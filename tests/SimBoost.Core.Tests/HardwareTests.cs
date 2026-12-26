using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class HardwareTests
{
    static IEnumerable<CoreInfo> Cores(int count, int threads, int efficiency = 0) =>
        Enumerable.Range(0, count).Select(_ => new CoreInfo(efficiency, threads));

    [Fact]
    public void Intel_hybrid_reports_p_and_e_cores()
    {
        var cpu = CpuAnalyzer.Analyze("GenuineIntel", [.. Cores(8, 2, 1), .. Cores(8, 1, 0)], [16]);
        Assert.Equal((16, 24, 8, 8), (cpu.Cores, cpu.Threads, cpu.PerformanceCores, cpu.EfficiencyCores));
        Assert.Null(cpu.Ccds);
    }

    [Fact]
    public void Amd_one_and_two_ccd()
    {
        Assert.Equal(1, CpuAnalyzer.Analyze("AuthenticAMD", [.. Cores(8, 2)], [8]).Ccds);
        Assert.Equal(2, CpuAnalyzer.Analyze("AuthenticAMD", [.. Cores(16, 2)], [8, 8]).Ccds);
    }

    [Fact]
    public void Small_l3_groups_do_not_prove_the_ccd_count()
    {
        // Zen 2: due gruppi L3 (CCX) nello stesso CCD.
        Assert.Null(CpuAnalyzer.Analyze("AuthenticAMD", [.. Cores(8, 2)], [4, 4]).Ccds);
    }

    [Fact]
    public void Non_hybrid_cpu_has_no_p_e_split()
    {
        var cpu = CpuAnalyzer.Analyze("GenuineIntel", [.. Cores(6, 2)], [6]);
        Assert.Null(cpu.PerformanceCores);
        Assert.Null(cpu.EfficiencyCores);
    }

    [Theory]
    [InlineData("PCI\\VEN_10DE&DEV_2684", GpuVendor.Nvidia)]
    [InlineData("PCI\\VEN_1002&DEV_744C", GpuVendor.Amd)]
    [InlineData("PCI\\VEN_8086&DEV_56A0", GpuVendor.Intel)]
    [InlineData("ROOT\\BASICDISPLAY", GpuVendor.Unknown)]
    public void Gpu_vendor_from_device_id(string id, GpuVendor expected) =>
        Assert.Equal(expected, GpuAnalyzer.Vendor(id));

    [Fact]
    public void Max_refresh_is_taken_at_the_current_resolution()
    {
        var max = MonitorAnalyzer.MaxRefresh([new(2560, 1440, 60), new(2560, 1440, 165), new(1920, 1080, 240)], 2560, 1440);
        Assert.Equal(165, max);
        Assert.Null(MonitorAnalyzer.MaxRefresh([], 2560, 1440));
    }

    [Theory]
    [InlineData(10, false, FormFactor.Laptop)]
    [InlineData(3, false, FormFactor.Desktop)]
    [InlineData(3, true, FormFactor.Desktop)]   // fisso con UPS
    [InlineData(2, true, FormFactor.Laptop)]    // telaio sconosciuto
    [InlineData(2, false, FormFactor.Desktop)]
    public void Form_factor(int chassis, bool battery, FormFactor expected) =>
        Assert.Equal(expected, FormFactorAnalyzer.From([chassis], battery));

    [Fact]
    public void Form_factor_unknown_when_nothing_is_readable() =>
        Assert.Equal(FormFactor.Unknown, FormFactorAnalyzer.From([], null));

    [Fact]
    public void Windows_name_comes_from_the_build()
    {
        Assert.Equal("Windows 10", WindowsVersion.Name(19045));
        Assert.Equal("Windows 11", WindowsVersion.Name(22631));
    }

    [Fact]
    public void Laptop_amd_multi_monitor_compatibility_is_explained()
    {
        var profile = Fake.Profile(FormFactor.Laptop, GpuVendor.Amd, onBattery: true, build: 19045);
        var features = Compatibility.Evaluate(profile).ToDictionary(f => f.Name);
        Assert.False(features["Piano energetico"].Available);
        Assert.Contains("batteria", features["Piano energetico"].Reason);
        Assert.False(features["NVIDIA Reflex"].Available);
        Assert.True(features["AMD Anti-Lag"].Available);
        Assert.False(features["Ottimizzazioni per giochi in finestra"].Available);
    }

    [Fact]
    public void Desktop_nvidia_windows11_has_the_matching_features()
    {
        var features = Compatibility.Evaluate(Fake.Profile(FormFactor.Desktop, GpuVendor.Nvidia)).ToDictionary(f => f.Name);
        Assert.True(features["Piano energetico"].Available);
        Assert.True(features["NVIDIA Reflex"].Available);
        Assert.False(features["AMD Anti-Lag"].Available);
        Assert.True(features["Ottimizzazioni per giochi in finestra"].Available);
    }
}
