using YModbus.Abstractions;
using YModbus.Clients;
using YModbus.Protocol;

namespace YModbus.Tests;

public sealed class ModbusClientTypedWriteExtensionsTests
{
    [Fact]
    public async Task WriteHoldingRegisterUInt16Async_WritesSingleRegister()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.WriteSingleRegister, request.FunctionCode);
            Assert.Equal([0x00, 0x05, 0x34, 0x12], request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, request.Payload);
        });
        await using ModbusClient client = new(1, transport);

        await client.WriteHoldingRegisterUInt16Async(5, 0x1234, ModbusByteOrder.LittleEndian);
    }

    [Fact]
    public async Task WriteHoldingRegisterInt32Async_WritesTwoRegisters()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.WriteMultipleRegisters, request.FunctionCode);
            Assert.Equal([0x00, 0x64, 0x00, 0x02, 0x04, 0x56, 0x78, 0x12, 0x34], request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x00, 0x64, 0x00, 0x02]);
        });
        await using ModbusClient client = new(1, transport);

        await client.WriteHoldingRegisterInt32Async(100, 0x12345678, ModbusWordOrder.LowWordFirst);
    }

    [Fact]
    public async Task WriteHoldingRegisterSingleAsync_WritesIeee754Single()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.WriteMultipleRegisters, request.FunctionCode);
            Assert.Equal([0x00, 0x0A, 0x00, 0x02, 0x04, 0x3F, 0x80, 0x00, 0x00], request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x00, 0x0A, 0x00, 0x02]);
        });
        await using ModbusClient client = new(1, transport);

        await client.WriteHoldingRegisterSingleAsync(10, 1.0F);
    }

    [Fact]
    public async Task WriteHoldingRegisterDoubleAsync_WritesFourRegisters()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.WriteMultipleRegisters, request.FunctionCode);
            Assert.Equal([0x00, 0x14, 0x00, 0x04, 0x08, 0x3F, 0xF0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00], request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x00, 0x14, 0x00, 0x04]);
        });
        await using ModbusClient client = new(1, transport);

        await client.WriteHoldingRegisterDoubleAsync(20, 1.0D);
    }

    [Fact]
    public async Task WriteHoldingRegisterInt64Async_UsesConfiguredOrder()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.WriteMultipleRegisters, request.FunctionCode);
            Assert.Equal([0x00, 0x1E, 0x00, 0x04, 0x08, 0xF0, 0xDE, 0xBC, 0x9A, 0x78, 0x56, 0x34, 0x12], request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x00, 0x1E, 0x00, 0x04]);
        });
        await using ModbusClient client = new(1, transport);

        await client.WriteHoldingRegisterInt64Async(30, unchecked((long)0x123456789ABCDEF0), ModbusWordOrder.LowWordFirst, ModbusByteOrder.LittleEndian);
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
