using System.Management;
using System.Runtime.Versioning;
using SimBoost.Core;

namespace SimBoost.Windows;

/// <summary>Legge l'elenco da WMI: SimBoost non apre i processi, quindi nemmeno quelli dei giochi.</summary>
[SupportedOSPlatform("windows")]
public static class ProcessProbe
{
    public static IReadOnlyList<ProcessInfo> Snapshot(string windowsDir) => Wmi.Query(
        "SELECT ProcessId, ParentProcessId, Name, ExecutablePath, CreationDate, KernelModeTime, UserModeTime, " +
        "WorkingSetSize, ReadTransferCount, WriteTransferCount FROM Win32_Process",
        o =>
        {
            var path = o.Text("ExecutablePath");
            return new ProcessInfo(
                (int)o.Number("ProcessId"),
                (int)o.Number("ParentProcessId"),
                o.Text("Name") ?? "?",
                path,
                path is null || WinPath.IsUnder(path, windowsDir) ? null : Signature.Publisher(path),
                o.Text("CreationDate") is { } date ? ManagementDateTimeConverter.ToDateTime(date) : DateTime.MinValue,
                TimeSpan.FromTicks(o.Number("KernelModeTime") + o.Number("UserModeTime")),
                o.Number("WorkingSetSize"),
                o.Number("ReadTransferCount") + o.Number("WriteTransferCount"));
        })
        // PID 0 è il processo inattivo: non è un programma.
        .Where(p => p.Pid != 0).ToList();

    /// <summary>Solo i numeri dei processi: non apre nessun handle.</summary>
    public static int[] Ids()
    {
        for (var size = 1024; ; size *= 2)
        {
            var ids = new int[size];
            if (!EnumProcesses(ids, size * sizeof(int), out var written)) return [];
            if (written < size * sizeof(int)) return ids[..(written / sizeof(int))];
        }
    }

    [System.Runtime.InteropServices.DllImport("psapi.dll")]
    private static extern bool EnumProcesses([System.Runtime.InteropServices.Out] int[] ids, int bytes, out int written);
}
