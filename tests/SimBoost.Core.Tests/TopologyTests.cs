using System.Buffers.Binary;
using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class TopologyTests
{
    // Record SYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX su x64.
    static byte[] Core(byte efficiency, ulong mask)
    {
        var r = new byte[48];
        BinaryPrimitives.WriteInt32LittleEndian(r, 0);
        BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(4), r.Length);
        r[9] = efficiency;
        BinaryPrimitives.WriteUInt16LittleEndian(r.AsSpan(30), 1);
        BinaryPrimitives.WriteUInt64LittleEndian(r.AsSpan(32), mask);
        return r;
    }

    static byte[] Cache(byte level, ulong mask)
    {
        var r = new byte[56];
        BinaryPrimitives.WriteInt32LittleEndian(r, 2);
        BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(4), r.Length);
        r[8] = level;
        BinaryPrimitives.WriteUInt16LittleEndian(r.AsSpan(38), 1);
        BinaryPrimitives.WriteUInt64LittleEndian(r.AsSpan(40), mask);
        return r;
    }

    [Fact]
    public void Reads_cores_and_counts_them_per_l3()
    {
        byte[] buffer = [.. Core(1, 0b0011), .. Core(0, 0b0100), .. Core(0, 0b1000), .. Cache(2, 0b0011), .. Cache(3, 0b1111)];
        var topology = TopologyParser.Parse(buffer);
        Assert.Equal([new(1, 2), new(0, 1), new(0, 1)], topology.Cores);
        Assert.Equal([3], topology.CoresPerL3);
    }

    [Fact]
    public void Truncated_data_does_not_loop_or_crash()
    {
        var topology = TopologyParser.Parse([.. Core(0, 1), 0, 0, 0, 0, 0, 0, 0, 0]);
        Assert.Single(topology.Cores);
        Assert.Empty(TopologyParser.Parse([1, 2, 3]).Cores);
    }
}
