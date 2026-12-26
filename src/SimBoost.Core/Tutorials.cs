using System.Text.RegularExpressions;

namespace SimBoost.Core;

public sealed record Tutorial(
    string Section, string Title, int Stars, string Body, string? Source, string? Open, IReadOnlyList<string> Conditions);

/// <summary>Il file dei tutorial si può modificare: per questo non può far aprire qualunque cosa.</summary>
public static partial class SafeLinks
{
    [GeneratedRegex(@"^ms-settings:[a-z\-]+$")]
    private static partial Regex SettingsPage();

    public static bool CanOpen(string address) =>
        address is "control:powercfg.cpl" or "steam://open/settings" || SettingsPage().IsMatch(address);
}

public static partial class Tutorials
{
    [GeneratedRegex(@"^###\s+(?:\d+\.\s*)?(.+?)\s*(★*)\s*$")]
    private static partial Regex Heading();

    public static IReadOnlyList<Tutorial> Parse(string markdown)
    {
        var result = new List<Tutorial>();
        var section = "";
        string? title = null;
        var stars = 0;
        var body = new List<string>();
        string? source = null, open = null;
        List<string> conditions = [];

        void Close()
        {
            if (title is not null)
                result.Add(new(section, title, stars, string.Join('\n', body).Trim(), source, open, conditions));
            (title, source, open, conditions) = (null, null, null, []);
            body.Clear();
        }

        foreach (var line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.StartsWith("## "))
            {
                Close();
                section = line[3..].Trim();
            }
            else if (Heading().Match(line) is { Success: true } heading)
            {
                Close();
                (title, stars) = (heading.Groups[1].Value, heading.Groups[2].Length);
            }
            else if (title is null) continue;
            else if (line.StartsWith("<!--"))
            {
                foreach (var part in line.Replace("<!--", "").Replace("-->", "").Split(';'))
                {
                    var pair = part.Split(':', 2, StringSplitOptions.TrimEntries);
                    if (pair.Length != 2) continue;
                    if (pair[0] == "apri" && SafeLinks.CanOpen(pair[1])) open = pair[1];
                    if (pair[0] == "se") conditions = [.. pair[1].Split(',', StringSplitOptions.TrimEntries)];
                }
            }
            else if (line.StartsWith("Fonte:") && line[6..].Trim() is var link && link.StartsWith("https://"))
                source = link.Split(' ')[0];
            else body.Add(line.Replace("**", ""));
        }
        Close();
        return result;
    }

    public static bool Applies(Tutorial tutorial, HardwareProfile profile) => tutorial.Conditions.All(c => c switch
    {
        "nvidia" => profile.Gpus.Any(g => g.Vendor == GpuVendor.Nvidia),
        "amd" => profile.Gpus.Any(g => g.Vendor == GpuVendor.Amd),
        "windows11" => profile.WindowsBuild >= 22000,
        "windows10" => profile.WindowsBuild < 22000,
        "portatile" => profile.FormFactor == FormFactor.Laptop,
        "fisso" => profile.FormFactor == FormFactor.Desktop,
        _ => true,
    });
}
