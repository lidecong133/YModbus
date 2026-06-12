using YModbus.Abstractions;
using YModbus.Diagnostics;
using YModbus.Protocol;
using YModbus.Transports;

namespace YModbus.Tests;

public sealed class ModbusRtuTransportTests
{
    [Fact]
    public async Task SendAsync_WritesRtuFrameAndDecodesResponse()
    {
        byte[] responseFrame = BuildFrame(1, ModbusFunctionCode.ReadHoldingRegisters, [0x04, 0x12, 0x34, 0xAB, 0xCD]);
        MemoryByteChannel channel = new(responseFrame, maxReadChunkSize: 2);
        await using ModbusRtuTransport transport = new(channel);
        List<ModbusFrameEventArgs> frames = [];
        transport.FrameTransferred += (_, args) => frames.Add(args);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x64, 0x00, 0x02]);

        ModbusResponse response = await transport.SendAsync(request);

        Assert.Equal(BuildFrame(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x64, 0x00, 0x02]), channel.Written.ToArray());
        Assert.Equal(1, response.UnitId);
        Assert.Equal(ModbusFunctionCode.ReadHoldingRegisters, response.FunctionCode);
        Assert.Equal([0x04, 0x12, 0x34, 0xAB, 0xCD], response.Payload);
        Assert.Equal(1, channel.DiscardInputCount);
        Assert.Collection(
            frames,
            sent => Assert.Equal(ModbusFrameDirection.Sent, sent.Direction),
            received => Assert.Equal(ModbusFrameDirection.Received, received.Direction));
    }

    [Fact]
    public async Task SendAsync_DecodesFixedLengthWriteResponse()
    {
        byte[] responseFrame = BuildFrame(1, ModbusFunctionCode.WriteSingleRegister, [0x00, 0x05, 0x12, 0x34]);
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.WriteSingleRegister, [0x00, 0x05, 0x12, 0x34]);

        ModbusResponse response = await transport.SendAsync(request);

        Assert.Equal([0x00, 0x05, 0x12, 0x34], response.Payload);
    }

    [Fact]
    public async Task SendAsync_MapsExceptionResponse()
    {
        byte[] responseFrame = BuildExceptionFrame(1, ModbusFunctionCode.ReadHoldingRegisters, ModbusExceptionCode.IllegalDataAddress);
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        ModbusResponse response = await transport.SendAsync(request);

        Assert.True(response.IsException);
        Assert.Equal(ModbusExceptionCode.IllegalDataAddress, response.ExceptionCode);
    }

    [Fact]
    public async Task SendAsync_RejectsInvalidCrc()
    {
        byte[] responseFrame = BuildFrame(1, ModbusFunctionCode.ReadHoldingRegisters, [0x02, 0x12, 0x34]);
        responseFrame[^1] ^= 0x01;
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusCrcException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_RejectsUnexpectedUnitId()
    {
        byte[] responseFrame = BuildFrame(2, ModbusFunctionCode.ReadHoldingRegisters, [0x02, 0x12, 0x34]);
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_RejectsUnexpectedFunctionCode()
    {
        byte[] responseFrame = BuildFrame(1, ModbusFunctionCode.ReadInputRegisters, [0x02, 0x12, 0x34]);
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_ThrowsTransportException_WhenPrefixClosesEarly()
    {
        MemoryByteChannel channel = new([0x01]);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusTransportException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_ThrowsTransportException_WhenByteCountPayloadClosesEarly()
    {
        MemoryByteChannel channel = new([0x01, 0x03, 0x04, 0x12]);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x02]);

        await Assert.ThrowsAsync<ModbusTransportException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_DecodesDeviceIdentificationResponse()
    {
        byte[] responseFrame = BuildFrame(
            1,
            ModbusFunctionCode.ReadDeviceIdentification,
            [
                0x0E, 0x01, 0x82, 0x00, 0x00, 0x02,
                0x00, 0x04, 0x41, 0x63, 0x6D, 0x65,
                0x01, 0x03, 0x59, 0x4D, 0x53
            ]);
        MemoryByteChannel channel = new(responseFrame, maxReadChunkSize: 3);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadDeviceIdentification, [0x0E, 0x01, 0x00]);

        ModbusResponse response = await transport.SendAsync(request);

        Assert.Equal(
            [
                0x0E, 0x01, 0x82, 0x00, 0x00, 0x02,
                0x00, 0x04, 0x41, 0x63, 0x6D, 0x65,
                0x01, 0x03, 0x59, 0x4D, 0x53
            ],
            response.Payload);
    }

    [Fact]
    public async Task SendAsync_ThrowsTransportException_WhenDeviceIdentificationObjectClosesEarly()
    {
        MemoryByteChannel channel = new(
        [
            0x01, 0x2B,
            0x0E, 0x01, 0x82, 0x00, 0x00, 0x01,
            0x00, 0x04, 0x41
        ]);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadDeviceIdentification, [0x0E, 0x01, 0x00]);

        await Assert.ThrowsAsync<ModbusTransportException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_BroadcastWrite_DoesNotReadResponse()
    {
        MemoryByteChannel channel = new([]);
        await using ModbusRtuTransport transport = new(channel);
        List<ModbusFrameEventArgs> frames = [];
        transport.FrameTransferred += (_, args) => frames.Add(args);
        ModbusRequest request = ModbusRequest.Create(0, ModbusFunctionCode.WriteSingleRegister, [0x00, 0x05, 0x12, 0x34]);

        ModbusResponse response = await transport.SendAsync(request);

        Assert.Equal(0, response.UnitId);
        Assert.Equal(ModbusFunctionCode.WriteSingleRegister, response.FunctionCode);
        Assert.Equal([0x00, 0x05, 0x12, 0x34], response.Payload);
        Assert.Single(frames);
        Assert.Equal(0, channel.ReadCount);
    }

    [Fact]
    public async Task SendAsync_DecodesCustomFixedLengthResponse()
    {
        byte[] responseFrame = BuildCustomFrame(1, 0x41, [0x12, 0x34]);
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.CreateCustom(
            1,
            0x41,
            [0x00],
            ModbusRtuResponseReadStrategy.FixedLength(2));

        ModbusResponse response = await transport.SendAsync(request);

        Assert.Equal(0x41, response.FunctionCodeValue);
        Assert.Equal([0x12, 0x34], response.Payload);
    }

    [Fact]
    public async Task SendAsync_DecodesCustomByteCountResponse()
    {
        byte[] responseFrame = BuildCustomFrame(1, 0x42, [0x03, 0xAA, 0xBB, 0xCC]);
        MemoryByteChannel channel = new(responseFrame, maxReadChunkSize: 2);
        await using ModbusRtuTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.CreateCustom(
            1,
            0x42,
            [0x00],
            ModbusRtuResponseReadStrategy.ByteCountPrefixed());

        ModbusResponse response = await transport.SendAsync(request);

        Assert.Equal([0x03, 0xAA, 0xBB, 0xCC], response.Payload);
    }

    private static byte[] BuildFrame(byte unitId, ModbusFunctionCode functionCode, ReadOnlySpan<byte> payload)
    {
        byte[] frame = new byte[payload.Length + 4];
        frame[0] = unitId;
        frame[1] = (byte)functionCode;
        payload.CopyTo(frame.AsSpan(2));
        ModbusChecksum.WriteCrc(frame.AsSpan(0, frame.Length - 2), frame.AsSpan(frame.Length - 2, 2));
        return frame;
    }

    private static byte[] BuildCustomFrame(byte unitId, byte functionCode, ReadOnlySpan<byte> payload)
    {
        byte[] frame = new byte[payload.Length + 4];
        frame[0] = unitId;
        frame[1] = functionCode;
        payload.CopyTo(frame.AsSpan(2));
        ModbusChecksum.WriteCrc(frame.AsSpan(0, frame.Length - 2), frame.AsSpan(frame.Length - 2, 2));
        return frame;
    }

    private static byte[] BuildExceptionFrame(byte unitId, ModbusFunctionCode functionCode, ModbusExceptionCode exceptionCode)
    {
        byte[] frame = [unitId, (byte)((byte)functionCode | 0x80), (byte)exceptionCode, 0x00, 0x00];
        ModbusChecksum.WriteCrc(frame.AsSpan(0, 3), frame.AsSpan(3, 2));
        return frame;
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

        public int DiscardInputCount { get; private set; }

        public int ReadCount { get; private set; }

        public int ReadTimeout { get; set; }

        public int WriteTimeout { get; set; }

        public ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            ReadCount++;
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
            DiscardInputCount++;
        }

        public void Dispose()
        {
        }
    }
}
