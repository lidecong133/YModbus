using YModbus.Abstractions;
using YModbus.Diagnostics;
using YModbus.Protocol;
using YModbus.Transports;

namespace YModbus.Tests;

public sealed class ModbusTcpTransportTests
{
    [Fact]
    public async Task SendAsync_WritesMbapFrameAndDecodesResponse()
    {
        byte[] response =
        [
            0x00, 0x01, 0x00, 0x00, 0x00, 0x07, 0x01,
            0x03, 0x04, 0x12, 0x34, 0xAB, 0xCD
        ];
        MemoryByteChannel channel = new(response, maxReadChunkSize: 3);
        await using ModbusTcpTransport transport = new(channel);
        List<ModbusFrameEventArgs> frames = [];
        transport.FrameTransferred += (_, args) => frames.Add(args);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x64, 0x00, 0x02]);

        ModbusResponse modbusResponse = await transport.SendAsync(request);

        Assert.Equal(
            [
                0x00, 0x01, 0x00, 0x00, 0x00, 0x06, 0x01,
                0x03, 0x00, 0x64, 0x00, 0x02
            ],
            channel.Written.ToArray());
        Assert.Equal(1, modbusResponse.UnitId);
        Assert.Equal(ModbusFunctionCode.ReadHoldingRegisters, modbusResponse.FunctionCode);
        Assert.Equal([0x04, 0x12, 0x34, 0xAB, 0xCD], modbusResponse.Payload);
        Assert.Collection(
            frames,
            sent => Assert.Equal(ModbusFrameDirection.Sent, sent.Direction),
            received => Assert.Equal(ModbusFrameDirection.Received, received.Direction));
    }

    [Fact]
    public async Task SendAsync_RejectsUnexpectedTransactionId()
    {
        byte[] response = [0x00, 0x02, 0x00, 0x00, 0x00, 0x03, 0x01, 0x03, 0x00];
        MemoryByteChannel channel = new(response);
        await using ModbusTcpTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_RejectsUnexpectedProtocolId()
    {
        byte[] response = [0x00, 0x01, 0x00, 0x99, 0x00, 0x03, 0x01, 0x03, 0x00];
        MemoryByteChannel channel = new(response);
        await using ModbusTcpTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_RejectsUnexpectedUnitId()
    {
        byte[] response = [0x00, 0x01, 0x00, 0x00, 0x00, 0x03, 0x02, 0x03, 0x00];
        MemoryByteChannel channel = new(response);
        await using ModbusTcpTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_RejectsUnexpectedFunctionCode()
    {
        byte[] response = [0x00, 0x01, 0x00, 0x00, 0x00, 0x03, 0x01, 0x04, 0x00];
        MemoryByteChannel channel = new(response);
        await using ModbusTcpTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_RejectsTooShortResponseLength()
    {
        byte[] response = [0x00, 0x01, 0x00, 0x00, 0x00, 0x01, 0x01];
        MemoryByteChannel channel = new(response);
        await using ModbusTcpTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_ThrowsTransportException_WhenHeaderClosesEarly()
    {
        byte[] response = [0x00, 0x01, 0x00];
        MemoryByteChannel channel = new(response);
        await using ModbusTcpTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusTransportException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_ThrowsTransportException_WhenPduClosesEarly()
    {
        byte[] response = [0x00, 0x01, 0x00, 0x00, 0x00, 0x05, 0x01, 0x03];
        MemoryByteChannel channel = new(response);
        await using ModbusTcpTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x02]);

        await Assert.ThrowsAsync<ModbusTransportException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_MapsExceptionResponse()
    {
        byte[] response = [0x00, 0x01, 0x00, 0x00, 0x00, 0x03, 0x01, 0x83, 0x02];
        MemoryByteChannel channel = new(response);
        await using ModbusTcpTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        ModbusResponse responseMessage = await transport.SendAsync(request);

        Assert.True(responseMessage.IsException);
        Assert.Equal(ModbusExceptionCode.IllegalDataAddress, responseMessage.ExceptionCode);
        await Assert.ThrowsAsync<ModbusProtocolException>(async () =>
        {
            await Task.Yield();
            responseMessage.ThrowIfException();
        });
    }

    private sealed class MemoryByteChannel : IModbusByteChannel
    {
        private readonly Queue<byte> _readBytes;
        private readonly int _maxReadChunkSize;

        public MemoryByteChannel(IEnumerable<byte> readBytes, int maxReadChunkSize = int.MaxValue)
        {
            _readBytes = new Queue<byte>(readBytes);
            _maxReadChunkSize = maxReadChunkSize;
        }

        public List<byte> Written { get; } = [];

        public int ReadTimeout { get; set; }

        public int WriteTimeout { get; set; }

        public ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            int count = Math.Min(Math.Min(buffer.Length, _maxReadChunkSize), _readBytes.Count);
            for (int i = 0; i < count; i++)
            {
                buffer.Span[i] = _readBytes.Dequeue();
            }

            return ValueTask.FromResult(count);
        }

        public ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            Written.AddRange(buffer.ToArray());
            return ValueTask.CompletedTask;
        }

        public void DiscardInput()
        {
            _readBytes.Clear();
        }

        public void Dispose()
        {
        }
    }
}
