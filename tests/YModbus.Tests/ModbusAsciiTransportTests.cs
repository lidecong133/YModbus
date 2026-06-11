using YModbus.Abstractions;
using YModbus.Diagnostics;
using YModbus.Protocol;
using YModbus.Protocol.Frames;
using YModbus.Transports;

namespace YModbus.Tests;

public sealed class ModbusAsciiTransportTests
{
    [Fact]
    public async Task SendAsync_WritesAsciiFrameAndDecodesResponse()
    {
        byte[] responseFrame = BuildFrame(1, ModbusFunctionCode.ReadHoldingRegisters, [0x04, 0x12, 0x34, 0xAB, 0xCD]);
        MemoryByteChannel channel = new([0x00, .. responseFrame], maxReadChunkSize: 2);
        await using ModbusAsciiTransport transport = new(channel);
        List<ModbusFrameEventArgs> frames = [];
        transport.FrameTransferred += (_, args) => frames.Add(args);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x64, 0x00, 0x02]);

        ModbusResponse response = await transport.SendAsync(request);

        Assert.Equal(":01030064000296\r\n", ToAscii(channel.Written));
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
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.WriteSingleRegister, [0x00, 0x05, 0x12, 0x34]);

        ModbusResponse response = await transport.SendAsync(request);

        Assert.Equal([0x00, 0x05, 0x12, 0x34], response.Payload);
    }

    [Fact]
    public async Task SendAsync_MapsExceptionResponse()
    {
        byte[] responseFrame = BuildExceptionFrame(1, ModbusFunctionCode.ReadHoldingRegisters, ModbusExceptionCode.IllegalDataAddress);
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        ModbusResponse response = await transport.SendAsync(request);

        Assert.True(response.IsException);
        Assert.Equal(ModbusExceptionCode.IllegalDataAddress, response.ExceptionCode);
    }

    [Fact]
    public async Task SendAsync_RejectsInvalidLrc()
    {
        byte[] responseFrame = BuildFrame(1, ModbusFunctionCode.ReadHoldingRegisters, [0x02, 0x12, 0x34]);
        responseFrame[^3] = responseFrame[^3] == (byte)'0' ? (byte)'1' : (byte)'0';
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusLrcException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_RejectsUnexpectedUnitId()
    {
        byte[] responseFrame = BuildFrame(2, ModbusFunctionCode.ReadHoldingRegisters, [0x02, 0x12, 0x34]);
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_RejectsUnexpectedFunctionCode()
    {
        byte[] responseFrame = BuildFrame(1, ModbusFunctionCode.ReadInputRegisters, [0x02, 0x12, 0x34]);
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_ThrowsTransportException_WhenChannelClosesBeforeStartDelimiter()
    {
        MemoryByteChannel channel = new([0x00]);
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusTransportException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_ThrowsTransportException_WhenFrameClosesBeforeCarriageReturn()
    {
        MemoryByteChannel channel = new(ToAsciiBytes(":0103021234B4"));
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusTransportException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_RejectsCarriageReturnWithoutLineFeed()
    {
        MemoryByteChannel channel = new(ToAsciiBytes(":0103021234B4\rX"));
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_ThrowsTransportException_WhenFrameExceedsMaximumLength()
    {
        byte[] responseFrame = [ModbusAsciiFrame.StartDelimiter, .. Enumerable.Repeat((byte)'0', ModbusAsciiFrame.MaxAsciiDataCharacters + 3)];
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusTransportException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_RejectsNonHexCharacter()
    {
        MemoryByteChannel channel = new(ToAsciiBytes(":01030Z1234B3\r\n"));
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        await Assert.ThrowsAsync<ModbusProtocolException>(async () => await transport.SendAsync(request));
    }

    [Fact]
    public async Task SendAsync_AcceptsLowercaseHex()
    {
        byte[] responseFrame = ToAsciiBytes(ToAscii(BuildFrame(1, ModbusFunctionCode.ReadHoldingRegisters, [0x02, 0x12, 0x34])).ToLowerInvariant());
        MemoryByteChannel channel = new(responseFrame);
        await using ModbusAsciiTransport transport = new(channel);
        ModbusRequest request = ModbusRequest.Create(1, ModbusFunctionCode.ReadHoldingRegisters, [0x00, 0x00, 0x00, 0x01]);

        ModbusResponse response = await transport.SendAsync(request);

        Assert.Equal([0x02, 0x12, 0x34], response.Payload);
    }

    [Fact]
    public async Task SendAsync_BroadcastWrite_DoesNotReadResponse()
    {
        MemoryByteChannel channel = new([]);
        await using ModbusAsciiTransport transport = new(channel);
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

    private static byte[] BuildFrame(byte unitId, ModbusFunctionCode functionCode, ReadOnlySpan<byte> payload)
    {
        byte[] binaryFrame = new byte[payload.Length + 3];
        binaryFrame[0] = unitId;
        binaryFrame[1] = (byte)functionCode;
        payload.CopyTo(binaryFrame.AsSpan(2));
        binaryFrame[^1] = ModbusChecksum.ComputeLrc(binaryFrame.AsSpan(0, binaryFrame.Length - 1));
        return ToAsciiFrame(binaryFrame);
    }

    private static byte[] BuildExceptionFrame(byte unitId, ModbusFunctionCode functionCode, ModbusExceptionCode exceptionCode)
    {
        byte[] binaryFrame = [unitId, (byte)((byte)functionCode | 0x80), (byte)exceptionCode, 0x00];
        binaryFrame[^1] = ModbusChecksum.ComputeLrc(binaryFrame.AsSpan(0, binaryFrame.Length - 1));
        return ToAsciiFrame(binaryFrame);
    }

    private static byte[] ToAsciiFrame(ReadOnlySpan<byte> binaryFrame)
    {
        char[] chars = new char[1 + (binaryFrame.Length * 2) + 2];
        chars[0] = ':';
        int index = 1;
        foreach (byte value in binaryFrame)
        {
            chars[index++] = GetHexChar(value >> 4);
            chars[index++] = GetHexChar(value & 0x0F);
        }

        chars[index++] = '\r';
        chars[index] = '\n';
        return ToAsciiBytes(new string(chars));
    }

    private static char GetHexChar(int value)
    {
        return (char)(value < 10 ? '0' + value : 'A' + value - 10);
    }

    private static byte[] ToAsciiBytes(string text)
    {
        return text.Select(static value => (byte)value).ToArray();
    }

    private static string ToAscii(IEnumerable<byte> bytes)
    {
        return new string(bytes.Select(static value => (char)value).ToArray());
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
