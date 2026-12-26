namespace SimBoost.Core;

/// <summary>Applica le modifiche quando parte un gioco e le toglie quando si chiude l'ultimo.</summary>
public sealed class SessionController(
    ChangeManager manager, ProcessRules rules, string windowsDir, SessionTracker tracker)
{
    private readonly Lock _lock = new();
    private readonly HashSet<(SettingTarget, string)> _handled = [];
    private readonly HashSet<string> _said = [];
    private bool _paused, _real, _stopped;
    private string? _game;

    public bool Active { get; private set; }

    /// <summary>Vero dopo "Ripristina tutto", fino alla fine della sessione.</summary>
    public bool Paused => _paused;

    /// <summary>Processi dei giochi e loro categorie, all'ultimo controllo.</summary>
    public IReadOnlyCollection<int> GamePids { get; private set; } = [];
    public IReadOnlyDictionary<int, Classification> LastClasses { get; private set; } = new Dictionary<int, Classification>();

    /// <summary>Restituisce le righe nuove per il registro.</summary>
    public IReadOnlyList<string> Tick(
        IReadOnlyList<ProcessInfo> processes, IReadOnlyList<GameInstall> games, AppConfig config,
        Func<PowerState> power, DateTime now)
    {
        lock (_lock)
        {
            var lines = new List<string>();
            if (_stopped) return lines;
            var choices = new Dictionary<string, Category>(config.CategoryChoices, StringComparer.OrdinalIgnoreCase);
            var classes = new Classifier(rules, windowsDir, games.Select(g => g.InstallDir).ToList(), choices)
                .Classify(processes);
            var running = GameProcessFinder.Find(processes, games)
                .Where(c => !rules.Untouchable.Contains(c.Process.Name, StringComparer.OrdinalIgnoreCase)
                    && (config.ExecutableFor(c.Game) is not { } exe || WinPath.Same(exe, c.Process.Path!)))
                .ToList();
            (GamePids, LastClasses) = (running.Select(r => r.Process.Pid).ToHashSet(), classes);
            // Il profilo resta anche mentre il gioco si riavvia.
            if (running.Count > 0) _game = running[0].Game.Name;

            switch (tracker.Tick(running.Count > 0, now))
            {
                case SessionAction.Start:
                    (Active, _paused, _real) = (true, false, config.RealMode);
                    Forget();
                    lines.Add($"Gioco rilevato: {running[0].Game.Name}.");
                    break;
                case SessionAction.End:
                    (Active, _paused, _game) = (false, false, null);
                    Adopt(processes, classes);
                    lines.Add("Gioco chiuso.");
                    lines.AddRange(Summary(manager.RestoreAll()));
                    return lines;
            }
            if (!Active) return lines;

            if (_real != config.RealMode)
            {
                _real = config.RealMode;
                Forget();
                if (!_real) lines.AddRange(Summary(manager.RestoreAll()));
            }
            if (_paused) return lines;

            var state = power();
            if (config.RealMode)
            {
                Adopt(processes, classes);
                if (state.OnBattery)
                {
                    lines.AddRange(Summary(manager.Restore(e => e.Target.Kind is "powerplan" or "usb")));
                    _handled.RemoveWhere(h => h.Item1.Kind is "powerplan" or "usb");
                }
            }

            var plan = Planner.Build(processes, classes, running, config.For(_game), state);
            foreach (var note in plan.Notes) Say(lines, note);
            foreach (var change in plan.Changes)
            {
                if (!_handled.Add((change.Target, change.Value))) continue;
                if (!config.RealMode)
                {
                    Say(lines, $"Simulazione. Farei: {change.Description}.");
                    continue;
                }
                switch (manager.Apply(change.Target, change.Value, change.OnlyFrom))
                {
                    case ApplyResult.Applied: Say(lines, $"Fatto: {change.Description}."); break;
                    case ApplyResult.Failed: Say(lines, $"Modifica non riuscita (accesso negato?): {change.Description}."); break;
                }
            }
            return lines;
        }
    }

    /// <summary>"Ripristina tutto": fino alla fine della sessione non si riapplica nulla.</summary>
    public IReadOnlyList<string> RestoreNow()
    {
        lock (_lock)
        {
            _paused = Active;
            return Summary(manager.RestoreAll());
        }
    }

    /// <summary>Chiusura dell'app o spegnimento: ripristina e non applica più nulla.</summary>
    public IReadOnlyList<string> Stop()
    {
        lock (_lock)
        {
            _stopped = true;
            return Summary(manager.RestoreAll());
        }
    }

    /// <summary>Dopo un cambio di opzioni: ripristina e lascia che il prossimo controllo riapplichi.</summary>
    public IReadOnlyList<string> Reset()
    {
        lock (_lock)
        {
            Forget();
            return Summary(manager.RestoreAll());
        }
    }

    private void Forget()
    {
        _handled.Clear();
        _said.Clear();
    }

    private void Say(List<string> lines, string line)
    {
        if (_said.Add(line)) lines.Add(line);
    }

    // Windows fa ereditare Below Normal ai figli: senza registrarli resterebbero lenti.
    private void Adopt(IReadOnlyList<ProcessInfo> processes, IReadOnlyDictionary<int, Classification> classes)
    {
        var lowered = manager.Pending
            .Where(e => e.Target is { Kind: "priority", Process: not null } && e.Applied == Priorities.BelowNormal)
            .GroupBy(e => e.Target.Process!.Pid)
            .ToDictionary(g => g.Key, g => g.Last());
        if (lowered.Count == 0) return;

        foreach (var p in processes.Where(p => p.Path is not null).OrderBy(p => p.Started))
        {
            if (!lowered.TryGetValue(p.ParentPid, out var parent) || parent.Target.Process!.Started > p.Started) continue;
            var target = Targets.Priority(p);
            if (!manager.Adopt(target, parent.Original, Priorities.BelowNormal)) continue;
            lowered[p.Pid] = new(target, parent.Original, Priorities.BelowNormal, Priorities.BelowNormal);
            // Un gioco o un programma intoccabile torna subito com'era.
            if (classes[p.Pid].Category != Category.Slow) manager.Restore(e => e.Target == target);
        }
    }

    public static IReadOnlyList<string> Summary(IReadOnlyList<RestoreItem> items)
    {
        if (items.Count == 0) return [];
        var restored = items.Count(i => i.Result is RestoreResult.Restored or RestoreResult.Unchanged);
        var gone = items.Count(i => i.Result == RestoreResult.TargetGone);
        var lines = new List<string> { $"Ripristino: {restored} voci a posto, {gone} di programmi già chiusi." };
        lines.AddRange(items
            .Where(i => i.Result is RestoreResult.ChangedByOthers or RestoreResult.Failed)
            .Select(i => i.Result == RestoreResult.Failed
                ? $"Non riuscito per {i.Target.Kind} {i.Target.Process?.Path ?? i.Target.Id}: riproverò."
                : $"Cambiato da altri, lasciato così: {i.Target.Kind} {i.Target.Process?.Path ?? i.Target.Id}."));
        return lines;
    }
}
