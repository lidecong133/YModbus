namespace YModbus.Protocol;

/// <summary>
/// Describes the order of 16-bit registers when a value spans multiple Modbus registers.
/// </summary>
public enum ModbusWordOrder
{
    /// <summary>
    /// Stores the high-order 16-bit word at the lowest register address.
    /// </summary>
    HighWordFirst,

    /// <summary>
    /// Stores the low-order 16-bit word at the lowest register address.
    /// </summary>
    LowWordFirst
}
