using System.Net;
using YModbus.Clients;
using YModbus.Slave;

namespace YModbus.IntegrationTests;

public sealed class ModbusTcpSlaveNetworkIntegrationTests
{
    [Fact]
    public async Task Network_RoutesRequestsByUnitId()
    {
        ModbusSlaveDataStore unitOneStore = new(pointCount: 10);
        unitOneStore.SetHoldingRegister(0, 0x1111);

        ModbusSlaveDataStore unitTwoStore = new(pointCount: 10);
        unitTwoStore.SetHoldingRegister(0, 0x2222);

        await using ModbusTcpSlaveNetwork network = new(new ModbusTcpSlaveNetworkOptions
        {
            ListenAddress = IPAddress.Loopback,
            Port = 0
        });

        network.AddSlave(new ModbusSlaveDefinition { UnitId = 1, PointCount = 10 }, unitOneStore);
        network.AddSlave(new ModbusSlaveDefinition { UnitId = 2, PointCount = 10 }, unitTwoStore);
        await network.StartAsync();

        int port = network.ActiveEndPoint.Port;
        await using ModbusClient unitOneClient = await ModbusClientFactory.CreateTcpAsync("127.0.0.1", port, unitId: 1);
        await using ModbusClient unitTwoClient = await ModbusClientFactory.CreateTcpAsync("127.0.0.1", port, unitId: 2);

        ushort[] unitOneValues = await unitOneClient.ReadHoldingRegistersAsync(0, 1);
        ushort[] unitTwoValues = await unitTwoClient.ReadHoldingRegistersAsync(0, 1);

        Assert.Equal(0x1111, unitOneValues[0]);
        Assert.Equal(0x2222, unitTwoValues[0]);
    }
}
