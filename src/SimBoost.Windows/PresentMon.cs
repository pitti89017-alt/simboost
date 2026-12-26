using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Principal;
using SimBoost.Core;

namespace SimBoost.Windows;

public sealed record Capture(Metrics? Metrics, string Message);

/// <summary>Avvia PresentMon di Intel, mai con privilegi elevati.</summary>
[SupportedOSPlatform("windows")]
public static class PresentMon
{
    // Versione 2.6.1: se il file accanto a SimBoost è un altro, non viene avviato.
    private const string Hash = "809c339627136cb618b1c702a330045614d90bed42a9a4c74f0d817d8142845a";

    // Il gruppo si indica con il suo SID: il nome cambia con la lingua di Windows.
    public const string AccessHelp =
        "Per misurare, il tuo utente deve stare nel gruppo Windows \"Performance Log Users\". "
        + "Una volta sola: apri PowerShell come amministratore ed esegui  "
        + "Add-LocalGroupMember -SID S-1-5-32-559 -Member \"$env:USERNAME\"  "
        + "(se l'amministratore è un altro account, scrivi il tuo nome utente al posto di $env:USERNAME), poi esci da Windows e rientra.";

    public static string Executable => Path.Combine(AppContext.BaseDirectory, "PresentMon.exe");

    public static bool Allowed()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var user = new WindowsPrincipal(identity);
        return user.IsInRole(new SecurityIdentifier("S-1-5-32-559")) || user.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static async Task<Capture> CaptureAsync(
        string process, int seconds, string csv, CancellationToken cancel, bool trackDisplay = true)
    {
        if (!FrameCsv.IsProcessName(process)) return new(null, "Scrivi il nome dell'eseguibile del gioco, per esempio gioco.exe.");
        if (!File.Exists(Executable)) return new(null, "PresentMon.exe non è accanto a SimBoost.");
        // Il file resta aperto in sola lettura fino all'avvio: nessuno può sostituirlo nel frattempo.
        using var pin = new FileStream(Executable, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (!Convert.ToHexString(SHA256.HashData(pin)).Equals(Hash, StringComparison.OrdinalIgnoreCase))
            return new(null, "PresentMon.exe non è quello previsto: non lo avvio.");

        Directory.CreateDirectory(Path.GetDirectoryName(csv)!);
        var info = new ProcessStartInfo(Executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        foreach (var argument in new[]
        {
            "--process_name", process, "--output_file", csv, "--timed", seconds.ToString(), "--terminate_after_timed",
            "--session_name", "SimBoost", "--stop_existing_session", "--no_console_stats",
        })
            info.ArgumentList.Add(argument);
        // Senza schermo (macchina di prova) PresentMon riporta fotogrammi solo se non segue la visualizzazione.
        if (!trackDisplay)
            foreach (var argument in new[] { "--no_track_display", "--no_track_gpu", "--no_track_input" })
                info.ArgumentList.Add(argument);

        using var tool = Process.Start(info)!;
        var errors = tool.StandardError.ReadToEndAsync();
        var output = tool.StandardOutput.ReadToEndAsync();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromSeconds(seconds + 30));
        try { await tool.WaitForExitAsync(limit.Token); }
        catch (OperationCanceledException)
        {
            tool.Kill();
            return new(null, "Prova interrotta.");
        }

        var metrics = File.Exists(csv) ? FrameCsv.Analyze(await File.ReadAllTextAsync(csv, cancel)) : null;
        if (metrics is not null) return new(metrics, $"{metrics.Frames} fotogrammi registrati.");
        var said = $"{await errors} {await output}".Trim();
        return new(null, said.Contains("access denied", StringComparison.OrdinalIgnoreCase) ? AccessHelp
            : $"Nessun fotogramma di {process}: il gioco era aperto e in primo piano? {said}".Trim());
    }
}
