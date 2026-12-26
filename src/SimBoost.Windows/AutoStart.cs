using System.Runtime.Versioning;
using Microsoft.Win32;
using SimBoost.Core;

namespace SimBoost.Windows;

/// <summary>Avvio con Windows: facoltativo, voce Run del solo utente.</summary>
[SupportedOSPlatform("windows")]
public static class AutoStart
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(Key);
            return key?.GetValue("SimBoost") is not null;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(Key);
            if (value) key.SetValue("SimBoost", RestoreCommand.Tray(Environment.ProcessPath!));
            else key.DeleteValue("SimBoost", throwOnMissingValue: false);
        }
    }
}
