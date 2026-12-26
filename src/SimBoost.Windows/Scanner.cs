using System.Runtime.Versioning;
using SimBoost.Core;

namespace SimBoost.Windows;

public sealed record ScanResult(
    HardwareProfile Hardware, IReadOnlyList<GameInstall> Games,
    IReadOnlyList<GameCandidate> Running, IReadOnlyList<ProcessRow> Processes,
    IReadOnlyList<Finding> Activity, IReadOnlyList<Finding> Diagnosis);

[SupportedOSPlatform("windows")]
public static class Scanner
{
    public static ScanResult Scan(AppConfig config)
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var hardware = HardwareProbe.Collect();
        var games = GameProbe.Find(config.ManualGames);

        var before = ProcessProbe.Snapshot(windows);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Thread.Sleep(1000);
        var processes = ProcessProbe.Snapshot(windows);
        var usage = UsageCalculator.Compute(before, processes, clock.Elapsed, Environment.ProcessorCount);

        var classes = new Classifier(ProcessRules.Default, windows, games.Select(g => g.InstallDir).ToList(),
                new Dictionary<string, Category>(config.CategoryChoices, StringComparer.OrdinalIgnoreCase))
            .Classify(processes);
        var rows = processes.Select(p => new ProcessRow(p, classes[p.Pid], usage.GetValueOrDefault(p.Pid)))
            .OrderByDescending(r => r.Usage?.CpuPercent ?? 0).ToList();
        return new(hardware, games, GameProcessFinder.Find(processes, games), rows,
            ActivityCheck.Run(AdviceProbe.Flags(), rows),
            Diagnostics.Run(hardware, AdviceProbe.ChipsetVersion()));
    }
}
