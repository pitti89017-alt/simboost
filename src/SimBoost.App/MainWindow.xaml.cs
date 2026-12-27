using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using SimBoost.Core;
using SimBoost.Windows;

namespace SimBoost.App;

public partial class MainWindow : Window
{
    private sealed record GameRow(string Name, string Source, string InstallDir, string Mark, Brush Colour, string State);
    private sealed record ProcessView(string? Path, string Name, string Category, double Cpu, long Ram, long Disk, string? Publisher, string Reason);
    private sealed record RunningView(GameCandidate Candidate)
    {
        public override string ToString() => $"{Candidate.Game.Name}: {Candidate.Process.Path}";
    }

    private AppConfig _config;
    private readonly string? _configWarning;
    private sealed record ValueRow(string Name, string? Now, string? Original);

    private const int HotKeyId = 1, MeasureKeyId = 2, WmHotKey = 0x0312;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    private readonly RestoreService _restore = new();
    private readonly LiveService _live = new();
    private bool _closed;
    private IReadOnlyList<Tutorial> _tutorials = [];
    private ScanResult? _scan;

    public MainWindow()
    {
        InitializeComponent();
        WatchMotion();
        (_config, _configWarning) = ConfigStore.Load(ConfigStore.DefaultPath);
        Closing += (_, _) => Stop("Ripristino alla chiusura.");
    }

    // Ctrl+Alt+R funziona anche con un gioco in primo piano; è RegisterHotKey, non un hook.
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        const uint alt = 1, control = 2, noRepeat = 0x4000;
        var handle = new WindowInteropHelper(this).Handle;
        DarkTitleBar(handle);
        HwndSource.FromHwnd(handle)!.AddHook((nint window, int message, nint w, nint l, ref bool handled) =>
        {
            if (message == WmHotKey && w == HotKeyId)
            {
                handled = true;
                RestoreAll("Ripristino da tastiera.");
            }
            if (message == WmHotKey && w == MeasureKeyId)
            {
                handled = true;
                Measure_Click(null, null);
            }
            return 0;
        });
        if (!RegisterHotKey(handle, HotKeyId, control | alt | noRepeat, 'R'))
            AddLog(["Ctrl+Alt+R è già usata da un altro programma."]);
        if (!RegisterHotKey(handle, MeasureKeyId, control | alt | noRepeat, 'M'))
            AddLog(["Ctrl+Alt+M è già usata da un altro programma."]);
    }

    /// <summary>Ripristina le prove finte e le modifiche vere.</summary>
    public void RestoreAll(string reason) => Restore(reason, _live.RestoreNow);

    /// <summary>Chiusura o spegnimento: dopo non si applica più nulla.</summary>
    public void Stop(string reason)
    {
        _closed = true;
        _measuring?.Cancel();
        AdviceProbe.KeepAwake(false);
        Restore(reason, _live.Stop);
    }

    private void Restore(string reason, Func<IReadOnlyList<string>> live)
    {
        try
        {
            List<string> lines = [.. live()];
            if (_restore.Changes.Pending.Count > 0) lines.AddRange(_restore.RestoreAll());
            if (_live.Changes.Warning is { } a) lines.Add(a);
            if (_restore.Changes.Warning is { } b) lines.Add(b);
            if (lines.Count > 0) AddLog([reason, .. lines]);
        }
        catch (Exception error) { AddLog([$"{reason} Non riuscito: {error.Message}"]); }
        ShowValues();
    }

    // Controllo leggero ogni 3 secondi: non servono privilegi di amministratore.
    private async Task WatchAsync()
    {
        while (!_closed)
        {
            try
            {
                var games = _scan?.Games ?? [];
                var config = AppConfig.FromJson(_config.ToJson());
                AddLog(await Task.Run(() => _live.Tick(games, config)));
                ShowSession(_live.Session.Active);
                SessionReport.ItemsSource = _live.LastSession;
                InstallIfHidden();
                if (_scan is not null) ShowRunning(_live.Running);
                ShowGuide();
                // Qui, sul thread della finestra: la richiesta vale per il thread che la fa.
                AdviceProbe.KeepAwake(!_closed && _live.Session is { Active: true, Paused: false }
                    && _config is { RealMode: true, KeepAwake: true });
            }
            catch (Exception error)
            {
                SessionText.Text = "Controllo\nnon riuscito.";
                HeroText.Text = error.Message;
            }
            await Task.Delay(3000);
        }
    }

    private void ShowOptions()
    {
        var game = SelectedGame;
        var shown = _config.For(game);
        SlowBox.IsChecked = shown.SlowBackground;
        PlanBox.IsChecked = shown.PowerPlan;
        UsbBox.IsChecked = shown.UsbSuspend;
        GameBox.IsChecked = shown.GamePriority;
        HighBox.IsChecked = shown.GamePriorityHigh;
        AwakeBox.IsChecked = _config.KeepAwake;
        AwakeBox.IsEnabled = game is null;
        ProfileText.Text = game is null ? ""
            : _config.Profiles.ContainsKey(game) ? "Questo gioco ha opzioni proprie." : "Usa le opzioni generali: cambiane una per dargli le sue.";
        DropProfileButton.IsEnabled = game is not null && _config.Profiles.ContainsKey(game);
        ShowSwitch();
    }

    private void Option_Click(object sender, RoutedEventArgs e)
    {
        var options = new GameProfile(SlowBox.IsChecked == true, PlanBox.IsChecked == true,
            UsbBox.IsChecked == true, GameBox.IsChecked == true, HighBox.IsChecked == true);
        if (SelectedGame is { } game) _config.Profiles[game] = options;
        else
        {
            (_config.SlowBackground, _config.PowerPlan, _config.UsbSuspend, _config.GamePriority, _config.GamePriorityHigh) = options;
            _config.KeepAwake = AwakeBox.IsChecked == true;
        }
        ApplyChange();
        ShowOptions();
    }

    private void ApplyChange()
    {
        Try(() => ConfigStore.Save(_config, ConfigStore.DefaultPath));
        try { AddLog(_live.Reset()); }
        catch (Exception error) { AddLog([$"Ripristino non riuscito: {error.Message}"]); }
    }

    private async void Category_Click(object sender, RoutedEventArgs e)
    {
        if (ProcessGrid.SelectedItem is not ProcessView { Path: { } path }) return;
        foreach (var old in _config.CategoryChoices.Keys.Where(k => WinPath.Same(k, path)).ToList())
            _config.CategoryChoices.Remove(old);
        if (Enum.TryParse<Category>((string)((System.Windows.Controls.MenuItem)sender).Tag, out var choice))
            _config.CategoryChoices[path] = choice;
        ApplyChange();
        await RefreshAsync();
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
        _still = true;
        while (_scan is null) await Task.Delay(500);
        TabItem[] pages = [.. Tabs.Items.Cast<TabItem>().SelectMany(t =>
            t.Content is TabControl sub ? sub.Items.Cast<TabItem>() : [t])];
        var number = 0;
        foreach (var page in pages)
        {
            Go(page);
            await SaveImageAsync(folder, ++number);
        }
        // La Partenza anche alla misura minima: lì le sovrapposizioni si vedono.
        (Width, Height) = (MinWidth, MinHeight);
        Go(SessionTab);
        await SaveImageAsync(folder, ++number);
    }

    private async Task SaveImageAsync(string folder, int number)
    {
        await Task.Delay(700);
        var root = (FrameworkElement)Content;
        var image = new RenderTargetBitmap((int)root.ActualWidth * 2, (int)root.ActualHeight * 2, 192, 192, PixelFormats.Pbgra32);
        image.Render(root);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var file = File.Create(Path.Combine(folder, $"scheda-{number:00}.png"));
        encoder.Save(file);
    }

    public static string ReportText(ScanResult scan) => Report.Build(
            scan.Hardware, scan.Games, scan.Processes, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))
        + "\nAttività e diagnosi:\n"
        + string.Concat(scan.Activity.Concat(scan.Diagnosis).Select(f => $"- [{FindingView.Label(f.Status)}] {f.Title}: {f.Detail}\n"));

    private void LoadTutorials()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "Tutorial SimBoost.md");
        try { _tutorials = Tutorials.Parse(File.ReadAllText(file)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            AddLog([$"Tutorial non letti: {e.Message}"]);
        }
        ShowTutorials();
    }

    private void ShowTutorials()
    {
        var search = SearchBox.Text.Trim();
        TutorialList.ItemsSource = _tutorials
            .Where(t => ShowAllBox.IsChecked == true || _scan is null || Tutorials.Applies(t, _scan.Hardware))
            .Where(t => search.Length == 0 || $"{t.Section} {t.Title} {t.Body}".Contains(search, StringComparison.CurrentCultureIgnoreCase))
            .Select(t => new TutorialView(t, _config.DoneTutorials.Contains(t.Title)))
            .ToList();
    }

    private void Tutorial_Filter(object sender, RoutedEventArgs e)
    {
        if (IsInitialized && TutorialList is not null) ShowTutorials();
    }

    private void Done_Click(object sender, RoutedEventArgs e)
    {
        var box = (CheckBox)sender;
        var title = (string)box.Tag;
        _config.DoneTutorials.Remove(title);
        if (box.IsChecked == true) _config.DoneTutorials.Add(title);
        Try(() => ConfigStore.Save(_config, ConfigStore.DefaultPath));
        ShowTutorials();
    }

    private void Open_Click(object sender, RoutedEventArgs e) => Links.Open((sender as System.Windows.Controls.Button)?.Tag as string);

    // Solo su richiesta: apre il browser.
    private void Source_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as System.Windows.Controls.Button)?.Tag is string url && url.StartsWith("https://"))
            Links.Start(new(url) { UseShellExecute = true });
    }

    private async Task RefreshAsync()
    {
        RefreshButton.IsEnabled = false;
        Status.Text = "Lettura in corso...";
        try
        {
            _scan = await Task.Run(() => Scanner.Scan(_config));
            HardwareText.Text = Report.Hardware(_scan.Hardware);
            GamesList.ItemsSource = _scan.Games.Select(Card).ToList();
            GamesEmpty.Visibility = _scan.Games.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ShowRunning(_scan.Running);
            ProcessGrid.ItemsSource = _scan.Processes.Select(r => new ProcessView(
                r.Process.Path, r.Process.Name, Report.Label(r.Classification.Category), r.Usage?.CpuPercent ?? 0,
                r.Process.MemoryBytes >> 20, (r.Usage?.DiskBytesPerSecond ?? 0) >> 10,
                r.Process.Publisher, r.Classification.Reason)).ToList();
            ActivityList.ItemsSource = _scan.Activity.Select(f => new FindingView(f)).ToList();
            DiagnosisList.ItemsSource = _scan.Diagnosis.Select(f => new FindingView(f)).ToList();
            ShowChecks(_scan);
            ShowTutorials();
            ShowProfiles();
            ExportButton.IsEnabled = true;
            Status.Text = _configWarning ?? $"Letto alle {DateTime.Now:HH:mm:ss}.";
        }
        catch (Exception error)
        {
            Status.Text = "Lettura non riuscita: " + error.Message;
        }
        finally { RefreshButton.IsEnabled = true; }
    }

    // In Partenza: gli avvisi per nome, il resto in un conteggio. Il dettaglio è in Controlli.
    private void ShowChecks(ScanResult scan)
    {
        var all = scan.Activity.Concat(scan.Diagnosis).ToList();
        var shown = all.Where(f => f.Status == FindingStatus.Warning).Take(3).ToList();
        var fine = all.Count(f => f.Status == FindingStatus.Ok);
        if (fine > 0) shown.Add(new($"{fine} controlli a posto", FindingStatus.Ok, "L'elenco è in Controlli."));
        CheckList.ItemsSource = shown.Select(f => new FindingView(f)).ToList();
    }

    private GameRow Card(GameInstall game)
    {
        var confirmed = Path.GetFileName(_config.ExecutableFor(game));
        return new(game.Name, game.Source, game.InstallDir, confirmed is null ? "!" : "✓",
            (Brush)FindResource(confirmed is null ? "Warn" : "Ok"),
            confirmed is null ? "Aprilo una volta e conferma l'eseguibile" : $"Pronto: {confirmed}");
    }

    // La lista si rifà solo quando cambia: la selezione dell'utente resta.
    private void ShowRunning(IReadOnlyList<GameCandidate> running)
    {
        var shown = RunningList.Items.Cast<RunningView>().Select(v => v.Candidate.Process.Path);
        if (!shown.SequenceEqual(running.Select(c => c.Process.Path)))
            RunningList.ItemsSource = running.Select(c => new RunningView(c)).ToList();
        var visible = running.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        (RunningPanel.Visibility, ConfirmButton.Visibility) = (visible, visible);
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAsync();

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { FileName = "SimBoost-report.txt", Filter = "Testo|*.txt" };
        if (_scan is null || dialog.ShowDialog(this) != true) return;
        Try(() => File.WriteAllText(dialog.FileName, ExportText(_scan)));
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
