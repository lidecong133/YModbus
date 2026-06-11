# YModbus Function Code Support

This document records the current Modbus function-code scope for the YModbus core libraries.

Hex notation is used for protocol function codes. Some UI text may also show the decimal form used by common Modbus tools, for example `0x16` is decimal `22`.

For protocol framing, address, exception, and quantity rules, see [Modbus protocol reference](protocol-reference.md).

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

## Transport Coverage

The implemented transports are:

- Modbus TCP/IP.
- Modbus RTU.
- Modbus ASCII.

The client API and slave request processor are transport-independent where the Modbus frame shape allows it. TCP uses MBAP framing. RTU uses CRC framing. ASCII uses colon-prefixed ASCII hex frames and LRC validation.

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
