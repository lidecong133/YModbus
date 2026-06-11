using YModbus.Protocol;

namespace YModbus.Tests;

public sealed class RegisterConverterTests
{
    [Theory]
    [InlineData(ModbusWordOrder.HighWordFirst, ModbusByteOrder.BigEndian, 0x1234, 0x5678)]
    [InlineData(ModbusWordOrder.LowWordFirst, ModbusByteOrder.BigEndian, 0x5678, 0x1234)]
    [InlineData(ModbusWordOrder.HighWordFirst, ModbusByteOrder.LittleEndian, 0x3412, 0x7856)]
    [InlineData(ModbusWordOrder.LowWordFirst, ModbusByteOrder.LittleEndian, 0x7856, 0x3412)]
    public void ToUInt32_UsesWordAndByteOrder(ModbusWordOrder wordOrder, ModbusByteOrder byteOrder, ushort first, ushort second)
    {
        uint value = RegisterConverter.ToUInt32([first, second], wordOrder, byteOrder);

        Assert.Equal(0x12345678u, value);
    }

    [Theory]
    [InlineData(ModbusWordOrder.HighWordFirst, ModbusByteOrder.BigEndian, 0x1234, 0x5678)]
    [InlineData(ModbusWordOrder.LowWordFirst, ModbusByteOrder.BigEndian, 0x5678, 0x1234)]
    [InlineData(ModbusWordOrder.HighWordFirst, ModbusByteOrder.LittleEndian, 0x3412, 0x7856)]
    [InlineData(ModbusWordOrder.LowWordFirst, ModbusByteOrder.LittleEndian, 0x7856, 0x3412)]
    public void FromUInt32_UsesWordAndByteOrder(ModbusWordOrder wordOrder, ModbusByteOrder byteOrder, ushort first, ushort second)
    {
        ushort[] registers = RegisterConverter.FromUInt32(0x12345678u, wordOrder, byteOrder);

        Assert.Equal([first, second], registers);
    }

    [Fact]
    public void ToSingle_DecodesIeee754Single()
    {
        float value = RegisterConverter.ToSingle([0x3F80, 0x0000]);

        Assert.Equal(1.0F, value);
    }

    [Fact]
    public void FromSingle_EncodesIeee754Single()
    {
        ushort[] registers = RegisterConverter.FromSingle(1.0F);

        Assert.Equal([0x3F80, 0x0000], registers);
    }

    [Fact]
    public void ToDouble_DecodesIeee754Double()
    {
        double value = RegisterConverter.ToDouble([0x3FF0, 0x0000, 0x0000, 0x0000]);

        Assert.Equal(1.0D, value);
    }

    [Fact]
    public void FromDouble_EncodesIeee754Double()
    {
        ushort[] registers = RegisterConverter.FromDouble(1.0D);

        Assert.Equal([0x3FF0, 0x0000, 0x0000, 0x0000], registers);
    }

    [Fact]
    public void ToInt16_CanSwapRegisterBytes()
    {
        short value = RegisterConverter.ToInt16(0x3412, ModbusByteOrder.LittleEndian);

        Assert.Equal(0x1234, value);
    }

    [Fact]
    public void ToInt32_RejectsTooFewRegisters()
    {
        Assert.Throws<ArgumentException>(() => RegisterConverter.ToInt32([0x1234]));
    }

    [Fact]
    public void ToInt32_RejectsUndefinedWordOrder()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RegisterConverter.ToInt32([0x1234, 0x5678], (ModbusWordOrder)99));
    }

    [Fact]
    public void ToInt32_RejectsUndefinedByteOrder()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RegisterConverter.ToInt32([0x1234, 0x5678], byteOrder: (ModbusByteOrder)99));
    }
}
