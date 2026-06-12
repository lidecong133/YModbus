using YModbus.Abstractions;
using YModbus.Clients;
using YModbus.Protocol;

namespace YModbus.Tests;

public sealed class ModbusClientTests
{
    [Fact]
    public async Task ReadHoldingRegistersAsync_BuildsRequestAndDecodesResponse()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal((byte)1, request.UnitId);
            Assert.Equal(ModbusFunctionCode.ReadHoldingRegisters, request.FunctionCode);
            Assert.Equal(new byte[] { 0x00, 0x64, 0x00, 0x02 }, request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x04, 0x12, 0x34, 0xAB, 0xCD]);
        });
        await using ModbusClient client = new(1, transport);

        ushort[] values = await client.ReadHoldingRegistersAsync(100, 2);

        Assert.Equal([0x1234, 0xABCD], values);
    }

    [Fact]
    public async Task ReadCoilsAsync_DecodesPackedBits()
    {
        FakeTransport transport = new(static request =>
            ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x01, 0b0000_1101]));
        await using ModbusClient client = new(7, transport);

        bool[] values = await client.ReadCoilsAsync(0, 4);

        Assert.Equal([true, false, true, true], values);
    }

    [Fact]
    public async Task WriteSingleRegisterAsync_RequiresEcho()
    {
        FakeTransport transport = new(static request =>
            ModbusResponse.Success(request.UnitId, request.FunctionCode, request.Payload));
        await using ModbusClient client = new(3, transport);

        await client.WriteSingleRegisterAsync(12, 0x4567);
    }

    [Fact]
    public async Task WriteMultipleCoilsAsync_PacksBitsAndRequiresEcho()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.WriteMultipleCoils, request.FunctionCode);
            Assert.Equal(new byte[] { 0x00, 0x05, 0x00, 0x0A, 0x02, 0b0100_1101, 0b0000_0010 }, request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x00, 0x05, 0x00, 0x0A]);
        });
        await using ModbusClient client = new(3, transport);

        await client.WriteMultipleCoilsAsync(5, [true, false, true, true, false, false, true, false, false, true]);
    }

    [Fact]
    public async Task MaskWriteRegisterAsync_BuildsRequestAndRequiresEcho()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.MaskWriteRegister, request.FunctionCode);
            Assert.Equal(new byte[] { 0x00, 0x0A, 0x0F, 0x0F, 0xF0, 0x00 }, request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, request.Payload);
        });
        await using ModbusClient client = new(1, transport);

        await client.MaskWriteRegisterAsync(10, 0x0F0F, 0xF000);
    }

    [Fact]
    public async Task ReadWriteMultipleRegistersAsync_BuildsRequestAndDecodesResponse()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.ReadWriteMultipleRegisters, request.FunctionCode);
            Assert.Equal(
                new byte[]
                {
                    0x00, 0x0A, 0x00, 0x03,
                    0x00, 0x14, 0x00, 0x02,
                    0x04, 0x11, 0x11, 0x22, 0x22
                },
                request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x06, 0xAA, 0xAA, 0xBB, 0xBB, 0xCC, 0xCC]);
        });
        await using ModbusClient client = new(1, transport);

        ushort[] values = await client.ReadWriteMultipleRegistersAsync(10, 3, 20, [0x1111, 0x2222]);

        Assert.Equal([0xAAAA, 0xBBBB, 0xCCCC], values);
    }

    [Fact]
    public async Task ReadDeviceIdentificationAsync_BuildsRequestAndDecodesResponse()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.ReadDeviceIdentification, request.FunctionCode);
            Assert.Equal(new byte[] { 0x0E, 0x01, 0x00 }, request.Payload);
            return ModbusResponse.Success(
                request.UnitId,
                request.FunctionCode,
                [
                    0x0E, 0x01, 0x82, 0x00, 0x00, 0x02,
                    0x00, 0x04, 0x41, 0x63, 0x6D, 0x65,
                    0x01, 0x03, 0x59, 0x4D, 0x53
                ]);
        });
        await using ModbusClient client = new(1, transport);

        ModbusDeviceIdentificationResult result = await client.ReadDeviceIdentificationAsync();

        Assert.Equal(ModbusDeviceIdentificationReadCode.Basic, result.ReadCode);
        Assert.Equal(0x82, result.ConformityLevel);
        Assert.False(result.MoreFollows);
        Assert.Equal(0x00, result.NextObjectId);
        Assert.Equal("Acme", result.Objects[0x00]);
        Assert.Equal("YMS", result.Objects[0x01]);
    }

    [Fact]
    public async Task ExecuteDiagnosticsAsync_BuildsRequestAndDecodesResponse()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.Diagnostics, request.FunctionCode);
            Assert.Equal(new byte[] { 0x00, 0x00, 0x12, 0x34 }, request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x00, 0x00, 0x12, 0x34]);
        });
        await using ModbusClient client = new(1, transport);

        ModbusDiagnosticsResult result = await client.ExecuteDiagnosticsAsync(ModbusDiagnosticSubFunction.ReturnQueryData, [0x1234]);

        Assert.Equal(ModbusDiagnosticSubFunction.ReturnQueryData, result.SubFunction);
        Assert.Equal([0x1234], result.Data);
    }

    [Fact]
    public async Task GetCommunicationEventCounterAsync_BuildsRequestAndDecodesResponse()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.GetCommunicationEventCounter, request.FunctionCode);
            Assert.Empty(request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x00, 0x00, 0x00, 0x02]);
        });
        await using ModbusClient client = new(1, transport);

        ModbusCommunicationEventCounter counter = await client.GetCommunicationEventCounterAsync();

        Assert.False(counter.IsBusy);
        Assert.Equal(2, counter.EventCount);
    }

    [Fact]
    public async Task ReportServerIdAsync_BuildsRequestAndDecodesResponse()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal(ModbusFunctionCode.ReportServerId, request.FunctionCode);
            Assert.Empty(request.Payload);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x05, 0x11, 0xFF, 0x59, 0x4D, 0x53]);
        });
        await using ModbusClient client = new(1, transport);

        ModbusServerIdReport report = await client.ReportServerIdAsync();

        Assert.Equal(0x11, report.ServerId);
        Assert.True(report.RunIndicatorOn);
        Assert.Equal("YMS", report.AdditionalDataText);
    }

    [Fact]
    public async Task ExecuteCustomAsync_BuildsCustomRequestAndReturnsResponse()
    {
        ModbusRtuResponseReadStrategy strategy = ModbusRtuResponseReadStrategy.FixedLength(2);
        FakeTransport transport = new(request =>
        {
            Assert.Equal((byte)9, request.UnitId);
            Assert.Equal(0x41, request.FunctionCodeValue);
            Assert.Equal((ModbusFunctionCode)0x41, request.FunctionCode);
            Assert.Equal(new byte[] { 0x12, 0x34 }, request.Payload);
            Assert.Same(strategy, request.RtuResponseReadStrategy);
            return ModbusResponse.SuccessCustom(request.UnitId, request.FunctionCodeValue, [0x56, 0x78]);
        });
        await using ModbusClient client = new(9, transport);

        ModbusResponse response = await client.ExecuteCustomAsync(0x41, new byte[] { 0x12, 0x34 }, strategy);

        Assert.Equal(0x41, response.FunctionCodeValue);
        Assert.Equal([0x56, 0x78], response.Payload);
    }

    [Fact]
    public async Task MasterClient_UsesRequestedUnitIdPerCall()
    {
        List<byte> unitIds = [];
        FakeTransport transport = new(request =>
        {
            unitIds.Add(request.UnitId);
            Assert.Equal(ModbusFunctionCode.ReadHoldingRegisters, request.FunctionCode);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, [0x02, 0x00, request.UnitId]);
        });
        await using ModbusMultiUnitClient multiUnitClient = new(transport);

        ushort[] first = await multiUnitClient.ReadHoldingRegistersAsync(1, 0, 1);
        ushort[] second = await multiUnitClient.ReadHoldingRegistersAsync(7, 0, 1);

        Assert.Equal([1, 7], unitIds);
        Assert.Equal([1], first);
        Assert.Equal([7], second);
    }

    [Fact]
    public async Task MasterClient_ExecuteCustomAsync_UsesRequestedUnitId()
    {
        FakeTransport transport = new(static request =>
        {
            Assert.Equal((byte)6, request.UnitId);
            Assert.Equal(0x45, request.FunctionCodeValue);
            Assert.Equal(new byte[] { 0x01 }, request.Payload);
            return ModbusResponse.SuccessCustom(request.UnitId, request.FunctionCodeValue, [0x02]);
        });
        await using ModbusMultiUnitClient multiUnitClient = new(transport);

        ModbusResponse response = await multiUnitClient.ExecuteCustomAsync(6, 0x45, new byte[] { 0x01 });

        Assert.Equal(0x45, response.FunctionCodeValue);
        Assert.Equal([0x02], response.Payload);
    }

    [Fact]
    public async Task ExceptionResponse_ThrowsProtocolException()
    {
        FakeTransport transport = new(static request =>
            ModbusResponse.Exception(request.UnitId, request.FunctionCode, ModbusExceptionCode.IllegalDataAddress));
        await using ModbusClient client = new(2, transport);

        ModbusProtocolException exception = await Assert.ThrowsAsync<ModbusProtocolException>(() =>
            client.ReadInputRegistersAsync(0, 1));

        Assert.Equal(ModbusExceptionCode.IllegalDataAddress, exception.ExceptionCode);
    }

    [Fact]
    public async Task ReadHoldingRegistersAsync_RejectsOverflowingAddressRange()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.ReadHoldingRegistersAsync(ushort.MaxValue, 2));
    }

    [Fact]
    public async Task ReadCoilsAsync_RejectsZeroQuantity()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.ReadCoilsAsync(0, 0));
    }

    [Fact]
    public async Task ReadCoilsAsync_RejectsQuantityAboveProtocolLimit()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.ReadCoilsAsync(0, ModbusLimits.MaxReadBits + 1));
    }

    [Fact]
    public async Task ReadHoldingRegistersAsync_RejectsQuantityAboveProtocolLimit()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.ReadHoldingRegistersAsync(0, ModbusLimits.MaxReadRegisters + 1));
    }

    [Fact]
    public async Task WriteMultipleRegistersAsync_RejectsOverflowingAddressRange()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.WriteMultipleRegistersAsync(ushort.MaxValue, [0x0001, 0x0002]));
    }

    [Fact]
    public async Task WriteMultipleCoilsAsync_RejectsEmptyValues()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.WriteMultipleCoilsAsync(0, []));
    }

    [Fact]
    public async Task WriteMultipleCoilsAsync_RejectsQuantityAboveProtocolLimit()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);
        bool[] values = Enumerable.Repeat(true, ModbusLimits.MaxWriteCoils + 1).ToArray();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.WriteMultipleCoilsAsync(0, values));
    }

    [Fact]
    public async Task WriteMultipleRegistersAsync_RejectsEmptyValues()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.WriteMultipleRegistersAsync(0, []));
    }

    [Fact]
    public async Task WriteMultipleRegistersAsync_RejectsQuantityAboveProtocolLimit()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);
        ushort[] values = Enumerable.Repeat((ushort)1, ModbusLimits.MaxWriteRegisters + 1).ToArray();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.WriteMultipleRegistersAsync(0, values));
    }

    [Fact]
    public async Task ReadWriteMultipleRegistersAsync_RejectsOverflowingWriteAddressRange()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.ReadWriteMultipleRegistersAsync(0, 1, ushort.MaxValue, [0x0001, 0x0002]));
    }

    [Fact]
    public async Task ReadWriteMultipleRegistersAsync_RejectsOverflowingReadAddressRange()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.ReadWriteMultipleRegistersAsync(ushort.MaxValue, 2, 0, [0x0001]));
    }

    [Fact]
    public async Task ReadWriteMultipleRegistersAsync_RejectsWriteQuantityAboveProtocolLimit()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);
        ushort[] values = Enumerable.Repeat((ushort)1, ModbusLimits.MaxReadWriteMultipleWriteRegisters + 1).ToArray();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.ReadWriteMultipleRegistersAsync(0, 1, 0, values));
    }

    [Fact]
    public async Task ExecuteDiagnosticsAsync_RejectsDataAboveProtocolLimit()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);
        ushort[] data = Enumerable.Repeat((ushort)0x1234, ModbusLimits.MaxDiagnosticDataWords + 1).ToArray();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.ExecuteDiagnosticsAsync(ModbusDiagnosticSubFunction.ReturnQueryData, data));
    }

    [Fact]
    public void Constructor_RejectsOutOfRangeUnitId()
    {
        FakeTransport transport = new(static request =>
            ModbusResponse.Success(request.UnitId, request.FunctionCode, []));

        Assert.Throws<ArgumentOutOfRangeException>(() => new ModbusClient(248, transport));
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
