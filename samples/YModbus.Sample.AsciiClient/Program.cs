using System.Globalization;
using System.IO.Ports;
using YModbus.Clients;
using YModbus.Serial;

namespace YModbus.Sample.AsciiClient;

public static class Program
{
    public static async Task Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: YModbus.Sample.AsciiClient <COM port> [baud] [slaveID] [start] [quantity]");
            Console.WriteLine("Example: YModbus.Sample.AsciiClient COM3 9600 1 0 4");
            return;
        }

        string portName = args[0];
        int baudRate = GetIntArg(args, 1, 9600);
        byte slaveID = GetByteArg(args, 2, 1);
        ushort startAddress = GetUShortArg(args, 3, 0);
        ushort quantity = GetUShortArg(args, 4, 4);

        await ModbusSerialAsciiMasterReadHoldingRegistersAsync(
            portName,
            baudRate,
            slaveID,
            startAddress,
            quantity);
    }

    /// <summary>
    ///     Simple Modbus serial ASCII client read holding registers example.
    /// </summary>
    public static async Task ModbusSerialAsciiMasterReadHoldingRegistersAsync(
        string portName,
        int baudRate,
        byte slaveID,
        ushort startAddress,
        ushort quantity)
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));

        using SerialPort port = new(portName)
        {
            // Configure the serial port. A common Modbus ASCII setting is 7E1.
            BaudRate = baudRate,
            DataBits = 7,
            Parity = Parity.Even,
            StopBits = StopBits.One,
            ReadTimeout = 2000,
            WriteTimeout = 2000
        };

        // Open the serial port before creating the Modbus client.
        port.Open();

        // Create a Modbus ASCII client over the opened serial port.
        await using ModbusClient client = ModbusSerialClientFactory.CreateAscii(
            slaveID,
            port,
            leaveOpen: true);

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
