namespace YModbus.Protocol;

/// <summary>
/// Describes the byte order used inside each 16-bit Modbus register.
/// </summary>
public enum ModbusByteOrder
{
    /// <summary>
    /// Stores the most significant byte first, which is the normal Modbus register byte order.
    /// </summary>
    BigEndian,

    /// <summary>
    /// Stores the least significant byte first for devices that expose swapped register bytes.
    /// </summary>
    LittleEndian
}
