using System.Runtime.Versioning;
using SimBoost.Core;

namespace SimBoost.Windows;

/// <summary>Il sistema vero. Modifica qualcosa solo se la configurazione ha realMode acceso.</summary>
[SupportedOSPlatform("windows")]
public sealed class LiveService
{
    private readonly string _windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    public LiveService()
    {
        Changes = new(
            new JournalStore(Path.Combine(RestoreService.Folder, "journal.json")),
            new Dictionary<string, ISettingAdapter>
            {
                ["priority"] = new PriorityAdapter(),
                ["ecoqos"] = new EcoQosAdapter(),
                ["powerplan"] = new PowerPlanAdapter(),
                ["usb"] = new UsbSuspendAdapter(),
            },
            new WindowsProcessTable(), new RunOnceTrigger("SimBoostRestore"));
        Session = new(Changes, ProcessRules.Default, _windows, new SessionTracker(TimeSpan.FromSeconds(15)));
    }

    public ChangeManager Changes { get; }
    public SessionController Session { get; }

    private SessionMonitor? _monitor;
    private IReadOnlyList<ProcessInfo> _previous = [];
    private DateTime _previousAt;
    private long _network;
    private readonly IdleGate _idle = new(TimeSpan.FromSeconds(30));
    private IReadOnlyList<GameInstall>? _games;

    /// <summary>I giochi aperti, secondo l'ultima lettura.</summary>
    public IReadOnlyList<GameCandidate> Running => GameProcessFinder.Find(_previous, _games ?? []);

    /// <summary>Resoconto dell'ultima sessione finita.</summary>
    public IReadOnlyList<string> LastSession { get; private set; } = [];

    public IReadOnlyList<string> Tick(IReadOnlyList<GameInstall> games, AppConfig config)
    {
        var now = DateTime.UtcNow;
        if (!ReferenceEquals(games, _games))
        {
            _games = games;
            _idle.Invalidate();
        }
        // Senza gioco la lettura completa costa: si fa solo se l'elenco dei processi è cambiato.
        if (!_idle.ShouldScan(ProcessProbe.Ids(), Session.Active, now)) return [];
        var processes = ProcessProbe.Snapshot(_windows);
        var wasActive = Session.Active;
        List<string> lines = [.. Session.Tick(processes, games, config, Power.State, now)];

        if (Session.Active && !wasActive)
        {
            (_monitor, _network) = (new(), AdviceProbe.ReceivedBytes());
            lines.AddRange(Warnings(processes, now));
        }
        if (Session.Active) _monitor?.Add(processes, Session.LastClasses, Session.GamePids);
        else if (wasActive && _monitor is not null)
        {
            LastSession = _monitor.Report(AdviceProbe.Services(), Math.Max(0, AdviceProbe.ReceivedBytes() - _network));
            lines.AddRange(LastSession);
            _monitor = null;
        }
        (_previous, _previousAt) = (processes, now);
        return RestoreService.Log(lines);
    }

    private IEnumerable<string> Warnings(IReadOnlyList<ProcessInfo> processes, DateTime now)
    {
        var usage = _previous.Count == 0
            ? new Dictionary<int, Usage>()
            : UsageCalculator.Compute(_previous, processes, now - _previousAt, Environment.ProcessorCount);
        var rows = processes.Select(p => new ProcessRow(p, Session.LastClasses[p.Pid], usage.GetValueOrDefault(p.Pid))).ToList();
        return ActivityCheck.Run(AdviceProbe.Flags(), rows)
            .Where(f => f.Status == FindingStatus.Warning)
            .Select(f => $"Attenzione, {f.Title}: {f.Detail}");
    }

    public IReadOnlyList<string> RestoreNow() => RestoreService.Log(Session.RestoreNow());
    public IReadOnlyList<string> Stop() => RestoreService.Log(Session.Stop());
    public IReadOnlyList<string> Reset()
    {
        _idle.Invalidate();
        return RestoreService.Log(Session.Reset());
    }
}
