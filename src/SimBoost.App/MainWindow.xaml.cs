using System.IO;
using System.Windows;
using Microsoft.Win32;
using SimBoost.Core;
using SimBoost.Windows;

namespace SimBoost.App;

public partial class MainWindow : Window
{
    private sealed record GameRow(string Name, string Source, string InstallDir, string? Executable, GameInstall Game);
    private sealed record ProcessView(string Name, string Category, double Cpu, long Ram, long Disk, string? Publisher, string Reason);
    private sealed record RunningView(GameCandidate Candidate)
    {
        public override string ToString() => $"{Candidate.Game.Name}: {Candidate.Process.Path}";
    }

    private readonly AppConfig _config;
    private readonly string? _configWarning;
    private ScanResult? _scan;

    public MainWindow()
    {
        InitializeComponent();
        (_config, _configWarning) = ConfigStore.Load(ConfigStore.DefaultPath);
        Loaded += async (_, _) => await RefreshAsync();
    }

    public static string ReportText(ScanResult scan) => Report.Build(
        scan.Hardware, scan.Games, scan.Processes, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    private async Task RefreshAsync()
    {
        RefreshButton.IsEnabled = false;
        Status.Text = "Lettura in corso...";
        try
        {
            _scan = await Task.Run(() => Scanner.Scan(_config));
            HardwareText.Text = Report.Hardware(_scan.Hardware);
            GamesGrid.ItemsSource = _scan.Games
                .Select(g => new GameRow(g.Name, g.Source, g.InstallDir, Path.GetFileName(_config.ExecutableFor(g)), g)).ToList();
            RunningList.ItemsSource = _scan.Running.Select(c => new RunningView(c)).ToList();
            ProcessGrid.ItemsSource = _scan.Processes.Select(r => new ProcessView(
                r.Process.Name, Report.Label(r.Classification.Category), r.Usage?.CpuPercent ?? 0,
                r.Process.MemoryBytes >> 20, (r.Usage?.DiskBytesPerSecond ?? 0) >> 10,
                r.Process.Publisher, r.Classification.Reason)).ToList();
            ExportButton.IsEnabled = true;
            Status.Text = _configWarning ?? $"Letto alle {DateTime.Now:HH:mm:ss}.";
        }
        catch (Exception error)
        {
            Status.Text = "Lettura non riuscita: " + error.Message;
        }
        finally { RefreshButton.IsEnabled = true; }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAsync();

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { FileName = "SimBoost-report.txt", Filter = "Testo|*.txt" };
        if (_scan is null || dialog.ShowDialog(this) != true) return;
        Try(() => File.WriteAllText(dialog.FileName, ReportText(_scan)));
    }

    private async void AddGame_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Scegli la cartella del gioco" };
        if (dialog.ShowDialog(this) != true) return;
        _config.ManualGames.Add(new(Path.GetFileName(dialog.FolderName), dialog.FolderName, "A mano"));
        if (Try(() => ConfigStore.Save(_config, ConfigStore.DefaultPath))) await RefreshAsync();
    }

    private async void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (RunningList.SelectedItem is not RunningView { Candidate: var candidate })
        {
            Status.Text = "Seleziona prima un processo in \"In esecuzione adesso\".";
            return;
        }
        _config.Confirm(candidate.Game, candidate.Process.Path!);
        if (Try(() => ConfigStore.Save(_config, ConfigStore.DefaultPath))) await RefreshAsync();
    }

    private bool Try(Action action)
    {
        try { action(); return true; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Status.Text = "Non riesco a salvare: " + e.Message;
            return false;
        }
    }
}
