using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;
using SimBoost.Core;

namespace SimBoost.Windows;

/// <summary>Solo letture. Una sezione che fallisce finisce in Problems e non blocca le altre.</summary>
[SupportedOSPlatform("windows")]
public static class HardwareProbe
{
    public static HardwareProfile Collect()
    {
        var problems = new List<string>();
        T Try<T>(string what, Func<T> read, T fallback)
        {
            try { return read(); }
            catch (Exception e) { problems.Add($"{what} ({e.GetType().Name})"); return fallback; }
        }

        bool? onBattery = null, hasBattery = null;
        if (Native.GetSystemPowerStatus(out var power))
        {
            onBattery = power.AcLineStatus switch { 0 => true, 1 => false, _ => null };
            hasBattery = power.BatteryFlag == 255 ? null : (power.BatteryFlag & 128) == 0;
        }

        var chassis = Try("tipo di PC", () => Wmi.Query("SELECT ChassisTypes FROM Win32_SystemEnclosure",
            o => (o["ChassisTypes"] as ushort[] ?? []).Select(t => (int)t)).SelectMany(t => t).ToList(), []);

        return new HardwareProfile
        {
            WindowsBuild = Environment.OSVersion.Version.Build,
            OnBattery = onBattery,
            FormFactor = FormFactorAnalyzer.From(chassis, hasBattery),
            Cpu = Try<CpuSummary?>("CPU", ReadCpu, null),
            Gpus = Try("GPU", () => Wmi.Query("SELECT Name, PNPDeviceID, DriverVersion FROM Win32_VideoController",
                o => new GpuInfo(o.Text("Name") ?? "?", GpuAnalyzer.Vendor(o.Text("PNPDeviceID") ?? ""), o.Text("DriverVersion"))), []),
            Ram = Try("RAM", () => Wmi.Query("SELECT Capacity, Speed, ConfiguredClockSpeed FROM Win32_PhysicalMemory",
                o => new RamModule(o.Number("Capacity"), Positive(o.Number("Speed")), Positive(o.Number("ConfiguredClockSpeed")))), []),
            Disks = Try("dischi", ReadDisks, []),
            Monitors = Try("monitor", ReadMonitors, []),
            UsbDevices = Try("periferiche USB", () => Wmi.Query(
                @"SELECT Name FROM Win32_PnPEntity WHERE PNPDeviceID LIKE 'USB\\%'", o => o.Text("Name"))
                .OfType<string>().Where(n => !n.Contains("hub", StringComparison.OrdinalIgnoreCase)).Distinct().Order().ToList(), []),
            VrRuntime = Try("VR", ReadVr, null),
            Problems = problems,
        };
    }

    private static int? Positive(long value) => value > 0 ? (int)value : null;

    private static CpuSummary? ReadCpu()
    {
        var (name, vendor) = Wmi.Query("SELECT Name, Manufacturer FROM Win32_Processor",
            o => (o.Text("Name") ?? "?", o.Text("Manufacturer") ?? "")).First();
        const int all = 0xffff;
        var length = 0;
        Native.GetLogicalProcessorInformationEx(all, null, ref length);
        var buffer = new byte[length];
        if (!Native.GetLogicalProcessorInformationEx(all, buffer, ref length))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        var topology = TopologyParser.Parse(buffer.AsSpan(0, length));
        return CpuAnalyzer.Analyze(vendor, topology.Cores, topology.CoresPerL3, name);
    }

    private static List<DiskInfo> ReadDisks() => Wmi.Query(
        "SELECT FriendlyName, MediaType, BusType, Size FROM MSFT_PhysicalDisk",
        o => new DiskInfo(
            o.Text("FriendlyName") ?? "?",
            o.Number("BusType") == 17 ? "NVMe" : o.Number("MediaType") switch { 3 => "HDD", 4 => "SSD", _ => "tipo non rilevato" },
            o.Number("Size")),
        @"root\Microsoft\Windows\Storage");

    private static List<MonitorInfo> ReadMonitors()
    {
        const int attachedToDesktop = 1, currentSettings = -1;
        var monitors = new List<MonitorInfo>();
        var device = new Native.DisplayDevice { Size = Marshal.SizeOf<Native.DisplayDevice>() };
        for (var i = 0; Native.EnumDisplayDevicesW(null, i, ref device, 0); i++)
        {
            if ((device.StateFlags & attachedToDesktop) == 0) continue;
            var mode = new Native.DevMode { Size = (short)Marshal.SizeOf<Native.DevMode>() };
            if (!Native.EnumDisplaySettingsW(device.DeviceName, currentSettings, ref mode)) continue;
            var (width, height, refresh) = (mode.PelsWidth, mode.PelsHeight, mode.DisplayFrequency);
            var modes = new List<DisplayMode>();
            for (var m = 0; Native.EnumDisplaySettingsW(device.DeviceName, m, ref mode); m++)
                modes.Add(new(mode.PelsWidth, mode.PelsHeight, mode.DisplayFrequency));

            var child = new Native.DisplayDevice { Size = Marshal.SizeOf<Native.DisplayDevice>() };
            var name = Native.EnumDisplayDevicesW(device.DeviceName, 0, ref child, 0) ? child.DeviceString : device.DeviceName;
            monitors.Add(new(name, width, height, refresh, MonitorAnalyzer.MaxRefresh(modes, width, height)));
        }
        return monitors;
    }

    private static string? ReadVr()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Khronos\OpenXR\1");
        return key?.GetValue("ActiveRuntime") is string path ? "OpenXR: " + Path.GetFileNameWithoutExtension(path) : null;
    }
}
