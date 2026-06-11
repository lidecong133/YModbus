using YModbus.Abstractions;
using YModbus.Clients;
using YModbus.Protocol;

namespace YModbus.Tests;

public sealed class ModbusClientTypedReadExtensionsTests
{
    [Fact]
    public async Task ReadHoldingRegisterInt32Async_ReadsTwoHoldingRegisters()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.ReadHoldingRegisters, request.FunctionCode);
            Assert.Equal([0x00, 0x64, 0x00, 0x02], request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x04, 0x56, 0x78, 0x12, 0x34]);
        });
        await using ModbusClient client = new(1, transport);

        int value = await client.ReadHoldingRegisterInt32Async(100, ModbusWordOrder.LowWordFirst);

        Assert.Equal(0x12345678, value);
    }

    [Fact]
    public async Task ReadInputRegisterSingleAsync_ReadsTwoInputRegisters()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.ReadInputRegisters, request.FunctionCode);
            Assert.Equal([0x00, 0x0A, 0x00, 0x02], request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x04, 0x3F, 0x80, 0x00, 0x00]);
        });
        await using ModbusClient client = new(1, transport);

        float value = await client.ReadInputRegisterSingleAsync(10);

        Assert.Equal(1.0F, value);
    }

    [Fact]
    public async Task ReadHoldingRegisterDoubleAsync_ReadsFourHoldingRegisters()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.ReadHoldingRegisters, request.FunctionCode);
            Assert.Equal([0x00, 0x14, 0x00, 0x04], request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x08, 0x3F, 0xF0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00]);
        });
        await using ModbusClient client = new(1, transport);

        double value = await client.ReadHoldingRegisterDoubleAsync(20);

        Assert.Equal(1.0D, value);
    }

    [Fact]
    public async Task ReadInputRegisterUInt16Async_ReadsOneInputRegister()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.ReadInputRegisters, request.FunctionCode);
            Assert.Equal([0x00, 0x05, 0x00, 0x01], request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x02, 0x34, 0x12]);
        });
        await using ModbusClient client = new(1, transport);

        ushort value = await client.ReadInputRegisterUInt16Async(5, ModbusByteOrder.LittleEndian);

        Assert.Equal(0x1234, value);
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
