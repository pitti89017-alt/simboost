using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.IO.Path;
using SimBoost.Core;
using SimBoost.Windows;

namespace SimBoost.App;

public partial class MainWindow
{
    private Comparison _comparison = new();
    private CancellationTokenSource? _measuring;

    private static string MeasureFolder => Path.Combine(Path.GetDirectoryName(ConfigStore.DefaultPath)!, "misure");

    private void LoadComparison()
    {
        var file = Path.Combine(MeasureFolder, "confronto.json");
        try { if (File.Exists(file)) _comparison = Comparison.FromJson(File.ReadAllText(file)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            AddLog([$"Confronto precedente non letto: {e.Message}"]);
        }
        MeasureGame.Text = _comparison.Game;
        AccessText.Text = PresentMon.Allowed() ? "" : PresentMon.AccessHelp;
        ShowComparison();
    }

    private void ShowComparison()
    {
        ShowGuide();
        ResultText.Text = _comparison.Runs.Count == 0 ? "" : _comparison.Summary();
        HeadlineText.Text = _comparison.Headline();
        WarningText.Text = string.Join('\n', _comparison.Warnings());
        NumberList.ItemsSource = _comparison.Results().Take(3).Select(r => new NumberView(
            r.Name.Replace(" (FPS)", ""), r.B.ToString("F0"), r.A.ToString("F0"), r.Verdict switch
            {
                Verdict.TooFew => $"servono {Comparison.RunsPerSide} prove per lato",
                Verdict.Better => "B meglio di A",
                Verdict.Worse => "B peggio di A",
                _ => "differenza dentro il rumore",
            })).ToList();
        var runs = _comparison.Runs;
        var next = new Comparison { Runs = [.. runs] };
        var cells = new List<RunCell>();
        for (var i = 0; i < Math.Max(6, runs.Count); i++)
        {
            var done = i < runs.Count;
            char side;
            if (done) side = runs[i].Side;
            else
            {
                side = next.NextSide;
                next.Runs.Add(new(side, new(0, 0, 0, 0, 0, null, null, null), default, ""));
            }
            cells.Add(new(side.ToString(), done ? $"prova {i + 1}" : "da fare",
                (Brush)FindResource(side == 'B' ? "Accent" : "Text"), done ? (Brush)FindResource("Raised") : Brushes.Transparent));
        }
        RunList.ItemsSource = cells;
        LoadChart();
    }

    private IReadOnlyList<double> _seriesA = [], _seriesB = [];

    // Il grafico mostra l'ultima prova di ogni lato, se il suo file c'è ancora.
    private void LoadChart()
    {
        IReadOnlyList<double> Read(char side)
        {
            if (_comparison.Runs.LastOrDefault(r => r.Side == side)?.Csv is not { } name) return [];
            try { return FrameCsv.Series(File.ReadAllText(Path.Combine(MeasureFolder, Path.GetFileName(name))), 400); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
        }
        (_seriesA, _seriesB) = (Read('A'), Read('B'));
        ChartPanel.Visibility = _seriesA.Count + _seriesB.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        DrawChart();
    }

    private void Chart_SizeChanged(object sender, SizeChangedEventArgs e) => DrawChart();

    private void DrawChart()
    {
        Chart.Children.Clear();
        double width = Chart.ActualWidth, height = Chart.ActualHeight;
        var top = _seriesA.Concat(_seriesB).DefaultIfEmpty(0).Max();
        ChartScale.Text = $"tempo di ogni fotogramma, in alto {top:F0} ms";
        if (width <= 0 || top <= 0) return;
        for (var i = 0; i < 4; i++)
            Chart.Children.Add(new Line { X2 = width, Y1 = height * i / 3, Y2 = height * i / 3, Stroke = (Brush)FindResource("Line"), StrokeThickness = 1 });
        foreach (var (series, brush) in new[] { (_seriesA, (Brush)Brushes.Gray), (_seriesB, (Brush)FindResource("Accent")) })
        {
            if (series.Count < 2) continue;
            Chart.Children.Add(new Polyline
            {
                Stroke = brush, StrokeThickness = 1.4, StrokeLineJoin = PenLineJoin.Round,
                Points = new(series.Select((v, i) => new Point(width * i / (series.Count - 1), height - v / top * (height - 2)))),
            });
        }
    }

    private string _foundGame = "";

    // Un passo alla volta. Il gioco aperto finisce da solo nella casella, se l'utente non ha scritto altro.
    private void ShowGuide()
    {
        var open = MeasureGuide.PickGame(_live.Running, _config);
        var typed = MeasureGame.Text.Trim();
        if (_comparison.Runs.Count == 0 && open is not null && (typed.Length == 0 || typed == _foundGame))
            MeasureGame.Text = _foundGame = open;
        typed = MeasureGame.Text.Trim();
        // Il nome scritto vale solo se quel programma è aperto davvero (anche se non è nell'elenco dei giochi).
        var step = MeasureGuide.Next(_comparison, IsOpen(typed) ? typed : open, _config.RealMode);
        (NextRun.Text, GuideText.Text) = (step.Title, step.Text);
    }

    // Solo l'elenco dei nomi: non apre il processo.
    private static bool IsOpen(string exe)
    {
        if (!FrameCsv.IsProcessName(exe)) return false;
        var found = System.Diagnostics.Process.GetProcessesByName(exe[..^4]);
        foreach (var process in found) process.Dispose();
        return found.Length > 0;
    }

    private void Game_Changed(object sender, TextChangedEventArgs e)
    {
        if (IsInitialized && GuideText is not null) ShowGuide();
    }

    private void SaveComparison() => Try(() =>
        AtomicFile.Write(Path.Combine(MeasureFolder, "confronto.json"), _comparison.ToJson()));

    // Ciò che SimBoost sta facendo durante la prova: se cambia dentro un lato, il confronto lo segnala.
    private string Setup()
    {
        var used = _config.For(_live.Running is [var running, ..] ? running.Game.Name : null);
        return used.RealMode
            ? $"vere;rallenta={used.SlowBackground};piano={used.PowerPlan};usb={used.UsbSuspend};priorità={used.GamePriority}/{used.GamePriorityHigh}"
            : "simulazione";
    }

    private async void Measure_Click(object? sender, RoutedEventArgs? e)
    {
        if (_measuring is not null) { _measuring.Cancel(); return; }
        var game = MeasureGame.Text.Trim();
        if (game.Length == 0 && MeasureGuide.PickGame(_live.Running, _config) is { } open) MeasureGame.Text = game = open;
        if (!FrameCsv.IsProcessName(game))
        {
            MeasureStatus.Text = "Scrivi il nome dell'eseguibile del gioco, per esempio gioco.exe.";
            return;
        }
        if (_comparison.Runs.Count > 0 && !game.Equals(_comparison.Game, StringComparison.OrdinalIgnoreCase))
        {
            MeasureStatus.Text = $"Il confronto in corso è su {_comparison.Game}: premi \"Ricomincia da capo\" per cambiare gioco.";
            return;
        }
        var seconds = int.Parse((string)((ComboBoxItem)DurationBox.SelectedItem).Content);
        var (side, setup) = (_comparison.NextSide, Setup());
        using var cancel = _measuring = new CancellationTokenSource();
        MeasureButton.Content = "Annulla la prova";
        try
        {
            MeasureStatus.Text = $"Configurazione {side}: la prova parte tra 10 secondi.";
            await Task.Delay(TimeSpan.FromSeconds(10), cancel.Token);
            MeasureStatus.Text = $"Registro per {seconds} secondi.";
            SystemSounds.Asterisk.Play();
            var csv = Path.Combine(MeasureFolder, $"{DateTime.Now:yyyyMMdd-HHmmss}-{side}.csv");
            var capture = await PresentMon.CaptureAsync(game, seconds, csv, cancel.Token);
            SystemSounds.Asterisk.Play();
            if (capture.Metrics is { } metrics)
            {
                _comparison.Game = game;
                _comparison.Runs.Add(new(side, metrics, DateTime.Now, setup, Path.GetFileName(csv)));
                SaveComparison();
                ShowComparison();
            }
            MeasureStatus.Text = capture.Message;
        }
        catch (OperationCanceledException) { MeasureStatus.Text = "Prova annullata."; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            MeasureStatus.Text = "Prova non riuscita: " + error.Message;
        }
        finally
        {
            _measuring = null;
            MeasureButton.Content = "Avvia prova (Ctrl+Alt+M)";
        }
    }

    private void DropRun_Click(object sender, RoutedEventArgs e)
    {
        if (_comparison.Runs.Count == 0) return;
        _comparison.Runs.RemoveAt(_comparison.Runs.Count - 1);
        SaveComparison();
        ShowComparison();
    }

    private void ResetRuns_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Cancellare tutte le prove di questo confronto?", "SimBoost", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        _comparison = new();
        SaveComparison();
        ShowComparison();
    }
}
