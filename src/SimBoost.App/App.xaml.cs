using System.IO;
using System.Windows;
using SimBoost.Core;
using SimBoost.Windows;

namespace SimBoost.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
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
        new global::SimBoost.App.MainWindow().Show();
    }
}
