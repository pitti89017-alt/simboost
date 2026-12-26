using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class GamesTests
{
    const string Libraries = """
        "libraryfolders"
        {
            "0" { "path" "C:\\Program Files (x86)\\Steam" "apps" { "244210" "1" } }
            "1" { "path" "D:\\SteamLibrary" }
        }
        """;

    static string Manifest(string name, string dir) =>
        $"\"AppState\"\n{{\n \"appid\" \"1\"\n \"name\" \"{name}\"\n \"installdir\" \"{dir}\"\n}}";

    static FakeFiles TwoDisks() => new()
    {
        [@"C:\Program Files (x86)\Steam\steamapps\libraryfolders.vdf"] = Libraries,
        [@"C:\Program Files (x86)\Steam\steamapps\appmanifest_1.acf"] = Manifest("Assetto Corsa", "assettocorsa"),
        [@"D:\SteamLibrary\steamapps\appmanifest_2.acf"] = Manifest("Assetto Corsa Competizione", "Assetto Corsa Competizione"),
        [@"D:\SteamLibrary\steamapps\appmanifest_3.acf"] = Manifest("RaceRoom Racing Experience", "raceroom racing experience"),
        [@"D:\SteamLibrary\steamapps\appmanifest_4.acf"] = Manifest("Gioco qualsiasi", "altro"),
    };

    [Fact]
    public void Vdf_reads_nested_blocks_and_escapes()
    {
        var root = Vdf.Parse(Libraries);
        Assert.Equal(@"D:\SteamLibrary", root.Child("libraryfolders")!.Child("1")!.Value("path"));
    }

    [Fact]
    public void Finds_supported_sims_on_every_library()
    {
        var games = GameLocator.FromSteam(@"C:\Program Files (x86)\Steam", TwoDisks());
        Assert.Equal(
            new[] { "Assetto Corsa", "Assetto Corsa Competizione", "RaceRoom" },
            games.Select(g => g.Name).Order());
        Assert.Equal(@"D:\SteamLibrary\steamapps\common\Assetto Corsa Competizione",
            games.Single(g => g.Name == "Assetto Corsa Competizione").InstallDir);
    }

    [Fact]
    public void Broken_manifest_and_missing_disk_are_skipped()
    {
        var files = TwoDisks();
        files[@"C:\Program Files (x86)\Steam\steamapps\appmanifest_9.acf"] = "\"AppState\" { \"name\" ";
        files.Remove(@"D:\SteamLibrary\steamapps\appmanifest_2.acf");
        files.Remove(@"D:\SteamLibrary\steamapps\appmanifest_3.acf");
        files.Remove(@"D:\SteamLibrary\steamapps\appmanifest_4.acf");
        var games = GameLocator.FromSteam(@"C:\Program Files (x86)\Steam", files);
        Assert.Equal("Assetto Corsa", Assert.Single(games).Name);
    }

    [Fact]
    public void No_steam_means_no_games() =>
        Assert.Empty(GameLocator.FromSteam(@"C:\Nessuno", new FakeFiles()));

    [Fact]
    public void Finds_sims_among_installed_programs_only_with_a_folder()
    {
        var games = GameLocator.FromInstalledPrograms(
        [
            new("F1® 25", @"E:\EA\F1 25", "EA app"),
            new("iRacing.com Race Simulation", @"E:\iRacing", "iRacing"),
            new("Le Mans Ultimate", null, "x"),
            new("Editor foto", @"C:\Foto", "x"),
        ]);
        Assert.Equal(new[] { "F1 25", "iRacing" }, games.Select(g => g.Name).Order());
    }

    [Fact]
    public void Same_folder_found_twice_is_listed_once()
    {
        var merged = GameLocator.Merge(
            [new("iRacing", @"E:\iRacing", "Steam")],
            [new("iRacing", @"e:\iracing\", "Programmi installati")]);
        Assert.Equal("Steam", Assert.Single(merged).Source);
    }

    [Fact]
    public void Running_game_is_recognised_by_folder_not_by_similar_name()
    {
        GameInstall ac = new("Assetto Corsa", @"D:\common\Assetto Corsa", "Steam");
        GameInstall acc = new("Assetto Corsa Competizione", @"D:\common\Assetto Corsa Competizione", "Steam");
        var processes = new[] { Proc.At(1, @"D:\common\Assetto Corsa Competizione\AC2\acc.exe") };
        var match = Assert.Single(GameProcessFinder.Find(processes, [ac, acc]));
        Assert.Equal("Assetto Corsa Competizione", match.Game.Name);
        Assert.Equal(1, match.Process.Pid);
    }
}
