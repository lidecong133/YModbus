# YModbus Samples

These samples are small, buildable entry points for the current YModbus release scope: TCP, RTU, ASCII, slave simulation, and register conversion.

## TCP Slave

Starts a local slave simulator on `127.0.0.1:502`, unit `1`.

```powershell
dotnet run --project .\samples\YModbus.Sample.TcpSlave
```

## TCP Client

Reads holding registers from a TCP slave.

```powershell
dotnet run --project .\samples\YModbus.Sample.TcpClient -- 127.0.0.1 502 1 0 4
```

## RTU Client

Reads holding registers through a serial port using Modbus RTU framing.

```powershell
dotnet run --project .\samples\YModbus.Sample.RtuClient -- COM3 9600 1 0 4
```

## ASCII Client

Reads holding registers through a serial port using Modbus ASCII framing.

```powershell
dotnet run --project .\samples\YModbus.Sample.AsciiClient -- COM3 9600 1 0 4
```

## Register Conversion

Shows how to convert typed values to and from Modbus register arrays.

```powershell
dotnet run --project .\samples\YModbus.Sample.RegisterConversion
```
