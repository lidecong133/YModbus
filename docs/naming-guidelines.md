# YModbus Naming Guidelines

This document defines naming rules for YModbus. The goal is clear API semantics, stable long-term maintenance, and clean separation between protocol concepts and convenience helpers.

## 1. General Rules

- Use `YModbus` only for assembly, package, root namespace, and repository identity.
- Use `Modbus` for protocol concepts inside the public API.
- Public APIs use PascalCase.
- Private fields use `_camelCase`.
- Local variables and parameters use camelCase.
- Async methods end with `Async`.
- Avoid abbreviations unless they are industry-standard protocol terms such as `Tcp`, `Rtu`, `Ascii`, `Udp`, `Pdu`, `Mbap`, `Crc`, and `Lrc`.
- Prefer names that describe Modbus meaning, not implementation mechanics.

Good:

```csharp
ReadHoldingRegistersAsync(...)
WriteSingleRegisterAsync(...)
ModbusTcpTransport
ModbusRtuFrame
```

Avoid:

```csharp
ReadAsync1(...)
SendData(...)
NetDeviceBase
DoModbus(...)
```

## 2. Namespace Rules

Namespaces should describe responsibility:

```text
YModbus.Abstractions
YModbus.Clients
YModbus.Protocol
YModbus.Protocol.Codecs
YModbus.Protocol.Frames
YModbus.Transports
YModbus.Conversion
YModbus.Diagnostics
YModbus.Serial
```

Rules:

- `YModbus.Protocol` is for protocol constants, request/response models, frame rules, and exceptions.
- `YModbus.Clients` is for user-facing client classes.
- `YModbus.Transports` is for TCP/RTU/ASCII frame transport implementations in the current release scope. Add UDP here only when the UDP feature enters the active roadmap.
- `YModbus.Serial` is a separate package for `SerialPort` integration.
- `YModbus.Conversion` is for typed value conversion such as registers to `float`, `int`, `string`.
- Do not put everything in the root `YModbus` namespace.

## 3. Project and Assembly Names

Use these names unless there is a strong reason to change:

```text
YModbus                Core protocol and client package
YModbus.Serial         SerialPort adapter package
YModbus.Tests          Unit tests
YModbus.IntegrationTests
YModbus.Samples
```

Do not use names that imply inheritance from another library.

## 4. Protocol Naming

Use names from the Modbus protocol where they are clear:

```csharp
ModbusFunctionCode
ModbusExceptionCode
ModbusRequest
ModbusResponse
ModbusLimits
```

Use full Modbus area names:

```csharp
ReadCoilsAsync
ReadDiscreteInputsAsync
ReadHoldingRegistersAsync
ReadInputRegistersAsync
```

Do not shorten these to ambiguous names:

```csharp
ReadInputsAsync       // unclear: discrete inputs or input registers?
ReadRegistersAsync    // unclear: holding or input registers?
ReadBitsAsync         // unclear: coils or discrete inputs?
```

If a lower-level helper must be generic, include the area as a parameter or make it internal:

```csharp
internal static byte[] EncodeAddressAndQuantity(...)
```

## 5. Client API Naming

The client API should answer three questions from the method name:

1. Is this read or write?
2. Which Modbus data area is used?
3. Is it single-value, multiple-value, or typed conversion?

Preferred low-level API:

```csharp
Task<bool[]> ReadCoilsAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);
Task<bool[]> ReadDiscreteInputsAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);
Task<ushort[]> ReadHoldingRegistersAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);
Task<ushort[]> ReadInputRegistersAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);

Task WriteSingleCoilAsync(ushort address, bool value, CancellationToken cancellationToken = default);
Task WriteSingleRegisterAsync(ushort address, ushort value, CancellationToken cancellationToken = default);
Task WriteMultipleCoilsAsync(ushort startAddress, IReadOnlyList<bool> values, CancellationToken cancellationToken = default);
Task WriteMultipleRegistersAsync(ushort startAddress, IReadOnlyList<ushort> values, CancellationToken cancellationToken = default);
```

Typed helper API should include the type name:

```csharp
Task<short> ReadInt16Async(...)
Task<int> ReadInt32Async(...)
Task<float> ReadSingleAsync(...)
Task<double> ReadDoubleAsync(...)
Task<string> ReadStringAsync(...)
```

For typed helpers, the method must also make the backing data area clear through either the class or method name.

Acceptable:

```csharp
holdingRegisters.ReadInt32Async(...)
client.ReadHoldingRegisterInt32Async(...)
```

Avoid:

```csharp
client.ReadInt32Async(...) // unclear whether it reads holding registers, input registers, or something else
```

## 6. Address and Quantity Terms

Use these parameter names consistently:

```csharp
byte unitId
byte slaveId
ushort address
ushort startAddress
ushort quantity
IReadOnlyList<ushort> values
CancellationToken cancellationToken
```

Rules:

- Use `unitId` for Modbus TCP MBAP Unit ID and transport-neutral core objects.
- Use `slaveId` for Modbus RTU/ASCII slave addresses.
- Do not use vague alternatives such as `station`, `stationNumber`, or `deviceAddress`.
- Use `startAddress` for multi-point operations.
- Use `address` for single-point operations.
- Use `quantity` for protocol counts.
- Use `values` for write payloads.
- Do not use `length` for Modbus point counts; reserve `length` for byte/string lengths.

## 7. Transport Naming

Transport classes should include both protocol and responsibility:

```csharp
ModbusTcpTransport
ModbusUdpTransport
ModbusRtuTransport
ModbusAsciiTransport
```

Frame types should be explicit:

```csharp
ModbusTcpFrame
ModbusRtuFrame
ModbusAsciiFrame
MbapHeader
```

Byte channel adapters should name the underlying technology:

```csharp
SerialPortChannel
TcpClientChannel
StreamModbusChannel
```

Avoid vague names:

```csharp
NetTransport
SerialBase
Pipe
DeviceConnection
```

## 8. Codec and Conversion Naming

Protocol codecs encode and decode Modbus frames or payloads:

```csharp
ModbusPduCodec
ModbusTcpFrameCodec
ModbusRtuFrameCodec
ModbusAsciiFrameCodec
```

Typed conversion helpers convert registers to .NET values:

```csharp
RegisterConverter
ModbusByteOrder
WordOrder
StringEncodingOptions
```

Rules:

- Use `Codec` for protocol bytes.
- Use `Converter` for .NET value conversion.
- Do not mix protocol codec and typed conversion in the same class.

## 9. Options Naming

Options classes end with `Options`:

```csharp
ModbusTcpOptions
ModbusRtuOptions
ModbusRetryOptions
ModbusConversionOptions
```

Common option property names:

```csharp
Host
Port
ConnectTimeout
ReadTimeout
WriteTimeout
RetryCount
RetryDelay
UnitId
SlaveId
ByteOrder
WordOrder
```

Use `TimeSpan` for time-based options in public API.

## 10. Exception Naming

Use a small, meaningful exception hierarchy:

```csharp
ModbusProtocolException
ModbusTimeoutException
ModbusTransportException
ModbusCrcException
```

Rules:

- Protocol exception means the remote Modbus response is valid Modbus but represents an error or protocol mismatch.
- Transport exception means the channel failed, timed out, disconnected, or returned incomplete bytes.
- CRC/LRC validation errors should identify the frame validation problem.
- Exception messages should be original to YModbus and should not copy messages from other projects.

## 11. Internal Helper Naming

Internal helpers should be specific and boring:

```csharp
ModbusGuard
BufferWriter
BitPacking
EndianPrimitives
```

Rules:

- Avoid project-personality names.
- Avoid inherited names from reference projects.
- Avoid `Helper` unless the class is truly small and hard to categorize.
- Prefer splitting a large helper into a codec, converter, validator, or options type.

## 12. Test Naming

Test method names should describe behavior:

```csharp
ReadHoldingRegistersAsync_BuildsRequestAndDecodesResponse
ReadCoilsAsync_DecodesPackedBits
WriteSingleRegisterAsync_RequiresEcho
ExceptionResponse_ThrowsProtocolException
```

Use this pattern:

```text
MethodOrScenario_Condition_ExpectedBehavior
```

Test data names should describe protocol meaning:

```csharp
byte[] responsePayload
ushort startAddress
ushort quantity
```

Do not copy test names or expected-message text from other libraries.

## 13. Documentation Naming

Documentation files use kebab-case:

```text
architecture.md
naming-guidelines.md
tcp-transport-design.md
rtu-frame-design.md
```

Document titles use clear topic names:

```markdown
# TCP Transport Design
# RTU Frame Design
# Register Conversion Design
```

## 14. Compatibility Naming

If compatibility APIs are added later, put them behind explicit namespaces or packages:

```text
YModbus.Compatibility
YModbus.LegacyCompatibility
```

Do not pollute the clean core API with compatibility names.

Compatibility methods should clearly say what they accept:

```csharp
ParseLegacyAddress(...)
ReadLegacyAddressAsync(...)
```

## 15. Versioning and Breaking Changes

Names in public API should be treated as stable once released.

Before releasing `1.0.0`:

- Prefer renaming unclear APIs immediately.
- Prefer longer clear names over short ambiguous names.
- Keep internal names flexible.

After releasing `1.0.0`:

- Do not rename public APIs without a major version bump.
- Obsolete old APIs before removal.
- Add replacement guidance in `[Obsolete]` messages.

## 16. Naming Checklist

Before adding a new public API, check:

- Does the name say which Modbus data area it touches?
- Does the name say whether it reads, writes, encodes, decodes, converts, or transports?
- Is `Async` present when returning `Task` or `ValueTask`?
- Are `unitId` / `slaveId`, `address`, `startAddress`, and `quantity` used consistently?
- Is the API free of names copied from third-party or legacy Modbus implementations?
- Could a user understand the method without reading implementation code?

If the answer is no, rename before implementing.
