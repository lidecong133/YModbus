# YModbus

YModbus is a Modbus protocol library for .NET.

This repository contains only the open-source core libraries, tests, samples, and protocol documentation. Desktop workbench applications are maintained separately and are not part of this Apache-2.0 repository.

## Documentation

Start from the [documentation index](docs/README.md), or jump directly to:

- [API reference](docs/api-reference.md)
- [Protocol reference](docs/protocol-reference.md)
- [Function-code support](docs/function-code-support.md)
- [CLI guide](docs/cli.md)
- [Samples](samples/README.md)
- [Article series](docs/articles)

## Projects

- `src/YModbus` - protocol abstractions, Modbus client and multi-unit client logic, TCP transport, diagnostics, request/response models, custom function requests, block read/write helpers, and register conversion helpers.
- `src/YModbus.Serial` - serial byte-channel adapter support for RTU and ASCII transports.
- `src/YModbus.Slave` - Modbus slave/server data store, request-processing components, and TCP/RTU/ASCII slave network hosts.
- `src/YModbus.Cli` - JSON-first command-line tool for scripts and AI agents.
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

Custom and vendor-specific function codes can be sent by the client API and handled by the slave library without changing the built-in function-code set.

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

## CLI

```powershell
dotnet run --project .\src\YModbus.Cli\YModbus.Cli.csproj -- read-holding-registers --host 127.0.0.1 --port 502 --unit-id 1 --address 0 --quantity 10
dotnet run --project .\src\YModbus.Cli\YModbus.Cli.csproj -- write-single-register --address 0 --value 123
dotnet run --project .\src\YModbus.Cli\YModbus.Cli.csproj -- write-single-register --address 0 --value 123 --confirm
```

CLI commands return JSON. Write commands are dry-run by default and require `--confirm` before they send write requests.

See [CLI guide](docs/cli.md) for command details.

## Custom Function Codes

Use `ModbusClient.ExecuteCustomAsync(...)` when a single-target client needs to send a vendor-specific function code. Use `ModbusMultiUnitClient.ExecuteCustomAsync(...)` when the target identifier changes per request.

For slave/server scenarios, register one or more `IModbusCustomFunctionHandler` instances in the slave options. Built-in function codes remain owned by YModbus and cannot be replaced by custom handlers.

## Multi-Unit Client API

`ModbusMultiUnitClient` is a facade for polling multiple targets over one transport connection. For TCP this identifier is the MBAP Unit ID; for RTU/ASCII it is the Slave ID.

```csharp
await using ModbusMultiUnitClient multiUnitClient = await ModbusClientFactory.CreateTcpMultiUnitAsync("127.0.0.1", 502);
ushort[] unit1 = await multiUnitClient.ReadHoldingRegistersAsync(1, 0, 10);
ushort[] unit7 = await multiUnitClient.ReadHoldingRegistersAsync(7, 0, 10);
```

## Block Read/Write Helpers

Use the `InBlocksAsync` extension methods when an application needs a range larger than one Modbus request can carry. The helper keeps each frame inside the Modbus protocol limit and combines the results for the caller:

```csharp
ushort[] registers = await client.ReadHoldingRegistersInBlocksAsync(0, 1000);
await client.WriteHoldingRegistersInBlocksAsync(0, registers);

ushort[] unit7Registers = await multiUnitClient.ReadHoldingRegistersInBlocksAsync(7, 0, 1000);
```

## Multi-Unit Slave Networks

The slave library can host multiple targets behind one listener or byte channel. TCP networks route by Unit ID; RTU and ASCII networks route by Slave ID:

```csharp
await using ModbusRtuSlaveNetwork network = new(channel);
network.AddSlave(new ModbusSlaveDefinition { SlaveId = 1 });
network.AddSlave(new ModbusSlaveDefinition { SlaveId = 2 });
await network.StartAsync();
```

Use `ModbusTcpSlaveNetwork` for TCP/IP, `ModbusRtuSlaveNetwork` for RTU, and `ModbusAsciiSlaveNetwork` for ASCII.

## License

YModbus core libraries are licensed under the [Apache License, Version 2.0](LICENSE).
