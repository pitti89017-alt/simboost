using System.Text.Json;

namespace SimBoost.Core;

/// <summary>Impostazioni finte salvate su file, per provare journal e ripristino senza toccare il PC.</summary>
public sealed class SimulatedSystem(string path, IReadOnlyDictionary<SettingTarget, string>? defaults = null) : ISettingAdapter
{
    public const string Kind = "simulazione";

    public string? Read(SettingTarget target) =>
        Load().GetValueOrDefault(target.Id) ?? defaults?.GetValueOrDefault(target);

    public void Write(SettingTarget target, string value)
    {
        var values = Load();
        values[target.Id] = value;
        AtomicFile.Write(path, JsonSerializer.Serialize(values));
    }

    private Dictionary<string, string> Load()
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? []
                : [];
        }
        catch (JsonException) { return []; }
    }
}
