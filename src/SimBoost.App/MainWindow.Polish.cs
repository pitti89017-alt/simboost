using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using SimBoost.Core;
using SimBoost.Windows;

namespace SimBoost.App;

public partial class MainWindow
{
    private const string AllGames = "Tutti i giochi";
    private Tray? _tray;
    private bool _started;

    /// <summary>Avvia il controllo, con o senza finestra visibile.</summary>
    public async void Start(bool inTray)
    {
        if (_started) return;
        _started = true;
        _tray = new(Reveal, () => RestoreAll("Ripristino dall'icona."), Close);
        StateChanged += (_, _) => { if (WindowState == WindowState.Minimized) Hide(); };
        Closed += (_, _) => _tray.Dispose();
        // Crea la finestra anche se nascosta: servono le scorciatoie da tastiera.
        new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();

        // Voci rimaste nel journal: l'app è stata chiusa male.
        RestoreAll("Ripristino dopo una chiusura imprevista.");
        if (_configWarning is not null) AddLog([_configWarning]);
        Try(() => AutoStartBox.IsChecked = AutoStart.Enabled);
        Go(_config.FirstRunDone ? SessionTab : GuideTab);
        if (!inTray) Show();
        ShowOptions();
        LoadTutorials();
        LoadComparison();
        ShowUpdateChoice();
        _ = UpdateLoopAsync();
        await RefreshAsync();
        await WatchAsync();
    }

    public void Reveal()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private string? SelectedGame => ProfileBox.SelectedItem as string is { } name && name != AllGames ? name : null;

    private void ShowProfiles()
    {
        var selected = SelectedGame;
        var names = new[] { AllGames }.Concat((_scan?.Games ?? []).Select(g => g.Name).Concat(_config.Profiles.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase)).ToList();
        ProfileBox.ItemsSource = names;
        ProfileBox.SelectedItem = names.Contains(selected ?? AllGames) ? selected ?? AllGames : AllGames;
    }

    private void Profile_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (IsInitialized && ProfileBox.SelectedItem is not null) ShowOptions();
    }

    private void DropProfile_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedGame is not { } game) return;
        _config.Profiles.Remove(game);
        ApplyChange();
        ShowOptions();
    }

    private void Switch_Click(object sender, RoutedEventArgs e)
    {
        if (!_config.RealMode && MessageBox.Show(this,
                "Durante il gioco SimBoost cambierà davvero priorità dei programmi e impostazioni di alimentazione, "
                + "e le rimetterà com'erano alla chiusura. Hai già provato il ripristino con la sessione di prova?",
                "SimBoost", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        _config.RealMode = !_config.RealMode;
        ApplyChange();
        ShowOptions();
    }

    private void Simulation_Click(object sender, RoutedEventArgs e)
    {
        if (_config.RealMode) Switch_Click(sender, e);
        ShowSwitch();
    }

    // Se l'avviso viene rifiutato, il selettore torna dov'era.
    private void Live_Click(object sender, RoutedEventArgs e)
    {
        if (!_config.RealMode) Switch_Click(sender, e);
        ShowSwitch();
    }

    private void TryRestore_Click(object sender, RoutedEventArgs e)
    {
        StartDemo_Click(sender, e);
        Go(LogTab);
    }

    private void ShowSwitch()
    {
        SwitchButton.Content = _config.RealMode ? "Torna in simulazione" : "Attiva le modifiche";
        ModeText.Text = _config.RealMode ? "Modifiche vere attive." : "Simulazione: non modifica nulla.";
        (_config.RealMode ? LiveRadio : SimulationRadio).IsChecked = true;
        ShowGuide();
        ShowLights();
    }

    private void AutoStart_Click(object sender, RoutedEventArgs e)
    {
        Try(() => AutoStart.Enabled = AutoStartBox.IsChecked == true);
        Try(() => AutoStartBox.IsChecked = AutoStart.Enabled);
    }

    private void ExportConfig_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { FileName = "SimBoost-configurazione.json", Filter = "Configurazione|*.json" };
        if (dialog.ShowDialog(this) == true) Try(() => File.WriteAllText(dialog.FileName, _config.ToJson()));
    }

    private async void ImportConfig_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Configurazione|*.json" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var (imported, summary) = AppConfig.Import(File.ReadAllText(dialog.FileName), _config);
            var lines = summary.Count == 0 ? "Nessun gioco o programma nel file."
                : string.Join('\n', summary.Take(30)) + (summary.Count > 30 ? $"\n... e altre {summary.Count - 30} voci" : "");
            if (MessageBox.Show(this, $"Il file contiene:\n\n{lines}\n\nLe modifiche vere resteranno spente. Importare?",
                    "SimBoost", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;
            _config = imported;
            ApplyChange();
            ShowOptions();
            ShowUpdateChoice();
            await RefreshAsync();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Status.Text = "Importazione non riuscita: " + error.Message;
        }
    }

    private void GuideDone_Click(object sender, RoutedEventArgs e)
    {
        _config.FirstRunDone = true;
        Try(() => ConfigStore.Save(_config, ConfigStore.DefaultPath));
        Go(SessionTab);
    }

    private void Checklist_Click(object sender, RoutedEventArgs e) => Links.Start(new ProcessStartInfo(
        Path.Combine(Environment.SystemDirectory, "notepad.exe"), $"\"{Path.Combine(AppContext.BaseDirectory, "PROVE-MANUALI.md")}\""));

    // Registro e misure finiscono nel report: un solo file da mandare.
    private string ExportText(ScanResult scan)
    {
        var text = ReportText(scan);
        if (_comparison.Runs.Count > 0) text += $"\nMisure ({_comparison.Game}):\n{_comparison.Summary()}";
        text += "\nRegistro:\n" + string.Join('\n', LogList.Items.Cast<object>().TakeLast(300));
        return WinPath.HideUser(text, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    }
}
