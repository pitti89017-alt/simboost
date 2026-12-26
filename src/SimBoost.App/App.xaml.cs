using System.Diagnostics;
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

        // --check-update <file>: cerca, scarica e controlla l'ultima versione, senza installarla.
        if (e.Args is ["--check-update", var answer])
        {
            try
            {
                using var client = new UpdateClient();
                var release = await client.LatestAsync(CancellationToken.None);
                var temporary = Directory.CreateTempSubdirectory("simboost-controllo").FullName;
                File.WriteAllText(answer, release is null ? "nessuna versione pubblicata"
                    : $"{release.Version} {Path.GetFileName(await client.DownloadAsync(release, temporary, CancellationToken.None))}");
                Directory.Delete(temporary, true);
                Shutdown(0);
            }
            catch (Exception error)
            {
                File.WriteAllText(answer, "ERRORE: " + error.Message);
                Shutdown(1);
            }
            return;
        }

        // --quit: chiede all'app aperta di ripristinare e uscire (installer e disinstallazione).
        if (e.Args is ["--quit"])
        {
            Shutdown(Quit() ? 0 : 1);
            return;
        }

        // Una sola copia alla volta, così due processi non scrivono lo stesso journal.
        _single = new Mutex(true, @"Local\SimBoost", out var first);
        // All'accesso --restore può essere ancora al lavoro: l'avvio automatico lo aspetta.
        if (!first && e.Args is ["--tray"]) first = Acquire(_single, TimeSpan.FromSeconds(60));
        if (!first)
        {
            if (e.Args is not (["--restore"] or ["--tray"])) Signal(ShowSignal);
            // --restore non ha potuto ripristinare nulla: non deve risultare riuscito.
            Shutdown(e.Args is ["--restore"] ? 1 : 0);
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
        MainWindow = window;
        Listen(ShowSignal, window.Reveal);
        Listen(QuitSignal, window.Close);
        DispatcherUnhandledException += (_, error) =>
        {
            window.Stop("Errore imprevisto: ripristino. " + error.Exception.Message);
            MessageBox.Show("SimBoost si è fermato per un errore e ha ripristinato le modifiche:\n" + error.Exception.Message, "SimBoost");
        };
        if (e.Args is ["--screenshot", var folder])
        {
            window.Start(inTray: false);
            await window.ScreenshotsAsync(folder);
            window.Close();
        }
        else window.Start(inTray: e.Args is ["--tray"]);
    }

    private const string ShowSignal = @"Local\SimBoost.apri", QuitSignal = @"Local\SimBoost.esci";
    private readonly List<EventWaitHandle> _signals = [];

    private void Listen(string name, Action action)
    {
        var signal = new EventWaitHandle(false, EventResetMode.AutoReset, name);
        _signals.Add(signal);
        ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => Dispatcher.BeginInvoke(action), null, Timeout.Infinite, false);
    }

    private static bool Signal(string name)
    {
        if (!EventWaitHandle.TryOpenExisting(name, out var signal)) return false;
        using (signal) return signal.Set();
    }

    private static bool Acquire(Mutex mutex, TimeSpan wait)
    {
        try { return mutex.WaitOne(wait); }
        catch (AbandonedMutexException) { return true; }
    }

    // Si aspetta la fine del processo: il blocco di copia unica si libera un attimo prima,
    // mentre l'eseguibile è ancora in uso.
    private static bool Quit()
    {
        using var own = Process.GetCurrentProcess();
        var others = Process.GetProcessesByName(own.ProcessName)
            .Where(p => p.Id != own.Id && p.SessionId == own.SessionId).ToList();
        if (others.Count == 0) return true;
        var limit = Stopwatch.StartNew();
        // Appena avviata, l'app potrebbe non essere ancora in ascolto: il segnale si ripete.
        while (limit.Elapsed < TimeSpan.FromSeconds(30))
        {
            Signal(QuitSignal);
            if (others.All(p => p.WaitForExit(500))) return true;
        }
        return false;
    }

    private void Open_Click(object sender, RoutedEventArgs e) => Links.Open((sender as System.Windows.Controls.Button)?.Tag as string);

    // Spegnimento o disconnessione di Windows.
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        (MainWindow as global::SimBoost.App.MainWindow)?.Stop("Ripristino allo spegnimento.");
        base.OnSessionEnding(e);
    }
}
