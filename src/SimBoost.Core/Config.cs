using System.Text.Json;

namespace SimBoost.Core;

public sealed record GameProfile(
    bool SlowBackground, bool PowerPlan, bool UsbSuspend, bool GamePriority, bool GamePriorityHigh);

public sealed class AppConfig
{
    public const int CurrentVersion = 1;
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    public int Version { get; set; } = CurrentVersion;
    public List<GameInstall> ManualGames { get; set; } = [];

    /// <summary>Spenta: SimBoost elenca cosa farebbe senza farlo.</summary>
    public bool RealMode { get; set; }
    public bool SlowBackground { get; set; } = true;
    public bool PowerPlan { get; set; } = true;
    public bool UsbSuspend { get; set; }
    public bool GamePriority { get; set; } = true;
    public bool GamePriorityHigh { get; set; }

    /// <summary>Tiene schermo e PC attivi durante il gioco (solo con le modifiche vere).</summary>
    public bool KeepAwake { get; set; } = true;

    /// <summary>Titoli dei tutorial spuntati come fatti su questo PC.</summary>
    public List<string> DoneTutorials { get; set; } = [];

    /// <summary>Percorso dell'eseguibile → categoria scelta dall'utente.</summary>
    public Dictionary<string, Category> CategoryChoices { get; set; } = [];

    /// <summary>Cartella del gioco → eseguibile confermato dall'utente.</summary>
    public Dictionary<string, string> Executables { get; set; } = [];

    public void Confirm(GameInstall game, string executable)
    {
        if (!WinPath.IsUnder(executable, game.InstallDir))
            throw new ArgumentException("L'eseguibile non è nella cartella del gioco.", nameof(executable));
        Executables[Key(game)] = executable;
    }

    public string? ExecutableFor(GameInstall game) => Executables.GetValueOrDefault(Key(game));

    private static string Key(GameInstall game) => WinPath.Clean(game.InstallDir).ToLowerInvariant();

    /// <summary>Nome del gioco → opzioni diverse da quelle generali.</summary>
    public Dictionary<string, GameProfile> Profiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Aggiornamenti automatici: nullo finché non si risponde. Senza sì, niente internet.</summary>
    public bool? AutoUpdate { get; set; }

    /// <summary>La guida del primo avvio è già stata vista.</summary>
    public bool FirstRunDone { get; set; }

    /// <summary>Le opzioni da usare per quel gioco.</summary>
    public AppConfig For(string? game)
    {
        var profile = Profiles.FirstOrDefault(p => p.Key.Equals(game, StringComparison.OrdinalIgnoreCase)).Value;
        if (profile is null) return this;
        var copy = FromJson(ToJson());
        (copy.SlowBackground, copy.PowerPlan, copy.UsbSuspend, copy.GamePriority, copy.GamePriorityHigh) = profile;
        return copy;
    }

    /// <summary>Un file di un altro PC non accende le modifiche vere; i percorsi vanno mostrati e confermati.</summary>
    public static (AppConfig Config, IReadOnlyList<string> Summary) Import(string json, AppConfig current)
    {
        var config = FromJson(json);
        (config.RealMode, config.FirstRunDone, config.DoneTutorials) = (false, current.FirstRunDone, [.. current.DoneTutorials]);
        config.AutoUpdate = current.AutoUpdate;
        List<string> summary =
        [
            .. config.ManualGames.Select(g => $"Gioco aggiunto a mano: {g.Name} in {g.InstallDir}"),
            .. config.Executables.Values.Select(e => $"Eseguibile confermato: {e}"),
            .. config.CategoryChoices.Select(c => $"Programma {(c.Value == Category.Slow ? "da rallentare" : "da lasciare stare")}: {c.Key}"),
            .. config.Profiles.Keys.Select(k => $"Opzioni proprie per: {k}"),
        ];
        return (config, summary);
    }

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    public static AppConfig FromJson(string json)
    {
        AppConfig? config;
        try { config = JsonSerializer.Deserialize<AppConfig>(json, Options); }
        catch (JsonException e) { throw new InvalidDataException("Configurazione illeggibile.", e); }
        if (config is null || config.Version != CurrentVersion || config.ManualGames is null || config.Executables is null || config.CategoryChoices is null || config.DoneTutorials is null
            || config.Profiles is null || config.Profiles.Values.Any(p => p is null)
            || config.ManualGames.Any(g => g is not { Name: not null, InstallDir: not null, Source: not null })
            || config.Executables.Values.Any(e => e is null) || config.DoneTutorials.Any(t => t is null))
            throw new InvalidDataException("Configurazione di una versione non supportata.");
        return config;
    }
}
