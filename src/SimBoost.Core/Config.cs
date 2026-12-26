using System.Text.Json;

namespace SimBoost.Core;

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

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    public static AppConfig FromJson(string json)
    {
        AppConfig? config;
        try { config = JsonSerializer.Deserialize<AppConfig>(json, Options); }
        catch (JsonException e) { throw new InvalidDataException("Configurazione illeggibile.", e); }
        if (config is null || config.Version != CurrentVersion || config.ManualGames is null || config.Executables is null || config.CategoryChoices is null || config.DoneTutorials is null)
            throw new InvalidDataException("Configurazione di una versione non supportata.");
        return config;
    }
}
