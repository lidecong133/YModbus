namespace YModbus.Protocol;

/// <summary>
/// Defines the read-code values used by function code 43 / MEI type 14 device identification.
/// </summary>
public enum ModbusDeviceIdentificationReadCode : byte
{
    /// <summary>
    /// Reads the mandatory basic identification objects.
    /// </summary>
    Basic = 0x01,

    /// <summary>
    /// Reads the regular identification object set.
    /// </summary>
    Regular = 0x02,

    /// <summary>
    /// Reads the extended identification object set.
    /// </summary>
    Extended = 0x03,

    /// <summary>
    /// Reads one specific identification object.
    /// </summary>
    Specific = 0x04
}
