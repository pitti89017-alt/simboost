using System.Buffers.Binary;
using System.Numerics;

namespace SimBoost.Core;

public sealed record Topology(IReadOnlyList<CoreInfo> Cores, IReadOnlyList<int> CoresPerL3);

/// <summary>Legge il risultato di GetLogicalProcessorInformationEx (processi a 64 bit).</summary>
public static class TopologyParser
{
    private const int ProcessorCore = 0, Cache = 2;

    public static Topology Parse(ReadOnlySpan<byte> data)
    {
        var cores = new List<(CoreInfo Info, int Group, ulong Mask)>();
        var l3 = new List<(int Group, ulong Mask)>();
        while (data.Length >= 8)
        {
            var type = BinaryPrimitives.ReadInt32LittleEndian(data);
            var size = BinaryPrimitives.ReadInt32LittleEndian(data[4..]);
            if (size < 8 || size > data.Length) break;
            var record = data[..size];
            if (type == ProcessorCore && size >= 48)
            {
                var (group, mask) = Affinity(record[32..]);
                cores.Add((new(record[9], BitOperations.PopCount(mask)), group, mask));
            }
            else if (type == Cache && size >= 56 && record[8] == 3)
                l3.Add(Affinity(record[40..]));
            data = data[size..];
        }
        return new(
            cores.Select(c => c.Info).ToList(),
            l3.Select(cache => cores.Count(c => c.Group == cache.Group && (c.Mask & cache.Mask) != 0)).ToList());
    }

    private static (int Group, ulong Mask) Affinity(ReadOnlySpan<byte> data) =>
        (BinaryPrimitives.ReadUInt16LittleEndian(data[8..]), BinaryPrimitives.ReadUInt64LittleEndian(data));
}
