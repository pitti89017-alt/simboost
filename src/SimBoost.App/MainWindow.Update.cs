using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using SimBoost.Core;
using SimBoost.Windows;

namespace SimBoost.App;

/// <summary>Aggiornamento da sola: solo col consenso, solo la copia installata, mai mentre si gioca.</summary>
public partial class MainWindow
{
    private (Release Release, string Setup)? _update;
    private bool _checkingUpdate;

    private static string UpdateFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SimBoost", "aggiornamento");

    // L'installer lascia il disinstallatore: una copia scompattata a mano non si aggiorna da sola.
    private static bool Installed => File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));

    private static Version Current => typeof(App).Assembly.GetName().Version!;

    private void ShowUpdateChoice()
    {
        VersionText.Text = $"Versione {Current.ToString(3)}";
        AutoUpdateBox.IsChecked = _config.AutoUpdate == true;
        AutoUpdateBox.IsEnabled = Installed;
        UpdateQuestion.Visibility = Installed && _config.AutoUpdate is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SetAutoUpdate(bool on)
    {
        _config.AutoUpdate = on;
        Try(() => ConfigStore.Save(_config, ConfigStore.DefaultPath));
        ShowUpdateChoice();
        if (on) _ = CheckUpdateAsync(alone: false);
        else
        {
            _update = null;
            UpdateButton.Visibility = Visibility.Collapsed;
        }
    }

    private void AutoUpdate_Click(object sender, RoutedEventArgs e) => SetAutoUpdate(AutoUpdateBox.IsChecked == true);

    private void UpdateYes_Click(object sender, RoutedEventArgs e) => SetAutoUpdate(true);

    private void UpdateNo_Click(object sender, RoutedEventArgs e) => SetAutoUpdate(false);

    // All'avvio e poi ogni 6 ore.
    private async Task UpdateLoopAsync()
    {
        for (var first = true; !_closed; first = false)
        {
            await CheckUpdateAsync(alone: first);
            await Task.Delay(TimeSpan.FromHours(6));
        }
    }

    private async Task CheckUpdateAsync(bool alone)
    {
        if (_config.AutoUpdate != true || !Installed || _checkingUpdate || _still) return;
        _checkingUpdate = true;
        try
        {
            using var client = new UpdateClient();
            var release = await client.LatestAsync(CancellationToken.None);
            if (release is null || !Updates.IsNewer(release, Current)) return;
            _update = (release, await client.DownloadAsync(release, UpdateFolder, CancellationToken.None));
            AddLog([$"Scaricata la versione {release.Version}."]);
            UpdateButton.Content = $"Aggiorna alla {release.Version}";
            UpdateButton.Visibility = Visibility.Visible;
            if (alone) InstallUpdate(byHand: false);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException
            or InvalidDataException or UnauthorizedAccessException)
        {
            AddLog([$"Aggiornamento non riuscito: {e.Message}"]);
        }
        finally { _checkingUpdate = false; }
    }

    // Con la finestra chiusa nell'icona si installa senza chiedere.
    private void InstallIfHidden()
    {
        if (_update is not null && !IsVisible) InstallUpdate(byHand: false);
    }

    private void Update_Click(object sender, RoutedEventArgs e) => InstallUpdate(byHand: true);

    private void InstallUpdate(bool byHand)
    {
        if (_closed || _update is not var (release, setup) || _config.AutoUpdate != true) return;
        if (_live.Session.Active || _measuring is not null
            || _live.Changes.Pending.Count + _restore.Changes.Pending.Count > 0)
        {
            if (byHand) Status.Text = "Aggiornamento rimandato: chiudi il gioco, finisci la prova o ripristina.";
            return;
        }
        var attempted = Path.Combine(UpdateFolder, "tentata.txt");
        try
        {
            if (!byHand && !Updates.MayInstallAlone(release, File.Exists(attempted) ? File.ReadAllText(attempted) : null)) return;
            File.WriteAllText(attempted, release.Version.ToString());
            // L'installer chiude l'app (--quit), la sostituisce e la riapre com'era.
            Process.Start(new ProcessStartInfo(setup,
                ["/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/RIAPRI=" + (IsVisible ? "finestra" : "tray")])
                { UseShellExecute = false });
            _update = null;
            AddLog([$"Installo la versione {release.Version}."]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or Win32Exception)
        {
            AddLog([$"Aggiornamento non avviato: {e.Message}"]);
        }
    }
}
