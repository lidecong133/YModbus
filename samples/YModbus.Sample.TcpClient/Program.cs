using System.Globalization;
using System.Net.Sockets;
using YModbus.Clients;
using YModbus.Diagnostics;
using YModbus.Transports;

string host = args.ElementAtOrDefault(0) ?? "127.0.0.1";
int port = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 502;
byte unitId = args.Length > 2 ? byte.Parse(args[2], CultureInfo.InvariantCulture) : (byte)1;
ushort startAddress = args.Length > 3 ? ushort.Parse(args[3], CultureInfo.InvariantCulture) : (ushort)0;
ushort quantity = args.Length > 4 ? ushort.Parse(args[4], CultureInfo.InvariantCulture) : (ushort)4;

using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));
using TcpClient tcpClient = new();

Console.WriteLine($"Connecting to {host}:{port}, unit {unitId}...");
await tcpClient.ConnectAsync(host, port, timeout.Token);

await using ModbusTcpTransport transport = new(new TcpClientChannel(tcpClient));
transport.FrameTransferred += (_, frame) =>
{
    string direction = frame.Direction == ModbusFrameDirection.Sent ? "TX" : "RX";
    Console.WriteLine($"{direction} {Convert.ToHexString(frame.Frame)}");
};

ModbusClient client = new(unitId, transport);
ushort[] registers = await client.ReadHoldingRegistersAsync(startAddress, quantity, timeout.Token);

Console.WriteLine($"Holding registers {startAddress}..{startAddress + quantity - 1}:");
for (int i = 0; i < registers.Length; i++)
{
    Console.WriteLine($"  {startAddress + i}: {registers[i]}");
}
