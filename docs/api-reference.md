# YModbus API Reference

This document summarizes the public API surface of the YModbus core libraries. It is intended as a practical entry point for application developers. For wire-level rules and protocol limits, see [protocol reference](protocol-reference.md) and [function-code support](function-code-support.md).

## Packages

| Package | Main namespaces | Purpose |
| --- | --- | --- |
| `YModbus` | `YModbus.Clients`, `YModbus.Abstractions`, `YModbus.Protocol`, `YModbus.Transports` | Client APIs, transport abstractions, TCP transport, protocol models, retry, typed register conversion. |
| `YModbus.Serial` | `YModbus.Serial` | `SerialPort` adapter and serial client factories for RTU and ASCII. |
| `YModbus.Slave` | `YModbus.Slave` | Slave/server data store, TCP/RTU/ASCII slave servers, multi-slave networks, custom slave handlers. |

## Naming Rule

YModbus uses transport-specific names at public configuration boundaries:

- TCP uses `UnitId`, matching the MBAP Unit ID field.
- RTU and ASCII use `SlaveId`, matching the serial slave address.
- Transport-neutral core types, such as `ModbusRequest`, `ModbusResponse`, and `IModbusMultiUnitClient`, use `UnitId` as the common target identifier before a transport-specific frame is encoded.

## Client Creation

Use `ModbusClientFactory` when the application does not need to assemble transports manually.

### TCP Client

```csharp
await using ModbusClient client =
    await ModbusClientFactory.CreateTcpAsync("127.0.0.1", 502, unitId: 1);

ushort[] values = await client.ReadHoldingRegistersAsync(0, 10);
```

Related APIs:

| API | Description |
| --- | --- |
| `ModbusClientFactory.CreateTcp(...)` | Creates a TCP client over an existing connected `TcpClient`. |
| `ModbusClientFactory.CreateTcpAsync(...)` | Connects to a TCP endpoint and creates a single-target client. |
| `ModbusClientFactory.CreateTcpMultiUnit(...)` | Creates a multi-target TCP client over an existing connected `TcpClient`. |
| `ModbusClientFactory.CreateTcpMultiUnitAsync(...)` | Connects to a TCP endpoint and creates a multi-target TCP client. |

### RTU Client

```csharp
using SerialPort port = new("COM3", 9600, Parity.None, 8, StopBits.One);
port.Open();

await using ModbusClient client =
    ModbusSerialClientFactory.CreateRtu(slaveId: 1, port);

ushort[] values = await client.ReadHoldingRegistersAsync(0, 10);
```

### ASCII Client

```csharp
using SerialPort port = new("COM3", 9600, Parity.Even, 7, StopBits.One);
port.Open();

await using ModbusClient client =
    ModbusSerialClientFactory.CreateAscii(slaveId: 1, port);

bool[] coils = await client.ReadCoilsAsync(0, 16);
```

Related APIs:

| API | Description |
| --- | --- |
| `ModbusSerialClientFactory.CreateRtu(slaveId, serialPort, ...)` | Creates a single-slave RTU client over an existing `SerialPort`. |
| `ModbusSerialClientFactory.CreateAscii(slaveId, serialPort, ...)` | Creates a single-slave ASCII client over an existing `SerialPort`. |
| `ModbusSerialClientFactory.CreateRtuMultiUnit(serialPort, ...)` | Creates a multi-slave RTU client over one serial port. |
| `ModbusSerialClientFactory.CreateAsciiMultiUnit(serialPort, ...)` | Creates a multi-slave ASCII client over one serial port. |
| `SerialPortChannel` | Adapts `System.IO.Ports.SerialPort` to `IModbusByteChannel`. |

## Single-Target Client API

`IModbusClient` and `ModbusClient` target one configured Unit ID or Slave ID.

| Method | Function code |
| --- | --- |
| `ReadCoilsAsync(startAddress, quantity)` | `01` Read Coils |
| `ReadDiscreteInputsAsync(startAddress, quantity)` | `02` Read Discrete Inputs |
| `ReadHoldingRegistersAsync(startAddress, quantity)` | `03` Read Holding Registers |
| `ReadInputRegistersAsync(startAddress, quantity)` | `04` Read Input Registers |
| `WriteSingleCoilAsync(address, value)` | `05` Write Single Coil |
| `WriteSingleRegisterAsync(address, value)` | `06` Write Single Register |
| `ExecuteDiagnosticsAsync(subFunction, data)` | `08` Diagnostics |
| `GetCommunicationEventCounterAsync()` | `0B` Get Communication Event Counter |
| `ReportServerIdAsync()` | `11` Report Server ID |
| `WriteMultipleCoilsAsync(startAddress, values)` | `0F` Write Multiple Coils |
| `WriteMultipleRegistersAsync(startAddress, values)` | `10` Write Multiple Registers |
| `MaskWriteRegisterAsync(address, andMask, orMask)` | `16` Mask Write Register |
| `ReadWriteMultipleRegistersAsync(readStartAddress, readQuantity, writeStartAddress, writeValues)` | `17` Read/Write Multiple Registers |
| `ReadDeviceIdentificationAsync(readCode, objectId)` | `2B/0E` Read Device Identification |
| `ExecuteCustomAsync(functionCode, payload, rtuResponseReadStrategy)` | Custom or vendor-specific function code |

All addresses are zero-based protocol addresses.

## Multi-Target Master API

Use `IModbusMultiUnitClient` or `ModbusMultiUnitClient` when one connection is shared across multiple targets.

```csharp
await using ModbusMultiUnitClient multiUnitClient =
    await ModbusClientFactory.CreateTcpMultiUnitAsync("127.0.0.1", 502);

ushort[] unit1 = await multiUnitClient.ReadHoldingRegistersAsync(1, 0, 10);
ushort[] unit7 = await multiUnitClient.ReadHoldingRegistersAsync(7, 0, 10);
```

For RTU/ASCII, the first argument is the Slave ID:

```csharp
await using ModbusMultiUnitClient multiUnitClient =
    ModbusSerialClientFactory.CreateRtuMultiUnit(port);

ushort[] slave1 = await multiUnitClient.ReadHoldingRegistersAsync(1, 0, 10);
ushort[] slave2 = await multiUnitClient.ReadHoldingRegistersAsync(2, 0, 10);
```

The multi-target method set mirrors `IModbusClient`, with the target identifier as the first parameter.

## Block Read/Write Extensions

The `ModbusClientBlockExtensions` methods split a large operation into protocol-sized requests and combine the result.

```csharp
ushort[] registers = await client.ReadHoldingRegistersInBlocksAsync(0, 1000);
await client.WriteHoldingRegistersInBlocksAsync(0, registers);
```

Available for `IModbusClient` and `IModbusMultiUnitClient`:

| Method | Purpose |
| --- | --- |
| `ReadCoilsInBlocksAsync(...)` | Reads a large coil range. |
| `ReadDiscreteInputsInBlocksAsync(...)` | Reads a large discrete-input range. |
| `ReadHoldingRegistersInBlocksAsync(...)` | Reads a large holding-register range. |
| `ReadInputRegistersInBlocksAsync(...)` | Reads a large input-register range. |
| `WriteCoilsInBlocksAsync(...)` | Writes a large coil range. |
| `WriteHoldingRegistersInBlocksAsync(...)` | Writes a large holding-register range. |

Default block sizes use `ModbusLimits`: 2000 bits per read, 125 registers per read, 1968 coils per write, and 123 registers per write.

## Typed Register Conversion

Use typed read/write extensions when registers represent .NET numeric values.

```csharp
float temperature = await client.ReadHoldingRegisterSingleAsync(
    startAddress: 100,
    wordOrder: ModbusWordOrder.HighWordFirst,
    byteOrder: ModbusByteOrder.BigEndian);

await client.WriteHoldingRegisterInt32Async(120, 123456);
```

Main conversion options:

| Type | Read helpers | Write helpers |
| --- | --- | --- |
| 16-bit integer | `ReadHoldingRegisterInt16Async`, `ReadHoldingRegisterUInt16Async`, input-register variants | `WriteHoldingRegisterInt16Async`, `WriteHoldingRegisterUInt16Async` |
| 32-bit integer | `ReadHoldingRegisterInt32Async`, `ReadHoldingRegisterUInt32Async`, input-register variants | `WriteHoldingRegisterInt32Async`, `WriteHoldingRegisterUInt32Async` |
| 64-bit integer | `ReadHoldingRegisterInt64Async`, `ReadHoldingRegisterUInt64Async`, input-register variants | `WriteHoldingRegisterInt64Async`, `WriteHoldingRegisterUInt64Async` |
| Floating point | `ReadHoldingRegisterSingleAsync`, `ReadHoldingRegisterDoubleAsync`, input-register variants | `WriteHoldingRegisterSingleAsync`, `WriteHoldingRegisterDoubleAsync` |

Low-level conversion is available through `RegisterConverter`.

## Retry Options

Pass `ModbusRetryOptions` to factory methods to retry transient transport failures and selected Modbus exception responses.

```csharp
ModbusRetryOptions retry = new()
{
    RetryCount = 2,
    RetryDelayMilliseconds = 100,
    RetryOnTransportException = true,
    RetryOnServerDeviceBusy = true
};

await using ModbusClient client =
    await ModbusClientFactory.CreateTcpAsync("127.0.0.1", 502, unitId: 1, retryOptions: retry);
```

Retry is opt-in. A `RetryCount` of `0` disables retry behavior.

## Slave Data Store

`IModbusSlaveDataStore` represents the four standard Modbus data areas.

```csharp
ModbusSlaveDataStore store = new(pointCount: 1000);
store.SetHoldingRegister(0, 123);
store.WriteCoils(0, [true, false, true]);
store.DataChanged += (_, args) =>
{
    Console.WriteLine($"{args.Area} {args.StartAddress} {args.Quantity}");
};
```

Data-store APIs:

| API | Description |
| --- | --- |
| `ReadCoils`, `ReadDiscreteInputs` | Reads bit data. |
| `ReadHoldingRegisters`, `ReadInputRegisters` | Reads register data. |
| `GetCoil`, `GetDiscreteInput`, `GetHoldingRegister`, `GetInputRegister` | Reads one point. |
| `SetCoil`, `SetDiscreteInput`, `SetHoldingRegister`, `SetInputRegister` | Writes one point. |
| `WriteCoils`, `WriteHoldingRegisters` | Writes multiple writable points. |
| `MaskWriteHoldingRegister` | Applies function-code `16` mask write behavior. |
| `DataChanged` | Raised when writable data changes. |

## Single-Slave Servers

Single-slave servers own one data store and process one configured identifier.

### TCP Server

```csharp
ModbusTcpSlaveOptions options = new()
{
    ListenAddress = IPAddress.Loopback,
    Port = 502,
    UnitId = 1
};

await using ModbusTcpSlaveServer server = new(options);
server.DataStore.SetHoldingRegister(0, 1234);
await server.StartAsync();
```

### RTU Server

```csharp
using SerialPort port = new("COM3", 9600, Parity.None, 8, StopBits.One);
port.Open();

await using ModbusRtuSlaveServer server = new(
    new SerialPortChannel(port, leaveOpen: true),
    new ModbusRtuSlaveOptions { SlaveId = 1 });

await server.StartAsync();
```

### ASCII Server

```csharp
await using ModbusAsciiSlaveServer server = new(
    new SerialPortChannel(port, leaveOpen: true),
    new ModbusAsciiSlaveOptions { SlaveId = 1 });

await server.StartAsync();
```

Common single-slave server members:

| Member | Description |
| --- | --- |
| `DataStore` | The server data store. |
| `IsRunning` | Indicates whether the server loop is active. |
| `Traffic` | Emits request, response, information, and error events. |
| `StartAsync(...)` | Starts processing requests. |
| `StopAsync()` | Stops processing requests. |
| `DisposeAsync()` | Stops and releases owned resources. |

## Multi-Slave Networks

Use network classes when one listener or byte channel hosts multiple logical slaves.

### TCP Network

```csharp
ModbusTcpSlaveNetworkOptions options = new()
{
    ListenAddress = IPAddress.Loopback,
    Port = 502
};

await using ModbusTcpSlaveNetwork network = new(options);
network.AddSlave(new ModbusSlaveDefinition { UnitId = 1, PointCount = 1000 });
network.AddSlave(new ModbusSlaveDefinition { UnitId = 2, PointCount = 1000 });
await network.StartAsync();
```

### RTU / ASCII Network

```csharp
await using ModbusRtuSlaveNetwork network = new(new SerialPortChannel(port, leaveOpen: true));
network.AddSlave(new ModbusSlaveDefinition { SlaveId = 1, PointCount = 1000 });
network.AddSlave(new ModbusSlaveDefinition { SlaveId = 2, PointCount = 1000 });
await network.StartAsync();
```

Network members:

| Member | TCP | RTU/ASCII | Description |
| --- | --- | --- | --- |
| `AddSlave(definition, dataStore)` | Uses `UnitId` | Uses `SlaveId` | Adds one logical slave. |
| `RemoveSlave(id)` | Unit ID | Slave ID | Removes one logical slave. |
| `TryGetDataStore(id, out dataStore)` | Unit ID | Slave ID | Gets the registered data store. |
| `UnitIds` | Preferred | Compatibility alias | Gets registered TCP Unit IDs or neutral identifiers. |
| `SlaveIds` | Not applicable | Preferred | Gets registered serial Slave IDs. |
| `Traffic` | Yes | Yes | Emits traffic and diagnostic events. |

Serial broadcast writes use `SlaveId` 0 and are processed without a response.

## Custom Function Codes

Client side:

```csharp
ModbusResponse response = await client.ExecuteCustomAsync(
    functionCode: 0x41,
    payload: new byte[] { 0x12, 0x34 },
    rtuResponseReadStrategy: ModbusRtuResponseReadStrategy.FixedLength(2));
```

Slave side:

```csharp
public sealed class MyFunctionHandler : IModbusCustomFunctionHandler
{
    public byte FunctionCode => 0x41;

    public ModbusRtuRequestReadStrategy RtuRequestReadStrategy =>
        ModbusRtuRequestReadStrategy.FixedLength(payloadLength: 2);

    public ModbusCustomFunctionResponse HandleRequest(
        ModbusCustomFunctionRequest request,
        IModbusSlaveDataStore dataStore)
    {
        return ModbusCustomFunctionResponse.Success(FunctionCode, new byte[] { 0x56, 0x78 });
    }
}
```

Register handlers through slave options:

```csharp
ModbusRtuSlaveOptions options = new() { SlaveId = 1 };
options.CustomFunctionHandlers.Add(new MyFunctionHandler());
```

Built-in YModbus function codes cannot be replaced by custom handlers.

RTU custom functions require read strategies because RTU frames do not include an explicit message length:

| API | Direction | Purpose |
| --- | --- | --- |
| `ModbusRtuResponseReadStrategy.FixedLength(payloadLength)` | Client response | Reads a fixed response payload length plus CRC. |
| `ModbusRtuResponseReadStrategy.ByteCountPrefixed()` | Client response | Reads a byte-count-prefixed response. |
| `ModbusRtuRequestReadStrategy.FixedLength(payloadLength)` | Slave request | Reads a fixed request payload length plus CRC. |
| `ModbusRtuRequestReadStrategy.ByteCountPrefixed(headerLengthAfterFunction)` | Slave request | Reads a request whose header ends with a byte-count field. |

## Protocol Helpers

| API | Purpose |
| --- | --- |
| `ModbusLimits` | Protocol limits such as max read/write quantities and max Unit ID / Slave ID. |
| `ModbusAddressRange` | Address-space validation helpers. |
| `ModbusChecksum` | CRC/LRC computation and validation. |
| `MbapHeader` | Modbus TCP MBAP encode/decode helper. |
| `ModbusAsciiFrame` | ASCII frame encode/decode helper. |
| `ModbusRequest`, `ModbusResponse` | Transport-neutral request and response models. |
| `ModbusProtocolException`, `ModbusCrcException`, `ModbusLrcException`, `ModbusTransportException` | Exception types. |

## Traffic Events

Slave servers and networks expose `Traffic` events:

```csharp
server.Traffic += (_, entry) =>
{
    Console.WriteLine($"{entry.Direction}: {entry.Message}");
};
```

`ModbusTrafficDirection` values:

- `Received`
- `Sent`
- `Information`
- `Error`

## Disposal

Client, multi-unit client, server, and network types implement `IAsyncDisposable`. Prefer `await using`:

```csharp
await using ModbusClient client = await ModbusClientFactory.CreateTcpAsync("127.0.0.1", 502);
```

Byte-channel adapters such as `SerialPortChannel` and `TcpClientChannel` can be created with `leaveOpen` when the caller owns the underlying port or socket lifetime.
