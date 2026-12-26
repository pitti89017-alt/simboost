using SimBoost.Core;

namespace SimBoost.Windows;

public static class ConfigStore
{
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SimBoost", "config.json");

    /// <summary>Un file illeggibile viene messo da parte, mai cancellato.</summary>
    public static (AppConfig Config, string? Warning) Load(string path)
    {
        if (!File.Exists(path)) return (new AppConfig(), null);
        try { return (AppConfig.FromJson(File.ReadAllText(path)), null); }
        catch (InvalidDataException)
        {
            var copy = $"{path}.{DateTime.Now:yyyyMMddHHmmss}.bak";
            File.Move(path, copy);
            return (new AppConfig(), $"Configurazione illeggibile, salvata in {copy}.");
        }
    }

    public static void Save(AppConfig config, string path) => AtomicFile.Write(path, config.ToJson());
}
