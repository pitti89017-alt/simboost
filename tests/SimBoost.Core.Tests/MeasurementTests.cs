using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class MeasurementTests
{
    private const string Header = "Application,ProcessID,SwapChainAddress,MsBetweenPresents,MsGPUBusy,DisplayLatency,MsAllInputToPhotonLatency";

    private static string Csv(IEnumerable<string> rows) => Header + "\n" + string.Join('\n', rows);

    [Fact]
    public void Averages_and_lows_come_from_frame_times()
    {
        // 990 fotogrammi da 10 ms, 9 da 20 ms, 1 da 50 ms.
        var rows = Enumerable.Repeat("g,1,0xA,10,5,30,NA", 990)
            .Concat(Enumerable.Repeat("g,1,0xA,20,5,30,NA", 9))
            .Append("g,1,0xA,50,5,30,NA");
        var m = FrameCsv.Analyze(Csv(rows))!;

        Assert.Equal(1000, m.Frames);
        Assert.Equal(1000.0 * 1000 / 10130, m.AverageFps, 3);
        Assert.Equal(1000.0 / 23, m.Low1Fps, 3);      // 10 peggiori: (50 + 9 * 20) / 10
        Assert.Equal(20.0, m.Low01Fps, 3);            // il peggiore: 50 ms
        Assert.Equal(10.13, m.FrameTimeMs, 3);
        Assert.Equal(5, m.GpuBusyMs);
        Assert.Equal(30, m.DisplayLatencyMs);
        Assert.Null(m.InputLatencyMs);
    }

    [Fact]
    public void Only_the_main_swap_chain_counts()
    {
        var rows = Enumerable.Repeat("g,1,0xA,10,1,1,NA", 100).Concat(Enumerable.Repeat("g,1,0xB,500,1,1,NA", 5));
        Assert.Equal(100, FrameCsv.Analyze(Csv(rows))!.Frames);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Application,Altro\ng,1")]
    [InlineData(Header)]
    [InlineData(Header + "\ng,1,0xA,NA,NA,NA,NA\nriga troncata")]
    public void Unusable_files_give_no_result(string csv) => Assert.Null(FrameCsv.Analyze(csv));

    private static Run Of(char side, double fps, double low = 80, string setup = "") => new(side,
        new(1000, fps, low, 60, 1000 / fps, 5, 30, null), DateTime.UnixEpoch, setup.Length > 0 ? setup : side.ToString());

    private static Comparison With(params double[] fps)
    {
        var c = new Comparison();
        foreach (var f in fps) c.Runs.Add(Of(c.NextSide, f));
        return c;
    }

    private static Verdict AverageFps(Comparison c) => c.Results().Single(r => r.Name == "FPS medi").Verdict;

    [Fact]
    public void Sides_alternate_abbaab()
    {
        var c = new Comparison();
        var order = "";
        for (var i = 0; i < 8; i++)
        {
            order += c.NextSide;
            c.Runs.Add(Of(c.NextSide, 100));
        }
        Assert.Equal("ABBAABAB", order);
    }

    [Fact]
    public void Fewer_than_three_runs_per_side_prove_nothing() =>
        Assert.Equal(Verdict.TooFew, AverageFps(With(100, 130, 131, 101, 100)));

    [Fact]
    public void Difference_inside_the_noise_is_not_an_improvement()
    {
        //        A    B    B    A    A    B
        var c = With(100, 108, 95, 110, 92, 103);
        Assert.Equal(Verdict.NotProven, AverageFps(c));
        Assert.Contains("nessun miglioramento dimostrato", c.Summary());
    }

    [Fact]
    public void Clear_gain_and_clear_loss_are_named()
    {
        Assert.Equal(Verdict.Better, AverageFps(With(100, 120, 121, 101, 99, 119)));
        Assert.Equal(Verdict.Worse, AverageFps(With(120, 100, 101, 121, 119, 99)));
    }

    [Fact]
    public void Lower_frame_time_is_better()
    {
        var c = With(100, 120, 121, 101, 99, 119);
        Assert.Equal(Verdict.Better, c.Results().Single(r => r.Name == "Frametime medio (ms)").Verdict);
    }

    [Fact]
    public void Changed_settings_within_a_side_are_flagged()
    {
        var c = new Comparison();
        c.Runs.AddRange([Of('A', 100, setup: "x"), Of('B', 100, setup: "y"), Of('B', 100, setup: "y"), Of('A', 100, setup: "z")]);
        Assert.Contains(c.Warnings(), w => w.Contains("lato A"));
    }

    [Fact]
    public void Comparison_survives_saving()
    {
        var c = With(100, 110);
        Assert.Equal(2, Comparison.FromJson(c.ToJson()).Runs.Count);
        Assert.Throws<InvalidDataException>(() => Comparison.FromJson("{ rotto"));
    }

    [Theory]
    [InlineData("acs.exe", true)]
    [InlineData("F1 25.exe", true)]
    [InlineData(@"C:\x\acs.exe", false)]
    [InlineData("acs", false)]
    [InlineData("a\".exe", false)]
    [InlineData("", false)]
    public void Only_a_plain_executable_name_is_captured(string name, bool valid) =>
        Assert.Equal(valid, FrameCsv.IsProcessName(name));
}
