namespace YModbus.Protocol;

/// <summary>
/// Provides CRC and LRC checksum helpers used by Modbus RTU and Modbus ASCII frames.
/// </summary>
public static class ModbusChecksum
{
    /// <summary>
    /// Computes the Modbus RTU CRC-16 value for a binary frame without its trailing CRC bytes.
    /// </summary>
    /// <param name="data">The frame bytes to include in the CRC calculation.</param>
    /// <returns>The computed CRC value in host integer form.</returns>
    public static ushort ComputeCrc(ReadOnlySpan<byte> data)
    {
        ushort crc = 0xFFFF;
        foreach (byte value in data)
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
            {
                bool leastSignificantBitSet = (crc & 0x0001) != 0;
                crc >>= 1;
                if (leastSignificantBitSet)
                {
                    crc ^= 0xA001;
                }
            }
        }

        return crc;
    }

    /// <summary>
    /// Writes the Modbus RTU CRC-16 bytes for <paramref name="data"/> to a destination span.
    /// </summary>
    /// <param name="data">The frame bytes to include in the CRC calculation.</param>
    /// <param name="destination">The destination span that receives the low CRC byte followed by the high CRC byte.</param>
    /// <exception cref="ArgumentException"><paramref name="destination"/> contains fewer than two bytes.</exception>
    public static void WriteCrc(ReadOnlySpan<byte> data, Span<byte> destination)
    {
        if (destination.Length < 2)
        {
            throw new ArgumentException("Destination must contain at least two bytes.", nameof(destination));
        }

        ushort crc = ComputeCrc(data);
        destination[0] = (byte)(crc & 0x00FF);
        destination[1] = (byte)(crc >> 8);
    }

    /// <summary>
    /// Validates the trailing Modbus RTU CRC bytes in a complete binary frame.
    /// </summary>
    /// <param name="frame">The complete RTU frame, including the two trailing CRC bytes.</param>
    /// <returns><see langword="true"/> when the frame contains a valid trailing CRC; otherwise, <see langword="false"/>.</returns>
    public static bool ValidateCrc(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < 2)
        {
            return false;
        }

        ReadOnlySpan<byte> data = frame.Slice(0, frame.Length - 2);
        ReadOnlySpan<byte> expected = frame.Slice(frame.Length - 2, 2);
        ushort crc = ComputeCrc(data);
        return expected[0] == (byte)(crc & 0x00FF)
            && expected[1] == (byte)(crc >> 8);
    }

    /// <summary>
    /// Computes the Modbus ASCII longitudinal redundancy check value.
    /// </summary>
    /// <param name="data">The binary unit-frame bytes to include in the LRC calculation.</param>
    /// <returns>The computed LRC byte.</returns>
    public static byte ComputeLrc(ReadOnlySpan<byte> data)
    {
        byte sum = 0;
        foreach (byte value in data)
        {
            unchecked
            {
                sum += value;
            }
        }

        unchecked
        {
            return (byte)-sum;
        }
    }

    /// <summary>
    /// Writes the Modbus ASCII LRC byte for <paramref name="data"/> to a destination span.
    /// </summary>
    /// <param name="data">The binary unit-frame bytes to include in the LRC calculation.</param>
    /// <param name="destination">The destination span that receives the LRC byte.</param>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is empty.</exception>
    public static void WriteLrc(ReadOnlySpan<byte> data, Span<byte> destination)
    {
        if (destination.Length < 1)
        {
            throw new ArgumentException("Destination must contain at least one byte.", nameof(destination));
        }

        destination[0] = ComputeLrc(data);
    }

    /// <summary>
    /// Validates the trailing Modbus ASCII LRC byte in a complete binary unit frame.
    /// </summary>
    /// <param name="frame">The binary frame, including the trailing LRC byte.</param>
    /// <returns><see langword="true"/> when the frame contains a valid trailing LRC; otherwise, <see langword="false"/>.</returns>
    public static bool ValidateLrc(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < 1)
        {
            return false;
        }

        return ComputeLrc(frame.Slice(0, frame.Length - 1)) == frame[frame.Length - 1];
    }
}
