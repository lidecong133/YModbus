namespace YModbus.Protocol;

/// <summary>
/// Describes how Modbus RTU should read a response whose function code has no built-in length rule.
/// </summary>
public sealed class ModbusRtuResponseReadStrategy
{
    private ModbusRtuResponseReadStrategy(ModbusRtuResponseReadMode mode, int fixedPayloadLength)
    {
        Mode = mode;
        FixedPayloadLength = fixedPayloadLength;
    }

    /// <summary>
    /// Gets the response read mode.
    /// </summary>
    public ModbusRtuResponseReadMode Mode { get; }

    /// <summary>
    /// Gets the fixed payload length used when <see cref="Mode"/> is <see cref="ModbusRtuResponseReadMode.FixedPayloadLength"/>.
    /// </summary>
    public int FixedPayloadLength { get; }

    /// <summary>
    /// Creates a strategy for responses with a fixed payload length after the function code.
    /// </summary>
    /// <param name="payloadLength">The number of payload bytes after the function code, excluding CRC.</param>
    /// <returns>A fixed-length RTU response read strategy.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="payloadLength"/> is outside the Modbus PDU range.</exception>
    public static ModbusRtuResponseReadStrategy FixedLength(int payloadLength)
    {
        if (payloadLength < 0 || payloadLength > ModbusLimits.MaxPduLength - 1)
        {
            throw new ArgumentOutOfRangeException(nameof(payloadLength), payloadLength, $"Payload length must be in range 0..{ModbusLimits.MaxPduLength - 1}.");
        }

        return new ModbusRtuResponseReadStrategy(ModbusRtuResponseReadMode.FixedPayloadLength, payloadLength);
    }

    /// <summary>
    /// Creates a strategy for responses whose first payload byte is a byte count.
    /// </summary>
    /// <returns>A byte-count-prefixed RTU response read strategy.</returns>
    public static ModbusRtuResponseReadStrategy ByteCountPrefixed()
    {
        return new ModbusRtuResponseReadStrategy(ModbusRtuResponseReadMode.ByteCountPrefixedPayload, 0);
    }
}
