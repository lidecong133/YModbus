using System.Net;
using YModbus.Slave;

ModbusSlaveDataStore dataStore = new(pointCount: 100);
dataStore.SetHoldingRegister(0, 1234);
dataStore.SetHoldingRegister(1, 5678);
dataStore.SetCoil(0, true);

ModbusTcpSlaveOptions options = new()
{
    ListenAddress = IPAddress.Loopback,
    Port = 502,
    UnitId = 1,
    PointCount = dataStore.PointCount
};

await using ModbusTcpSlaveServer server = new(options, dataStore);
server.Traffic += (_, traffic) =>
{
    Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {traffic.Direction,-11} {traffic.Message,-8} {Convert.ToHexString(traffic.Frame)}");
};

await server.StartAsync();
Console.WriteLine("YModbus TCP slave is listening on 127.0.0.1:502, unit 1.");
Console.WriteLine("Try: dotnet run --project samples/YModbus.Sample.TcpClient");
Console.WriteLine("Press Enter or Ctrl+C to stop.");

TaskCompletionSource stopSignal = new();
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

await stopSignal.Task;
await server.StopAsync();
