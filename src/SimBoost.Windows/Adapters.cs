using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using SimBoost.Core;

namespace SimBoost.Windows;

/// <summary>
/// Apre il processo solo con i diritti per leggere o impostare la priorità: nessun accesso alla memoria.
/// Se l'accesso è negato (anti-cheat, processo elevato) l'errore sale e viene registrato.
/// </summary>
[SupportedOSPlatform("windows")]
internal abstract class ProcessAdapter : ISettingAdapter
{
    private const int QueryLimited = 0x1000, SetInformation = 0x200, InvalidParameter = 87;

    public string? Read(SettingTarget target) => With(target, QueryLimited, Get);

    public void Write(SettingTarget target, string value)
    {
        if (With(target, SetInformation, h => { Set(h, value); return ""; }) is null)
            throw new InvalidOperationException("Il processo non c'è più.");
    }

    protected abstract string? Get(nint process);
    protected abstract void Set(nint process, string value);

    private static string? With(SettingTarget target, int access, Func<nint, string?> action)
    {
        var handle = Native.OpenProcess(access, false, target.Process!.Pid);
        if (handle == 0)
        {
            var error = Marshal.GetLastWin32Error();
            return error == InvalidParameter ? null : throw new Win32Exception(error);
        }
        try { return action(handle); }
        finally { Native.CloseHandle(handle); }
    }
}

[SupportedOSPlatform("windows")]
internal sealed class PriorityAdapter : ProcessAdapter
{
    // Realtime non c'è: non si può né impostare né ripristinare.
    private static readonly Dictionary<string, int> Classes = new()
    {
        ["Idle"] = 0x40, [Priorities.BelowNormal] = 0x4000, [Priorities.Normal] = 0x20,
        [Priorities.AboveNormal] = 0x8000, [Priorities.High] = 0x80,
    };

    protected override string? Get(nint process)
    {
        var value = Native.GetPriorityClass(process);
        if (value == 0) throw new Win32Exception(Marshal.GetLastWin32Error());
        return Classes.FirstOrDefault(c => c.Value == value).Key ?? "altro";
    }

    protected override void Set(nint process, string value)
    {
        if (!Native.SetPriorityClass(process, Classes[value])) throw new Win32Exception(Marshal.GetLastWin32Error());
    }
}

[SupportedOSPlatform("windows")]
internal sealed class EcoQosAdapter : ProcessAdapter
{
    private const int PowerThrottlingClass = 4;
    private const uint ExecutionSpeed = 1;

    protected override string? Get(nint process)
    {
        var state = new Native.PowerThrottling { Version = 1 };
        // Se questo Windows non sa leggerlo, non si tocca: null = niente da modificare.
        if (!Native.GetProcessInformation(process, PowerThrottlingClass, ref state, Marshal.SizeOf(state))) return null;
        return (state.ControlMask & ExecutionSpeed) == 0 ? EcoQos.Automatic
            : (state.StateMask & ExecutionSpeed) != 0 ? EcoQos.Reduced : EcoQos.Off;
    }

    protected override void Set(nint process, string value)
    {
        var state = new Native.PowerThrottling
        {
            Version = 1,
            ControlMask = value == EcoQos.Automatic ? 0 : ExecutionSpeed,
            StateMask = value == EcoQos.Reduced ? ExecutionSpeed : 0,
        };
        if (!Native.SetProcessInformation(process, PowerThrottlingClass, ref state, Marshal.SizeOf(state)))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }
}

[SupportedOSPlatform("windows")]
internal static class Power
{
    public static void Check(int error)
    {
        if (error != 0) throw new Win32Exception(error);
    }

    public static Guid Active()
    {
        Check(Native.PowerGetActiveScheme(0, out var pointer));
        try { return Marshal.PtrToStructure<Guid>(pointer); }
        finally { Native.LocalFree(pointer); }
    }

    public static bool Exists(Guid scheme)
    {
        var size = 0;
        return Native.PowerReadFriendlyName(0, ref scheme, 0, 0, null, ref size) == 0;
    }

    public static PowerState State()
    {
        var battery = !Native.GetSystemPowerStatus(out var status)
            || (status.AcLineStatus != 1 && status.BatteryFlag != 128);
        return new(Active().ToString(), Exists(new(PowerPlans.HighPerformance)), battery);
    }
}

[SupportedOSPlatform("windows")]
internal sealed class PowerPlanAdapter : ISettingAdapter
{
    public string? Read(SettingTarget target) => Power.Active().ToString();

    public void Write(SettingTarget target, string value)
    {
        var scheme = new Guid(value);
        Power.Check(Native.PowerSetActiveScheme(0, ref scheme));
    }
}

[SupportedOSPlatform("windows")]
internal sealed class UsbSuspendAdapter : ISettingAdapter
{
    private static readonly Guid Usb = new("2a737441-1930-4402-8d77-b2bebba308a3");
    private static readonly Guid Suspend = new("48e6b7a6-50f5-4782-a5d4-53bb8f07e226");

    public string? Read(SettingTarget target)
    {
        Guid scheme = new(target.Id), sub = Usb, setting = Suspend;
        // La voce non esiste su tutti i PC: null = niente da modificare.
        return Native.PowerReadACValueIndex(0, ref scheme, ref sub, ref setting, out var value) == 0
            ? value.ToString()
            : null;
    }

    public void Write(SettingTarget target, string value)
    {
        Guid scheme = new(target.Id), sub = Usb, setting = Suspend;
        Power.Check(Native.PowerWriteACValueIndex(0, ref scheme, ref sub, ref setting, int.Parse(value)));
        // Sul piano attivo la modifica vale solo dopo averlo riattivato.
        if (Power.Active() == scheme) Power.Check(Native.PowerSetActiveScheme(0, ref scheme));
    }
}
