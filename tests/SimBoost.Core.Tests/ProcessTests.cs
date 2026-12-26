using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class ProcessTests
{
    static readonly Classifier Classifier = new(
        ProcessRules.Default, windowsDir: @"C:\Windows", gameDirs: [@"D:\Giochi\Sim"]);

    static Category Of(ProcessInfo p) => Classifier.Classify([p])[p.Pid].Category;

    [Fact]
    public void Windows_games_and_listed_tools_are_untouchable()
    {
        Assert.Equal(Category.Untouchable, Of(Proc.At(1, @"C:\Windows\System32\audiodg.exe")));
        Assert.Equal(Category.Untouchable, Of(Proc.At(2, @"D:\Giochi\Sim\bin\game.exe")));
        Assert.Equal(Category.Untouchable, Of(Proc.At(3, @"E:\x\SimHubWPF.exe")));
        Assert.Equal(Category.Untouchable, Of(Proc.NoPath(4, "EasyAntiCheat.exe")));
    }

    // Trovati nella prova su Windows: senza percorso leggibile.
    [Theory]
    [InlineData("System")]
    [InlineData("Registry")]
    [InlineData("Secure System")]
    [InlineData("csrss.exe")]
    [InlineData("smss.exe")]
    [InlineData("wininit.exe")]
    [InlineData("services.exe")]
    [InlineData("LsaIso.exe")]
    [InlineData("lsass.exe")]
    [InlineData("MpDefenderCoreService.exe")]
    [InlineData("SimBoost.exe")]
    public void Protected_system_processes_without_a_path_are_untouchable(string name) =>
        Assert.Equal(Category.Untouchable, Of(Proc.NoPath(1, name)));

    [Fact]
    public void Browser_is_slowed_only_with_a_matching_publisher()
    {
        Assert.Equal(Category.Slow, Of(Proc.At(1, @"C:\P\chrome.exe", "Google LLC")));
        Assert.Equal(Category.LeaveAlone, Of(Proc.At(2, @"C:\P\chrome.exe", "Altro")));
        Assert.Equal(Category.LeaveAlone, Of(Proc.At(3, @"C:\P\chrome.exe")));
        Assert.Equal(Category.LeaveAlone, Of(Proc.NoPath(4, "chrome.exe")));
    }

    [Fact]
    public void Unknown_discord_and_obs_are_left_alone()
    {
        Assert.Equal(Category.LeaveAlone, Of(Proc.At(1, @"C:\P\Discord.exe", "Discord Inc.")));
        Assert.Equal(Category.LeaveAlone, Of(Proc.At(2, @"C:\P\obs64.exe", "OBS")));
        Assert.Equal(Category.LeaveAlone, Of(Proc.At(3, @"C:\P\boh.exe")));
    }

    [Fact]
    public void Children_of_a_slowed_process_are_slowed_except_untouchable_ones()
    {
        var result = Classifier.Classify(
        [
            Proc.At(10, @"C:\P\chrome.exe", "Google LLC", start: 1),
            Proc.At(11, @"C:\P\helper.exe", parent: 10, start: 2),
            Proc.At(12, @"C:\P\grandchild.exe", parent: 11, start: 3),
            Proc.At(13, @"E:\x\SimHubWPF.exe", parent: 10, start: 4),
        ]);
        Assert.Equal(Category.Slow, result[11].Category);
        Assert.Equal(Category.Slow, result[12].Category);
        Assert.Equal(Category.Untouchable, result[13].Category);
        Assert.Contains("chrome.exe", result[11].Reason);
    }

    [Fact]
    public void Reused_parent_pid_is_not_inherited()
    {
        var result = Classifier.Classify(
        [
            Proc.At(10, @"C:\P\chrome.exe", "Google LLC", start: 50),
            Proc.At(11, @"C:\P\old.exe", parent: 10, start: 2),
        ]);
        Assert.Equal(Category.LeaveAlone, result[11].Category);
    }

    [Fact]
    public void User_choice_applies_but_never_beats_the_untouchable_list()
    {
        var classifier = new Classifier(ProcessRules.Default, @"C:\Windows", [],
            new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase)
            {
                [@"C:\P\boh.exe"] = Category.Slow,
                [@"C:\Windows\explorer.exe"] = Category.Slow,
            });
        var result = classifier.Classify([Proc.At(1, @"C:\P\boh.exe"), Proc.At(2, @"C:\Windows\explorer.exe")]);
        Assert.Equal(Category.Slow, result[1].Category);
        Assert.Equal(Category.Untouchable, result[2].Category);
    }

    [Fact]
    public void Usage_compares_only_the_same_process()
    {
        var before = new[] { Proc.At(1, @"C:\a.exe", start: 1, cpuSeconds: 1, io: 0), Proc.At(2, @"C:\b.exe", start: 1, cpuSeconds: 9) };
        var after = new[] { Proc.At(1, @"C:\a.exe", start: 1, cpuSeconds: 3, io: 4_000_000), Proc.At(2, @"C:\c.exe", start: 7, cpuSeconds: 1) };
        var usage = UsageCalculator.Compute(before, after, TimeSpan.FromSeconds(2), logicalProcessors: 4);
        Assert.Equal(25, usage[1].CpuPercent);
        Assert.Equal(2_000_000, usage[1].DiskBytesPerSecond);
        Assert.False(usage.ContainsKey(2));
    }

    [Fact]
    public void The_measuring_tool_is_never_slowed() =>
        Assert.Contains("PresentMon.exe", ProcessRules.Default.Untouchable, StringComparer.OrdinalIgnoreCase);

}
