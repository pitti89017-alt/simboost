namespace SimBoost.Core;

public sealed record GameInstall(string Name, string InstallDir, string Source);

public sealed record InstalledProgram(string Name, string? InstallDir, string Source);

public sealed record GameCandidate(GameInstall Game, ProcessInfo Process);

public interface IFileReader
{
    /// <summary>Restituisce null se il file non c'è o non si può leggere.</summary>
    string? ReadText(string path);

    IEnumerable<string> List(string directory, string prefix, string suffix);
}

public static class GameCatalog
{
    private static readonly (string Name, string[] Aliases)[] Sims =
    [
        ("Assetto Corsa", []),
        ("Assetto Corsa Competizione", []),
        ("Assetto Corsa EVO", []),
        ("Assetto Corsa Rally", []),
        ("iRacing", ["iRacing.com Race Simulation"]),
        ("Le Mans Ultimate", []),
        ("F1 25", ["EA SPORTS F1 25"]),
        ("Automobilista 2", []),
        ("RaceRoom", ["RaceRoom Racing Experience"]),
        ("BeamNG.drive", []),
    ];

    /// <summary>Nome del simulatore supportato, o null. Il confronto è esatto, a meno di ®, ™ e maiuscole.</summary>
    public static string? Match(string name)
    {
        var clean = name.Replace("®", "").Replace("™", "").Trim();
        return Sims.FirstOrDefault(s => s.Aliases.Prepend(s.Name)
            .Contains(clean, StringComparer.OrdinalIgnoreCase)).Name;
    }
}

public static class GameLocator
{
    public static IReadOnlyList<GameInstall> FromSteam(string steamDir, IFileReader files)
    {
        var libraries = new List<string> { WinPath.Clean(steamDir) };
        var folders = Read(files, WinPath.Join(steamDir, "steamapps", "libraryfolders.vdf"))?.Child("libraryfolders");
        libraries.AddRange(folders?.Children.Select(c => c.Value("path")).OfType<string>() ?? []);

        var games = new List<GameInstall>();
        foreach (var library in libraries.Select(WinPath.Clean).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var apps = WinPath.Join(library, "steamapps");
            foreach (var manifest in files.List(apps, "appmanifest_", ".acf"))
            {
                var state = Read(files, manifest)?.Child("AppState");
                if (state?.Value("name") is { } name && state.Value("installdir") is { Length: > 0 } dir
                    && GameCatalog.Match(name) is { } sim)
                    games.Add(new(sim, WinPath.Join(apps, "common", dir), "Steam"));
            }
        }
        return Merge(games);
    }

    public static IReadOnlyList<GameInstall> FromInstalledPrograms(IEnumerable<InstalledProgram> programs) =>
        Merge(programs
            .Where(p => !string.IsNullOrWhiteSpace(p.InstallDir))
            .Select(p => (Sim: GameCatalog.Match(p.Name), p))
            .Where(x => x.Sim is not null)
            .Select(x => new GameInstall(x.Sim!, WinPath.Clean(x.p.InstallDir!.Trim('"')), x.p.Source))
            .ToList());

    /// <summary>Unisce le fonti: a parità di cartella vince la prima.</summary>
    public static IReadOnlyList<GameInstall> Merge(params IEnumerable<GameInstall>[] sources) =>
        sources.SelectMany(s => s)
            .DistinctBy(g => WinPath.Clean(g.InstallDir), StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static Vdf? Read(IFileReader files, string path)
    {
        try { return files.ReadText(path) is { } text ? Vdf.Parse(text) : null; }
        catch (FormatException) { return null; }
    }
}

public static class GameProcessFinder
{
    public static IReadOnlyList<GameCandidate> Find(IEnumerable<ProcessInfo> processes, IReadOnlyList<GameInstall> games) =>
        (from process in processes
         where process.Path is not null
         let game = games.FirstOrDefault(g => WinPath.IsUnder(process.Path!, g.InstallDir))
         where game is not null
         select new GameCandidate(game, process)).ToList();

}
