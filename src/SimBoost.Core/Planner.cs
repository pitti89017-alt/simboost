namespace SimBoost.Core;

public sealed record PowerState(string? ActivePlan, bool HighPerformanceExists, bool OnBattery);

public static class PowerPlans
{
    public const string HighPerformance = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
}

public static class Priorities
{
    public const string Normal = "Normal", BelowNormal = "BelowNormal", AboveNormal = "AboveNormal", High = "High";
}

public static class EcoQos
{
    public const string Automatic = "automatico", Reduced = "ridotto", Off = "pieno";
}

public static class PowerTargets
{
    public static readonly SettingTarget Plan = new("powerplan", "attivo");

    /// <summary>Sospensione selettiva USB del piano indicato: "0" spenta, "1" accesa.</summary>
    public static SettingTarget Usb(string scheme) => new("usb", scheme);
}

public static class Targets
{
    public static ProcessIdentity? Identity(ProcessInfo p) => p.Path is null ? null : new(p.Pid, p.Started, p.Path);
    public static SettingTarget Priority(ProcessInfo p) => new("priority", p.Pid.ToString(), Identity(p));
    public static SettingTarget EcoQos(ProcessInfo p) => new("ecoqos", p.Pid.ToString(), Identity(p));
}

public sealed record PlannedChange(SettingTarget Target, string Value, string Description, string? OnlyFrom = null);

public sealed record Plan(IReadOnlyList<PlannedChange> Changes, IReadOnlyList<string> Notes);

public static class Planner
{
    public static Plan Build(
        IReadOnlyList<ProcessInfo> processes, IReadOnlyDictionary<int, Classification> classes,
        IReadOnlyList<GameCandidate> running, AppConfig config, PowerState power)
    {
        var changes = new List<PlannedChange>();
        var notes = new List<string>();

        if (power.OnBattery)
            notes.Add("A batteria o alimentazione non rilevata: nessuna modifica energetica.");
        else
        {
            var scheme = power.ActivePlan;
            if (config.PowerPlan)
            {
                if (power.HighPerformanceExists)
                {
                    scheme = PowerPlans.HighPerformance;
                    changes.Add(new(PowerTargets.Plan, scheme, "piano energetico Prestazioni elevate"));
                }
                else
                    notes.Add("Su questo PC non c'è il piano Prestazioni elevate: imposta a mano la modalità di alimentazione \"Prestazioni migliori\".");
            }
            if (config.UsbSuspend && scheme is not null)
                changes.Add(new(PowerTargets.Usb(scheme), "0", "sospensione selettiva USB disattivata"));
        }

        if (config.SlowBackground)
            foreach (var p in processes.Where(p => p.Path is not null && classes[p.Pid].Category == Category.Slow))
            {
                changes.Add(new(Targets.Priority(p), Priorities.BelowNormal, $"priorità ridotta a {p.Name}", Priorities.Normal));
                changes.Add(new(Targets.EcoQos(p), EcoQos.Reduced, $"EcoQoS per {p.Name}", EcoQos.Automatic));
            }

        // La priorità del gioco solo sull'eseguibile confermato: non si indovina.
        var priority = config.GamePriorityHigh ? Priorities.High : Priorities.AboveNormal;
        if (config.GamePriority)
            foreach (var game in running.Where(c => config.ExecutableFor(c.Game) is not null))
                changes.Add(new(Targets.Priority(game.Process), priority,
                    $"priorità {priority} a {game.Game.Name}", Priorities.Normal));

        return new(changes, notes);
    }
}
