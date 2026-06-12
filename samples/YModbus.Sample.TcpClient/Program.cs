using System.Globalization;
using YModbus.Clients;

namespace YModbus.Sample.TcpClient;

public static class Program
{
    public static async Task Main(string[] args)
    {
        string host = GetStringArg(args, 0, "127.0.0.1");
        int port = GetIntArg(args, 1, 1502);
        byte unitId = GetByteArg(args, 2, 1);
        ushort startAddress = GetUShortArg(args, 3, 0);
        ushort quantity = GetUShortArg(args, 4, 4);

        await ModbusTcpMasterReadHoldingRegistersAsync(host, port, unitId, startAddress, quantity);
    }

    /// <summary>
    ///     Simple Modbus TCP multi-unit client read holding registers example.
    /// </summary>
    public static async Task ModbusTcpMasterReadHoldingRegistersAsync(
        string host,
        int port,
        byte unitId,
        ushort startAddress,
        ushort quantity)
    {
        // Use a short timeout so the sample does not wait forever if no slave is running.
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));

        Console.WriteLine($"Connecting to {host}:{port}, unit {unitId}...");

        // Create a Modbus TCP client. The factory opens the TCP connection for us.
        await using ModbusClient client = await ModbusClientFactory.CreateTcpAsync(
            host,
            port,
            unitId,
            cancellationToken: timeout.Token);

        // Read holding registers with function code 03.
        ushort[] registers = await client.ReadHoldingRegistersAsync(
            startAddress,
            quantity,
            timeout.Token);

        // Print the result in a simple address/value table.
        PrintRegisters("Holding registers", startAddress, registers);
    }

    private static void PrintRegisters(string title, ushort startAddress, IReadOnlyList<ushort> registers)
    {
        Console.WriteLine($"{title} {startAddress}..{startAddress + registers.Count - 1}:");
        for (int i = 0; i < registers.Count; i++)
        {
            Console.WriteLine($"  {startAddress + i}: {registers[i]}");
        }
    }

    private static string GetStringArg(string[] args, int index, string defaultValue)
    {
        return args.ElementAtOrDefault(index) ?? defaultValue;
    }

    private static int GetIntArg(string[] args, int index, int defaultValue)
    {
        return args.Length > index ? int.Parse(args[index], CultureInfo.InvariantCulture) : defaultValue;
    }

    private static byte GetByteArg(string[] args, int index, byte defaultValue)
    {
        return args.Length > index ? byte.Parse(args[index], CultureInfo.InvariantCulture) : defaultValue;
    }

    private static ushort GetUShortArg(string[] args, int index, ushort defaultValue)
    {
        return args.Length > index ? ushort.Parse(args[index], CultureInfo.InvariantCulture) : defaultValue;
    }
}
