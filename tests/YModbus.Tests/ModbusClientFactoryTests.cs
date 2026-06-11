using YModbus.Abstractions;
using YModbus.Clients;
using YModbus.Protocol;
using YModbus.Transports;

namespace YModbus.Tests;

public sealed class ModbusClientFactoryTests
{
    [Fact]
    public async Task Create_AppliesRetryOptions()
    {
        int attempts = 0;
        FakeTransport inner = new(request =>
        {
            attempts++;
            return attempts == 1
                ? ModbusResponse.Exception(request.UnitId, request.FunctionCode, ModbusExceptionCode.ServerDeviceBusy)
                : ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x02, 0xCA, 0xFE]);
        });

        await using ModbusClient client = ModbusClientFactory.Create(1, inner, new ModbusRetryOptions
        {
            RetryCount = 1,
            RetryDelayMilliseconds = 0
        });

        ushort[] values = await client.ReadHoldingRegistersAsync(0, 1);

        Assert.Equal(0xCAFE, values[0]);
        Assert.Equal(2, attempts);
    }

    private sealed class FakeTransport(Func<ModbusRequest, ModbusResponse> handler) : IModbusTransport
    {
        public ValueTask<ModbusResponse> SendAsync(ModbusRequest request, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(handler(request));
        }

        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }
    }
}
