using System.IO;
using System.Windows;
using SimBoost.Core;
using SimBoost.Windows;

namespace SimBoost.App;

public partial class App : Application
{
    private Mutex? _single;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // --report <file>: legge tutto, scrive il report ed esce, senza finestra.
        if (e.Args is ["--report", var path])
        {
            try
            {
                var (config, _) = ConfigStore.Load(ConfigStore.DefaultPath);
                File.WriteAllText(path, global::SimBoost.App.MainWindow.ReportText(Scanner.Scan(config)));
                Shutdown(0);
            }
            catch (Exception error)
            {
                File.WriteAllText(path, "ERRORE: " + error);
                Shutdown(1);
            }
            return;
        }

        // --measure <gioco.exe> <secondi> <risultato> [--no-display]: una prova senza finestra.
        if (e.Args is ["--measure", var process, var seconds, var result, .. var rest] && int.TryParse(seconds, out var duration))
        {
            var capture = await PresentMon.CaptureAsync(process, duration, result + ".csv", CancellationToken.None,
                trackDisplay: rest is not ["--no-display"]);
            File.WriteAllText(result, capture.Metrics?.ToString() ?? "ERRORE: " + capture.Message);
            Shutdown(capture.Metrics is null ? 1 : 0);
            return;
        }

        // Una sola copia alla volta, così due processi non scrivono lo stesso journal.
        _single = new Mutex(true, @"Local\SimBoost", out var first);
        if (!first)
        {
            if (e.Args is not ["--restore"]) MessageBox.Show("SimBoost è già aperto.", "SimBoost");
            Shutdown(0);
            return;
        }

        // --restore: lanciato al prossimo accesso dalla voce di avvio.
        if (e.Args is ["--restore"])
        {
            var service = new RestoreService();
            service.RestoreAll();
            var live = new LiveService();
            live.RestoreNow();
            Shutdown(service.Changes.Pending.Count + live.Changes.Pending.Count == 0 ? 0 : 1);
            return;
        }

        // --demo-start: avvia la sessione di prova ed esce senza ripristinare, come un crash.
        if (e.Args is ["--demo-start"])
        {
            var service = new RestoreService();
            service.StartDemo();
            Shutdown(service.Changes.Pending.Count == RestoreService.Demo.Count ? 0 : 1);
            return;
        }

        var window = new global::SimBoost.App.MainWindow();
        window.Show();
        if (e.Args is ["--screenshot", var folder])
        {
            await window.ScreenshotsAsync(folder);
            window.Close();
        }
    }

    private void Open_Click(object sender, RoutedEventArgs e) => Links.Open((sender as System.Windows.Controls.Button)?.Tag as string);

    // Spegnimento o disconnessione di Windows.
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        (MainWindow as global::SimBoost.App.MainWindow)?.Stop("Ripristino allo spegnimento.");
        base.OnSessionEnding(e);
    }
}
