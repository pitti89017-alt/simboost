using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class TutorialTests
{
    private static readonly IReadOnlyList<Tutorial> Real =
        Tutorials.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Tutorial SimBoost.md")));

    [Fact]
    public void Reads_section_title_stars_action_and_conditions()
    {
        var t = Assert.Single(Tutorials.Parse("""
            ## Scheda video NVIDIA
            ### 12. Prova ★★
            <!-- apri: ms-settings:display; se: nvidia, windows11 -->
            1. Passo
            Annullare: indietro.
            Fonte: https://esempio.it/a
            """));
        Assert.Equal(("Scheda video NVIDIA", "Prova", 2), (t.Section, t.Title, t.Stars));
        Assert.Equal("ms-settings:display", t.Open);
        Assert.Equal(["nvidia", "windows11"], t.Conditions);
        Assert.Equal("https://esempio.it/a", t.Source);
        Assert.DoesNotContain("<!--", t.Body);
    }

    [Theory]
    [InlineData("ms-settings:gaming-gamemode", true)]
    [InlineData("control:powercfg.cpl", true)]
    [InlineData("steam://open/settings", true)]
    [InlineData("calc.exe", false)]
    [InlineData("https://esempio.it", false)]
    [InlineData("ms-settings:x & calc", false)]
    [InlineData("steam://run/1", false)]
    [InlineData("control:altro.cpl", false)]
    public void Only_settings_pages_can_be_opened_from_the_file(string address, bool allowed) =>
        Assert.Equal(allowed, SafeLinks.CanOpen(address));

    [Fact]
    public void A_dangerous_action_in_the_file_is_dropped()
    {
        var t = Assert.Single(Tutorials.Parse("### X ★\n<!-- apri: calc.exe -->\n1. a"));
        Assert.Null(t.Open);
    }

    [Fact]
    public void Shipped_file_has_every_tutorial_with_undo_check_and_source_or_reason()
    {
        Assert.Equal(15, Real.Count);
        Assert.All(Real, t =>
        {
            Assert.True(t.Stars is >= 1 and <= 3, t.Title);
            Assert.True(t.Body.Contains("Annullare:"), t.Title);
            Assert.True(t.Body.Contains("Verifica:"), t.Title);
        });
    }

    [Fact]
    public void Only_tutorials_for_this_pc_are_shown()
    {
        var nvidia10 = Fake.Profile(FormFactor.Desktop, GpuVendor.Nvidia, build: 19045);
        var shown = Real.Where(t => Tutorials.Applies(t, nvidia10)).Select(t => t.Title).ToList();
        Assert.Contains(shown, t => t.Contains("Reflex"));
        Assert.DoesNotContain(shown, t => t.Contains("Anti-Lag"));
        Assert.DoesNotContain(shown, t => t.Contains("finestra"));
    }
}
