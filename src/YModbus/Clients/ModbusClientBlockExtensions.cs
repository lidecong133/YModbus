using YModbus.Abstractions;
using YModbus.Protocol;

namespace YModbus.Clients;

/// <summary>
/// Provides block-based helpers for reading and writing Modbus ranges larger than one protocol frame.
/// </summary>
public static class ModbusClientBlockExtensions
{
    /// <summary>
    /// Reads coil values in protocol-sized blocks and returns one combined result.
    /// </summary>
    public static async Task<bool[]> ReadCoilsInBlocksAsync(
        this IModbusClient client,
        ushort startAddress,
        int quantity,
        int blockSize = ModbusLimits.MaxReadBits,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ValidateBlockRead(startAddress, quantity, blockSize, ModbusLimits.MaxReadBits);
        return await ReadBitsInBlocksAsync(client.ReadCoilsAsync, startAddress, quantity, blockSize, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads discrete input values in protocol-sized blocks and returns one combined result.
    /// </summary>
    public static async Task<bool[]> ReadDiscreteInputsInBlocksAsync(
        this IModbusClient client,
        ushort startAddress,
        int quantity,
        int blockSize = ModbusLimits.MaxReadBits,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ValidateBlockRead(startAddress, quantity, blockSize, ModbusLimits.MaxReadBits);
        return await ReadBitsInBlocksAsync(client.ReadDiscreteInputsAsync, startAddress, quantity, blockSize, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads holding register values in protocol-sized blocks and returns one combined result.
    /// </summary>
    public static async Task<ushort[]> ReadHoldingRegistersInBlocksAsync(
        this IModbusClient client,
        ushort startAddress,
        int quantity,
        int blockSize = ModbusLimits.MaxReadRegisters,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ValidateBlockRead(startAddress, quantity, blockSize, ModbusLimits.MaxReadRegisters);
        return await ReadRegistersInBlocksAsync(client.ReadHoldingRegistersAsync, startAddress, quantity, blockSize, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads input register values in protocol-sized blocks and returns one combined result.
    /// </summary>
    public static async Task<ushort[]> ReadInputRegistersInBlocksAsync(
        this IModbusClient client,
        ushort startAddress,
        int quantity,
        int blockSize = ModbusLimits.MaxReadRegisters,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ValidateBlockRead(startAddress, quantity, blockSize, ModbusLimits.MaxReadRegisters);
        return await ReadRegistersInBlocksAsync(client.ReadInputRegistersAsync, startAddress, quantity, blockSize, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Writes coil values in protocol-sized blocks.
    /// </summary>
    public static async Task WriteCoilsInBlocksAsync(
        this IModbusClient client,
        ushort startAddress,
        IReadOnlyList<bool> values,
        int blockSize = ModbusLimits.MaxWriteCoils,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        global::YModbus.ThrowHelper.ThrowIfNull(values, nameof(values));
        ValidateBlockWrite(startAddress, values.Count, blockSize, ModbusLimits.MaxWriteCoils);

        for (int offset = 0; offset < values.Count; offset += blockSize)
        {
            int count = Math.Min(blockSize, values.Count - offset);
            bool[] block = CopyBlock(values, offset, count);
            await client.WriteMultipleCoilsAsync(checked((ushort)(startAddress + offset)), block, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Writes holding register values in protocol-sized blocks.
    /// </summary>
    public static async Task WriteHoldingRegistersInBlocksAsync(
        this IModbusClient client,
        ushort startAddress,
        IReadOnlyList<ushort> values,
        int blockSize = ModbusLimits.MaxWriteRegisters,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        global::YModbus.ThrowHelper.ThrowIfNull(values, nameof(values));
        ValidateBlockWrite(startAddress, values.Count, blockSize, ModbusLimits.MaxWriteRegisters);

        for (int offset = 0; offset < values.Count; offset += blockSize)
        {
            int count = Math.Min(blockSize, values.Count - offset);
            ushort[] block = CopyBlock(values, offset, count);
            await client.WriteMultipleRegistersAsync(checked((ushort)(startAddress + offset)), block, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Reads coil values for the specified unit id in protocol-sized blocks and returns one combined result.
    /// </summary>
    public static async Task<bool[]> ReadCoilsInBlocksAsync(
        this IModbusMultiUnitClient client,
        byte unitId,
        ushort startAddress,
        int quantity,
        int blockSize = ModbusLimits.MaxReadBits,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ValidateBlockRead(startAddress, quantity, blockSize, ModbusLimits.MaxReadBits);
        return await ReadBitsInBlocksAsync(
            (address, count, token) => client.ReadCoilsAsync(unitId, address, count, token),
            startAddress,
            quantity,
            blockSize,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads discrete input values for the specified unit id in protocol-sized blocks and returns one combined result.
    /// </summary>
    public static async Task<bool[]> ReadDiscreteInputsInBlocksAsync(
        this IModbusMultiUnitClient client,
        byte unitId,
        ushort startAddress,
        int quantity,
        int blockSize = ModbusLimits.MaxReadBits,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ValidateBlockRead(startAddress, quantity, blockSize, ModbusLimits.MaxReadBits);
        return await ReadBitsInBlocksAsync(
            (address, count, token) => client.ReadDiscreteInputsAsync(unitId, address, count, token),
            startAddress,
            quantity,
            blockSize,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads holding register values for the specified unit id in protocol-sized blocks and returns one combined result.
    /// </summary>
    public static async Task<ushort[]> ReadHoldingRegistersInBlocksAsync(
        this IModbusMultiUnitClient client,
        byte unitId,
        ushort startAddress,
        int quantity,
        int blockSize = ModbusLimits.MaxReadRegisters,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ValidateBlockRead(startAddress, quantity, blockSize, ModbusLimits.MaxReadRegisters);
        return await ReadRegistersInBlocksAsync(
            (address, count, token) => client.ReadHoldingRegistersAsync(unitId, address, count, token),
            startAddress,
            quantity,
            blockSize,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads input register values for the specified unit id in protocol-sized blocks and returns one combined result.
    /// </summary>
    public static async Task<ushort[]> ReadInputRegistersInBlocksAsync(
        this IModbusMultiUnitClient client,
        byte unitId,
        ushort startAddress,
        int quantity,
        int blockSize = ModbusLimits.MaxReadRegisters,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        ValidateBlockRead(startAddress, quantity, blockSize, ModbusLimits.MaxReadRegisters);
        return await ReadRegistersInBlocksAsync(
            (address, count, token) => client.ReadInputRegistersAsync(unitId, address, count, token),
            startAddress,
            quantity,
            blockSize,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Writes coil values for the specified unit id in protocol-sized blocks.
    /// </summary>
    public static async Task WriteCoilsInBlocksAsync(
        this IModbusMultiUnitClient client,
        byte unitId,
        ushort startAddress,
        IReadOnlyList<bool> values,
        int blockSize = ModbusLimits.MaxWriteCoils,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        global::YModbus.ThrowHelper.ThrowIfNull(values, nameof(values));
        ValidateBlockWrite(startAddress, values.Count, blockSize, ModbusLimits.MaxWriteCoils);

        for (int offset = 0; offset < values.Count; offset += blockSize)
        {
            int count = Math.Min(blockSize, values.Count - offset);
            bool[] block = CopyBlock(values, offset, count);
            await client.WriteMultipleCoilsAsync(unitId, checked((ushort)(startAddress + offset)), block, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Writes holding register values for the specified unit id in protocol-sized blocks.
    /// </summary>
    public static async Task WriteHoldingRegistersInBlocksAsync(
        this IModbusMultiUnitClient client,
        byte unitId,
        ushort startAddress,
        IReadOnlyList<ushort> values,
        int blockSize = ModbusLimits.MaxWriteRegisters,
        CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(client, nameof(client));
        global::YModbus.ThrowHelper.ThrowIfNull(values, nameof(values));
        ValidateBlockWrite(startAddress, values.Count, blockSize, ModbusLimits.MaxWriteRegisters);

        for (int offset = 0; offset < values.Count; offset += blockSize)
        {
            int count = Math.Min(blockSize, values.Count - offset);
            ushort[] block = CopyBlock(values, offset, count);
            await client.WriteMultipleRegistersAsync(unitId, checked((ushort)(startAddress + offset)), block, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<bool[]> ReadBitsInBlocksAsync(
        Func<ushort, ushort, CancellationToken, Task<bool[]>> readBlockAsync,
        ushort startAddress,
        int quantity,
        int blockSize,
        CancellationToken cancellationToken)
    {
        bool[] result = new bool[quantity];
        for (int offset = 0; offset < quantity; offset += blockSize)
        {
            int count = Math.Min(blockSize, quantity - offset);
            bool[] block = await readBlockAsync(checked((ushort)(startAddress + offset)), checked((ushort)count), cancellationToken).ConfigureAwait(false);
            Array.Copy(block, 0, result, offset, count);
        }

        return result;
    }

    private static async Task<ushort[]> ReadRegistersInBlocksAsync(
        Func<ushort, ushort, CancellationToken, Task<ushort[]>> readBlockAsync,
        ushort startAddress,
        int quantity,
        int blockSize,
        CancellationToken cancellationToken)
    {
        ushort[] result = new ushort[quantity];
        for (int offset = 0; offset < quantity; offset += blockSize)
        {
            int count = Math.Min(blockSize, quantity - offset);
            ushort[] block = await readBlockAsync(checked((ushort)(startAddress + offset)), checked((ushort)count), cancellationToken).ConfigureAwait(false);
            Array.Copy(block, 0, result, offset, count);
        }

        return result;
    }

    private static void ValidateBlockRead(ushort startAddress, int quantity, int blockSize, int maxBlockSize)
    {
        ModbusGuard.ValidateQuantity(quantity, int.MaxValue, nameof(quantity));
        ModbusGuard.ValidateQuantity(blockSize, maxBlockSize, nameof(blockSize));
        ModbusGuard.ValidateAddressRange(startAddress, quantity, nameof(quantity));
    }

    private static void ValidateBlockWrite(ushort startAddress, int count, int blockSize, int maxBlockSize)
    {
        ModbusGuard.ValidateQuantity(count, int.MaxValue, "values");
        ModbusGuard.ValidateQuantity(blockSize, maxBlockSize, nameof(blockSize));
        ModbusGuard.ValidateAddressRange(startAddress, count, "values");
    }

    private static T[] CopyBlock<T>(IReadOnlyList<T> values, int startIndex, int count)
    {
        T[] block = new T[count];
        for (int i = 0; i < count; i++)
        {
            block[i] = values[startIndex + i];
        }

        return block;
    }
}
