using YModbus.Protocol.Frames;

namespace YModbus.Tests;

public sealed class MbapHeaderTests
{
    [Fact]
    public void Encode_WritesSevenByteHeader()
    {
        MbapHeader header = MbapHeader.Create(0x1234, 0x11, 5);
        Span<byte> buffer = stackalloc byte[MbapHeader.Size];

        header.Encode(buffer);

        Assert.Equal([0x12, 0x34, 0x00, 0x00, 0x00, 0x06, 0x11], buffer.ToArray());
    }

    [Fact]
    public void Decode_ReadsSevenByteHeader()
    {
        MbapHeader header = MbapHeader.Decode([0xAB, 0xCD, 0x00, 0x00, 0x00, 0x07, 0x02]);

        Assert.Equal(0xABCD, header.TransactionId);
        Assert.Equal(0, header.ProtocolId);
        Assert.Equal(7, header.Length);
        Assert.Equal(2, header.UnitId);
    }
}
