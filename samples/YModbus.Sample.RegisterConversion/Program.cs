using System.Globalization;
using YModbus.Protocol;

namespace YModbus.Sample.RegisterConversion;

public static class Program
{
    public static void Main()
    {
        ModbusRegisterFloatConversionExample();
        Console.WriteLine();
        ModbusRegisterInt32ConversionExample();
    }

    /// <summary>
    ///     Simple Modbus register conversion example for a 32-bit floating-point value.
    /// </summary>
    public static void ModbusRegisterFloatConversionExample()
    {
        float temperature = 23.5F;

        // Convert a .NET float to two Modbus holding register values.
        ushort[] registers = RegisterConverter.FromSingle(
            temperature,
            ModbusWordOrder.HighWordFirst,
            ModbusByteOrder.BigEndian);

        // Convert the two Modbus registers back to a .NET float.
        float decodedTemperature = RegisterConverter.ToSingle(
            registers,
            ModbusWordOrder.HighWordFirst,
            ModbusByteOrder.BigEndian);

        Console.WriteLine("Float conversion");
        Console.WriteLine($"  Value    : {temperature.ToString(CultureInfo.InvariantCulture)}");
        Console.WriteLine($"  Registers: {FormatRegisters(registers)}");
        Console.WriteLine($"  Decoded  : {decodedTemperature.ToString(CultureInfo.InvariantCulture)}");
    }

    /// <summary>
    ///     Simple Modbus register conversion example for a 32-bit signed integer value.
    /// </summary>
    public static void ModbusRegisterInt32ConversionExample()
    {
        int counter = 123456789;

        // Some devices store the low word first. Choose the word order from the device manual.
        ushort[] registers = RegisterConverter.FromInt32(
            counter,
            ModbusWordOrder.LowWordFirst,
            ModbusByteOrder.BigEndian);

        // Use the same word order and byte order when decoding the value.
        int decodedCounter = RegisterConverter.ToInt32(
            registers,
            ModbusWordOrder.LowWordFirst,
            ModbusByteOrder.BigEndian);

        Console.WriteLine("Int32 conversion");
        Console.WriteLine($"  Value    : {counter.ToString(CultureInfo.InvariantCulture)}");
        Console.WriteLine($"  Registers: {FormatRegisters(registers)}");
        Console.WriteLine($"  Decoded  : {decodedCounter.ToString(CultureInfo.InvariantCulture)}");
    }

    private static string FormatRegisters(IEnumerable<ushort> registers)
    {
        return string.Join(" ", registers.Select(static value => $"0x{value:X4}"));
    }
}
