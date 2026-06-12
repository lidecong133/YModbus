using YModbus.Abstractions;
using YModbus.Protocol;
using YModbus.Slave;
using System.Text;

namespace YModbus.Tests;

public sealed class ModbusRtuSlaveServerTests
{
    [Fact]
    public async Task ProcessesReadHoldingRegistersRequest()
    {
        byte[] requestFrame = BuildFrame([0x01, 0x03, 0x00, 0x00, 0x00, 0x02]);
        MemoryByteChannel channel = new(requestFrame, maxReadChunkSize: 3);
        await using ModbusRtuSlaveServer server = new(channel, new ModbusRtuSlaveOptions { SlaveId = 1, PointCount = 10 });
        server.DataStore.WriteHoldingRegisters(0, [0x1234, 0x5678]);

        await server.StartAsync();
        await channel.WaitForWriteAsync();
        await server.StopAsync();

        byte[] expectedFrame = BuildFrame([0x01, 0x03, 0x04, 0x12, 0x34, 0x56, 0x78]);
        Assert.Equal(expectedFrame, channel.Written.ToArray());
    }

    [Fact]
    public async Task ProcessesBroadcastWriteWithoutResponse()
    {
        byte[] requestFrame = BuildFrame([0x00, 0x06, 0x00, 0x01, 0x12, 0x34]);
        MemoryByteChannel channel = new(requestFrame);
        await using ModbusRtuSlaveServer server = new(channel, new ModbusRtuSlaveOptions { SlaveId = 1, PointCount = 10 });

        await server.StartAsync();
        await WaitUntilAsync(() => !server.IsRunning);

        Assert.Empty(channel.Written);
        Assert.Equal(0x1234, server.DataStore.GetHoldingRegister(1));
    }

    [Fact]
    public async Task RejectsInvalidCrcWithoutResponse()
    {
        byte[] requestFrame = BuildFrame([0x01, 0x06, 0x00, 0x01, 0x12, 0x34]);
        requestFrame[^1] ^= 0xFF;
        MemoryByteChannel channel = new(requestFrame);
        List<ModbusTrafficEventArgs> traffic = [];
        await using ModbusRtuSlaveServer server = new(channel, new ModbusRtuSlaveOptions { SlaveId = 1, PointCount = 10 });
        server.Traffic += (_, args) => traffic.Add(args);

        await server.StartAsync();
        await WaitUntilAsync(() => !server.IsRunning);

        Assert.Empty(channel.Written);
        Assert.Equal(0, server.DataStore.GetHoldingRegister(1));
        Assert.Contains(traffic, args => args.Direction == ModbusTrafficDirection.Error);
    }

    [Fact]
    public async Task CanCorruptResponseCrcForSimulation()
    {
        byte[] requestFrame = BuildFrame([0x01, 0x03, 0x00, 0x00, 0x00, 0x01]);
        MemoryByteChannel channel = new(requestFrame);
        await using ModbusRtuSlaveServer server = new(channel, new ModbusRtuSlaveOptions { SlaveId = 1, PointCount = 10, CorruptChecksum = true });
        server.DataStore.WriteHoldingRegisters(0, [0x1234]);

        await server.StartAsync();
        await channel.WaitForWriteAsync();
        await server.StopAsync();

        byte[] response = channel.Written.ToArray();
        Assert.Equal([0x01, 0x03, 0x02, 0x12, 0x34], response[..^2]);
        Assert.False(ModbusChecksum.ValidateCrc(response));
    }

    [Fact]
    public async Task ProcessesReadWriteMultipleRegistersRequest()
    {
        byte[] requestFrame = BuildFrame(
        [
            0x01,
            0x17,
            0x00,
            0x00,
            0x00,
            0x02,
            0x00,
            0x02,
            0x00,
            0x02,
            0x04,
            0xAA,
            0xAA,
            0xBB,
            0xBB
        ]);
        MemoryByteChannel channel = new(requestFrame, maxReadChunkSize: 4);
        await using ModbusRtuSlaveServer server = new(channel, new ModbusRtuSlaveOptions { SlaveId = 1, PointCount = 10 });
        server.DataStore.WriteHoldingRegisters(0, [0x1111, 0x2222]);

        await server.StartAsync();
        await channel.WaitForWriteAsync();
        await server.StopAsync();

        byte[] expectedFrame = BuildFrame([0x01, 0x17, 0x04, 0x11, 0x11, 0x22, 0x22]);
        Assert.Equal(expectedFrame, channel.Written.ToArray());
        Assert.Equal(0xAAAA, server.DataStore.GetHoldingRegister(2));
        Assert.Equal(0xBBBB, server.DataStore.GetHoldingRegister(3));
    }

    [Fact]
    public async Task ProcessesDiagnosticsRequest()
    {
        byte[] requestFrame = BuildFrame([0x01, 0x08, 0x00, 0x00, 0x12, 0x34]);
        MemoryByteChannel channel = new(requestFrame, maxReadChunkSize: 2);
        await using ModbusRtuSlaveServer server = new(channel, new ModbusRtuSlaveOptions { SlaveId = 1, PointCount = 10 });

        await server.StartAsync();
        await channel.WaitForWriteAsync();
        await server.StopAsync();

        byte[] expectedFrame = BuildFrame([0x01, 0x08, 0x00, 0x00, 0x12, 0x34]);
        Assert.Equal(expectedFrame, channel.Written.ToArray());
    }

    [Fact]
    public async Task ProcessesGetCommunicationEventCounterRequest()
    {
        byte[] requestFrame = BuildFrame([0x01, 0x0B]);
        MemoryByteChannel channel = new(requestFrame, maxReadChunkSize: 1);
        await using ModbusRtuSlaveServer server = new(channel, new ModbusRtuSlaveOptions { SlaveId = 1, PointCount = 10 });

        await server.StartAsync();
        await channel.WaitForWriteAsync();
        await server.StopAsync();

        byte[] expectedFrame = BuildFrame([0x01, 0x0B, 0x00, 0x00, 0x00, 0x00]);
        Assert.Equal(expectedFrame, channel.Written.ToArray());
    }

    [Fact]
    public async Task ProcessesReportServerIdRequest()
    {
        byte[] requestFrame = BuildFrame([0x01, 0x11]);
        MemoryByteChannel channel = new(requestFrame, maxReadChunkSize: 1);
        ModbusRtuSlaveOptions options = new()
        {
            SlaveId = 1,
            PointCount = 10,
            ReportServerId = new ModbusReportServerId
            {
                ServerId = 0x11,
                RunIndicatorOn = true,
                AdditionalData = "YMS"
            }
        };
        await using ModbusRtuSlaveServer server = new(channel, options);

        await server.StartAsync();
        await channel.WaitForWriteAsync();
        await server.StopAsync();

        byte[] expectedFrame = BuildFrame([0x01, 0x11, 0x05, 0x11, 0xFF, 0x59, 0x4D, 0x53]);
        Assert.Equal(expectedFrame, channel.Written.ToArray());
    }

    [Fact]
    public async Task ProcessesMaskWriteRegisterRequest()
    {
        byte[] requestFrame = BuildFrame([0x01, 0x16, 0x00, 0x02, 0x0F, 0x0F, 0xF0, 0x00]);
        MemoryByteChannel channel = new(requestFrame, maxReadChunkSize: 3);
        await using ModbusRtuSlaveServer server = new(channel, new ModbusRtuSlaveOptions { SlaveId = 1, PointCount = 10 });
        server.DataStore.SetHoldingRegister(2, 0x00FF);

        await server.StartAsync();
        await channel.WaitForWriteAsync();
        await server.StopAsync();

        byte[] expectedFrame = BuildFrame([0x01, 0x16, 0x00, 0x02, 0x0F, 0x0F, 0xF0, 0x00]);
        Assert.Equal(expectedFrame, channel.Written.ToArray());
        Assert.Equal(0xF00F, server.DataStore.GetHoldingRegister(2));
    }

    [Fact]
    public async Task ProcessesReadDeviceIdentificationRequest()
    {
        byte[] requestFrame = BuildFrame([0x01, 0x2B, 0x0E, 0x01, 0x00]);
        MemoryByteChannel channel = new(requestFrame, maxReadChunkSize: 2);
        ModbusRtuSlaveOptions options = new()
        {
            SlaveId = 1,
            PointCount = 10,
            DeviceIdentification = new ModbusDeviceIdentification
            {
                VendorName = "Acme",
                ProductCode = "YMS",
                MajorMinorRevision = "1.2"
            }
        };
        await using ModbusRtuSlaveServer server = new(channel, options);

        await server.StartAsync();
        await channel.WaitForWriteAsync();
        await server.StopAsync();

        byte[] responseFrame = channel.Written.ToArray();
        Assert.True(ModbusChecksum.ValidateCrc(responseFrame));
        byte[] response = responseFrame[..^2];
        Assert.Equal(0x01, response[0]);
        Assert.Equal(0x2B, response[1]);
        Assert.Equal(0x0E, response[2]);
        Assert.Equal(0x01, response[3]);
        Assert.Equal(0x03, response[7]);

        Dictionary<byte, string> objects = DecodeDeviceIdentificationObjects(response);
        Assert.Equal("Acme", objects[0x00]);
        Assert.Equal("YMS", objects[0x01]);
        Assert.Equal("1.2", objects[0x02]);
    }

    private static byte[] BuildFrame(ReadOnlySpan<byte> unitFrame)
    {
        byte[] frame = new byte[unitFrame.Length + 2];
        unitFrame.CopyTo(frame);
        ModbusChecksum.WriteCrc(unitFrame, frame.AsSpan(unitFrame.Length, 2));
        return frame;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using CancellationTokenSource cancellation = new(TimeSpan.FromSeconds(5));
        while (!condition())
        {
            await Task.Delay(10, cancellation.Token);
        }
    }

    private static Dictionary<byte, string> DecodeDeviceIdentificationObjects(byte[] responseUnitFrame)
    {
        Dictionary<byte, string> objects = [];
        int objectCount = responseUnitFrame[7];
        int offset = 8;
        for (int i = 0; i < objectCount; i++)
        {
            byte id = responseUnitFrame[offset++];
            int length = responseUnitFrame[offset++];
            objects[id] = Encoding.ASCII.GetString(responseUnitFrame, offset, length);
            offset += length;
        }

        return objects;
    }

    private sealed class MemoryByteChannel : IModbusByteChannel
    {
        private readonly Queue<byte> _readBytes;
        private readonly int _maxReadChunkSize;
        private readonly TaskCompletionSource _writeSignal = new(TaskCreationOptions.RunContinuationsAsynchronously);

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
            if (_readBytes.Count == 0)
            {
                return ValueTask.FromResult(0);
            }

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
            _writeSignal.TrySetResult();
            return ValueTask.CompletedTask;
        }

        public Task WaitForWriteAsync()
        {
            return _writeSignal.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }

        public void DiscardInput()
        {
        }

        public void Dispose()
        {
        }
    }
}
