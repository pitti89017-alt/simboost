using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class WalkthroughTests
{
    [Fact]
    public void ExplainsEveryMainPage()
    {
        var pages = Walkthrough.Steps.Select(s => s.Page).OfType<string>().ToHashSet();
        Assert.Superset(new HashSet<string> { "Partenza", "Giochi", "Misura" }, pages);
    }

    [Fact]
    public void RestoreComesBeforeRealChanges()
    {
        int Index(string word) => Walkthrough.Steps.ToList().FindIndex(s => s.Title.Contains(word, StringComparison.OrdinalIgnoreCase));
        Assert.True(Index("ripristino") >= 0);
        Assert.True(Index("ripristino") < Index("modifiche vere"));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(2, 2)]
    [InlineData(99, -1)]
    public void Clamp_StaysInside(int asked, int expected) =>
        Assert.Equal(expected < 0 ? Walkthrough.Steps.Count - 1 : expected, Walkthrough.Clamp(asked));
}
