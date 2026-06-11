# YModbus

YModbus is a Modbus protocol library for .NET.

This repository contains only the open-source core libraries, tests, samples, and protocol documentation. Desktop workbench applications are maintained separately and are not part of this Apache-2.0 repository.

## Projects

- `src/YModbus` - protocol abstractions, Modbus client logic, TCP transport, diagnostics, request/response models, and register conversion helpers.
- `src/YModbus.Serial` - serial byte-channel adapter support for RTU and ASCII transports.
- `src/YModbus.Slave` - Modbus slave/server data store and request-processing components.
- `tests/YModbus.Tests` - protocol, transport, conversion, and slave behavior tests.
- `tests/YModbus.IntegrationTests` - integration tests for local client/slave flows.
- `samples` - small buildable examples for TCP, RTU, ASCII, slave, and register conversion usage.

## Supported Transports

- Modbus TCP/IP.
- Modbus RTU.
- Modbus ASCII.

## Supported Function Codes

YModbus currently covers common read/write functions plus selected advanced Modbus functions:

- `01` Read Coils.
- `02` Read Discrete Inputs.
- `03` Read Holding Registers.
- `04` Read Input Registers.
- `05` Write Single Coil.
- `06` Write Single Register.
- `08` Diagnostics.
- `0B` Get Communication Event Counter.
- `0F` Write Multiple Coils.
- `10` Write Multiple Registers.
- `11` Report Server ID.
- `16` Mask Write Register.
- `17` Read/Write Multiple Registers.
- `2B/0E` Read Device Identification.

See [function-code support](docs/function-code-support.md) for the current matrix.

## Build

```powershell
dotnet restore .\YModbus.sln
dotnet build .\YModbus.sln --configuration Release
dotnet test .\YModbus.sln --configuration Release
```

## Pack

```powershell
dotnet pack .\src\YModbus\YModbus.csproj --configuration Release
dotnet pack .\src\YModbus.Serial\YModbus.Serial.csproj --configuration Release
dotnet pack .\src\YModbus.Slave\YModbus.Slave.csproj --configuration Release
```

Packages use the Apache-2.0 license expression.

## Samples

```powershell
dotnet run --project .\samples\YModbus.Sample.TcpSlave
dotnet run --project .\samples\YModbus.Sample.TcpClient -- 127.0.0.1 502 1 0 4
dotnet run --project .\samples\YModbus.Sample.RtuClient -- COM3 9600 1 0 4
dotnet run --project .\samples\YModbus.Sample.AsciiClient -- COM3 9600 1 0 4
dotnet run --project .\samples\YModbus.Sample.RegisterConversion
```

## Documentation

- [Function-code support](docs/function-code-support.md)
- [Protocol reference](docs/protocol-reference.md)
- [Naming guidelines](docs/naming-guidelines.md)
- [Repository boundary](docs/repository-boundary.md)

## License

YModbus core libraries are licensed under the [Apache License, Version 2.0](LICENSE).
