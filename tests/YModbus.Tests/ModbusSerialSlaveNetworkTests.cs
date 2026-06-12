using YModbus.Abstractions;
using YModbus.Protocol;
using YModbus.Protocol.Frames;
using YModbus.Slave;

namespace YModbus.Tests;

public sealed class ModbusSerialSlaveNetworkTests
{
    [Fact]
    public async Task RtuNetwork_RoutesRequestsBySlaveId()
    {
        byte[] firstRequest = BuildRtuFrame([0x01, 0x03, 0x00, 0x00, 0x00, 0x01]);
        byte[] secondRequest = BuildRtuFrame([0x02, 0x03, 0x00, 0x00, 0x00, 0x01]);
        MemoryByteChannel channel = new([.. firstRequest, .. secondRequest], maxReadChunkSize: 2);
        await using ModbusRtuSlaveNetwork network = new(channel);

        network.AddSlave(new ModbusSlaveDefinition { SlaveId = 1, PointCount = 10 });
        network.AddSlave(new ModbusSlaveDefinition { SlaveId = 2, PointCount = 10 });
        Assert.True(network.TryGetDataStore(1, out IModbusSlaveDataStore? firstStore));
        Assert.True(network.TryGetDataStore(2, out IModbusSlaveDataStore? secondStore));
        firstStore!.WriteHoldingRegisters(0, [0x1111]);
        secondStore!.WriteHoldingRegisters(0, [0x2222]);

        byte[] expected = [.. BuildRtuFrame([0x01, 0x03, 0x02, 0x11, 0x11]), .. BuildRtuFrame([0x02, 0x03, 0x02, 0x22, 0x22])];

        await network.StartAsync();
        await channel.WaitForWrittenBytesAsync(expected.Length);
        await network.StopAsync();

        Assert.Equal(expected, channel.GetWritten());
        Assert.Equal([1, 2], network.SlaveIds);
    }

    [Fact]
    public async Task RtuNetwork_ProcessesBroadcastWriteForAllSlavesWithoutResponse()
    {
        byte[] request = BuildRtuFrame([0x00, 0x06, 0x00, 0x01, 0x12, 0x34]);
        MemoryByteChannel channel = new(request);
        await using ModbusRtuSlaveNetwork network = new(channel);

        network.AddSlave(new ModbusSlaveDefinition { SlaveId = 1, PointCount = 10 });
        network.AddSlave(new ModbusSlaveDefinition { SlaveId = 2, PointCount = 10 });

        await network.StartAsync();
        await WaitUntilAsync(() => !network.IsRunning);

        Assert.Empty(channel.GetWritten());
        Assert.True(network.TryGetDataStore(1, out IModbusSlaveDataStore? firstStore));
        Assert.True(network.TryGetDataStore(2, out IModbusSlaveDataStore? secondStore));
        Assert.Equal(0x1234, firstStore!.GetHoldingRegister(1));
        Assert.Equal(0x1234, secondStore!.GetHoldingRegister(1));
    }

    [Fact]
    public async Task AsciiNetwork_RoutesRequestsBySlaveId()
    {
        byte[] firstRequest = ModbusAsciiFrame.Encode([0x01, 0x03, 0x00, 0x00, 0x00, 0x01]);
        byte[] secondRequest = ModbusAsciiFrame.Encode([0x02, 0x03, 0x00, 0x00, 0x00, 0x01]);
        MemoryByteChannel channel = new([0x00, .. firstRequest, .. secondRequest], maxReadChunkSize: 3);
        await using ModbusAsciiSlaveNetwork network = new(channel);

        network.AddSlave(new ModbusSlaveDefinition { SlaveId = 1, PointCount = 10 });
        network.AddSlave(new ModbusSlaveDefinition { SlaveId = 2, PointCount = 10 });
        Assert.True(network.TryGetDataStore(1, out IModbusSlaveDataStore? firstStore));
        Assert.True(network.TryGetDataStore(2, out IModbusSlaveDataStore? secondStore));
        firstStore!.WriteHoldingRegisters(0, [0x1111]);
        secondStore!.WriteHoldingRegisters(0, [0x2222]);

        byte[] expected = [.. ModbusAsciiFrame.Encode([0x01, 0x03, 0x02, 0x11, 0x11]), .. ModbusAsciiFrame.Encode([0x02, 0x03, 0x02, 0x22, 0x22])];

        await network.StartAsync();
        await channel.WaitForWrittenBytesAsync(expected.Length);
        await network.StopAsync();

        Assert.Equal(expected, channel.GetWritten());
        Assert.Equal([1, 2], network.SlaveIds);
    }

    private static byte[] BuildRtuFrame(ReadOnlySpan<byte> unitFrame)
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

    private sealed class MemoryByteChannel : IModbusByteChannel
    {
        private readonly Queue<byte> _readBytes;
        private readonly int _maxReadChunkSize;
        private readonly List<byte> _written = [];
        private readonly object _syncRoot = new();

        public MemoryByteChannel(IEnumerable<byte> readBytes, int maxReadChunkSize = int.MaxValue)
        {
            _readBytes = new Queue<byte>(readBytes);
            _maxReadChunkSize = maxReadChunkSize;
        }

        public int ReadTimeout { get; set; }

        public int WriteTimeout { get; set; }

        public ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            lock (_syncRoot)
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
        }

        public ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            lock (_syncRoot)
            {
                _written.AddRange(buffer.ToArray());
            }

            return ValueTask.CompletedTask;
        }

        public async Task WaitForWrittenBytesAsync(int byteCount)
        {
            using CancellationTokenSource cancellation = new(TimeSpan.FromSeconds(5));
            while (GetWritten().Length < byteCount)
            {
                await Task.Delay(10, cancellation.Token);
            }
        }

        public byte[] GetWritten()
        {
            lock (_syncRoot)
            {
                return _written.ToArray();
            }
        }

        public void DiscardInput()
        {
        }

        public void Dispose()
        {
        }
    }
}
