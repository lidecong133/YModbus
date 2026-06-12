using YModbus.Protocol;

namespace YModbus.Slave;

public sealed class ModbusRtuRequestReadStrategy
{
    private ModbusRtuRequestReadStrategy(ModbusRtuRequestReadMode mode, int fixedPayloadLength, int headerLengthAfterFunction)
    {
        Mode = mode;
        FixedPayloadLength = fixedPayloadLength;
        HeaderLengthAfterFunction = headerLengthAfterFunction;
    }

    public ModbusRtuRequestReadMode Mode { get; }

    public int FixedPayloadLength { get; }

    public int HeaderLengthAfterFunction { get; }

    public static ModbusRtuRequestReadStrategy FixedLength(int payloadLength)
    {
        if (payloadLength < 0 || payloadLength > ModbusLimits.MaxPduLength - 1)
        {
            throw new ArgumentOutOfRangeException(nameof(payloadLength), payloadLength, $"Payload length must be in range 0..{ModbusLimits.MaxPduLength - 1}.");
        }

        return new ModbusRtuRequestReadStrategy(ModbusRtuRequestReadMode.FixedPayloadLength, payloadLength, 0);
    }

    public static ModbusRtuRequestReadStrategy ByteCountPrefixed(int headerLengthAfterFunction)
    {
        if (headerLengthAfterFunction < 1 || headerLengthAfterFunction > ModbusLimits.MaxPduLength - 1)
        {
            throw new ArgumentOutOfRangeException(nameof(headerLengthAfterFunction), headerLengthAfterFunction, $"Header length must be in range 1..{ModbusLimits.MaxPduLength - 1}.");
        }

        return new ModbusRtuRequestReadStrategy(ModbusRtuRequestReadMode.ByteCountPrefixedPayload, 0, headerLengthAfterFunction);
    }
}
