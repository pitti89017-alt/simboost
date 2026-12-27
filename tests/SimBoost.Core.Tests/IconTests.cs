namespace SimBoost.Core.Tests;

public class IconTests
{
    // Le misure che Windows usa: con una mancante l'icona viene ridimensionata e sgranata.
    [Fact]
    public void Icon_HasEverySize()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "SimBoost.sln")) && !File.Exists(Path.Combine(folder.FullName, "SimBoost.slnx")))
            folder = folder.Parent ?? throw new DirectoryNotFoundException("radice del progetto");
        var bytes = File.ReadAllBytes(Path.Combine(folder.FullName, "src", "SimBoost.App", "Assets", "simboost.ico"));
        var sizes = Enumerable.Range(0, BitConverter.ToUInt16(bytes, 4))
            .Select(i => bytes[6 + 16 * i] is 0 ? 256 : (int)bytes[6 + 16 * i]).Order();
        Assert.Equal([16, 20, 24, 32, 40, 48, 64, 128, 256], sizes);
    }
}
