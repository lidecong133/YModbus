using System.Globalization;
using System.IO.Ports;
using YModbus.Clients;
using YModbus.Serial;

namespace YModbus.Sample.RtuClient;

public static class Program
{
    public static async Task Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: YModbus.Sample.RtuClient <COM port> [baud] [slaveID] [start] [quantity]");
            Console.WriteLine("Example: YModbus.Sample.RtuClient COM3 9600 1 0 4");
            return;
        }

        string portName = args[0];
        int baudRate = GetIntArg(args, 1, 9600);
        byte slaveID = GetByteArg(args, 2, 1);
        ushort startAddress = GetUShortArg(args, 3, 0);
        ushort quantity = GetUShortArg(args, 4, 4);

        await ModbusSerialRtuMasterReadHoldingRegistersAsync(
            portName,
            baudRate,
            slaveID,
            startAddress,
            quantity);
    }

    /// <summary>
    ///     Simple Modbus serial RTU client read holding registers example.
    /// </summary>
    public static async Task ModbusSerialRtuMasterReadHoldingRegistersAsync(
        string portName,
        int baudRate,
        byte slaveID,
        ushort startAddress,
        ushort quantity)
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));

        using SerialPort port = new(portName)
        {
            // Configure the serial port. Most RTU devices use 8 data bits.
            BaudRate = baudRate,
            DataBits = 8,
            Parity = Parity.None,
            StopBits = StopBits.One,
            ReadTimeout = 2000,
            WriteTimeout = 2000
        };

        // Open the serial port before creating the Modbus client.
        port.Open();

        // Create a Modbus RTU client over the opened serial port.
        await using ModbusClient client = ModbusSerialClientFactory.CreateRtu(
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

    /// <summary>
    ///     Simple Modbus serial RTU client write holding registers example.
    /// </summary>
    public static async Task ModbusSerialRtuMasterWriteRegistersAsync(
        string portName,
        int baudRate,
        byte slaveID,
        ushort startAddress,
        ushort[] registers)
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));

        using SerialPort port = new(portName)
        {
            // Configure the serial port to match the slave device.
            BaudRate = baudRate,
            DataBits = 8,
            Parity = Parity.None,
            StopBits = StopBits.One,
            ReadTimeout = 2000,
            WriteTimeout = 2000
        };

        // Open the serial port.
        port.Open();

        // Create a Modbus RTU client over the opened serial port.
        await using ModbusClient client = ModbusSerialClientFactory.CreateRtu(
            slaveID,
            port,
            leaveOpen: true);

        // Write multiple holding registers with function code 16.
        await client.WriteMultipleRegistersAsync(
            startAddress,
            registers,
            timeout.Token);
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
