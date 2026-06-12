# YModbus Documentation

This directory contains the main documentation for YModbus.

If you are new to the project, start with the API reference and samples, then read the protocol notes when you need to understand addresses, function codes, or frame formats.

## Start Here

| Document | What It Covers |
| --- | --- |
| [API Reference](api-reference.md) | Main client, multi-unit client, transport, slave/server, register conversion, and extension APIs. |
| [Protocol Reference](protocol-reference.md) | Modbus data areas, addresses, frame formats, function codes, limits, and exception responses. |
| [Function Code Support](function-code-support.md) | Supported function codes and the current client/server support matrix. |
| [CLI Guide](cli.md) | Command-line usage, JSON output, read/write commands, and dry-run behavior. |

## Project Guides

| Document | What It Covers |
| --- | --- |
| [Naming Guidelines](naming-guidelines.md) | Naming rules for Unit ID, Slave ID, client/server, and transport-specific terms. |
| [Repository Boundary](repository-boundary.md) | What belongs in this open-source core repository and what is kept outside it. |
| [Samples](../samples/README.md) | Buildable TCP, RTU, ASCII, slave/server, and register conversion examples. |

## Article Series

These articles are written in a more practical, conversational style for industrial-control debugging users.

| Article | Topic |
| --- | --- |
| [01 - Why Build YModbus](articles/01-why-build-ymodbus.md) | Why the project exists and what problems it tries to solve. |
| [02 - Modbus Protocol Basics](articles/02-modbus-protocol-basics.md) | Modbus concepts, RTU/TCP/ASCII, frame formats, function codes, and address areas. |
| [03 - YModbus Quick Start](articles/03-ymodbus-quick-start.md) | How to read and write registers with YModbus. |
| [04 - YModbus Library Features](articles/04-ymodbus-library-features.md) | Main YModbus capabilities and how the library is organized. |

## Common Paths

- Use `YModbus.Clients.ModbusClient` when one client talks to one fixed Unit ID or Slave ID.
- Use `YModbus.Clients.ModbusMultiUnitClient` when one connection needs to access multiple Unit IDs or Slave IDs.
- Use `YModbus.Serial.ModbusSerialClientFactory` for RTU and ASCII over `SerialPort`.
- Use `YModbus.Slave` when you need to simulate Modbus slave/server behavior.
- Use `RegisterConverter` or typed read/write helpers when values span multiple 16-bit registers.
