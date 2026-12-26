using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography.X509Certificates;

namespace SimBoost.Windows;

/// <summary>Editore di un eseguibile, solo se la firma incorporata è valida. Non usa la rete.</summary>
[SupportedOSPlatform("windows")]
internal static class Signature
{
    private static readonly Dictionary<string, string?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static string? Publisher(string path)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(path, out var known)) return known;
            return Cache[path] = Read(path);
        }
    }

    private static string? Read(string path)
    {
        try
        {
            if (!IsTrusted(path)) return null;
#pragma warning disable SYSLIB0057
            using var certificate = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
#pragma warning restore SYSLIB0057
            return certificate.GetNameInfo(X509NameType.SimpleName, false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException
            or System.Security.Cryptography.CryptographicException) { return null; }
    }

    private static bool IsTrusted(string path)
    {
        const int noUi = 2, noRevocation = 0, fileChoice = 1, verify = 1, close = 2, cacheOnly = 0x1000;
        var file = new Native.TrustFileInfo { Size = Marshal.SizeOf<Native.TrustFileInfo>(), FilePath = path };
        var pointer = Marshal.AllocHGlobal(file.Size);
        try
        {
            Marshal.StructureToPtr(file, pointer, false);
            var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            var data = new Native.TrustData
            {
                Size = Marshal.SizeOf<Native.TrustData>(), UiChoice = noUi, RevocationChecks = noRevocation,
                UnionChoice = fileChoice, FileInfo = pointer, StateAction = verify, ProvFlags = cacheOnly,
            };
            var result = Native.WinVerifyTrust(-1, ref action, ref data);
            data.StateAction = close;
            Native.WinVerifyTrust(-1, ref action, ref data);
            return result == 0;
        }
        finally
        {
            Marshal.DestroyStructure<Native.TrustFileInfo>(pointer);
            Marshal.FreeHGlobal(pointer);
        }
    }
}
