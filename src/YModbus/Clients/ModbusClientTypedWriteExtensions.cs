using YModbus.Abstractions;
using YModbus.Protocol;

namespace YModbus.Clients;

/// <summary>
/// Provides typed write helpers that convert .NET numeric values to Modbus holding registers.
/// </summary>
/// <remarks>
/// These methods are convenience wrappers over <see cref="IModbusClient.WriteSingleRegisterAsync"/>
/// and <see cref="IModbusClient.WriteMultipleRegistersAsync"/>. The caller is responsible for choosing
/// byte and word order values that match the target device manual.
/// </remarks>
public static class ModbusClientTypedWriteExtensions
{
    /// <summary>
    /// Converts a signed 16-bit integer and writes it to one holding register.
    /// </summary>
    public static Task WriteHoldingRegisterInt16Async(
        this IModbusClient client,
        ushort address,
        short value,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        return client.WriteSingleRegisterAsync(address, RegisterConverter.FromInt16(value, byteOrder), cancellationToken);
    }

    /// <summary>
    /// Converts an unsigned 16-bit integer and writes it to one holding register.
    /// </summary>
    public static Task WriteHoldingRegisterUInt16Async(
        this IModbusClient client,
        ushort address,
        ushort value,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        return client.WriteSingleRegisterAsync(address, RegisterConverter.FromUInt16(value, byteOrder), cancellationToken);
    }

    /// <summary>
    /// Converts a signed 32-bit integer and writes it to two holding registers.
    /// </summary>
    public static Task WriteHoldingRegisterInt32Async(
        this IModbusClient client,
        ushort startAddress,
        int value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        return client.WriteMultipleRegistersAsync(startAddress, RegisterConverter.FromInt32(value, wordOrder, byteOrder), cancellationToken);
    }

    /// <summary>
    /// Converts an unsigned 32-bit integer and writes it to two holding registers.
    /// </summary>
    public static Task WriteHoldingRegisterUInt32Async(
        this IModbusClient client,
        ushort startAddress,
        uint value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        return client.WriteMultipleRegistersAsync(startAddress, RegisterConverter.FromUInt32(value, wordOrder, byteOrder), cancellationToken);
    }

    /// <summary>
    /// Converts a signed 64-bit integer and writes it to four holding registers.
    /// </summary>
    public static Task WriteHoldingRegisterInt64Async(
        this IModbusClient client,
        ushort startAddress,
        long value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        return client.WriteMultipleRegistersAsync(startAddress, RegisterConverter.FromInt64(value, wordOrder, byteOrder), cancellationToken);
    }

    /// <summary>
    /// Converts an unsigned 64-bit integer and writes it to four holding registers.
    /// </summary>
    public static Task WriteHoldingRegisterUInt64Async(
        this IModbusClient client,
        ushort startAddress,
        ulong value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        return client.WriteMultipleRegistersAsync(startAddress, RegisterConverter.FromUInt64(value, wordOrder, byteOrder), cancellationToken);
    }

    /// <summary>
    /// Converts a 32-bit IEEE 754 floating-point value and writes it to two holding registers.
    /// </summary>
    public static Task WriteHoldingRegisterSingleAsync(
        this IModbusClient client,
        ushort startAddress,
        float value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        return client.WriteMultipleRegistersAsync(startAddress, RegisterConverter.FromSingle(value, wordOrder, byteOrder), cancellationToken);
    }

    /// <summary>
    /// Converts a 64-bit IEEE 754 floating-point value and writes it to four holding registers.
    /// </summary>
    public static Task WriteHoldingRegisterDoubleAsync(
        this IModbusClient client,
        ushort startAddress,
        double value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        return client.WriteMultipleRegistersAsync(startAddress, RegisterConverter.FromDouble(value, wordOrder, byteOrder), cancellationToken);
    }
}
