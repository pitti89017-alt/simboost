using System.Runtime.Versioning;
using Microsoft.Win32;
using SimBoost.Core;

namespace SimBoost.Windows;

public sealed class DiskFiles : IFileReader
{
    public string? ReadText(string path)
    {
        try { return File.Exists(path) ? File.ReadAllText(path) : null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    public IEnumerable<string> List(string directory, string prefix, string suffix)
    {
        try { return Directory.Exists(directory) ? Directory.GetFiles(directory, prefix + "*" + suffix) : []; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
    }
}

[SupportedOSPlatform("windows")]
public static class GameProbe
{
    public static IReadOnlyList<GameInstall> Find(IEnumerable<GameInstall> manual)
    {
        using var steam = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        var fromSteam = steam?.GetValue("SteamPath") is string path ? GameLocator.FromSteam(path, new DiskFiles()) : [];
        return GameLocator.Merge(manual, fromSteam, GameLocator.FromInstalledPrograms(InstalledPrograms()));
    }

    private static IEnumerable<InstalledProgram> InstalledPrograms()
    {
        foreach (var (hive, view) in new[]
        {
            (RegistryHive.LocalMachine, RegistryView.Registry64),
            (RegistryHive.LocalMachine, RegistryView.Registry32),
            (RegistryHive.CurrentUser, RegistryView.Default),
        })
        {
            using var root = RegistryKey.OpenBaseKey(hive, view);
            using var uninstall = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
            foreach (var name in uninstall?.GetSubKeyNames() ?? [])
            {
                using var program = uninstall!.OpenSubKey(name);
                if (program?.GetValue("DisplayName") is string display)
                    yield return new(display, program.GetValue("InstallLocation") as string, "Programmi installati");
            }
        }
    }
}
