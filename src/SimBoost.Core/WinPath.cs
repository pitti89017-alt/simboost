namespace SimBoost.Core;

/// <summary>Percorsi Windows confrontati come testo, così la logica si prova anche fuori da Windows.</summary>
public static class WinPath
{
    public static string Clean(string path) => path.Replace('/', '\\').TrimEnd('\\');

    public static bool Same(string a, string b) =>
        string.Equals(Clean(a), Clean(b), StringComparison.OrdinalIgnoreCase);

    public static bool IsUnder(string path, string directory) =>
        Clean(path).StartsWith(Clean(directory) + "\\", StringComparison.OrdinalIgnoreCase);

    public static string Join(string directory, params string[] parts) =>
        string.Join('\\', [Clean(directory), .. parts]);

    public static string HideUser(string text, string userProfile) =>
        string.IsNullOrEmpty(userProfile)
            ? text
            : text.Replace(Clean(userProfile), "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
}
