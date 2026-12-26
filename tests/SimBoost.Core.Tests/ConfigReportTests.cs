using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class ConfigReportTests
{
    [Fact]
    public void Config_round_trips_with_a_version()
    {
        var config = new AppConfig();
        config.ManualGames.Add(new("Mio sim", @"E:\Sim", "A mano"));
        var json = config.ToJson();
        Assert.Contains("\"version\": 1", json);
        Assert.Equal("Mio sim", Assert.Single(AppConfig.FromJson(json).ManualGames).Name);
    }

    [Theory]
    [InlineData("non json")]
    [InlineData("{\"version\": 99}")]
    public void Unreadable_or_newer_config_is_refused(string json) =>
        Assert.Throws<InvalidDataException>(() => AppConfig.FromJson(json));

    [Fact]
    public void Report_hides_the_user_folder_and_says_what_to_check_by_hand()
    {
        var text = Report.Build(
            Fake.Profile(FormFactor.Desktop, GpuVendor.Nvidia),
            [new("Sim", @"C:\Users\mario\Games\Sim", "A mano")],
            [], userProfile: @"C:\Users\mario");
        Assert.DoesNotContain("mario", text);
        Assert.Contains(@"%USERPROFILE%\Games\Sim", text);
        Assert.Contains("VRR: da controllare a mano", text);
    }
}

public class ConfirmedExecutableTests
{
    [Fact]
    public void Confirmed_executable_survives_saving_and_ignores_path_case()
    {
        var config = new AppConfig();
        config.Confirm(new("Sim", @"E:\Sim", "Steam"), @"E:\Sim\bin\sim.exe");
        var loaded = AppConfig.FromJson(config.ToJson());
        Assert.Equal(@"E:\Sim\bin\sim.exe", loaded.ExecutableFor(new("Sim", @"e:\sim\", "Steam")));
        Assert.Null(loaded.ExecutableFor(new("Altro", @"E:\Altro", "Steam")));
    }

    [Fact]
    public void Executable_outside_the_game_folder_is_refused() =>
        Assert.Throws<ArgumentException>(() => new AppConfig().Confirm(new("Sim", @"E:\Sim", "x"), @"C:\altro.exe"));
}
