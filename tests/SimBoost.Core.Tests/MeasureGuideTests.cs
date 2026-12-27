using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class MeasureGuideTests
{
    private static Comparison Runs(int count, string game = "sim.exe")
    {
        var comparison = new Comparison { Game = count > 0 ? game : "" };
        for (var i = 0; i < count; i++)
            comparison.Runs.Add(new(comparison.NextSide, new Metrics(2000, 100, 80, 60, 10, null, null, null), DateTime.UnixEpoch, "x"));
        return comparison;
    }

    private static GameCandidate Candidate(string path, long memory) => new(
        new GameInstall("Sim", @"C:\Sim", "A mano"),
        new ProcessInfo(1, 0, path[(path.LastIndexOf('\\') + 1)..], path, null, DateTime.UnixEpoch, TimeSpan.Zero, memory, 0));

    [Fact]
    public void PickGame_NothingOpen() => Assert.Null(MeasureGuide.PickGame([], new AppConfig()));

    [Fact]
    public void PickGame_TheBiggestProcess() => Assert.Equal("gioco.exe",
        MeasureGuide.PickGame([Candidate(@"C:\Sim\launcher.exe", 10), Candidate(@"C:\Sim\gioco.exe", 900)], new AppConfig()));

    [Fact]
    public void PickGame_TheConfirmedOneWins()
    {
        var config = new AppConfig();
        config.Confirm(new("Sim", @"C:\Sim", "A mano"), @"C:\Sim\sim.exe");
        Assert.Equal("sim.exe", MeasureGuide.PickGame([Candidate(@"C:\Sim\altro.exe", 900), Candidate(@"C:\Sim\sim.exe", 10)], config));
    }

    [Fact]
    public void Step_AsksToOpenTheGame()
    {
        var step = MeasureGuide.Next(Runs(0), null, realMode: false);
        Assert.Equal("Prova 1 di 6: apri il gioco.", step.Title);
    }

    [Fact]
    public void Step_AsksForTheModeOfThisRun()
    {
        Assert.Equal("Prova 1 di 6: scegli Simulazione.", MeasureGuide.Next(Runs(0), "sim.exe", realMode: true).Title);
        Assert.Equal("Prova 2 di 6: scegli Attivo.", MeasureGuide.Next(Runs(1), "sim.exe", realMode: false).Title);
    }

    [Fact]
    public void Step_Ready()
    {
        var step = MeasureGuide.Next(Runs(1), "SIM.exe", realMode: true);
        Assert.Equal("Prova 2 di 6: tutto pronto.", step.Title);
        Assert.Contains("Ctrl+Alt+M", step.Text);
    }

    [Fact]
    public void Step_AnotherGameIsOpen() =>
        Assert.Equal("È aperto un altro gioco.", MeasureGuide.Next(Runs(2), "altro.exe", realMode: true).Title);

    [Fact]
    public void Step_Complete() =>
        Assert.Equal("Confronto completo.", MeasureGuide.Next(Runs(6), null, realMode: false).Title);
}
