using System.Globalization;
using YModbus.Protocol;

float temperature = 23.5F;
ushort[] temperatureRegisters = RegisterConverter.FromSingle(
    temperature,
    ModbusWordOrder.HighWordFirst,
    ModbusByteOrder.BigEndian);

float decodedTemperature = RegisterConverter.ToSingle(
    temperatureRegisters,
    ModbusWordOrder.HighWordFirst,
    ModbusByteOrder.BigEndian);

Console.WriteLine($"Float value: {temperature.ToString(CultureInfo.InvariantCulture)}");
Console.WriteLine($"Registers  : {FormatRegisters(temperatureRegisters)}");
Console.WriteLine($"Decoded    : {decodedTemperature.ToString(CultureInfo.InvariantCulture)}");

int counter = 123456789;
ushort[] counterRegisters = RegisterConverter.FromInt32(
    counter,
    ModbusWordOrder.LowWordFirst,
    ModbusByteOrder.BigEndian);

int decodedCounter = RegisterConverter.ToInt32(
    counterRegisters,
    ModbusWordOrder.LowWordFirst,
    ModbusByteOrder.BigEndian);

Console.WriteLine();
Console.WriteLine($"Int32 value: {counter.ToString(CultureInfo.InvariantCulture)}");
Console.WriteLine($"Registers  : {FormatRegisters(counterRegisters)}");
Console.WriteLine($"Decoded    : {decodedCounter.ToString(CultureInfo.InvariantCulture)}");

static string FormatRegisters(IEnumerable<ushort> registers)
{
    return string.Join(" ", registers.Select(static value => $"0x{value:X4}"));
}
