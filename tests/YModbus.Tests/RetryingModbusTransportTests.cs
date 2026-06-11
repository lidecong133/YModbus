using YModbus.Abstractions;
using YModbus.Protocol;
using YModbus.Transports;

namespace YModbus.Tests;

public sealed class RetryingModbusTransportTests
{
    [Fact]
    public async Task SendAsync_RetriesServerBusyResponse()
    {
        int attempts = 0;
        FakeTransport inner = new(request =>
        {
            attempts++;
            return attempts == 1
                ? ModbusResponse.Exception(request.UnitId, request.FunctionCode, ModbusExceptionCode.ServerDeviceBusy)
                : ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x02, 0x12, 0x34]);
        });

        await using RetryingModbusTransport transport = new(inner, new ModbusRetryOptions
        {
            RetryCount = 1,
            RetryDelayMilliseconds = 0
        });

        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);
        ModbusResponse response = await transport.SendAsync(request);

        Assert.False(response.IsException);
        Assert.Equal(2, attempts);
    }

    [Fact]
    public async Task SendAsync_RetriesTransportException()
    {
        int attempts = 0;
        FakeTransport inner = new(request =>
        {
            attempts++;
            if (attempts == 1)
            {
                throw new ModbusTransportException("Temporary transport failure.");
            }

            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x02, 0x12, 0x34]);
        });

        await using RetryingModbusTransport transport = new(inner, new ModbusRetryOptions
        {
            RetryCount = 1,
            RetryDelayMilliseconds = 0
        });

        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);
        ModbusResponse response = await transport.SendAsync(request);

        Assert.False(response.IsException);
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
