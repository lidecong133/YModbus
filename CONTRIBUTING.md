# Contributing

Thanks for considering a contribution to YModbus.

## Contribution Requirement

Contributions must be original work based on public Modbus protocol behavior.

Do not copy source code, comments, tests, file structures, error messages, or implementation-specific naming from third-party or legacy Modbus libraries.

## Development Loop

```powershell
dotnet restore .\YModbus.sln
dotnet build .\YModbus.sln --configuration Release
dotnet test .\YModbus.sln --configuration Release
```

## Public API Naming

Before adding public APIs, read `docs/naming-guidelines.md`. API names should describe the Modbus area, operation, address semantics, and asynchronous behavior clearly.

## Tests

Add tests for protocol encoding/decoding, boundary validation, exception responses, and transport-specific frame behavior when changing protocol logic.
