# YModbus Function Code Support

This document records the current Modbus function-code scope for the YModbus core libraries.

Hex notation is used for protocol function codes. Some UI text may also show the decimal form used by common Modbus tools, for example `0x16` is decimal `22`.

For public API usage, see [API reference](api-reference.md). For protocol framing, address, exception, and quantity rules, see [Modbus protocol reference](protocol-reference.md).

## Support Matrix

| Function | Name | Client API | Slave library |
| --- | --- | --- | --- |
| `01` | Read Coils | Yes | Yes |
| `02` | Read Discrete Inputs | Yes | Yes |
| `03` | Read Holding Registers | Yes | Yes |
| `04` | Read Input Registers | Yes | Yes |
| `05` | Write Single Coil | Yes | Yes |
| `06` | Write Single Register | Yes | Yes |
| `08` | Diagnostics | Yes | Yes |
| `0B` | Get Communication Event Counter | Yes | Yes |
| `0F` | Write Multiple Coils | Yes | Yes |
| `10` | Write Multiple Registers | Yes | Yes |
| `11` | Report Server ID | Yes | Yes |
| `16` | Mask Write Register | Yes | Yes |
| `17` | Read/Write Multiple Registers | Yes | Yes |
| `2B/0E` | Read Device Identification | Yes | Yes |

Custom and vendor-specific function codes can be sent with `ExecuteCustomAsync(...)` and handled on the slave side with `IModbusCustomFunctionHandler`. Custom handlers cannot replace built-in YModbus function codes.

## Transport Coverage

The implemented transports are:

- Modbus TCP/IP.
- Modbus RTU.
- Modbus ASCII.

The client API and slave request processor are transport-independent where the Modbus frame shape allows it. TCP uses MBAP framing. RTU uses CRC framing. ASCII uses colon-prefixed ASCII hex frames and LRC validation.

Custom function codes work directly over TCP and ASCII. For RTU, the client must provide a `ModbusRtuResponseReadStrategy`, and the slave handler must provide a `ModbusRtuRequestReadStrategy`, because RTU frames do not carry an explicit message length.

The slave library supports both single-slave serial servers and multi-slave serial networks:

- `ModbusRtuSlaveServer` and `ModbusAsciiSlaveServer` process one configured Slave ID.
- `ModbusRtuSlaveNetwork` and `ModbusAsciiSlaveNetwork` host multiple `ModbusSlaveDefinition` instances on one byte channel and route frames by Slave ID.

## Client Shapes

YModbus exposes two client shapes:

- `ModbusClient` targets one configured identifier: TCP Unit ID for TCP, Slave ID for RTU/ASCII.
- `ModbusMultiUnitClient` accepts the target identifier per call and is intended for multi-slave polling over one transport connection.

Naming rule:

- TCP uses `Unit ID`, matching the MBAP field.
- RTU and ASCII use `Slave ID`, matching the serial slave address.
- Transport-neutral core objects may still expose `UnitId` because they represent the common Modbus target identifier before a transport-specific frame is encoded.

## Block Read/Write Helpers

The `InBlocksAsync` extension methods are application-level helpers for large ranges. They do not add new Modbus function codes; they split a large operation into standard function-code requests and combine the result:

- `ReadCoilsInBlocksAsync(...)`
- `ReadDiscreteInputsInBlocksAsync(...)`
- `ReadHoldingRegistersInBlocksAsync(...)`
- `ReadInputRegistersInBlocksAsync(...)`
- `WriteCoilsInBlocksAsync(...)`
- `WriteHoldingRegistersInBlocksAsync(...)`

Both `IModbusClient` and `IModbusMultiUnitClient` are supported. The default block sizes match the relevant Modbus protocol limits.

## Register Conversion

Register conversion is separate from protocol transport. The desktop tools and `RegisterConverter` support:

- 16-bit signed and unsigned values.
- 32-bit signed and unsigned values.
- 64-bit signed and unsigned values.
- IEEE 754 `Single`.
- IEEE 754 `Double`.
- Common byte and word order variants.

For multi-register values, the first address owns the format and the following covered addresses are continuation rows.

## Current Non-Goals

These items are intentionally outside the current release target:

- Modbus UDP.
- File record functions.
- FIFO queue functions.
- Encapsulated interface functions other than `2B/0E` Read Device Identification.
- Multi-session workspace UI.
- Scripted protocol test flows.

Add a new function code only after updating this matrix, the public API documentation, and automated tests for TCP/RTU/ASCII behavior.
