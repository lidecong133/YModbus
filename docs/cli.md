# YModbus CLI

`YModbus.Cli` provides a JSON-first command-line interface for scripts and AI agents.

## Build

```powershell
dotnet build .\src\YModbus.Cli\YModbus.Cli.csproj --configuration Release
```

Run from source:

```powershell
dotnet run --project .\src\YModbus.Cli\YModbus.Cli.csproj -- read-holding-registers --host 127.0.0.1 --port 502 --unit-id 1 --address 0 --quantity 10
```

## Supported Commands

- `read-coils`
- `read-discrete-inputs`
- `read-holding-registers`
- `read-input-registers`
- `write-single-coil`
- `write-single-register`
- `write-coils`
- `write-registers`
- `scan-units`
- `scan-addresses`
- `custom`

## Common Options

TCP:

```text
--transport tcp
--host 127.0.0.1
--port 502
--unit-id 1
--timeout-ms 5000
```

RTU/ASCII:

```text
--transport rtu
--serial-port COM1
--baud-rate 9600
--data-bits 8
--parity none
--stop-bits one
--slave-id 1
--timeout-ms 5000
```

`--slave-id` is accepted as an alias for `--unit-id`.

## Read Examples

```powershell
ymodbus read-holding-registers --host 127.0.0.1 --port 502 --unit-id 1 --address 0 --quantity 10
ymodbus read-coils --address 0 --quantity 20
```

Register reads return decimal and hex values:

```json
{"success":true,"operation":"read-holding-registers","transport":"tcp","endpoint":"127.0.0.1:502","unitId":1,"address":0,"quantity":2,"values":[1,2],"hexValues":["0x0001","0x0002"]}
```

## Write Safety

Write commands are dry-run by default. Add `--confirm` to perform the write.

Dry-run:

```powershell
ymodbus write-single-register --address 0 --value 123
```

Actual write:

```powershell
ymodbus write-single-register --address 0 --value 123 --confirm
```

Multiple values:

```powershell
ymodbus write-registers --address 0 --values 1,2,0x0003 --confirm
ymodbus write-coils --address 0 --values 1,0,true,false --confirm
```

## Scan Examples

Scan Unit IDs or serial slave IDs:

```powershell
ymodbus scan-units --start-unit-id 1 --end-unit-id 10 --function 03 --address 0 --quantity 1
```

Scan addresses for one Unit ID:

```powershell
ymodbus scan-addresses --unit-id 1 --function 03 --address 0 --end-address 100 --quantity 1
```

## Custom Function

```powershell
ymodbus custom --unit-id 1 --function-code 65 --payload 01-02-03 --response-bytes 2
```

`--response-bytes` is the expected custom response payload length for RTU/ASCII.
TCP responses use MBAP length framing, but the same option is accepted for a consistent command shape.

## AI Agent Notes

- Prefer `--timeout-ms` between `1000` and `5000` for scans.
- Use read commands before write commands.
- Never add `--confirm` unless the user explicitly asked for a real write.
- Treat non-zero process exit codes as failed calls; the output is still JSON.
