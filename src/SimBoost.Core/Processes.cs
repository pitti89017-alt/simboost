using System.Text.Json;

namespace SimBoost.Core;

public sealed record ProcessInfo(
    int Pid, int ParentPid, string Name, string? Path, string? Publisher,
    DateTime Started, TimeSpan CpuTime, long MemoryBytes, long IoBytes);

public enum Category { Untouchable, Slow, LeaveAlone }

public sealed record Classification(Category Category, string Reason);

public sealed record SlowRule(string Exe, string Publisher, string Kind);

public sealed record ProcessRules(IReadOnlyList<string> Untouchable, IReadOnlyList<SlowRule> Slow)
{
    public static ProcessRules Default { get; } = Load();

    private static ProcessRules Load()
    {
        using var stream = typeof(ProcessRules).Assembly.GetManifestResourceStream("process-rules.json")!;
        return JsonSerializer.Deserialize<ProcessRules>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}

public sealed class Classifier(
    ProcessRules rules, string windowsDir, IReadOnlyList<string> gameDirs,
    IReadOnlyDictionary<string, Category>? userChoices = null)
{
    public IReadOnlyDictionary<int, Classification> Classify(IReadOnlyList<ProcessInfo> processes)
    {
        var byPid = processes.DistinctBy(p => p.Pid).ToDictionary(p => p.Pid);
        var result = byPid.Values.ToDictionary(p => p.Pid, Own);

        foreach (var process in byPid.Values)
        {
            if (result[process.Pid].Category != Category.LeaveAlone || Chosen(process) is not null) continue;
            var seen = new HashSet<int> { process.Pid };
            var child = process;
            // Un padre nato dopo il figlio è un altro processo che ha riusato il PID.
            while (byPid.TryGetValue(child.ParentPid, out var parent) && parent.Started <= child.Started && seen.Add(parent.Pid))
            {
                var category = Own(parent).Category;
                if (category == Category.Untouchable) break;
                if (category == Category.Slow)
                {
                    if (process.Path is not null)
                        result[process.Pid] = new(Category.Slow, $"Avviato da {parent.Name}, che viene rallentato.");
                    break;
                }
                child = parent;
            }
        }
        return result;
    }

    private Category? Chosen(ProcessInfo p) =>
        p.Path is not null && userChoices?.TryGetValue(p.Path, out var choice) == true ? choice : null;

    private Classification Own(ProcessInfo p)
    {
        if (p.Path is not null && WinPath.IsUnder(p.Path, windowsDir))
            return new(Category.Untouchable, "Componente di Windows.");
        if (p.Path is not null && gameDirs.Any(d => WinPath.IsUnder(p.Path, d)))
            return new(Category.Untouchable, "Fa parte di un gioco.");
        if (rules.Untouchable.Contains(p.Name, StringComparer.OrdinalIgnoreCase))
            return new(Category.Untouchable, "Nella lista intoccabili (audio, sicurezza, anti-cheat, guida, VR, launcher).");

        if (Chosen(p) is { } choice) return new(choice, "Scelta tua.");

        var rule = rules.Slow.FirstOrDefault(r => r.Exe.Equals(p.Name, StringComparison.OrdinalIgnoreCase));
        if (rule is null) return new(Category.LeaveAlone, "Non è in nessun elenco.");
        return p.Path is not null && p.Publisher?.Contains(rule.Publisher, StringComparison.OrdinalIgnoreCase) == true
            ? new(Category.Slow, $"Tipo: {rule.Kind}, firmato da {p.Publisher}.")
            : new(Category.LeaveAlone, "Nome noto, ma la firma non lo conferma.");
    }
}

public sealed record Usage(double CpuPercent, long DiskBytesPerSecond);

public static class UsageCalculator
{
    public static IReadOnlyDictionary<int, Usage> Compute(
        IReadOnlyList<ProcessInfo> before, IReadOnlyList<ProcessInfo> after, TimeSpan interval, int logicalProcessors)
    {
        var earlier = before.DistinctBy(p => p.Pid).ToDictionary(p => p.Pid);
        var result = new Dictionary<int, Usage>();
        foreach (var now in after)
        {
            if (!earlier.TryGetValue(now.Pid, out var then) || then.Started != now.Started) continue;
            var cpu = (now.CpuTime - then.CpuTime) / interval / logicalProcessors * 100;
            result[now.Pid] = new(Math.Max(0, cpu), (long)Math.Max(0, (now.IoBytes - then.IoBytes) / interval.TotalSeconds));
        }
        return result;
    }
}
