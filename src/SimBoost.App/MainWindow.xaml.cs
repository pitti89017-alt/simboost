using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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
    private sealed record ValueRow(string Name, string? Now, string? Original);

    private const int HotKeyId = 1, WmHotKey = 0x0312;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    private readonly RestoreService _restore = new();
    private ScanResult? _scan;

    public MainWindow()
    {
        InitializeComponent();
        (_config, _configWarning) = ConfigStore.Load(ConfigStore.DefaultPath);
        Loaded += async (_, _) =>
        {
            // Voci rimaste nel journal: l'app è stata chiusa male.
            RestoreAll("Ripristino dopo una chiusura imprevista.");
            await RefreshAsync();
        };
        Closing += (_, _) => RestoreAll("Ripristino alla chiusura.");
    }

    // Ctrl+Alt+R funziona anche con un gioco in primo piano; è RegisterHotKey, non un hook.
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        const uint alt = 1, control = 2, noRepeat = 0x4000;
        var handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(handle)!.AddHook((nint window, int message, nint w, nint l, ref bool handled) =>
        {
            if (message == WmHotKey && w == HotKeyId)
            {
                handled = true;
                RestoreAll("Ripristino da tastiera.");
            }
            return 0;
        });
        if (!RegisterHotKey(handle, HotKeyId, control | alt | noRepeat, 'R'))
            AddLog(["Ctrl+Alt+R è già usata da un altro programma."]);
    }

    public void RestoreAll(string reason)
    {
        try
        {
            if (_restore.Changes.Pending.Count > 0) AddLog([reason, .. _restore.RestoreAll()]);
            else if (_restore.Changes.Warning is { } warning) AddLog([warning]);
        }
        catch (Exception error) { AddLog([$"{reason} Non riuscito: {error.Message}"]); }
        ShowValues();
    }

    private void AddLog(IEnumerable<string> lines)
    {
        foreach (var line in lines) LogList.Items.Add($"{DateTime.Now:HH:mm:ss}  {line}");
    }

    private void ShowValues()
    {
        var pending = _restore.Changes.Pending.ToDictionary(p => p.Target, p => p.Original);
        ValuesGrid.ItemsSource = RestoreService.Demo
            .Select(d => new ValueRow(d.Name, _restore.Current(d.Target), pending.GetValueOrDefault(d.Target))).ToList();
    }

    private void StartDemo_Click(object sender, RoutedEventArgs e)
    {
        Try(() => AddLog(_restore.StartDemo()));
        ShowValues();
    }

    private void RestoreAll_Click(object sender, RoutedEventArgs e) => RestoreAll("Ripristina tutto.");

    /// <summary>Salva un'immagine di ogni scheda: serve a controllare la grafica nelle prove automatiche.</summary>
    public async Task ScreenshotsAsync(string folder)
    {
        Directory.CreateDirectory(folder);
        while (_scan is null) await Task.Delay(500);
        for (var i = 0; i < Tabs.Items.Count; i++)
        {
            Tabs.SelectedIndex = i;
            await Task.Delay(700);
            var image = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32);
            image.Render(this);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var file = File.Create(Path.Combine(folder, $"scheda-{i + 1}.png"));
            encoder.Save(file);
        }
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
