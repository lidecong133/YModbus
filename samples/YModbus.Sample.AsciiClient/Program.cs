using System.Globalization;
using System.IO.Ports;
using System.Text;
using YModbus.Clients;
using YModbus.Diagnostics;
using YModbus.Serial;
using YModbus.Transports;

if (args.Length == 0)
{
    Console.WriteLine("Usage: YModbus.Sample.AsciiClient <COM port> [baud] [unit] [start] [quantity]");
    Console.WriteLine("Example: YModbus.Sample.AsciiClient COM3 9600 1 0 4");
    return;
}

string portName = args[0];
int baudRate = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 9600;
byte unitId = args.Length > 2 ? byte.Parse(args[2], CultureInfo.InvariantCulture) : (byte)1;
ushort startAddress = args.Length > 3 ? ushort.Parse(args[3], CultureInfo.InvariantCulture) : (ushort)0;
ushort quantity = args.Length > 4 ? ushort.Parse(args[4], CultureInfo.InvariantCulture) : (ushort)4;

using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));
using SerialPort serialPort = new(portName, baudRate, Parity.None, 7, StopBits.One)
{
    ReadTimeout = 2000,
    WriteTimeout = 2000
};

serialPort.Open();

await using ModbusAsciiTransport transport = new(new SerialPortChannel(serialPort));
transport.FrameTransferred += (_, frame) =>
{
    string direction = frame.Direction == ModbusFrameDirection.Sent ? "TX" : "RX";
    Console.WriteLine($"{direction} {Encoding.ASCII.GetString(frame.Frame).TrimEnd()}");
};

ModbusClient client = new(unitId, transport);
ushort[] registers = await client.ReadHoldingRegistersAsync(startAddress, quantity, timeout.Token);

Console.WriteLine($"Holding registers {startAddress}..{startAddress + quantity - 1}:");
for (int i = 0; i < registers.Length; i++)
{
    Console.WriteLine($"  {startAddress + i}: {registers[i]}");
}
