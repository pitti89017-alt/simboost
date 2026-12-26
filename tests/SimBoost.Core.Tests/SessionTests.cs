using SimBoost.Core;

namespace SimBoost.Core.Tests;

public sealed class SessionTests : IDisposable
{
    private const string High = PowerPlans.HighPerformance, Balanced = "balanced";
    private readonly string _dir = Directory.CreateTempSubdirectory("simboost").FullName;
    private readonly FakeSettings _system = new();
    private readonly FakeProcesses _processes = new();
    private readonly ChangeManager _manager;
    private readonly SessionController _session;
    private readonly AppConfig _config = new() { RealMode = true };
    private PowerState _power = new(Balanced, HighPerformanceExists: true, OnBattery: false);
    private DateTime _now = DateTime.UnixEpoch.AddHours(1);

    private static readonly GameInstall Sim = new("Sim", @"D:\Sim", "x");
    private static readonly ProcessInfo Game = Proc.At(1, @"D:\Sim\sim.exe", start: 5);
    private static readonly ProcessInfo Chrome = Proc.At(2, @"C:\P\chrome.exe", "Google LLC", start: 2);

    public SessionTests()
    {
        _manager = new(new JournalStore(Path.Combine(_dir, "j.json")),
            new[] { "priority", "ecoqos", "powerplan", "usb" }.ToDictionary(k => k, _ => (ISettingAdapter)_system),
            _processes, new FakeTrigger());
        _session = new(_manager, ProcessRules.Default, @"C:\Windows", new SessionTracker(TimeSpan.FromSeconds(10)));
        _system[PowerTargets.Plan] = Balanced;
        _system[PowerTargets.Usb(High)] = "1";
        _system[PowerTargets.Usb(Balanced)] = "1";
    }

    public void Dispose() => Directory.Delete(_dir, true);

    private void Alive(ProcessInfo p, string priority = "Normal")
    {
        _processes.Add(Targets.Identity(p)!);
        _system[Targets.Priority(p)] = priority;
        _system[Targets.EcoQos(p)] = "automatico";
    }

    private string PriorityOf(ProcessInfo p) => _system[Targets.Priority(p)];

    private IReadOnlyList<string> Tick(params ProcessInfo[] running)
    {
        _now = _now.AddSeconds(3);
        return _session.Tick(running, [Sim], _config, () => _power, _now);
    }

    private void EndSession(params ProcessInfo[] still)
    {
        Tick(still);
        _now = _now.AddSeconds(30);
        Tick(still);
    }

    [Fact]
    public void A_profile_is_used_for_its_game_even_while_it_restarts()
    {
        _config.Profiles["Sim"] = new(SlowBackground: false, PowerPlan: false, UsbSuspend: false, GamePriority: false, GamePriorityHigh: false);
        Alive(Game);
        Alive(Chrome);
        Tick(Game, Chrome);
        _now = _now.AddSeconds(3);
        Tick(Chrome);   // il gioco si sta riavviando: la sessione è ancora aperta
        Assert.Equal("Normal", PriorityOf(Chrome));
    }

    [Fact]
    public void Simulation_lists_and_changes_nothing()
    {
        _config.RealMode = false;
        Alive(Chrome);
        var log = Tick(Game, Chrome);
        Assert.Contains(log, l => l.Contains("Farei") && l.Contains("chrome.exe"));
        Assert.Contains(log, l => l.Contains("Prestazioni elevate"));
        Assert.Equal(0, _system.Writes);
        Assert.DoesNotContain(Tick(Game, Chrome), l => l.Contains("Farei"));
    }

    [Fact]
    public void Default_configuration_is_simulation() => Assert.False(new AppConfig().RealMode);

    [Fact]
    public void Session_applies_and_restores()
    {
        Alive(Chrome);
        Tick(Game, Chrome);
        Assert.Equal("BelowNormal", PriorityOf(Chrome));
        Assert.Equal("ridotto", _system[Targets.EcoQos(Chrome)]);
        Assert.Equal(High, _system[PowerTargets.Plan]);
        Assert.Equal("1", _system[PowerTargets.Usb(High)]);   // spenta finché non la scegli

        EndSession(Chrome);
        Assert.Equal("Normal", PriorityOf(Chrome));
        Assert.Equal(Balanced, _system[PowerTargets.Plan]);
        Assert.Empty(_manager.Pending);
    }

    [Fact]
    public void Without_a_game_nothing_happens()
    {
        Alive(Chrome);
        Tick(Chrome);
        Assert.Equal(0, _system.Writes);
    }

    [Fact]
    public void Priority_the_user_or_program_already_changed_is_left_alone()
    {
        Alive(Chrome, "Idle");
        Tick(Game, Chrome);
        Assert.Equal("Idle", PriorityOf(Chrome));
    }

    [Fact]
    public void Game_priority_only_for_the_confirmed_executable()
    {
        Alive(Game);
        Tick(Game);
        Assert.Equal("Normal", PriorityOf(Game));

        EndSession();
        _config.Confirm(Sim, Game.Path!);
        Tick(Game);
        Assert.Equal("AboveNormal", PriorityOf(Game));
    }

    [Fact]
    public void Game_priority_is_high_at_most_and_only_on_request()
    {
        _config.Confirm(Sim, Game.Path!);
        _config.GamePriorityHigh = true;
        Alive(Game);
        Tick(Game);
        Assert.Equal("High", PriorityOf(Game));
    }

    [Fact]
    public void Anticheat_in_the_game_folder_does_not_count_as_the_game()
    {
        Alive(Chrome);
        Tick(Proc.At(3, @"D:\Sim\EasyAntiCheat.exe"), Chrome);
        Assert.Equal(0, _system.Writes);
    }

    [Fact]
    public void Battery_means_no_power_changes_and_unplugging_restores_them()
    {
        _config.UsbSuspend = true;
        Tick(Game);
        Assert.Equal(High, _system[PowerTargets.Plan]);
        Assert.Equal("0", _system[PowerTargets.Usb(High)]);

        _power = _power with { OnBattery = true, ActivePlan = High };
        Tick(Game);
        Assert.Equal(Balanced, _system[PowerTargets.Plan]);
        Assert.Equal("1", _system[PowerTargets.Usb(High)]);
    }

    [Fact]
    public void Missing_high_performance_plan_is_explained_not_forced()
    {
        _power = _power with { HighPerformanceExists = false };
        var log = Tick(Game);
        Assert.Contains(log, l => l.Contains("Prestazioni migliori"));
        Assert.Equal(Balanced, _system[PowerTargets.Plan]);
    }

    [Fact]
    public void Manual_restore_is_not_undone_by_the_next_check()
    {
        Alive(Chrome);
        Tick(Game, Chrome);
        _session.RestoreNow();
        Tick(Game, Chrome);
        Assert.Equal("Normal", PriorityOf(Chrome));

        EndSession(Chrome);
        Tick(Game, Chrome);
        Assert.Equal("BelowNormal", PriorityOf(Chrome));
    }

    [Fact]
    public void Turning_real_mode_off_restores_everything()
    {
        Alive(Chrome);
        Tick(Game, Chrome);
        _config.RealMode = false;
        Tick(Game, Chrome);
        Assert.Equal("Normal", PriorityOf(Chrome));
        Assert.Empty(_manager.Pending);
    }

    [Fact]
    public void Refused_access_is_logged_once_and_the_session_goes_on()
    {
        _config.PowerPlan = false;
        Alive(Chrome);
        _system.OnWrite = () => throw new UnauthorizedAccessException();
        Assert.Contains(Tick(Game, Chrome), l => l.Contains("non riuscit"));
        Assert.DoesNotContain(Tick(Game, Chrome), l => l.Contains("non riuscit"));
    }

    [Fact]
    public void Child_born_slowed_is_recorded_and_restored()
    {
        Alive(Chrome);
        Tick(Game, Chrome);
        var child = Proc.At(4, @"C:\P\chrome.exe", "Google LLC", parent: 2, start: 9);
        Alive(child, "BelowNormal");   // Windows la fa ereditare
        Tick(Game, Chrome, child);

        EndSession(Chrome, child);
        Assert.Equal("Normal", PriorityOf(child));
    }

    [Fact]
    public void Child_born_just_before_the_end_is_restored_too()
    {
        Alive(Chrome);
        Tick(Game, Chrome);
        var child = Proc.At(4, @"C:\P\helper.exe", parent: 2, start: 9);
        Tick(Chrome);   // gioco chiuso, attesa in corso
        Alive(child, "BelowNormal");
        _now = _now.AddSeconds(30);
        Tick(Chrome, child);
        Assert.Equal("Normal", PriorityOf(child));
    }

    [Fact]
    public void Game_started_by_a_slowed_program_gets_normal_priority_back_at_once()
    {
        Alive(Chrome);
        Tick(Game, Chrome);
        var second = Proc.At(5, @"D:\Sim\second.exe", parent: 2, start: 9);
        Alive(second, "BelowNormal");
        Tick(Game, Chrome, second);
        Assert.Equal("Normal", PriorityOf(second));
    }

    [Fact]
    public void After_stop_a_late_check_applies_nothing()
    {
        Alive(Chrome);
        _session.Stop();   // chiusura dell'app prima ancora che la sessione parta
        Tick(Game, Chrome);
        Assert.Equal(0, _system.Writes);
    }
}
