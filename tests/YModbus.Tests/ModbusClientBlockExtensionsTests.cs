using System.Buffers.Binary;
using YModbus.Abstractions;
using YModbus.Clients;
using YModbus.Protocol;

namespace YModbus.Tests;

public sealed class ModbusClientBlockExtensionsTests
{
    [Fact]
    public async Task ReadHoldingRegistersInBlocksAsync_SplitsRequestsAndCombinesValues()
    {
        List<ModbusRequest> requests = [];
        FakeTransport transport = new(request =>
        {
            requests.Add(request);
            ushort startAddress = BinaryPrimitives.ReadUInt16BigEndian(request.Payload.AsSpan(0, 2));
            ushort quantity = BinaryPrimitives.ReadUInt16BigEndian(request.Payload.AsSpan(2, 2));
            byte[] payload = new byte[1 + (quantity * 2)];
            payload[0] = checked((byte)(quantity * 2));
            for (int i = 0; i < quantity; i++)
            {
                BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(1 + (i * 2), 2), checked((ushort)(startAddress + i)));
            }

            return ModbusResponse.Success(request.UnitId, request.FunctionCode, payload);
        });
        await using ModbusClient client = new(1, transport);

        ushort[] values = await client.ReadHoldingRegistersInBlocksAsync(10, 5, blockSize: 2);

        Assert.Equal([10, 11, 12, 13, 14], values);
        Assert.Equal(3, requests.Count);
        Assert.Equal(new byte[] { 0x00, 0x0A, 0x00, 0x02 }, requests[0].Payload);
        Assert.Equal(new byte[] { 0x00, 0x0C, 0x00, 0x02 }, requests[1].Payload);
        Assert.Equal(new byte[] { 0x00, 0x0E, 0x00, 0x01 }, requests[2].Payload);
    }

    [Fact]
    public async Task WriteHoldingRegistersInBlocksAsync_SplitsRequests()
    {
        List<ModbusRequest> requests = [];
        FakeTransport transport = new(request =>
        {
            requests.Add(request);
            return ModbusResponse.Success(request.UnitId, request.FunctionCode, request.Payload.AsSpan(0, 4).ToArray());
        });
        await using ModbusClient client = new(1, transport);

        await client.WriteHoldingRegistersInBlocksAsync(20, [0x1111, 0x2222, 0x3333, 0x4444, 0x5555], blockSize: 2);

        Assert.Equal(3, requests.Count);
        Assert.Equal(new byte[] { 0x00, 0x14, 0x00, 0x02, 0x04, 0x11, 0x11, 0x22, 0x22 }, requests[0].Payload);
        Assert.Equal(new byte[] { 0x00, 0x16, 0x00, 0x02, 0x04, 0x33, 0x33, 0x44, 0x44 }, requests[1].Payload);
        Assert.Equal(new byte[] { 0x00, 0x18, 0x00, 0x01, 0x02, 0x55, 0x55 }, requests[2].Payload);
    }

    [Fact]
    public async Task ReadCoilsInBlocksAsync_SplitsRequestsAndCombinesValues()
    {
        List<ModbusRequest> requests = [];
        FakeTransport transport = new(request =>
        {
            requests.Add(request);
            ushort quantity = BinaryPrimitives.ReadUInt16BigEndian(request.Payload.AsSpan(2, 2));
            bool[] blockValues = Enumerable.Range(0, quantity).Select(static index => (index % 2) == 0).ToArray();
            byte byteCount = checked((byte)((quantity + 7) / 8));
            byte[] payload = new byte[1 + byteCount];
            payload[0] = byteCount;
            for (int i = 0; i < blockValues.Length; i++)
            {
                if (blockValues[i])
                {
                    payload[1 + (i / 8)] |= checked((byte)(1 << (i % 8)));
                }
            }

            return ModbusResponse.Success(request.UnitId, request.FunctionCode, payload);
        });
        await using ModbusClient client = new(1, transport);

        bool[] values = await client.ReadCoilsInBlocksAsync(0, 7, blockSize: 3);

        Assert.Equal([true, false, true, true, false, true, true], values);
        Assert.Equal(3, requests.Count);
        Assert.Equal(new byte[] { 0x00, 0x00, 0x00, 0x03 }, requests[0].Payload);
        Assert.Equal(new byte[] { 0x00, 0x03, 0x00, 0x03 }, requests[1].Payload);
        Assert.Equal(new byte[] { 0x00, 0x06, 0x00, 0x01 }, requests[2].Payload);
    }

    [Fact]
    public async Task MasterReadHoldingRegistersInBlocksAsync_UsesRequestedUnitId()
    {
        List<byte> unitIds = [];
        FakeTransport transport = new(request =>
        {
            unitIds.Add(request.UnitId);
            ushort quantity = BinaryPrimitives.ReadUInt16BigEndian(request.Payload.AsSpan(2, 2));
            byte[] payload = new byte[1 + (quantity * 2)];
            payload[0] = checked((byte)(quantity * 2));
            for (int i = 0; i < quantity; i++)
            {
                BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(1 + (i * 2), 2), checked((ushort)(100 + i)));
            }

            return ModbusResponse.Success(request.UnitId, request.FunctionCode, payload);
        });
        await using ModbusMultiUnitClient multiUnitClient = new(transport);

        ushort[] values = await multiUnitClient.ReadHoldingRegistersInBlocksAsync(7, 0, 3, blockSize: 2);

        Assert.Equal([100, 101, 100], values);
        Assert.Equal([7, 7], unitIds);
    }

    [Fact]
    public async Task ReadHoldingRegistersInBlocksAsync_RejectsOverflowingAddressRange()
    {
        FakeTransport transport = new(static _ => throw new InvalidOperationException("Request should not be sent."));
        await using ModbusClient client = new(1, transport);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.ReadHoldingRegistersInBlocksAsync(ushort.MaxValue, 2));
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
