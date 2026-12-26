using SimBoost.Core;

namespace SimBoost.Core.Tests;

public sealed class RestoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("simboost").FullName;
    private readonly FakeSettings _system = new();
    private readonly FakeProcesses _processes = new();
    private readonly FakeTrigger _trigger = new();

    public void Dispose() => Directory.Delete(_dir, true);

    private string JournalPath => Path.Combine(_dir, "journal.json");

    // Ogni chiamata è come riaprire l'app: resta solo quello che è su disco.
    private ChangeManager Manager() => new(new JournalStore(JournalPath),
        new Dictionary<string, ISettingAdapter> { ["power"] = _system, ["priority"] = _system }, _processes, _trigger);

    private static readonly SettingTarget Plan = new("power", "plan");

    private static SettingTarget Priority(int pid, int start = 1) =>
        new("priority", pid.ToString(), new(pid, DateTime.UnixEpoch.AddSeconds(start), @"C:\p.exe"));

    [Fact]
    public void Apply_then_restore_after_reopening()
    {
        _system[Plan] = "balanced";
        Assert.Equal(ApplyResult.Applied, Manager().Apply(Plan, "high"));
        Assert.True(_trigger.Registered);

        var result = Assert.Single(Manager().RestoreAll());

        Assert.Equal(RestoreResult.Restored, result.Result);
        Assert.Equal("balanced", _system[Plan]);
        Assert.Empty(Manager().Pending);
        Assert.False(_trigger.Registered);
    }

    [Fact]
    public void Journal_and_trigger_exist_before_the_system_is_touched()
    {
        _system[Plan] = "balanced";
        _system.OnWrite = () =>
        {
            Assert.True(_trigger.Registered);
            Assert.Equal("balanced", Assert.Single(Manager().Pending).Original);
        };
        Manager().Apply(Plan, "high");
    }

    [Fact]
    public void Nothing_is_recorded_when_the_value_is_already_there()
    {
        _system[Plan] = "high";
        Assert.Equal(ApplyResult.AlreadySet, Manager().Apply(Plan, "high"));
        Assert.Empty(Manager().Pending);
        Assert.False(_trigger.Registered);
    }

    [Fact]
    public void Value_changed_by_someone_else_is_not_overwritten()
    {
        _system[Plan] = "balanced";
        Manager().Apply(Plan, "high");
        _system[Plan] = "saver";

        Assert.Equal(ApplyResult.ChangedByOthers, Manager().Apply(Plan, "high"));
        Assert.Equal(RestoreResult.ChangedByOthers, Assert.Single(Manager().RestoreAll()).Result);
        Assert.Equal("saver", _system[Plan]);
        Assert.Empty(Manager().Pending);
    }

    [Fact]
    public void Second_change_keeps_the_first_original()
    {
        _system[Plan] = "balanced";
        Manager().Apply(Plan, "high");
        Manager().Apply(Plan, "ultimate");
        Manager().RestoreAll();
        Assert.Equal("balanced", _system[Plan]);
    }

    [Fact]
    public void Crash_between_journal_and_change_leaves_nothing_to_undo()
    {
        _system[Plan] = "balanced";
        _system.OnWrite = () => throw new OutOfMemoryException("crash");
        Assert.Throws<OutOfMemoryException>(() => Manager().Apply(Plan, "high"));
        _system.OnWrite = null;

        Assert.Equal(RestoreResult.Unchanged, Assert.Single(Manager().RestoreAll()).Result);
        Assert.Equal("balanced", _system[Plan]);
    }

    [Fact]
    public void Crash_during_a_second_change_still_restores_the_original()
    {
        _system[Plan] = "balanced";
        Manager().Apply(Plan, "high");
        _system.OnWrite = () => throw new OutOfMemoryException("crash");
        Assert.Throws<OutOfMemoryException>(() => Manager().Apply(Plan, "ultimate"));
        _system.OnWrite = null;

        Manager().RestoreAll();
        Assert.Equal("balanced", _system[Plan]);
    }

    [Fact]
    public void Refused_change_is_not_kept_in_the_journal()
    {
        _system[Plan] = "balanced";
        _system.OnWrite = () => throw new UnauthorizedAccessException();
        Assert.Equal(ApplyResult.Failed, Manager().Apply(Plan, "high"));
        Assert.Empty(Manager().Pending);
        Assert.False(_trigger.Registered);
    }

    [Fact]
    public void Failed_restore_is_kept_and_retried()
    {
        _system[Plan] = "balanced";
        Manager().Apply(Plan, "high");
        _system.OnWrite = () => throw new UnauthorizedAccessException();
        Assert.Equal(RestoreResult.Failed, Assert.Single(Manager().RestoreAll()).Result);
        Assert.Single(Manager().Pending);
        Assert.True(_trigger.Registered);

        _system.OnWrite = null;
        Manager().RestoreAll();
        Assert.Equal("balanced", _system[Plan]);
    }

    // RunOnce cancella la voce prima di lanciare --restore: va riscritta subito.
    [Fact]
    public void Trigger_is_registered_again_before_restoring()
    {
        _system[Plan] = "balanced";
        Manager().Apply(Plan, "high");
        _trigger.Registered = false;
        _system.OnWrite = () => Assert.True(_trigger.Registered);

        Assert.Equal(RestoreResult.Restored, Assert.Single(Manager().RestoreAll()).Result);
        Assert.False(_trigger.Registered);
    }

    [Theory]
    [InlineData(2, @"C:\p.exe")]        // nato dopo
    [InlineData(1, @"C:\altro.exe")]    // altro programma
    public void Reused_pid_is_never_touched(int start, string path)
    {
        var target = Priority(42);
        _processes.Add(target.Process!);
        _system[target] = "normal";
        Manager().Apply(target, "below");
        _processes[42] = new(42, DateTime.UnixEpoch.AddSeconds(start), path);
        _system.Writes = 0;

        Assert.Equal(RestoreResult.TargetGone, Assert.Single(Manager().RestoreAll()).Result);
        Assert.Equal(0, _system.Writes);
        Assert.Empty(Manager().Pending);
    }

    [Fact]
    public void Closed_process_is_dropped_and_apply_needs_a_live_one()
    {
        var target = Priority(42);
        _system[target] = "normal";
        Assert.Equal(ApplyResult.TargetGone, Manager().Apply(target, "below"));
        Assert.Empty(Manager().Pending);
    }

    [Fact]
    public void Broken_journal_is_set_aside_not_deleted()
    {
        File.WriteAllText(JournalPath, "{ rotto");
        var store = new JournalStore(JournalPath);
        Assert.Empty(store.Load());
        Assert.NotNull(store.Warning);
        Assert.Single(Directory.GetFiles(_dir, "journal.json.*.bak"));
    }

    [Fact]
    public void Leftover_temporary_file_does_not_disturb()
    {
        _system[Plan] = "balanced";
        Manager().Apply(Plan, "high");
        File.WriteAllText(JournalPath + ".tmp", "a metà");
        Assert.Single(Manager().Pending);
    }

    [Fact]
    public void Simulated_system_survives_a_restart()
    {
        var path = Path.Combine(_dir, "state.json");
        var first = new SimulatedSystem(path);
        first.Write(Plan, "high");
        Assert.Equal("high", new SimulatedSystem(path).Read(Plan));
    }
}

public class SessionTrackerTests
{
    private static readonly DateTime T = DateTime.UnixEpoch;

    [Fact]
    public void Session_starts_once_and_ends_only_after_the_grace_period()
    {
        var tracker = new SessionTracker(TimeSpan.FromSeconds(15));
        Assert.Equal(SessionAction.None, tracker.Tick(false, T));
        Assert.Equal(SessionAction.Start, tracker.Tick(true, T.AddSeconds(2)));
        Assert.Equal(SessionAction.None, tracker.Tick(true, T.AddSeconds(4)));
        // Launcher che passa il testimone al gioco, o riavvio del gioco.
        Assert.Equal(SessionAction.None, tracker.Tick(false, T.AddSeconds(6)));
        Assert.Equal(SessionAction.None, tracker.Tick(true, T.AddSeconds(8)));
        Assert.Equal(SessionAction.None, tracker.Tick(false, T.AddSeconds(10)));
        Assert.Equal(SessionAction.None, tracker.Tick(false, T.AddSeconds(20)));
        Assert.Equal(SessionAction.End, tracker.Tick(false, T.AddSeconds(26)));
        Assert.Equal(SessionAction.None, tracker.Tick(false, T.AddSeconds(30)));
    }

    [Fact]
    public void Restore_command_is_quoted_and_within_the_windows_limit()
    {
        Assert.Equal("\"C:\\App x\\SimBoost.exe\" --restore", RestoreCommand.Build(@"C:\App x\SimBoost.exe"));
        Assert.Throws<InvalidOperationException>(() => RestoreCommand.Build(@"C:\" + new string('a', 260)));
    }
}
