using System.Runtime.InteropServices;

namespace SimBoost.Windows;

internal static class Native
{
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool GetLogicalProcessorInformationEx(int relationship, byte[]? buffer, ref int length);

    [StructLayout(LayoutKind.Sequential)]
    public struct PowerStatus
    {
        public byte AcLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public int BatteryLifeTime, BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll")]
    public static extern bool GetSystemPowerStatus(out PowerStatus status);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DisplayDevice
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        public short SpecVersion, DriverVersion, Size, DriverExtra;
        public int Fields, PositionX, PositionY, DisplayOrientation, DisplayFixedOutput;
        public short Color, Duplex, YResolution, TTOption, Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
        public short LogPixels;
        public int BitsPerPel, PelsWidth, PelsHeight, DisplayFlags, DisplayFrequency;
        public int IcmMethod, IcmIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool EnumDisplayDevicesW(string? device, int index, ref DisplayDevice info, int flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool EnumDisplaySettingsW(string device, int mode, ref DevMode settings);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct TrustFileInfo
    {
        public int Size;
        [MarshalAs(UnmanagedType.LPWStr)] public string FilePath;
        public nint File, KnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct TrustData
    {
        public int Size;
        public nint PolicyCallbackData, SipClientData;
        public int UiChoice, RevocationChecks, UnionChoice;
        public nint FileInfo;
        public int StateAction;
        public nint StateData, UrlReference;
        public int ProvFlags, UiContext;
        public nint SignatureSettings;
    }

    [DllImport("wintrust.dll")]
    public static extern int WinVerifyTrust(nint window, ref Guid action, ref TrustData data);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern nint OpenProcess(int access, bool inherit, int pid);

    [DllImport("kernel32.dll")]
    public static extern bool CloseHandle(nint handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern int GetPriorityClass(nint process);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool SetPriorityClass(nint process, int priority);

    [StructLayout(LayoutKind.Sequential)]
    public struct PowerThrottling
    {
        public uint Version, ControlMask, StateMask;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool GetProcessInformation(nint process, int informationClass, ref PowerThrottling info, int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool SetProcessInformation(nint process, int informationClass, ref PowerThrottling info, int size);

    [DllImport("kernel32.dll")]
    public static extern nint LocalFree(nint memory);

    [DllImport("powrprof.dll")]
    public static extern int PowerGetActiveScheme(nint rootKey, out nint scheme);

    [DllImport("powrprof.dll")]
    public static extern int PowerSetActiveScheme(nint rootKey, ref Guid scheme);

    [DllImport("powrprof.dll")]
    public static extern int PowerReadFriendlyName(nint rootKey, ref Guid scheme, nint subgroup, nint setting, byte[]? buffer, ref int size);

    [DllImport("powrprof.dll")]
    public static extern int PowerReadACValueIndex(nint rootKey, ref Guid scheme, ref Guid subgroup, ref Guid setting, out int value);

    [DllImport("powrprof.dll")]
    public static extern int PowerWriteACValueIndex(nint rootKey, ref Guid scheme, ref Guid subgroup, ref Guid setting, int value);
}
