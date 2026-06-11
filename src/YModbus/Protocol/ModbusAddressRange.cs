namespace YModbus.Protocol;

/// <summary>
/// Provides helpers for validating Modbus address ranges.
/// </summary>
/// <remarks>
/// YModbus uses zero-based protocol addresses. The maximum address is therefore
/// <see cref="ushort.MaxValue"/>, matching the 16-bit address field used by Modbus PDUs.
/// </remarks>
public static class ModbusAddressRange
{
    /// <summary>
    /// Gets the highest zero-based Modbus address that can be encoded in a request.
    /// </summary>
    public const int MaxAddress = ushort.MaxValue;

    /// <summary>
    /// Determines whether a start address and quantity fit in the 16-bit Modbus address space.
    /// </summary>
    /// <param name="startAddress">The zero-based starting address.</param>
    /// <param name="quantity">The number of points or registers in the range.</param>
    /// <returns><see langword="true"/> when the range contains at least one item and does not exceed <see cref="MaxAddress"/>.</returns>
    public static bool Contains(ushort startAddress, int quantity)
    {
        return quantity >= 1 && startAddress + (long)quantity - 1 <= MaxAddress;
    }

    /// <summary>
    /// Calculates the largest valid quantity for a request that starts at the specified address.
    /// </summary>
    /// <param name="startAddress">The zero-based starting address.</param>
    /// <param name="maxQuantity">The protocol or application limit to apply before the address-space limit.</param>
    /// <returns>The smaller of <paramref name="maxQuantity"/> and the remaining address count.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxQuantity"/> is less than one.</exception>
    public static int GetMaxQuantity(ushort startAddress, int maxQuantity)
    {
        if (maxQuantity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxQuantity), maxQuantity, "Maximum quantity must be at least 1.");
        }

        int remaining = MaxAddress - startAddress + 1;
        return Math.Min(maxQuantity, remaining);
    }
}
