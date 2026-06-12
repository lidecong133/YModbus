using System.Globalization;
using System.IO.Ports;
using System.Text.Json;
using System.Text.Json.Serialization;
using YModbus.Abstractions;
using YModbus.Clients;
using YModbus.Protocol;
using YModbus.Serial;
using YModbus.Transports;

namespace YModbus.Cli;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static async Task<int> Main(string[] args)
    {
        if (args.Length == 0 || IsHelpCommand(args[0]))
        {
            Console.WriteLine(GetHelpText());
            return 0;
        }

        try
        {
            string command = args[0].Trim().ToLowerInvariant();
            CliOptions options = CliOptions.Parse(args.Skip(1));
            object result = command switch
            {
                "read-coils" => await ReadBitsAsync(command, options, static (client, unitId, address, quantity, blockSize, token) => client.ReadCoilsInBlocksAsync(unitId, address, quantity, blockSize, token), ModbusLimits.MaxReadBits).ConfigureAwait(false),
                "read-discrete-inputs" => await ReadBitsAsync(command, options, static (client, unitId, address, quantity, blockSize, token) => client.ReadDiscreteInputsInBlocksAsync(unitId, address, quantity, blockSize, token), ModbusLimits.MaxReadBits).ConfigureAwait(false),
                "read-holding-registers" => await ReadRegistersAsync(command, options, static (client, unitId, address, quantity, blockSize, token) => client.ReadHoldingRegistersInBlocksAsync(unitId, address, quantity, blockSize, token), ModbusLimits.MaxReadRegisters).ConfigureAwait(false),
                "read-input-registers" => await ReadRegistersAsync(command, options, static (client, unitId, address, quantity, blockSize, token) => client.ReadInputRegistersInBlocksAsync(unitId, address, quantity, blockSize, token), ModbusLimits.MaxReadRegisters).ConfigureAwait(false),
                "write-single-coil" => await WriteSingleCoilAsync(command, options).ConfigureAwait(false),
                "write-single-register" => await WriteSingleRegisterAsync(command, options).ConfigureAwait(false),
                "write-coils" => await WriteCoilsAsync(command, options).ConfigureAwait(false),
                "write-registers" => await WriteRegistersAsync(command, options).ConfigureAwait(false),
                "scan-units" => await ScanUnitsAsync(command, options).ConfigureAwait(false),
                "scan-addresses" => await ScanAddressesAsync(command, options).ConfigureAwait(false),
                "custom" => await ExecuteCustomAsync(command, options).ConfigureAwait(false),
                _ => throw new CliException($"Unknown command '{command}'. Run 'ymodbus help' for usage.")
            };

            WriteJson(result);
            return 0;
        }
        catch (Exception exception) when (exception is CliException
            or ArgumentException
            or InvalidOperationException
            or IOException
            or TimeoutException
            or OperationCanceledException
            or ModbusProtocolException
            or ModbusTransportException)
        {
            WriteJson(CliResult.Error(exception.Message, exception.GetType().Name));
            return 1;
        }
    }

    private static async Task<object> ReadBitsAsync(
        string operation,
        CliOptions options,
        Func<IModbusMultiUnitClient, byte, ushort, int, int, CancellationToken, Task<bool[]>> readAsync,
        int blockSize)
    {
        ushort address = options.GetAddress();
        int quantity = options.GetQuantity();
        byte unitId = options.GetUnitId();
        ValidateAddressRange(address, quantity);

        using CancellationTokenSource timeout = options.CreateTimeout();
        await using ModbusMultiUnitClient client = await CreateMultiUnitAsync(options, timeout.Token).ConfigureAwait(false);
        bool[] values = await readAsync(client, unitId, address, quantity, blockSize, timeout.Token).ConfigureAwait(false);

        return ReadBitResult.Create(operation, options, unitId, address, quantity, values);
    }

    private static async Task<object> ReadRegistersAsync(
        string operation,
        CliOptions options,
        Func<IModbusMultiUnitClient, byte, ushort, int, int, CancellationToken, Task<ushort[]>> readAsync,
        int blockSize)
    {
        ushort address = options.GetAddress();
        int quantity = options.GetQuantity();
        byte unitId = options.GetUnitId();
        ValidateAddressRange(address, quantity);

        using CancellationTokenSource timeout = options.CreateTimeout();
        await using ModbusMultiUnitClient client = await CreateMultiUnitAsync(options, timeout.Token).ConfigureAwait(false);
        ushort[] values = await readAsync(client, unitId, address, quantity, blockSize, timeout.Token).ConfigureAwait(false);

        return ReadRegisterResult.Create(operation, options, unitId, address, quantity, values);
    }

    private static async Task<object> WriteSingleCoilAsync(string operation, CliOptions options)
    {
        ushort address = options.GetAddress();
        byte unitId = options.GetUnitId();
        bool value = options.GetSingleBoolValue();
        if (!options.Confirm)
        {
            return WritePlanResult.CreateDryRun(operation, options, unitId, address, [value ? "1" : "0"]);
        }

        using CancellationTokenSource timeout = options.CreateTimeout();
        await using ModbusMultiUnitClient client = await CreateMultiUnitAsync(options, timeout.Token).ConfigureAwait(false);
        await client.WriteSingleCoilAsync(unitId, address, value, timeout.Token).ConfigureAwait(false);
        return WritePlanResult.CreateWritten(operation, options, unitId, address, [value ? "1" : "0"]);
    }

    private static async Task<object> WriteSingleRegisterAsync(string operation, CliOptions options)
    {
        ushort address = options.GetAddress();
        byte unitId = options.GetUnitId();
        ushort value = options.GetSingleRegisterValue();
        if (!options.Confirm)
        {
            return WritePlanResult.CreateDryRun(operation, options, unitId, address, [FormatHexWord(value)]);
        }

        using CancellationTokenSource timeout = options.CreateTimeout();
        await using ModbusMultiUnitClient client = await CreateMultiUnitAsync(options, timeout.Token).ConfigureAwait(false);
        await client.WriteSingleRegisterAsync(unitId, address, value, timeout.Token).ConfigureAwait(false);
        return WritePlanResult.CreateWritten(operation, options, unitId, address, [FormatHexWord(value)]);
    }

    private static async Task<object> WriteCoilsAsync(string operation, CliOptions options)
    {
        ushort address = options.GetAddress();
        byte unitId = options.GetUnitId();
        bool[] values = options.GetBoolValues();
        ValidateAddressRange(address, values.Length);
        string[] valueTexts = values.Select(value => value ? "1" : "0").ToArray();
        if (!options.Confirm)
        {
            return WritePlanResult.CreateDryRun(operation, options, unitId, address, valueTexts);
        }

        using CancellationTokenSource timeout = options.CreateTimeout();
        await using ModbusMultiUnitClient client = await CreateMultiUnitAsync(options, timeout.Token).ConfigureAwait(false);
        await client.WriteCoilsInBlocksAsync(unitId, address, values, ModbusLimits.MaxWriteCoils, timeout.Token).ConfigureAwait(false);
        return WritePlanResult.CreateWritten(operation, options, unitId, address, valueTexts);
    }

    private static async Task<object> WriteRegistersAsync(string operation, CliOptions options)
    {
        ushort address = options.GetAddress();
        byte unitId = options.GetUnitId();
        ushort[] values = options.GetRegisterValues();
        ValidateAddressRange(address, values.Length);
        string[] valueTexts = values.Select(FormatHexWord).ToArray();
        if (!options.Confirm)
        {
            return WritePlanResult.CreateDryRun(operation, options, unitId, address, valueTexts);
        }

        using CancellationTokenSource timeout = options.CreateTimeout();
        await using ModbusMultiUnitClient client = await CreateMultiUnitAsync(options, timeout.Token).ConfigureAwait(false);
        await client.WriteHoldingRegistersInBlocksAsync(unitId, address, values, ModbusLimits.MaxWriteRegisters, timeout.Token).ConfigureAwait(false);
        return WritePlanResult.CreateWritten(operation, options, unitId, address, valueTexts);
    }

    private static async Task<object> ScanUnitsAsync(string operation, CliOptions options)
    {
        byte startUnitId = options.GetByte("start-unit-id", options.GetUnitId());
        byte endUnitId = options.GetByte("end-unit-id", startUnitId);
        if (options.TryGetRaw("start-slave-id", out string? startSlaveId) && startSlaveId is not null)
        {
            startUnitId = ParseByte(startSlaveId, "start-slave-id");
        }

        if (options.TryGetRaw("end-slave-id", out string? endSlaveId) && endSlaveId is not null)
        {
            endUnitId = ParseByte(endSlaveId, "end-slave-id");
        }

        if (startUnitId > endUnitId)
        {
            throw new CliException("The start unit id must be less than or equal to the end unit id.");
        }

        ushort address = options.GetAddress(defaultValue: 0);
        int quantity = options.GetQuantity(defaultValue: 1);
        ModbusFunctionCode functionCode = options.GetReadFunctionCode();
        ValidateAddressRange(address, quantity);

        List<ScanItemResult> results = [];
        using CancellationTokenSource timeout = options.CreateTimeout();
        await using ModbusMultiUnitClient client = await CreateMultiUnitAsync(options, timeout.Token).ConfigureAwait(false);

        for (int unitId = startUnitId; unitId <= endUnitId; unitId++)
        {
            results.Add(await ProbeAsync(client, (byte)unitId, functionCode, address, quantity, options).ConfigureAwait(false));
        }

        return new ScanResult(true, operation, options.Transport, options.EndpointText, startUnitId, endUnitId, address, quantity, functionCode.ToString(), results);
    }

    private static async Task<object> ScanAddressesAsync(string operation, CliOptions options)
    {
        byte unitId = options.GetUnitId();
        ushort startAddress = options.GetAddress(defaultValue: 0);
        ushort endAddress = options.GetUShort("end-address", startAddress);
        if (startAddress > endAddress)
        {
            throw new CliException("The start address must be less than or equal to the end address.");
        }

        int quantity = options.GetQuantity(defaultValue: 1);
        ModbusFunctionCode functionCode = options.GetReadFunctionCode();
        ValidateAddressRange(endAddress, quantity);

        List<ScanItemResult> results = [];
        using CancellationTokenSource timeout = options.CreateTimeout();
        await using ModbusMultiUnitClient client = await CreateMultiUnitAsync(options, timeout.Token).ConfigureAwait(false);

        for (int address = startAddress; address <= endAddress; address++)
        {
            results.Add(await ProbeAsync(client, unitId, functionCode, (ushort)address, quantity, options).ConfigureAwait(false));
        }

        return new AddressScanResult(true, operation, options.Transport, options.EndpointText, unitId, startAddress, endAddress, quantity, functionCode.ToString(), results);
    }

    private static async Task<object> ExecuteCustomAsync(string operation, CliOptions options)
    {
        byte unitId = options.GetUnitId();
        byte functionCode = options.GetByte("function-code");
        byte[] payload = options.GetPayload();
        int responseBytes = options.GetInt("response-bytes", 0);
        if (functionCode == 0 || functionCode > 0x7F)
        {
            throw new CliException("The custom function code must be in range 1..127.");
        }

        using CancellationTokenSource timeout = options.CreateTimeout();
        await using ModbusMultiUnitClient client = await CreateMultiUnitAsync(options, timeout.Token).ConfigureAwait(false);
        ModbusResponse response = await client.ExecuteCustomAsync(
            unitId,
            functionCode,
            payload,
            ModbusRtuResponseReadStrategy.FixedLength(responseBytes),
            timeout.Token).ConfigureAwait(false);

        return CustomResult.Create(operation, options, unitId, functionCode, payload, response);
    }

    private static async Task<ScanItemResult> ProbeAsync(
        IModbusMultiUnitClient client,
        byte unitId,
        ModbusFunctionCode functionCode,
        ushort address,
        int quantity,
        CliOptions options)
    {
        try
        {
            using CancellationTokenSource timeout = options.CreateTimeout();
            string summary = functionCode switch
            {
                ModbusFunctionCode.ReadCoils => FormatBoolPreview(await client.ReadCoilsInBlocksAsync(unitId, address, quantity, ModbusLimits.MaxReadBits, timeout.Token).ConfigureAwait(false)),
                ModbusFunctionCode.ReadDiscreteInputs => FormatBoolPreview(await client.ReadDiscreteInputsInBlocksAsync(unitId, address, quantity, ModbusLimits.MaxReadBits, timeout.Token).ConfigureAwait(false)),
                ModbusFunctionCode.ReadHoldingRegisters => FormatRegisterPreview(await client.ReadHoldingRegistersInBlocksAsync(unitId, address, quantity, ModbusLimits.MaxReadRegisters, timeout.Token).ConfigureAwait(false)),
                ModbusFunctionCode.ReadInputRegisters => FormatRegisterPreview(await client.ReadInputRegistersInBlocksAsync(unitId, address, quantity, ModbusLimits.MaxReadRegisters, timeout.Token).ConfigureAwait(false)),
                _ => throw new CliException("Only read function codes are supported for scanning.")
            };

            return new ScanItemResult(unitId, address, true, "ok", summary);
        }
        catch (Exception exception) when (exception is IOException
            or TimeoutException
            or OperationCanceledException
            or ModbusProtocolException
            or ModbusTransportException)
        {
            return new ScanItemResult(unitId, address, false, exception.GetType().Name, exception.Message);
        }
    }

    private static async Task<ModbusMultiUnitClient> CreateMultiUnitAsync(CliOptions options, CancellationToken cancellationToken)
    {
        ModbusRetryOptions? retryOptions = options.CreateRetryOptions();
        return options.Transport switch
        {
            "tcp" => await ModbusClientFactory.CreateTcpMultiUnitAsync(
                options.Host,
                options.Port,
                retryOptions,
                options.TimeoutMilliseconds,
                options.TimeoutMilliseconds,
                cancellationToken).ConfigureAwait(false),
            "rtu" => CreateSerialMultiUnit(options, retryOptions, ascii: false),
            "ascii" => CreateSerialMultiUnit(options, retryOptions, ascii: true),
            _ => throw new CliException("Transport must be tcp, rtu, or ascii.")
        };
    }

    private static ModbusMultiUnitClient CreateSerialMultiUnit(CliOptions options, ModbusRetryOptions? retryOptions, bool ascii)
    {
        SerialPort serialPort = new(options.SerialPortName, options.BaudRate, options.Parity, options.DataBits, options.StopBits)
        {
            ReadTimeout = options.TimeoutMilliseconds,
            WriteTimeout = options.TimeoutMilliseconds
        };

        try
        {
            serialPort.Open();
            return ascii
                ? ModbusSerialClientFactory.CreateAsciiMultiUnit(serialPort, retryOptions)
                : ModbusSerialClientFactory.CreateRtuMultiUnit(serialPort, retryOptions);
        }
        catch
        {
            serialPort.Dispose();
            throw;
        }
    }

    private static void ValidateAddressRange(ushort address, int quantity)
    {
        if (!ModbusAddressRange.Contains(address, quantity))
        {
            throw new CliException($"Address range is outside Modbus address space. address={address}, quantity={quantity}.");
        }
    }

    private static string FormatBoolPreview(IReadOnlyList<bool> values)
    {
        return string.Join(",", values.Take(16).Select(value => value ? "1" : "0")) + (values.Count > 16 ? ",..." : string.Empty);
    }

    private static string FormatRegisterPreview(IReadOnlyList<ushort> values)
    {
        return string.Join(",", values.Take(8).Select(FormatHexWord)) + (values.Count > 8 ? ",..." : string.Empty);
    }

    private static string FormatHexWord(ushort value)
    {
        return "0x" + value.ToString("X4", CultureInfo.InvariantCulture);
    }

    private static string FormatHexBytes(IReadOnlyList<byte> values)
    {
        return values.Count == 0
            ? string.Empty
            : string.Join(" ", values.Select(value => value.ToString("X2", CultureInfo.InvariantCulture)));
    }

    private static bool IsHelpCommand(string command)
    {
        return command is "-h" or "--help" or "help" or "/?";
    }

    private static void WriteJson(object value)
    {
        Console.WriteLine(JsonSerializer.Serialize(value, JsonOptions));
    }

    internal static byte ParseByte(string text, string optionName)
    {
        if (TryParseInteger(text, out int value) && value is >= 0 and <= ModbusLimits.MaxUnitId)
        {
            return (byte)value;
        }

        throw new CliException($"Option --{optionName} must be in range 0..{ModbusLimits.MaxUnitId}.");
    }

    internal static ushort ParseUShort(string text, string optionName)
    {
        if (TryParseInteger(text, out int value) && value is >= 0 and <= ushort.MaxValue)
        {
            return (ushort)value;
        }

        throw new CliException($"Option --{optionName} must be in range 0..65535.");
    }

    internal static int ParsePositiveInt(string text, string optionName)
    {
        if (TryParseInteger(text, out int value) && value >= 1)
        {
            return value;
        }

        throw new CliException($"Option --{optionName} must be a positive integer.");
    }

    internal static int ParseNonNegativeInt(string text, string optionName)
    {
        if (TryParseInteger(text, out int value) && value >= 0)
        {
            return value;
        }

        throw new CliException($"Option --{optionName} must be zero or a positive integer.");
    }

    private static bool TryParseInteger(string text, out int value)
    {
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            return int.TryParse(text[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }

        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static string GetHelpText()
    {
        return """
YModbus CLI

Usage:
  ymodbus <command> [options]

Commands:
  read-coils
  read-discrete-inputs
  read-holding-registers
  read-input-registers
  write-single-coil
  write-single-register
  write-coils
  write-registers
  scan-units
  scan-addresses
  custom

Common TCP options:
  --transport tcp|rtu|ascii     Default: tcp
  --host 127.0.0.1              TCP host. Default: 127.0.0.1
  --port 502                    TCP port. Default: 502
  --unit-id 1                   TCP Unit ID. Alias: --slave-id
  --timeout-ms 5000             Per command/request timeout.

Serial options:
  --serial-port COM1
  --baud-rate 9600
  --data-bits 8
  --parity none|odd|even|mark|space
  --stop-bits one|two|one-point-five

Read examples:
  ymodbus read-holding-registers --host 127.0.0.1 --port 502 --unit-id 1 --address 0 --quantity 10
  ymodbus read-coils --address 0 --quantity 20

Write examples:
  ymodbus write-single-register --address 0 --value 123
  ymodbus write-single-register --address 0 --value 123 --confirm
  ymodbus write-registers --address 0 --values 1,2,0x0003 --confirm

Scan examples:
  ymodbus scan-units --start-unit-id 1 --end-unit-id 10 --function 03 --address 0 --quantity 1
  ymodbus scan-addresses --unit-id 1 --function 03 --address 0 --end-address 100 --quantity 1

Custom function example:
  ymodbus custom --unit-id 1 --function-code 65 --payload 01-02-03 --response-bytes 2

All successful and failed command executions return JSON.
Write commands are dry-run by default. Add --confirm to perform the write.
""";
    }
}

internal sealed class CliOptions
{
    private readonly Dictionary<string, string> _values;

    private CliOptions(Dictionary<string, string> values)
    {
        _values = values;
        Transport = GetString("transport", "tcp").ToLowerInvariant();
        Host = GetString("host", "127.0.0.1");
        Port = GetInt("port", 502);
        SerialPortName = GetString("serial-port", "COM1");
        BaudRate = GetInt("baud-rate", 9600);
        DataBits = GetInt("data-bits", 8);
        Parity = ParseEnum(GetString("parity", "none"), Parity.None);
        StopBits = ParseStopBits(GetString("stop-bits", "one"));
        TimeoutMilliseconds = GetInt("timeout-ms", 5000);
        RetryCount = GetInt("retry-count", 0);
        RetryDelayMilliseconds = GetInt("retry-delay-ms", 100);
        Confirm = GetBool("confirm", false);

        if (TimeoutMilliseconds < 1)
        {
            throw new CliException("Option --timeout-ms must be a positive integer.");
        }

        if (Port is < 0 or > 65535)
        {
            throw new CliException("Option --port must be in range 0..65535.");
        }
    }

    public string Transport { get; }

    public string Host { get; }

    public int Port { get; }

    public string SerialPortName { get; }

    public int BaudRate { get; }

    public int DataBits { get; }

    public Parity Parity { get; }

    public StopBits StopBits { get; }

    public int TimeoutMilliseconds { get; }

    public int RetryCount { get; }

    public int RetryDelayMilliseconds { get; }

    public bool Confirm { get; }

    public string EndpointText => Transport == "tcp"
        ? $"{Host}:{Port.ToString(CultureInfo.InvariantCulture)}"
        : $"{SerialPortName},{BaudRate.ToString(CultureInfo.InvariantCulture)},{Parity},{DataBits.ToString(CultureInfo.InvariantCulture)},{StopBits}";

    public static CliOptions Parse(IEnumerable<string> args)
    {
        Dictionary<string, string> values = new(StringComparer.OrdinalIgnoreCase);
        string? pendingOption = null;

        foreach (string arg in args)
        {
            if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                if (pendingOption is not null)
                {
                    values[pendingOption] = "true";
                }

                string option = arg[2..];
                int equalsIndex = option.IndexOf('=');
                if (equalsIndex >= 0)
                {
                    values[NormalizeName(option[..equalsIndex])] = option[(equalsIndex + 1)..];
                    pendingOption = null;
                }
                else
                {
                    pendingOption = NormalizeName(option);
                }

                continue;
            }

            if (pendingOption is null)
            {
                throw new CliException($"Unexpected argument '{arg}'. Options must use --name value.");
            }

            values[pendingOption] = arg;
            pendingOption = null;
        }

        if (pendingOption is not null)
        {
            values[pendingOption] = "true";
        }

        return new CliOptions(values);
    }

    public bool TryGetRaw(string name, out string? value)
    {
        return _values.TryGetValue(NormalizeName(name), out value);
    }

    public string GetString(string name, string defaultValue)
    {
        return _values.TryGetValue(NormalizeName(name), out string? value) ? value : defaultValue;
    }

    public int GetInt(string name, int defaultValue)
    {
        return _values.TryGetValue(NormalizeName(name), out string? value)
            ? ParseNonNegativeInt(value, name)
            : defaultValue;
    }

    public byte GetByte(string name)
    {
        if (!_values.TryGetValue(NormalizeName(name), out string? value))
        {
            throw new CliException($"Missing required option --{name}.");
        }

        return ParseByte(value, name);
    }

    public byte GetByte(string name, byte defaultValue)
    {
        return _values.TryGetValue(NormalizeName(name), out string? value)
            ? ParseByte(value, name)
            : defaultValue;
    }

    public ushort GetUShort(string name, ushort defaultValue)
    {
        return _values.TryGetValue(NormalizeName(name), out string? value)
            ? ParseUShort(value, name)
            : defaultValue;
    }

    public ushort GetAddress(ushort defaultValue)
    {
        return GetUShort("address", defaultValue);
    }

    public ushort GetAddress()
    {
        if (!_values.TryGetValue("address", out string? value))
        {
            throw new CliException("Missing required option --address.");
        }

        return ParseUShort(value, "address");
    }

    public int GetQuantity(int defaultValue)
    {
        return _values.TryGetValue("quantity", out string? value)
            ? ParsePositiveInt(value, "quantity")
            : defaultValue;
    }

    public int GetQuantity()
    {
        if (!_values.TryGetValue("quantity", out string? value))
        {
            throw new CliException("Missing required option --quantity.");
        }

        return ParsePositiveInt(value, "quantity");
    }

    public byte GetUnitId()
    {
        if (_values.TryGetValue("unit-id", out string? unitValue))
        {
            return ParseByte(unitValue, "unit-id");
        }

        if (_values.TryGetValue("slave-id", out string? slaveValue))
        {
            return ParseByte(slaveValue, "slave-id");
        }

        return 1;
    }

    public bool GetSingleBoolValue()
    {
        string[] values = GetValueTokens("value");
        if (values.Length != 1 || !TryParseBool(values[0], out bool value))
        {
            throw new CliException("Option --value must be one coil value: 1, 0, true, false, on, or off.");
        }

        return value;
    }

    public ushort GetSingleRegisterValue()
    {
        string[] values = GetValueTokens("value");
        if (values.Length != 1 || !TryParseRegister(values[0], out ushort value))
        {
            throw new CliException("Option --value must be one 16-bit register value. Decimal and 0x-prefixed hex are supported.");
        }

        return value;
    }

    public bool[] GetBoolValues()
    {
        string[] tokens = GetValueTokens("values");
        if (tokens.Length == 0)
        {
            throw new CliException("Option --values must contain at least one coil value.");
        }

        bool[] values = new bool[tokens.Length];
        for (int i = 0; i < tokens.Length; i++)
        {
            if (!TryParseBool(tokens[i], out values[i]))
            {
                throw new CliException("Option --values contains an invalid coil value. Use 1, 0, true, false, on, or off.");
            }
        }

        return values;
    }

    public ushort[] GetRegisterValues()
    {
        string[] tokens = GetValueTokens("values");
        if (tokens.Length == 0)
        {
            throw new CliException("Option --values must contain at least one register value.");
        }

        ushort[] values = new ushort[tokens.Length];
        for (int i = 0; i < tokens.Length; i++)
        {
            if (!TryParseRegister(tokens[i], out values[i]))
            {
                throw new CliException("Option --values contains an invalid register value. Decimal and 0x-prefixed hex are supported.");
            }
        }

        return values;
    }

    public byte[] GetPayload()
    {
        if (!_values.TryGetValue("payload", out string? payload) || string.IsNullOrWhiteSpace(payload))
        {
            return [];
        }

        string normalized = payload.Replace("0x", string.Empty, StringComparison.OrdinalIgnoreCase);
        string[] tokens = normalized.Split([',', ';', '-', '_', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length == 1 && tokens[0].Length > 2)
        {
            string compact = tokens[0];
            if (compact.Length % 2 != 0)
            {
                throw new CliException("Option --payload must contain complete hex bytes.");
            }

            tokens = Enumerable.Range(0, compact.Length / 2)
                .Select(index => compact.Substring(index * 2, 2))
                .ToArray();
        }

        byte[] bytes = new byte[tokens.Length];
        for (int i = 0; i < tokens.Length; i++)
        {
            if (!byte.TryParse(tokens[i], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out bytes[i]))
            {
                throw new CliException("Option --payload must be hex bytes, for example 01-02-FF.");
            }
        }

        return bytes;
    }

    public ModbusFunctionCode GetReadFunctionCode()
    {
        string text = GetString("function", "03");
        byte functionCode = ParseByte(text, "function");
        return functionCode switch
        {
            1 => ModbusFunctionCode.ReadCoils,
            2 => ModbusFunctionCode.ReadDiscreteInputs,
            3 => ModbusFunctionCode.ReadHoldingRegisters,
            4 => ModbusFunctionCode.ReadInputRegisters,
            _ => throw new CliException("Option --function must be one of 01, 02, 03, or 04 for scan commands.")
        };
    }

    public CancellationTokenSource CreateTimeout()
    {
        return new CancellationTokenSource(TimeSpan.FromMilliseconds(TimeoutMilliseconds));
    }

    public ModbusRetryOptions? CreateRetryOptions()
    {
        if (RetryCount == 0)
        {
            return null;
        }

        return new ModbusRetryOptions
        {
            RetryCount = RetryCount,
            RetryDelayMilliseconds = RetryDelayMilliseconds
        };
    }

    private string[] GetValueTokens(string optionName)
    {
        if (!_values.TryGetValue(optionName, out string? value))
        {
            throw new CliException($"Missing required option --{optionName}.");
        }

        return value.Split([',', ';', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private bool GetBool(string name, bool defaultValue)
    {
        if (!_values.TryGetValue(NormalizeName(name), out string? value))
        {
            return defaultValue;
        }

        if (TryParseBool(value, out bool result))
        {
            return result;
        }

        throw new CliException($"Option --{name} must be true or false.");
    }

    private static string NormalizeName(string name)
    {
        return name.Trim().ToLowerInvariant();
    }

    private static bool TryParseBool(string text, out bool value)
    {
        if (text.Equals("true", StringComparison.OrdinalIgnoreCase)
            || text.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || text.Equals("on", StringComparison.OrdinalIgnoreCase)
            || text == "1")
        {
            value = true;
            return true;
        }

        if (text.Equals("false", StringComparison.OrdinalIgnoreCase)
            || text.Equals("no", StringComparison.OrdinalIgnoreCase)
            || text.Equals("off", StringComparison.OrdinalIgnoreCase)
            || text == "0")
        {
            value = false;
            return true;
        }

        value = false;
        return false;
    }

    private static bool TryParseRegister(string text, out ushort value)
    {
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            return ushort.TryParse(text[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }

        if (short.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out short signedValue))
        {
            value = unchecked((ushort)signedValue);
            return true;
        }

        return ushort.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static TEnum ParseEnum<TEnum>(string text, TEnum defaultValue)
        where TEnum : struct
    {
        return string.IsNullOrWhiteSpace(text)
            ? defaultValue
            : Enum.Parse<TEnum>(text, ignoreCase: true);
    }

    private static StopBits ParseStopBits(string text)
    {
        return text.Trim().ToLowerInvariant() switch
        {
            "one" or "1" => StopBits.One,
            "two" or "2" => StopBits.Two,
            "one-point-five" or "1.5" => StopBits.OnePointFive,
            _ => throw new CliException("Option --stop-bits must be one, two, or one-point-five.")
        };
    }

    private static byte ParseByte(string text, string optionName)
    {
        return Program.ParseByte(text, optionName);
    }

    private static ushort ParseUShort(string text, string optionName)
    {
        return Program.ParseUShort(text, optionName);
    }

    private static int ParsePositiveInt(string text, string optionName)
    {
        return Program.ParsePositiveInt(text, optionName);
    }

    private static int ParseNonNegativeInt(string text, string optionName)
    {
        return Program.ParseNonNegativeInt(text, optionName);
    }
}

internal sealed record CliResult(bool Success, string ErrorType, string Message)
{
    public static CliResult Error(string message, string errorType)
    {
        return new CliResult(false, errorType, message);
    }
}

internal sealed record ReadBitResult(
    bool Success,
    string Operation,
    string Transport,
    string Endpoint,
    byte UnitId,
    ushort Address,
    int Quantity,
    bool[] Values)
{
    public static ReadBitResult Create(string operation, CliOptions options, byte unitId, ushort address, int quantity, bool[] values)
    {
        return new ReadBitResult(true, operation, options.Transport, options.EndpointText, unitId, address, quantity, values);
    }
}

internal sealed record ReadRegisterResult(
    bool Success,
    string Operation,
    string Transport,
    string Endpoint,
    byte UnitId,
    ushort Address,
    int Quantity,
    ushort[] Values,
    string[] HexValues)
{
    public static ReadRegisterResult Create(string operation, CliOptions options, byte unitId, ushort address, int quantity, ushort[] values)
    {
        return new ReadRegisterResult(
            true,
            operation,
            options.Transport,
            options.EndpointText,
            unitId,
            address,
            quantity,
            values,
            values.Select(ProgramFormat.HexWord).ToArray());
    }
}

internal sealed record WritePlanResult(
    bool Success,
    bool DryRun,
    string Operation,
    string Transport,
    string Endpoint,
    byte UnitId,
    ushort Address,
    string[] Values,
    string Message)
{
    public static WritePlanResult CreateDryRun(string operation, CliOptions options, byte unitId, ushort address, string[] values)
    {
        return new WritePlanResult(true, true, operation, options.Transport, options.EndpointText, unitId, address, values, "Write skipped. Add --confirm to perform the write.");
    }

    public static WritePlanResult CreateWritten(string operation, CliOptions options, byte unitId, ushort address, string[] values)
    {
        return new WritePlanResult(true, false, operation, options.Transport, options.EndpointText, unitId, address, values, "Write completed.");
    }
}

internal sealed record ScanResult(
    bool Success,
    string Operation,
    string Transport,
    string Endpoint,
    byte StartUnitId,
    byte EndUnitId,
    ushort Address,
    int Quantity,
    string Function,
    IReadOnlyList<ScanItemResult> Results);

internal sealed record AddressScanResult(
    bool Success,
    string Operation,
    string Transport,
    string Endpoint,
    byte UnitId,
    ushort StartAddress,
    ushort EndAddress,
    int Quantity,
    string Function,
    IReadOnlyList<ScanItemResult> Results);

internal sealed record ScanItemResult(byte UnitId, ushort Address, bool Found, string Status, string Summary);

internal sealed record CustomResult(
    bool Success,
    string Operation,
    string Transport,
    string Endpoint,
    byte UnitId,
    byte FunctionCode,
    string FunctionCodeHex,
    string RequestPayload,
    bool IsException,
    string? ExceptionCode,
    string ResponsePayload)
{
    public static CustomResult Create(string operation, CliOptions options, byte unitId, byte functionCode, byte[] requestPayload, ModbusResponse response)
    {
        return new CustomResult(
            true,
            operation,
            options.Transport,
            options.EndpointText,
            unitId,
            functionCode,
            "0x" + functionCode.ToString("X2", CultureInfo.InvariantCulture),
            ProgramFormat.HexBytes(requestPayload),
            response.IsException,
            response.ExceptionCode?.ToString(),
            ProgramFormat.HexBytes(response.Payload));
    }
}

internal static class ProgramFormat
{
    public static string HexWord(ushort value)
    {
        return "0x" + value.ToString("X4", CultureInfo.InvariantCulture);
    }

    public static string HexBytes(IReadOnlyList<byte> values)
    {
        return values.Count == 0
            ? string.Empty
            : string.Join(" ", values.Select(value => value.ToString("X2", CultureInfo.InvariantCulture)));
    }
}

internal sealed class CliException : Exception
{
    public CliException(string message)
        : base(message)
    {
    }
}
