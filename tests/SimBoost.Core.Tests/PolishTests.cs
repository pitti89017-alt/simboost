using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class PolishTests
{
    [Fact]
    public void A_game_profile_overrides_only_the_toggles()
    {
        var config = new AppConfig { RealMode = true, UsbSuspend = false };
        config.Profiles["Sim"] = new(SlowBackground: false, PowerPlan: false, UsbSuspend: true, GamePriority: true, GamePriorityHigh: true);

        var sim = config.For("sim");
        Assert.True(sim is { RealMode: true, SlowBackground: false, PowerPlan: false, UsbSuspend: true, GamePriorityHigh: true });
        Assert.Same(config, config.For("Altro"));
        Assert.Same(config, config.For(null));
        Assert.True(config.PowerPlan);
        Assert.False(AppConfig.FromJson(config.ToJson()).For("SIM").PowerPlan);
    }

    [Fact]
    public void Import_never_turns_real_changes_on_and_lists_every_path()
    {
        var other = new AppConfig { RealMode = true, FirstRunDone = false, DoneTutorials = ["loro"] };
        other.ManualGames.Add(new("Sim", @"D:\Sim", "A mano"));
        other.Executables[@"d:\sim"] = @"D:\Sim\sim.exe";
        other.CategoryChoices[@"C:\P\b.exe"] = Category.Slow;

        var (config, summary) = AppConfig.Import(other.ToJson(), new AppConfig { FirstRunDone = true, DoneTutorials = ["mio"] });

        Assert.False(config.RealMode);
        Assert.True(config.FirstRunDone);
        Assert.Equal(["mio"], config.DoneTutorials);
        foreach (var path in new[] { @"D:\Sim", @"D:\Sim\sim.exe", @"C:\P\b.exe" })
            Assert.Contains(summary, l => l.Contains(path));
    }

    [Theory]
    [InlineData("{ rotto")]
    [InlineData("""{"version":1,"profiles":null}""")]
    [InlineData("""{"version":1,"manualGames":[{"name":"x","installDir":null,"source":"y"}]}""")]
    [InlineData("""{"version":1,"manualGames":[null]}""")]
    [InlineData("""{"version":1,"executables":{"a":null}}""")]
    public void A_broken_file_is_refused(string json) =>
        Assert.Throws<InvalidDataException>(() => AppConfig.Import(json, new AppConfig()));

    [Fact]
    public void Startup_command_opens_in_the_tray() =>
        Assert.Equal("\"C:\\a b\\SimBoost.exe\" --tray", RestoreCommand.Tray(@"C:\a b\SimBoost.exe"));

    [Fact]
    public void At_rest_a_full_scan_happens_only_when_something_changes()
    {
        var gate = new IdleGate(TimeSpan.FromSeconds(30));
        var t = new DateTime(2026, 1, 1);
        Assert.True(gate.ShouldScan([1, 2], active: false, t));
        Assert.False(gate.ShouldScan([2, 1], active: false, t.AddSeconds(3)));
        Assert.True(gate.ShouldScan([1, 2, 3], active: false, t.AddSeconds(6)));
        Assert.True(gate.ShouldScan([1, 2, 3], active: true, t.AddSeconds(9)));
        Assert.True(gate.ShouldScan([1, 2, 3], active: false, t.AddSeconds(45)));
        gate.Invalidate();
        Assert.True(gate.ShouldScan([1, 2, 3], active: false, t.AddSeconds(46)));
    }
}
