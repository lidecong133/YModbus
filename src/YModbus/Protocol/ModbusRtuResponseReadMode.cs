namespace YModbus.Protocol;

/// <summary>
/// Defines how an RTU transport should determine the response payload length for a custom function code.
/// </summary>
public enum ModbusRtuResponseReadMode
{
    /// <summary>
    /// The response payload has a fixed number of bytes after the function code.
    /// </summary>
    FixedPayloadLength,

    /// <summary>
    /// The first response payload byte is a byte count followed by that many data bytes.
    /// </summary>
    ByteCountPrefixedPayload
}
