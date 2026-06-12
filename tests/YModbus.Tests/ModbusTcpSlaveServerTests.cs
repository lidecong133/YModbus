using System.Net;
using System.Net.Sockets;
using System.Text;
using YModbus.Clients;
using YModbus.Protocol;
using YModbus.Protocol.Frames;
using YModbus.Slave;
using YModbus.Transports;

namespace YModbus.Tests;

public sealed class ModbusTcpSlaveServerTests
{
    [Fact]
    public async Task Server_AllowsClientToWriteAndReadHoldingRegisters()
    {
        ModbusTcpSlaveOptions options = new()
        {
            ListenAddress = IPAddress.Loopback,
            Port = 0,
            UnitId = 5
        };
        await using ModbusTcpSlaveServer server = new(options);
        await server.StartAsync();

        TcpClient tcpClient = new();
        await tcpClient.ConnectAsync(server.ActiveEndPoint.Address, server.ActiveEndPoint.Port);
        await using ModbusClient client = new(5, new ModbusTcpTransport(new TcpClientChannel(tcpClient)));

        await client.WriteSingleRegisterAsync(10, 0x1234);
        await client.WriteMultipleRegistersAsync(11, [0xABCD, 0x0102]);
        ushort[] values = await client.ReadHoldingRegistersAsync(10, 3);

        Assert.Equal([0x1234, 0xABCD, 0x0102], values);
    }

    [Fact]
    public async Task Server_AllowsClientToWriteAndReadCoils()
    {
        ModbusTcpSlaveOptions options = new()
        {
            ListenAddress = IPAddress.Loopback,
            Port = 0,
            UnitId = 1
        };
        await using ModbusTcpSlaveServer server = new(options);
        await server.StartAsync();

        TcpClient tcpClient = new();
        await tcpClient.ConnectAsync(server.ActiveEndPoint.Address, server.ActiveEndPoint.Port);
        await using ModbusClient client = new(1, new ModbusTcpTransport(new TcpClientChannel(tcpClient)));

        await client.WriteSingleCoilAsync(7, true);
        bool[] values = await client.ReadCoilsAsync(7, 1);

        Assert.Equal([true], values);
    }

    [Fact]
    public async Task Server_AllowsClientToWriteAndReadMultipleCoils()
    {
        ModbusTcpSlaveOptions options = new()
        {
            ListenAddress = IPAddress.Loopback,
            Port = 0,
            UnitId = 1
        };
        await using ModbusTcpSlaveServer server = new(options);
        await server.StartAsync();

        TcpClient tcpClient = new();
        await tcpClient.ConnectAsync(server.ActiveEndPoint.Address, server.ActiveEndPoint.Port);
        await using ModbusClient client = new(1, new ModbusTcpTransport(new TcpClientChannel(tcpClient)));

        await client.WriteMultipleCoilsAsync(3, [true, false, true, true, false]);
        bool[] values = await client.ReadCoilsAsync(3, 5);

        Assert.Equal([true, false, true, true, false], values);
    }

    [Fact]
    public async Task Server_HandlesMaskWriteRegister()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        await using ModbusTcpSlaveServer server = new(options);
        server.DataStore.SetHoldingRegister(10, 0x00FF);
        await server.StartAsync();

        byte[] responsePdu = await SendRawRequestAsync(
            server,
            options.UnitId,
            0x16,
            [0x00, 0x0A, 0x0F, 0x0F, 0xF0, 0x00]);

        Assert.Equal([0x16, 0x00, 0x0A, 0x0F, 0x0F, 0xF0, 0x00], responsePdu);
        Assert.Equal(0xF00F, server.DataStore.GetHoldingRegister(10));
    }

    [Fact]
    public async Task Server_HandlesReadWriteMultipleRegisters()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        await using ModbusTcpSlaveServer server = new(options);
        server.DataStore.SetHoldingRegister(12, 0x3333);
        await server.StartAsync();

        byte[] responsePdu = await SendRawRequestAsync(
            server,
            options.UnitId,
            0x17,
            [
                0x00, 0x0A, 0x00, 0x03,
                0x00, 0x0A, 0x00, 0x02,
                0x04, 0x11, 0x11, 0x22, 0x22
            ]);

        Assert.Equal([0x17, 0x06, 0x11, 0x11, 0x22, 0x22, 0x33, 0x33], responsePdu);
        Assert.Equal(0x1111, server.DataStore.GetHoldingRegister(10));
        Assert.Equal(0x2222, server.DataStore.GetHoldingRegister(11));
    }

    [Fact]
    public async Task Server_HandlesReadDeviceIdentification()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        options.DeviceIdentification = new ModbusDeviceIdentification
        {
            VendorName = "Acme",
            ProductCode = "YMS",
            MajorMinorRevision = "1.2"
        };
        await using ModbusTcpSlaveServer server = new(options);
        await server.StartAsync();

        byte[] responsePdu = await SendRawRequestAsync(
            server,
            options.UnitId,
            0x2B,
            [0x0E, 0x01, 0x00]);

        Assert.Equal(0x2B, responsePdu[0]);
        Assert.Equal(0x0E, responsePdu[1]);
        Assert.Equal(0x01, responsePdu[2]);
        Assert.Equal(0x82, responsePdu[3]);
        Assert.Equal(0x00, responsePdu[4]);
        Assert.Equal(0x00, responsePdu[5]);
        Assert.Equal(0x03, responsePdu[6]);

        Dictionary<byte, string> objects = DecodeDeviceIdentificationObjects(responsePdu);
        Assert.Equal("Acme", objects[0x00]);
        Assert.Equal("YMS", objects[0x01]);
        Assert.Equal("1.2", objects[0x02]);
    }

    [Fact]
    public async Task Server_HandlesDiagnostics()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        await using ModbusTcpSlaveServer server = new(options);
        await server.StartAsync();

        byte[] echoResponse = await SendRawRequestAsync(
            server,
            options.UnitId,
            0x08,
            [0x00, 0x00, 0x12, 0x34]);

        Assert.Equal([0x08, 0x00, 0x00, 0x12, 0x34], echoResponse);

        byte[] countResponse = await SendRawRequestAsync(
            server,
            options.UnitId,
            0x08,
            [0x00, 0x0B, 0x00, 0x00]);

        Assert.Equal([0x08, 0x00, 0x0B, 0x00, 0x02], countResponse);

        byte[] clearResponse = await SendRawRequestAsync(
            server,
            options.UnitId,
            0x08,
            [0x00, 0x0A, 0x00, 0x00]);

        Assert.Equal([0x08, 0x00, 0x0A, 0x00, 0x00], clearResponse);

        byte[] eventCounterResponse = await SendRawRequestAsync(server, options.UnitId, 0x0B, []);
        Assert.Equal([0x0B, 0x00, 0x00, 0x00, 0x00], eventCounterResponse);
    }

    [Fact]
    public async Task Server_HandlesGetCommunicationEventCounter()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        await using ModbusTcpSlaveServer server = new(options);
        await server.StartAsync();

        byte[] readResponse = await SendRawRequestAsync(
            server,
            options.UnitId,
            0x03,
            [0x00, 0x00, 0x00, 0x01]);
        Assert.Equal([0x03, 0x02, 0x00, 0x00], readResponse);

        byte[] eventCounterResponse = await SendRawRequestAsync(server, options.UnitId, 0x0B, []);

        Assert.Equal([0x0B, 0x00, 0x00, 0x00, 0x01], eventCounterResponse);
    }

    [Fact]
    public async Task Server_HandlesReportServerId()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        options.ReportServerId = new ModbusReportServerId
        {
            ServerId = 0x11,
            RunIndicatorOn = true,
            AdditionalData = "YMS"
        };
        await using ModbusTcpSlaveServer server = new(options);
        await server.StartAsync();

        byte[] responsePdu = await SendRawRequestAsync(server, options.UnitId, 0x11, []);

        Assert.Equal([0x11, 0x05, 0x11, 0xFF, 0x59, 0x4D, 0x53], responsePdu);
    }

    [Fact]
    public async Task Server_HandlesCustomFunction()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        options.CustomFunctionHandlers.Add(new EchoCustomFunctionHandler());
        await using ModbusTcpSlaveServer server = new(options);
        await server.StartAsync();

        byte[] responsePdu = await SendRawRequestAsync(server, options.UnitId, 0x41, [0x12, 0x34]);

        Assert.Equal([0x41, 0x34, 0x12], responsePdu);
        Assert.Equal(0x1234, server.DataStore.GetHoldingRegister(0));
    }

    [Fact]
    public void Server_RejectsCustomHandlerForBuiltInFunction()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        options.CustomFunctionHandlers.Add(new BuiltInFunctionHandler());

        Assert.Throws<ArgumentException>(() => new ModbusTcpSlaveServer(options));
    }

    [Fact]
    public async Task Server_ReturnsForcedException_WhenConfigured()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        options.ForcedExceptionCode = ModbusExceptionCode.ServerDeviceBusy;
        await using ModbusTcpSlaveServer server = new(options);
        await server.StartAsync();

        byte[] responsePdu = await SendRawRequestAsync(
            server,
            options.UnitId,
            0x03,
            [0x00, 0x00, 0x00, 0x01]);

        Assert.Equal([0x83, 0x06], responsePdu);
    }

    [Fact]
    public async Task Server_SkipsResponse_WhenConfigured()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        options.SkipResponse = true;
        await using ModbusTcpSlaveServer server = new(options);
        await server.StartAsync();

        using TcpClient tcpClient = new();
        await tcpClient.ConnectAsync(server.ActiveEndPoint.Address, server.ActiveEndPoint.Port);
        await using NetworkStream stream = tcpClient.GetStream();
        stream.ReadTimeout = 250;

        byte[] pdu = [0x03, 0x00, 0x00, 0x00, 0x01];
        byte[] request = new byte[MbapHeader.Size + pdu.Length];
        MbapHeader.Create(0x1234, options.UnitId, pdu.Length).Encode(request.AsSpan(0, MbapHeader.Size));
        pdu.CopyTo(request.AsSpan(MbapHeader.Size));

        await stream.WriteAsync(request);
        byte[] buffer = new byte[MbapHeader.Size];
        Assert.Throws<IOException>(() => stream.Read(buffer, 0, buffer.Length));
    }

    [Fact]
    public void Server_RejectsNegativeResponseDelay()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        options.ResponseDelayMilliseconds = -1;

        Assert.Throws<ArgumentOutOfRangeException>(() => new ModbusTcpSlaveServer(options));
    }

    [Fact]
    public void Server_RejectsUndefinedForcedExceptionCode()
    {
        ModbusTcpSlaveOptions options = CreateLoopbackOptions();
        options.ForcedExceptionCode = (ModbusExceptionCode)0x7F;

        Assert.Throws<ArgumentOutOfRangeException>(() => new ModbusTcpSlaveServer(options));
    }

    [Fact]
    public async Task StartAsync_ThrowsAddressInUseWhenEndpointIsOccupied()
    {
        TcpListener occupiedListener = new(IPAddress.Loopback, 0);
        occupiedListener.Start();
        try
        {
            int occupiedPort = ((IPEndPoint)occupiedListener.LocalEndpoint).Port;
            ModbusTcpSlaveOptions options = new()
            {
                ListenAddress = IPAddress.Loopback,
                Port = occupiedPort,
                UnitId = 1
            };

            await using ModbusTcpSlaveServer server = new(options);

            Exception? exception = await Record.ExceptionAsync(async () => await server.StartAsync());
            SocketException socketException = Assert.IsType<SocketException>(exception);
            Assert.Equal(SocketError.AddressAlreadyInUse, socketException.SocketErrorCode);
        }
        finally
        {
            occupiedListener.Stop();
        }
    }

    private static ModbusTcpSlaveOptions CreateLoopbackOptions()
    {
        return new ModbusTcpSlaveOptions
        {
            ListenAddress = IPAddress.Loopback,
            Port = 0,
            UnitId = 1
        };
    }

    private static async Task<byte[]> SendRawRequestAsync(
        ModbusTcpSlaveServer server,
        byte unitId,
        byte function,
        byte[] payload)
    {
        using TcpClient tcpClient = new();
        await tcpClient.ConnectAsync(server.ActiveEndPoint.Address, server.ActiveEndPoint.Port);
        await using NetworkStream stream = tcpClient.GetStream();

        byte[] pdu = new byte[1 + payload.Length];
        pdu[0] = function;
        payload.CopyTo(pdu.AsSpan(1));

        byte[] request = new byte[MbapHeader.Size + pdu.Length];
        MbapHeader.Create(0x1234, unitId, pdu.Length).Encode(request.AsSpan(0, MbapHeader.Size));
        pdu.CopyTo(request.AsSpan(MbapHeader.Size));

        await stream.WriteAsync(request);
        byte[] responseHeaderBytes = await ReadExactlyAsync(stream, MbapHeader.Size);
        MbapHeader responseHeader = MbapHeader.Decode(responseHeaderBytes);
        byte[] responsePdu = await ReadExactlyAsync(stream, responseHeader.Length - 1);

        Assert.Equal(0x1234, responseHeader.TransactionId);
        Assert.Equal(unitId, responseHeader.UnitId);
        return responsePdu;
    }

    private static async Task<byte[]> ReadExactlyAsync(NetworkStream stream, int length)
    {
        byte[] buffer = new byte[length];
        int offset = 0;
        while (offset < buffer.Length)
        {
            int count = await stream.ReadAsync(buffer.AsMemory(offset));
            if (count == 0)
            {
                throw new IOException("TCP stream closed before the expected bytes were received.");
            }

            offset += count;
        }

        return buffer;
    }

    private static Dictionary<byte, string> DecodeDeviceIdentificationObjects(byte[] responsePdu)
    {
        Dictionary<byte, string> objects = [];
        int objectCount = responsePdu[6];
        int offset = 7;
        for (int i = 0; i < objectCount; i++)
        {
            byte id = responsePdu[offset++];
            int length = responsePdu[offset++];
            objects[id] = Encoding.ASCII.GetString(responsePdu, offset, length);
            offset += length;
        }

        return objects;
    }

    private sealed class EchoCustomFunctionHandler : IModbusCustomFunctionHandler
    {
        public byte FunctionCode => 0x41;

        public ModbusRtuRequestReadStrategy RtuRequestReadStrategy { get; } = ModbusRtuRequestReadStrategy.FixedLength(2);

        public ModbusCustomFunctionResponse HandleRequest(ModbusCustomFunctionRequest request, IModbusSlaveDataStore dataStore)
        {
            Assert.Equal(0x41, request.FunctionCode);
            Assert.Equal(new byte[] { 0x12, 0x34 }, request.Payload);
            dataStore.SetHoldingRegister(0, 0x1234);
            return ModbusCustomFunctionResponse.Success(FunctionCode, [request.Payload[1], request.Payload[0]]);
        }
    }

    private sealed class BuiltInFunctionHandler : IModbusCustomFunctionHandler
    {
        public byte FunctionCode => 0x03;

        public ModbusRtuRequestReadStrategy RtuRequestReadStrategy { get; } = ModbusRtuRequestReadStrategy.FixedLength(4);

        public ModbusCustomFunctionResponse HandleRequest(ModbusCustomFunctionRequest request, IModbusSlaveDataStore dataStore)
        {
            return ModbusCustomFunctionResponse.Success(FunctionCode, []);
        }
    }
}
