# YModbus Samples

These samples are small, buildable entry points for the current YModbus release scope: TCP, RTU, ASCII, slave simulation, and register conversion.

The sample code is intentionally written in a tutorial style. Each `Program.cs` contains a small public example method with simple English comments, so users can copy the core steps into their own projects.

## TCP Slave

Starts a local TCP slave network on `127.0.0.1:1502` with two Unit IDs.

- Unit `1`: holding registers `0=1234`, `1=5678`.
- Unit `2`: holding registers `0=2222`, `1=3333`.

```powershell
dotnet run --project .\samples\YModbus.Sample.TcpSlave
```

## TCP Client

Reads holding registers from a TCP slave. By default, it connects to the TCP slave sample on `127.0.0.1:1502`, unit `1`.

```powershell
dotnet run --project .\samples\YModbus.Sample.TcpClient
dotnet run --project .\samples\YModbus.Sample.TcpClient -- 127.0.0.1 1502 2 0 2
```

## RTU Client

Reads holding registers through a serial port using Modbus RTU framing. The code also includes a simple write-multiple-registers method that can be copied into an application when writes are needed.

```powershell
dotnet run --project .\samples\YModbus.Sample.RtuClient -- COM3 9600 1 0 4
```

## ASCII Client

Reads holding registers through a serial port using Modbus ASCII framing. The sample uses a common `7E1` serial setting for ASCII mode; change it in code if your device manual requires a different setting.

```powershell
dotnet run --project .\samples\YModbus.Sample.AsciiClient -- COM3 9600 1 0 4
```

## Register Conversion

Shows how to convert typed values to and from Modbus register arrays.

```powershell
dotnet run --project .\samples\YModbus.Sample.RegisterConversion
```
