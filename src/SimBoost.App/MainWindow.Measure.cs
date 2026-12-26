using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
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
        NextRun.Text = $"Prossima prova: {_comparison.Runs.Count + 1}, configurazione {_comparison.NextSide}";
        ResultText.Text = _comparison.Runs.Count == 0 ? "" : _comparison.Summary();
    }

    private void SaveComparison() => Try(() =>
        AtomicFile.Write(Path.Combine(MeasureFolder, "confronto.json"), _comparison.ToJson()));

    // Ciò che SimBoost sta facendo durante la prova: se cambia dentro un lato, il confronto lo segnala.
    private string Setup()
    {
        var used = _config.For(_scan?.Running is [var running, ..] ? running.Game.Name : null);
        return used.RealMode
            ? $"vere;rallenta={used.SlowBackground};piano={used.PowerPlan};usb={used.UsbSuspend};priorità={used.GamePriority}/{used.GamePriorityHigh}"
            : "simulazione";
    }

    private async void Measure_Click(object? sender, RoutedEventArgs? e)
    {
        if (_measuring is not null) { _measuring.Cancel(); return; }
        var game = MeasureGame.Text.Trim();
        if (game.Length == 0 && _scan?.Running is [var running, ..]) MeasureGame.Text = game = running.Process.Name;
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
                _comparison.Runs.Add(new(side, metrics, DateTime.Now, setup));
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
