namespace SimBoost.Core;

public enum GpuVendor { Unknown, Nvidia, Amd, Intel }
public enum FormFactor { Unknown, Desktop, Laptop }

/// <summary>Un core fisico. EfficiencyClass più alta = core più prestante.</summary>
public sealed record CoreInfo(int EfficiencyClass, int LogicalProcessors);

public sealed record CpuSummary(string Name, int Cores, int Threads, int? PerformanceCores, int? EfficiencyCores, int? Ccds);
public sealed record GpuInfo(string Name, GpuVendor Vendor, string? DriverVersion);
public sealed record MonitorInfo(string Name, int Width, int Height, int RefreshHz, int? MaxRefreshHz);
public sealed record DisplayMode(int Width, int Height, int RefreshHz);
public sealed record RamModule(long CapacityBytes, int? RatedMhz, int? ConfiguredMhz);
public sealed record DiskInfo(string Name, string Type, long SizeBytes);

/// <summary>Un valore nullo o vuoto significa "non rilevato".</summary>
public sealed record HardwareProfile
{
    public int WindowsBuild { get; init; }
    public FormFactor FormFactor { get; init; }
    public bool? OnBattery { get; init; }
    public CpuSummary? Cpu { get; init; }
    public IReadOnlyList<GpuInfo> Gpus { get; init; } = [];
    public IReadOnlyList<RamModule> Ram { get; init; } = [];
    public IReadOnlyList<DiskInfo> Disks { get; init; } = [];
    public IReadOnlyList<MonitorInfo> Monitors { get; init; } = [];
    public IReadOnlyList<string> UsbDevices { get; init; } = [];
    public string? VrRuntime { get; init; }
    public IReadOnlyList<string> Problems { get; init; } = [];
}

public static class CpuAnalyzer
{
    public static CpuSummary Analyze(string vendor, IReadOnlyList<CoreInfo> cores, IReadOnlyList<int> coresPerL3, string name = "")
    {
        var hybrid = cores.Select(c => c.EfficiencyClass).Distinct().Count() > 1;
        var top = hybrid ? cores.Max(c => c.EfficiencyClass) : 0;
        var performance = hybrid ? cores.Count(c => c.EfficiencyClass == top) : (int?)null;
        // Da Zen 3 un CCD ha una sola L3 con 6-8 core. Gruppi più piccoli possono essere CCX: non si indovina.
        var ccds = vendor == "AuthenticAMD" && coresPerL3.Count > 0 && coresPerL3.All(n => n >= 6)
            ? coresPerL3.Count
            : (int?)null;
        return new(name, cores.Count, cores.Sum(c => c.LogicalProcessors),
            performance, hybrid ? cores.Count - performance : null, ccds);
    }
}

public static class GpuAnalyzer
{
    public static GpuVendor Vendor(string deviceId) =>
        deviceId.Contains("VEN_10DE", StringComparison.OrdinalIgnoreCase) ? GpuVendor.Nvidia
        : deviceId.Contains("VEN_1002", StringComparison.OrdinalIgnoreCase) ? GpuVendor.Amd
        : deviceId.Contains("VEN_8086", StringComparison.OrdinalIgnoreCase) ? GpuVendor.Intel
        : GpuVendor.Unknown;
}

public static class MonitorAnalyzer
{
    public static int? MaxRefresh(IEnumerable<DisplayMode> modes, int width, int height) =>
        modes.Where(m => m.Width == width && m.Height == height).Max(m => (int?)m.RefreshHz);
}

public static class FormFactorAnalyzer
{
    // Tipi di telaio SMBIOS (Win32_SystemEnclosure.ChassisTypes).
    private static readonly int[] Portable = [8, 9, 10, 14, 30, 31, 32];
    private static readonly int[] Fixed = [3, 4, 5, 6, 7, 13, 15, 16, 24, 35, 36];

    public static FormFactor From(IReadOnlyList<int> chassisTypes, bool? hasBattery) =>
        chassisTypes.Any(Portable.Contains) ? FormFactor.Laptop
        : chassisTypes.Any(Fixed.Contains) ? FormFactor.Desktop
        : hasBattery switch { true => FormFactor.Laptop, false => FormFactor.Desktop, null => FormFactor.Unknown };
}

public static class WindowsVersion
{
    public static string Name(int build) => build >= 22000 ? "Windows 11" : "Windows 10";
}

public sealed record Feature(string Name, bool Available, string Reason);

public static class Compatibility
{
    public static IReadOnlyList<Feature> Evaluate(HardwareProfile profile)
    {
        var nvidia = profile.Gpus.Any(g => g.Vendor == GpuVendor.Nvidia);
        var amd = profile.Gpus.Any(g => g.Vendor == GpuVendor.Amd);
        var windows11 = profile.WindowsBuild >= 22000;
        var battery = profile.FormFactor == FormFactor.Laptop && profile.OnBattery != false;
        return
        [
            new("Piano energetico", !battery, battery
                ? "Portatile a batteria o alimentazione non rilevata: non si applica."
                : "Disponibile con il PC collegato alla corrente."),
            new("NVIDIA Reflex", nvidia, nvidia
                ? "Scheda NVIDIA rilevata; serve anche il supporto del gioco."
                : "Nessuna scheda NVIDIA rilevata."),
            new("AMD Anti-Lag", amd, amd ? "Scheda AMD rilevata." : "Nessuna scheda AMD rilevata."),
            new("Ottimizzazioni per giochi in finestra", windows11, windows11
                ? "Windows 11 rilevato."
                : "Esiste solo su Windows 11."),
        ];
    }
}
