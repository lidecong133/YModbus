using YModbus.Protocol;

namespace YModbus.Tests;

public sealed class ModbusChecksumTests
{
    [Fact]
    public void ComputeCrc_ReturnsRtuCrc()
    {
        ushort crc = ModbusChecksum.ComputeCrc([0x01, 0x03, 0x00, 0x00, 0x00, 0x0A]);

        Assert.Equal(0xCDC5, crc);
    }

    [Fact]
    public void WriteCrc_WritesLowByteBeforeHighByte()
    {
        Span<byte> destination = stackalloc byte[2];

        ModbusChecksum.WriteCrc([0x01, 0x03, 0x00, 0x00, 0x00, 0x0A], destination);

        Assert.Equal([0xC5, 0xCD], destination.ToArray());
    }

    [Fact]
    public void ValidateCrc_AcceptsCompleteRtuFrame()
    {
        bool valid = ModbusChecksum.ValidateCrc([0x01, 0x03, 0x00, 0x00, 0x00, 0x0A, 0xC5, 0xCD]);

        Assert.True(valid);
    }

    [Fact]
    public void ValidateCrc_RejectsChangedFrame()
    {
        bool valid = ModbusChecksum.ValidateCrc([0x01, 0x03, 0x00, 0x01, 0x00, 0x0A, 0xC5, 0xCD]);

        Assert.False(valid);
    }

    [Fact]
    public void ComputeLrc_ReturnsAsciiLrc()
    {
        byte lrc = ModbusChecksum.ComputeLrc([0x01, 0x03, 0x00, 0x00, 0x00, 0x0A]);

        Assert.Equal(0xF2, lrc);
    }

    [Fact]
    public void ValidateLrc_AcceptsCompleteAsciiPayload()
    {
        bool valid = ModbusChecksum.ValidateLrc([0x01, 0x03, 0x00, 0x00, 0x00, 0x0A, 0xF2]);

        Assert.True(valid);
    }

    [Fact]
    public void ValidateLrc_RejectsChangedPayload()
    {
        bool valid = ModbusChecksum.ValidateLrc([0x01, 0x03, 0x00, 0x01, 0x00, 0x0A, 0xF2]);

        Assert.False(valid);
    }

    [Fact]
    public void WriteCrc_RejectsShortDestination()
    {
        static void Act()
        {
            Span<byte> destination = stackalloc byte[1];
            ModbusChecksum.WriteCrc([0x01], destination);
        }

        Assert.Throws<ArgumentException>(Act);
    }

    [Fact]
    public void WriteLrc_RejectsEmptyDestination()
    {
        static void Act()
        {
            Span<byte> destination = stackalloc byte[0];
            ModbusChecksum.WriteLrc([0x01], destination);
        }

        Assert.Throws<ArgumentException>(Act);
    }
}
