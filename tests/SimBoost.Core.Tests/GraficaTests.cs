using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class GraficaTests
{
    private static Comparison Compare(double[] a, double[] b)
    {
        var comparison = new Comparison();
        foreach (var (side, values) in new[] { ('A', a), ('B', b) })
            foreach (var fps in values)
                comparison.Runs.Add(new(side, new Metrics(5000, fps, fps - 30, fps - 50, 1000 / fps, null, null, null), DateTime.UnixEpoch, "x"));
        return comparison;
    }

    [Fact]
    public void Headline_WithoutRuns() => Assert.Equal("Nessuna prova ancora.", new Comparison().Headline());

    [Fact]
    public void Headline_WithTooFewRuns() => Assert.Equal("Servono altre prove.", Compare([140, 141], [150]).Headline());

    [Fact]
    public void Headline_InsideNoise() => Assert.Equal("Nessun miglioramento dimostrato.", Compare([130, 140, 150], [131, 139, 152]).Headline());

    [Fact]
    public void Headline_Better() => Assert.Equal("B va meglio di A.", Compare([100, 101, 102], [140, 141, 142]).Headline());

    [Fact]
    public void Headline_Worse() => Assert.Equal("B va peggio di A.", Compare([140, 141, 142], [100, 101, 102]).Headline());

    [Fact]
    public void Series_KeepsSpikesWhenReduced()
    {
        var csv = "MsBetweenPresents\n" + string.Join('\n', Enumerable.Range(0, 1000).Select(i => i == 500 ? "40" : "7"));
        var series = FrameCsv.Series(csv, 100);
        Assert.Equal(100, series.Count);
        Assert.Equal(40, series.Max());
        Assert.Equal(1, series.Count(v => v == 40));
    }

    [Fact]
    public void Series_ShortFileIsNotStretched() => Assert.Equal([7, 8], FrameCsv.Series("FrameTime\n7\n8", 100));

    [Fact]
    public void Series_UnreadableFileIsEmpty() => Assert.Empty(FrameCsv.Series("altro\n1", 100));
}
