using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;
using SimBoost.Core;

namespace SimBoost.Windows;

/// <summary>Solo letture. Ciò che non risponde resta "non rilevabile".</summary>
[SupportedOSPlatform("windows")]
public static class AdviceProbe
{
    public static SystemFlags Flags() => new(
        Com("Microsoft.Update.SystemInfo", o => (bool)o.RebootRequired),
        // Su alcune versioni IsBusy resta sempre falso: per questo si guardano anche i processi.
        Com("Microsoft.Update.Installer", o => (bool)o.IsBusy),
        DefenderScanning());

    private static bool? Com(string progId, Func<dynamic, bool> read)
    {
        try
        {
            var type = Type.GetTypeFromProgID(progId);
            return type is null ? null : read(Activator.CreateInstance(type)!);
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return null; }
    }

    // Defender non dichiara "scansione in corso": si deduce da un inizio più recente della fine.
    private static bool? DefenderScanning()
    {
        try
        {
            return Wmi.Query("SELECT QuickScanStartTime, QuickScanEndTime, FullScanStartTime, FullScanEndTime FROM MSFT_MpComputerStatus",
                o => Running(o.Text("QuickScanStartTime"), o.Text("QuickScanEndTime"))
                    || Running(o.Text("FullScanStartTime"), o.Text("FullScanEndTime")),
                @"root\Microsoft\Windows\Defender").Cast<bool?>().FirstOrDefault();
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return null; }

        static bool Running(string? start, string? end) =>
            start is not null && (end is null || string.CompareOrdinal(start, end) > 0);
    }

    public static string? ChipsetVersion()
    {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
            using var uninstall = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
            foreach (var name in uninstall?.GetSubKeyNames() ?? [])
            {
                using var program = uninstall!.OpenSubKey(name);
                if (program?.GetValue("DisplayName") is string display && display.Contains("Chipset", StringComparison.OrdinalIgnoreCase))
                    return $"{display} {program.GetValue("DisplayVersion")}".Trim();
            }
        }
        return null;
    }

    public static IReadOnlyDictionary<int, IReadOnlyList<string>> Services()
    {
        try
        {
            return Wmi.Query("SELECT ProcessId, DisplayName FROM Win32_Service WHERE State='Running'",
                    o => (Pid: (int)o.Number("ProcessId"), Name: o.Text("DisplayName") ?? "?"))
                .GroupBy(s => s.Pid)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(s => s.Name).ToList());
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return new Dictionary<int, IReadOnlyList<string>>(); }
    }

    public static long ReceivedBytes() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .Sum(n => n.GetIPStatistics().BytesReceived);

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    /// <summary>Vale per il thread che la chiama: usare sempre lo stesso (quello della finestra).</summary>
    public static void KeepAwake(bool on)
    {
        const uint continuous = 0x80000000, system = 0x1, display = 0x2;
        SetThreadExecutionState(on ? continuous | system | display : continuous);
    }
}
