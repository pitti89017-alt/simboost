using System.Text.Json;

namespace SimBoost.Core;

/// <summary>PID, ora di avvio e percorso: un PID riusato non passa per lo stesso processo.</summary>
public sealed record ProcessIdentity(int Pid, DateTime Started, string Path)
{
    public bool Matches(ProcessIdentity other) =>
        Pid == other.Pid && Started == other.Started && WinPath.Same(Path, other.Path);
}

public sealed record SettingTarget(string Kind, string Id, ProcessIdentity? Process = null);

/// <summary>Previous è il valore presente prima dell'ultima scrittura: copre un crash a metà.</summary>
public sealed record JournalEntry(SettingTarget Target, string Original, string Applied, string Previous);

public sealed class JournalStore(string path)
{
    private sealed record Document(int Version, List<JournalEntry> Entries);

    private const int CurrentVersion = 1;
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public string? Warning { get; private set; }

    public List<JournalEntry> Load()
    {
        if (!File.Exists(path)) return [];
        try
        {
            var document = JsonSerializer.Deserialize<Document>(File.ReadAllText(path), Options);
            if (document is { Version: CurrentVersion, Entries: not null }
                && document.Entries.All(e => e is { Target.Kind: not null, Target.Id: not null, Original: not null }))
                return document.Entries;
        }
        catch (JsonException) { }

        var copy = $"{path}.{DateTime.Now:yyyyMMddHHmmssfff}.bak";
        File.Move(path, copy);
        Warning = $"Journal illeggibile, conservato in {copy}. Controlla a mano le impostazioni.";
        return [];
    }

    public void Save(IReadOnlyList<JournalEntry> entries) =>
        AtomicFile.Write(path, JsonSerializer.Serialize(new Document(CurrentVersion, [.. entries]), Options));
}
