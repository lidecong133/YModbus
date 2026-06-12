namespace YModbus.Protocol.Frames;

/// <summary>
/// Encodes, decodes, and validates Modbus ASCII frames.
/// </summary>
/// <remarks>
/// The methods in this class operate on complete frames. Encoding accepts the
/// binary slave-address frame without LRC and returns an ASCII frame with ':' and CRLF
/// delimiters. Decoding performs ASCII hex conversion and leaves LRC validation
/// to <see cref="ValidateLrc(ReadOnlySpan{byte})"/>.
/// </remarks>
public static class ModbusAsciiFrame
{
    /// <summary>
    /// Gets the ASCII start delimiter byte, ':'.
    /// </summary>
    public const byte StartDelimiter = (byte)':';

    /// <summary>
    /// Gets the ASCII carriage-return terminator byte.
    /// </summary>
    public const byte CarriageReturn = 0x0D;

    /// <summary>
    /// Gets the ASCII line-feed terminator byte.
    /// </summary>
    public const byte LineFeed = 0x0A;

    /// <summary>
    /// Gets the maximum number of ASCII hex characters allowed between ':' and CRLF.
    /// </summary>
    public const int MaxAsciiDataCharacters = (1 + ModbusLimits.MaxPduLength + 1) * 2;

    /// <summary>
    /// Encodes a binary Modbus unit frame as a complete Modbus ASCII frame.
    /// </summary>
    /// <param name="unitFrame">The binary frame containing Slave ID and PDU bytes, excluding the LRC byte.</param>
    /// <returns>An ASCII frame containing ':', uppercase hex data, LRC, carriage return, and line feed.</returns>
    public static byte[] Encode(ReadOnlySpan<byte> unitFrame)
    {
        byte[] frame = new byte[1 + ((unitFrame.Length + 1) * 2) + 2];
        frame[0] = StartDelimiter;
        int offset = 1;
        for (int i = 0; i < unitFrame.Length; i++)
        {
            WriteAsciiHexByte(unitFrame[i], frame.AsSpan(offset, 2));
            offset += 2;
        }

        WriteAsciiHexByte(ModbusChecksum.ComputeLrc(unitFrame), frame.AsSpan(offset, 2));
        offset += 2;
        frame[offset++] = CarriageReturn;
        frame[offset] = LineFeed;
        return frame;
    }

    /// <summary>
    /// Decodes a complete Modbus ASCII frame to binary bytes.
    /// </summary>
    /// <param name="asciiFrame">The complete ASCII frame, including ':' and CRLF delimiters.</param>
    /// <returns>The decoded binary frame, including the trailing LRC byte.</returns>
    /// <exception cref="ModbusProtocolException">The frame is incomplete, malformed, or contains non-hex characters.</exception>
    public static byte[] Decode(ReadOnlySpan<byte> asciiFrame)
    {
        if (asciiFrame.Length < 9 ||
            asciiFrame[0] != StartDelimiter ||
            asciiFrame[asciiFrame.Length - 2] != CarriageReturn ||
            asciiFrame[asciiFrame.Length - 1] != LineFeed)
        {
            throw new ModbusProtocolException("ASCII frame is not complete.");
        }

        ReadOnlySpan<byte> asciiData = asciiFrame.Slice(1, asciiFrame.Length - 3);
        if ((asciiData.Length & 1) != 0)
        {
            throw new ModbusProtocolException("ASCII frame contains an odd number of hex characters.");
        }

        byte[] binaryFrame = new byte[asciiData.Length / 2];
        for (int i = 0; i < binaryFrame.Length; i++)
        {
            int high = FromAsciiHex(asciiData[i * 2]);
            int low = FromAsciiHex(asciiData[(i * 2) + 1]);
            binaryFrame[i] = (byte)((high << 4) | low);
        }

        if (binaryFrame.Length < 3)
        {
            throw new ModbusProtocolException("ASCII frame is too short.");
        }

        return binaryFrame;
    }

    /// <summary>
    /// Validates the trailing LRC byte in a decoded binary ASCII frame.
    /// </summary>
    /// <param name="binaryFrame">The decoded binary frame, including the trailing LRC byte.</param>
    /// <exception cref="ModbusLrcException">The trailing LRC byte does not match the frame contents.</exception>
    public static void ValidateLrc(ReadOnlySpan<byte> binaryFrame)
    {
        if (!ModbusChecksum.ValidateLrc(binaryFrame))
        {
            throw new ModbusLrcException("ASCII frame LRC is not valid.");
        }
    }

    private static void WriteAsciiHexByte(byte value, Span<byte> destination)
    {
        destination[0] = ToAsciiHex((value >> 4) & 0x0F);
        destination[1] = ToAsciiHex(value & 0x0F);
    }

    private static byte ToAsciiHex(int value)
    {
        return (byte)(value < 10 ? '0' + value : 'A' + value - 10);
    }

    private static int FromAsciiHex(byte value)
    {
        if (value is >= (byte)'0' and <= (byte)'9')
        {
            return value - '0';
        }

        if (value is >= (byte)'A' and <= (byte)'F')
        {
            return value - 'A' + 10;
        }

        if (value is >= (byte)'a' and <= (byte)'f')
        {
            return value - 'a' + 10;
        }

        throw new ModbusProtocolException("ASCII frame contains a non-hex character.");
    }
}
