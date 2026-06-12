using System.Globalization;
using System.Net;
using YModbus.Slave;

namespace YModbus.Sample.TcpSlave;

public static class Program
{
    public static async Task Main(string[] args)
    {
        int port = args.Length > 0 ? int.Parse(args[0], CultureInfo.InvariantCulture) : 1502;
        await ModbusTcpMultiUnitSlaveNetworkExampleAsync(port);
    }

    /// <summary>
    ///     Simple Modbus TCP slave network example with two Unit IDs.
    /// </summary>
    public static async Task ModbusTcpMultiUnitSlaveNetworkExampleAsync(int port)
    {
        // Create data for Unit ID 1.
        ModbusSlaveDataStore unitOneStore = new(pointCount: 100);
        unitOneStore.SetHoldingRegister(0, 1234);
        unitOneStore.SetHoldingRegister(1, 5678);
        unitOneStore.SetCoil(0, true);

        // Create data for Unit ID 2.
        ModbusSlaveDataStore unitTwoStore = new(pointCount: 100);
        unitTwoStore.SetHoldingRegister(0, 2222);
        unitTwoStore.SetHoldingRegister(1, 3333);
        unitTwoStore.SetCoil(0, false);

        // Create one TCP listener that can host several Modbus slave units.
        await using ModbusTcpSlaveNetwork network = new(new ModbusTcpSlaveNetworkOptions
        {
            ListenAddress = IPAddress.Loopback,
            Port = port
        });

        // Add two slaves to the same TCP endpoint. Requests are routed by Unit ID.
        network.AddSlave(new ModbusSlaveDefinition { UnitId = 1, PointCount = unitOneStore.PointCount }, unitOneStore);
        network.AddSlave(new ModbusSlaveDefinition { UnitId = 2, PointCount = unitTwoStore.PointCount }, unitTwoStore);

        // Print basic traffic information to the console.
        network.Traffic += (_, traffic) =>
        {
            string frame = traffic.Frame.Length == 0 ? string.Empty : Convert.ToHexString(traffic.Frame);
            Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {traffic.Direction,-11} {traffic.Message,-24} {frame}");
        };

        await network.StartAsync();

        Console.WriteLine($"YModbus TCP slave network is listening on 127.0.0.1:{network.ActiveEndPoint.Port}.");
        Console.WriteLine("Unit 1: holding registers 0=1234, 1=5678.");
        Console.WriteLine("Unit 2: holding registers 0=2222, 1=3333.");
        Console.WriteLine("Try: dotnet run --project samples/YModbus.Sample.TcpClient -- 127.0.0.1 1502 1 0 2");
        Console.WriteLine("Try: dotnet run --project samples/YModbus.Sample.TcpClient -- 127.0.0.1 1502 2 0 2");
        Console.WriteLine("Press Enter or Ctrl+C to stop.");

        await WaitForStopSignalAsync();
        await network.StopAsync();
    }

    private static Task WaitForStopSignalAsync()
    {
        TaskCompletionSource stopSignal = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            stopSignal.TrySetResult();
        };

        _ = Task.Run(() =>
        {
            if (Console.ReadLine() is not null)
            {
                stopSignal.TrySetResult();
            }
        });

        return stopSignal.Task;
    }
}
