using YModbus.Abstractions;
using YModbus.Protocol;

namespace YModbus.Clients;

/// <summary>
/// Provides typed read helpers that convert one or more Modbus registers to .NET numeric values.
/// </summary>
/// <remarks>
/// These methods are convenience wrappers over <see cref="IModbusClient.ReadHoldingRegistersAsync"/>
/// and <see cref="IModbusClient.ReadInputRegistersAsync"/>. The caller is responsible for choosing
/// byte and word order values that match the target device manual.
/// </remarks>
public static class ModbusClientTypedReadExtensions
{
    /// <summary>
    /// Reads one holding register and converts it to a signed 16-bit integer.
    /// </summary>
    public static async Task<short> ReadHoldingRegisterInt16Async(
        this IModbusClient client,
        ushort address,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadHoldingRegistersAsync(address, 1, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToInt16(registers[0], byteOrder);
    }

    /// <summary>
    /// Reads one holding register and converts it to an unsigned 16-bit integer.
    /// </summary>
    public static async Task<ushort> ReadHoldingRegisterUInt16Async(
        this IModbusClient client,
        ushort address,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadHoldingRegistersAsync(address, 1, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToUInt16(registers[0], byteOrder);
    }

    /// <summary>
    /// Reads two holding registers and converts them to a signed 32-bit integer.
    /// </summary>
    public static async Task<int> ReadHoldingRegisterInt32Async(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadHoldingRegistersAsync(startAddress, 2, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToInt32(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads two holding registers and converts them to an unsigned 32-bit integer.
    /// </summary>
    public static async Task<uint> ReadHoldingRegisterUInt32Async(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadHoldingRegistersAsync(startAddress, 2, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToUInt32(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads four holding registers and converts them to a signed 64-bit integer.
    /// </summary>
    public static async Task<long> ReadHoldingRegisterInt64Async(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadHoldingRegistersAsync(startAddress, 4, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToInt64(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads four holding registers and converts them to an unsigned 64-bit integer.
    /// </summary>
    public static async Task<ulong> ReadHoldingRegisterUInt64Async(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadHoldingRegistersAsync(startAddress, 4, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToUInt64(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads two holding registers and converts them to a 32-bit IEEE 754 floating-point value.
    /// </summary>
    public static async Task<float> ReadHoldingRegisterSingleAsync(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadHoldingRegistersAsync(startAddress, 2, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToSingle(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads four holding registers and converts them to a 64-bit IEEE 754 floating-point value.
    /// </summary>
    public static async Task<double> ReadHoldingRegisterDoubleAsync(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadHoldingRegistersAsync(startAddress, 4, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToDouble(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads one input register and converts it to a signed 16-bit integer.
    /// </summary>
    public static async Task<short> ReadInputRegisterInt16Async(
        this IModbusClient client,
        ushort address,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadInputRegistersAsync(address, 1, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToInt16(registers[0], byteOrder);
    }

    /// <summary>
    /// Reads one input register and converts it to an unsigned 16-bit integer.
    /// </summary>
    public static async Task<ushort> ReadInputRegisterUInt16Async(
        this IModbusClient client,
        ushort address,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadInputRegistersAsync(address, 1, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToUInt16(registers[0], byteOrder);
    }

    /// <summary>
    /// Reads two input registers and converts them to a signed 32-bit integer.
    /// </summary>
    public static async Task<int> ReadInputRegisterInt32Async(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadInputRegistersAsync(startAddress, 2, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToInt32(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads two input registers and converts them to an unsigned 32-bit integer.
    /// </summary>
    public static async Task<uint> ReadInputRegisterUInt32Async(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadInputRegistersAsync(startAddress, 2, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToUInt32(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads four input registers and converts them to a signed 64-bit integer.
    /// </summary>
    public static async Task<long> ReadInputRegisterInt64Async(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadInputRegistersAsync(startAddress, 4, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToInt64(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads four input registers and converts them to an unsigned 64-bit integer.
    /// </summary>
    public static async Task<ulong> ReadInputRegisterUInt64Async(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadInputRegistersAsync(startAddress, 4, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToUInt64(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads two input registers and converts them to a 32-bit IEEE 754 floating-point value.
    /// </summary>
    public static async Task<float> ReadInputRegisterSingleAsync(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadInputRegistersAsync(startAddress, 2, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToSingle(registers, wordOrder, byteOrder);
    }

    /// <summary>
    /// Reads four input registers and converts them to a 64-bit IEEE 754 floating-point value.
    /// </summary>
    public static async Task<double> ReadInputRegisterDoubleAsync(
        this IModbusClient client,
        ushort startAddress,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ushort[] registers = await client.ReadInputRegistersAsync(startAddress, 4, cancellationToken).ConfigureAwait(false);
        return RegisterConverter.ToDouble(registers, wordOrder, byteOrder);
    }
}
