using System.Management;
using System.Runtime.Versioning;

namespace SimBoost.Windows;

[SupportedOSPlatform("windows")]
internal static class Wmi
{
    public static List<T> Query<T>(string query, Func<ManagementBaseObject, T> read, string scope = @"root\cimv2")
    {
        using var searcher = new ManagementObjectSearcher(scope, query);
        using var results = searcher.Get();
        var list = new List<T>();
        foreach (var item in results)
            using (item) list.Add(read(item));
        return list;
    }

    public static string? Text(this ManagementBaseObject o, string name) => o[name]?.ToString()?.Trim();

    public static long Number(this ManagementBaseObject o, string name) => o[name] is { } v ? Convert.ToInt64(v) : 0;
}
