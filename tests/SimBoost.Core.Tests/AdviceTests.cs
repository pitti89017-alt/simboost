using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class AdviceTests
{
    private static Finding Named(IEnumerable<Finding> findings, string title) => findings.Single(f => f.Title == title);

    [Fact]
    public void Diagnosis_flags_slow_monitor_and_ram_and_never_guesses()
    {
        var profile = Fake.Profile(FormFactor.Desktop, GpuVendor.Nvidia) with { Ram = [new(8L << 30, 3600, 2133)] };
        var findings = Diagnostics.Run(profile, chipsetVersion: null);

        Assert.Equal(FindingStatus.Warning, Named(findings, "Frequenza del monitor").Status);
        Assert.Contains("165", Named(findings, "Frequenza del monitor").Detail);
        Assert.Equal(FindingStatus.Warning, Named(findings, "Velocità della RAM").Status);
        foreach (var manual in new[] { "VRR, V-SYNC e limite FPS", "Modalità gioco", "Pianificazione GPU (HAGS)", "Registrazione in background", "Resizable BAR", "Volante su porta USB diretta", "Temperature" })
            Assert.Equal(FindingStatus.Manual, Named(findings, manual).Status);
        Assert.All(findings.Where(f => f.Open is not null), f => Assert.True(SafeLinks.CanOpen(f.Open!)));
    }

    [Fact]
    public void Activity_reports_updates_reboot_scan_and_busy_programs()
    {
        var findings = ActivityCheck.Run(
            new(RebootRequired: true, UpdateInstalling: false, AntivirusScanning: null),
            [
                Row("steam.exe", io: 20_000_000),
                Row("SearchIndexer.exe", cpu: 9),
                Row("OneDrive.exe", io: 100),
                Row("TiWorker.exe", cpu: 12),
            ]);

        Assert.Equal(FindingStatus.Warning, Named(findings, "Riavvio in sospeso").Status);
        Assert.Equal(FindingStatus.Warning, Named(findings, "Aggiornamenti di Windows").Status);
        Assert.Equal(FindingStatus.Manual, Named(findings, "Scansione antivirus").Status);
        Assert.Equal(FindingStatus.Warning, Named(findings, "Steam").Status);
        Assert.Equal(FindingStatus.Warning, Named(findings, "Indicizzazione").Status);
        Assert.Equal(FindingStatus.Ok, Named(findings, "Sincronizzazione cloud").Status);
        Assert.Equal(FindingStatus.Manual, Named(findings, "Ottimizzazione recapito").Status);
    }

    [Fact]
    public void Session_monitor_names_who_disturbed_and_skips_the_game()
    {
        var monitor = new SessionMonitor();
        ProcessInfo At(int pid, string name, double cpu, long io) =>
            Proc.At(pid, @"C:\P\" + name, start: 1, cpuSeconds: cpu, io: io);
        var classes = new Dictionary<int, Classification>
        {
            [1] = new(Category.LeaveAlone, ""), [2] = new(Category.Slow, ""), [3] = new(Category.Untouchable, ""),
        };
        monitor.Add([At(1, "boh.exe", 0, 0), At(2, "chrome.exe", 0, 0), At(3, "sim.exe", 0, 0)], classes, gamePids: [3]);
        monitor.Add([At(1, "boh.exe", 30, 0), At(2, "chrome.exe", 5, 900_000_000), At(3, "sim.exe", 500, 0)], classes, gamePids: [3]);

        var report = monitor.Report(new Dictionary<int, IReadOnlyList<string>> { [1] = ["Servizio di prova"] }, networkBytes: 50_000_000);

        Assert.Contains(report, l => l.Contains("boh.exe") && l.Contains("30 s") && l.Contains("Servizio di prova"));
        Assert.Contains(report, l => l.Contains("chrome.exe") && l.Contains("858 MB"));
        Assert.DoesNotContain(report, l => l.Contains("sim.exe"));
        Assert.Contains(report, l => l.Contains("47 MB") && l.Contains("rete"));
    }

    [Fact]
    public void Session_monitor_with_nothing_relevant_says_so()
    {
        var report = new SessionMonitor().Report(new Dictionary<int, IReadOnlyList<string>>(), 0);
        Assert.Contains(report, l => l.Contains("Nessun programma"));
    }

    private static ProcessRow Row(string name, double cpu = 0, long io = 0) =>
        new(Proc.At(name.GetHashCode(), @"C:\P\" + name), new(Category.LeaveAlone, ""), new(cpu, io));
}
