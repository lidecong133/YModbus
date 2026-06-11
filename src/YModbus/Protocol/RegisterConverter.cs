using System.Buffers.Binary;

namespace YModbus.Protocol;

/// <summary>
/// Converts Modbus 16-bit register values to and from common .NET numeric types.
/// </summary>
/// <remarks>
/// Modbus transports only define 16-bit register values. Multi-register integer
/// and floating-point values are device conventions, so callers must choose the
/// byte order inside each register and the word order across registers to match
/// the target device documentation.
/// </remarks>
public static class RegisterConverter
{
    /// <summary>
    /// Converts one Modbus register to an unsigned 16-bit integer.
    /// </summary>
    /// <param name="register">The raw register value read from the device.</param>
    /// <param name="byteOrder">The byte order to apply inside the register.</param>
    /// <returns>The converted unsigned 16-bit integer.</returns>
    public static ushort ToUInt16(ushort register, ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        ValidateByteOrder(byteOrder);
        return ApplyByteOrder(register, byteOrder);
    }

    /// <summary>
    /// Converts one Modbus register to a signed 16-bit integer.
    /// </summary>
    /// <param name="register">The raw register value read from the device.</param>
    /// <param name="byteOrder">The byte order to apply inside the register.</param>
    /// <returns>The converted signed 16-bit integer.</returns>
    public static short ToInt16(ushort register, ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        return unchecked((short)ToUInt16(register, byteOrder));
    }

    /// <summary>
    /// Converts two Modbus registers to an unsigned 32-bit integer.
    /// </summary>
    /// <param name="registers">At least two registers read from the device.</param>
    /// <param name="wordOrder">The order of the two 16-bit words.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>The converted unsigned 32-bit integer.</returns>
    /// <exception cref="ArgumentException"><paramref name="registers"/> contains fewer than two registers.</exception>
    public static uint ToUInt32(
        ReadOnlySpan<ushort> registers,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        Span<byte> bytes = stackalloc byte[4];
        WriteLogicalBytes(registers, 2, wordOrder, byteOrder, bytes);
        return BinaryPrimitives.ReadUInt32BigEndian(bytes);
    }

    /// <summary>
    /// Converts two Modbus registers to a signed 32-bit integer.
    /// </summary>
    /// <param name="registers">At least two registers read from the device.</param>
    /// <param name="wordOrder">The order of the two 16-bit words.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>The converted signed 32-bit integer.</returns>
    /// <exception cref="ArgumentException"><paramref name="registers"/> contains fewer than two registers.</exception>
    public static int ToInt32(
        ReadOnlySpan<ushort> registers,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        return unchecked((int)ToUInt32(registers, wordOrder, byteOrder));
    }

    /// <summary>
    /// Converts four Modbus registers to an unsigned 64-bit integer.
    /// </summary>
    /// <param name="registers">At least four registers read from the device.</param>
    /// <param name="wordOrder">The order of the 16-bit words.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>The converted unsigned 64-bit integer.</returns>
    /// <exception cref="ArgumentException"><paramref name="registers"/> contains fewer than four registers.</exception>
    public static ulong ToUInt64(
        ReadOnlySpan<ushort> registers,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        Span<byte> bytes = stackalloc byte[8];
        WriteLogicalBytes(registers, 4, wordOrder, byteOrder, bytes);
        return BinaryPrimitives.ReadUInt64BigEndian(bytes);
    }

    /// <summary>
    /// Converts four Modbus registers to a signed 64-bit integer.
    /// </summary>
    /// <param name="registers">At least four registers read from the device.</param>
    /// <param name="wordOrder">The order of the 16-bit words.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>The converted signed 64-bit integer.</returns>
    /// <exception cref="ArgumentException"><paramref name="registers"/> contains fewer than four registers.</exception>
    public static long ToInt64(
        ReadOnlySpan<ushort> registers,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        return unchecked((long)ToUInt64(registers, wordOrder, byteOrder));
    }

    /// <summary>
    /// Converts two Modbus registers to a 32-bit IEEE 754 floating-point value.
    /// </summary>
    /// <param name="registers">At least two registers read from the device.</param>
    /// <param name="wordOrder">The order of the two 16-bit words.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>The converted 32-bit floating-point value.</returns>
    /// <exception cref="ArgumentException"><paramref name="registers"/> contains fewer than two registers.</exception>
    public static float ToSingle(
        ReadOnlySpan<ushort> registers,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        int bits = ToInt32(registers, wordOrder, byteOrder);
#if NETSTANDARD2_0
        return BitConverter.ToSingle(BitConverter.GetBytes(bits), 0);
#else
        return BitConverter.Int32BitsToSingle(bits);
#endif
    }

    /// <summary>
    /// Converts four Modbus registers to a 64-bit IEEE 754 floating-point value.
    /// </summary>
    /// <param name="registers">At least four registers read from the device.</param>
    /// <param name="wordOrder">The order of the 16-bit words.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>The converted 64-bit floating-point value.</returns>
    /// <exception cref="ArgumentException"><paramref name="registers"/> contains fewer than four registers.</exception>
    public static double ToDouble(
        ReadOnlySpan<ushort> registers,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        return BitConverter.Int64BitsToDouble(ToInt64(registers, wordOrder, byteOrder));
    }

    /// <summary>
    /// Converts an unsigned 16-bit integer to one Modbus register.
    /// </summary>
    /// <param name="value">The value to encode.</param>
    /// <param name="byteOrder">The byte order to apply inside the register.</param>
    /// <returns>The encoded register value.</returns>
    public static ushort FromUInt16(ushort value, ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        ValidateByteOrder(byteOrder);
        return ApplyByteOrder(value, byteOrder);
    }

    /// <summary>
    /// Converts a signed 16-bit integer to one Modbus register.
    /// </summary>
    /// <param name="value">The value to encode.</param>
    /// <param name="byteOrder">The byte order to apply inside the register.</param>
    /// <returns>The encoded register value.</returns>
    public static ushort FromInt16(short value, ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        return FromUInt16(unchecked((ushort)value), byteOrder);
    }

    /// <summary>
    /// Converts an unsigned 32-bit integer to two Modbus registers.
    /// </summary>
    /// <param name="value">The value to encode.</param>
    /// <param name="wordOrder">The order of the two 16-bit words in the returned register array.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>Two register values ready to write to a device.</returns>
    public static ushort[] FromUInt32(
        uint value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return ReadOrderedRegisters(bytes, 2, wordOrder, byteOrder);
    }

    /// <summary>
    /// Converts a signed 32-bit integer to two Modbus registers.
    /// </summary>
    /// <param name="value">The value to encode.</param>
    /// <param name="wordOrder">The order of the two 16-bit words in the returned register array.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>Two register values ready to write to a device.</returns>
    public static ushort[] FromInt32(
        int value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        return FromUInt32(unchecked((uint)value), wordOrder, byteOrder);
    }

    /// <summary>
    /// Converts an unsigned 64-bit integer to four Modbus registers.
    /// </summary>
    /// <param name="value">The value to encode.</param>
    /// <param name="wordOrder">The order of the 16-bit words in the returned register array.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>Four register values ready to write to a device.</returns>
    public static ushort[] FromUInt64(
        ulong value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        Span<byte> bytes = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(bytes, value);
        return ReadOrderedRegisters(bytes, 4, wordOrder, byteOrder);
    }

    /// <summary>
    /// Converts a signed 64-bit integer to four Modbus registers.
    /// </summary>
    /// <param name="value">The value to encode.</param>
    /// <param name="wordOrder">The order of the 16-bit words in the returned register array.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>Four register values ready to write to a device.</returns>
    public static ushort[] FromInt64(
        long value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        return FromUInt64(unchecked((ulong)value), wordOrder, byteOrder);
    }

    /// <summary>
    /// Converts a 32-bit IEEE 754 floating-point value to two Modbus registers.
    /// </summary>
    /// <param name="value">The value to encode.</param>
    /// <param name="wordOrder">The order of the two 16-bit words in the returned register array.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>Two register values ready to write to a device.</returns>
    public static ushort[] FromSingle(
        float value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
#if NETSTANDARD2_0
        return FromInt32(BitConverter.ToInt32(BitConverter.GetBytes(value), 0), wordOrder, byteOrder);
#else
        return FromInt32(BitConverter.SingleToInt32Bits(value), wordOrder, byteOrder);
#endif
    }

    /// <summary>
    /// Converts a 64-bit IEEE 754 floating-point value to four Modbus registers.
    /// </summary>
    /// <param name="value">The value to encode.</param>
    /// <param name="wordOrder">The order of the 16-bit words in the returned register array.</param>
    /// <param name="byteOrder">The byte order to apply inside each register.</param>
    /// <returns>Four register values ready to write to a device.</returns>
    public static ushort[] FromDouble(
        double value,
        ModbusWordOrder wordOrder = ModbusWordOrder.HighWordFirst,
        ModbusByteOrder byteOrder = ModbusByteOrder.BigEndian)
    {
        return FromInt64(BitConverter.DoubleToInt64Bits(value), wordOrder, byteOrder);
    }

    private static void WriteLogicalBytes(
        ReadOnlySpan<ushort> registers,
        int requiredRegisterCount,
        ModbusWordOrder wordOrder,
        ModbusByteOrder byteOrder,
        Span<byte> destination)
    {
        ValidateRegisterCount(registers, requiredRegisterCount);
        ValidateWordOrder(wordOrder);
        ValidateByteOrder(byteOrder);

        for (int logicalWordIndex = 0; logicalWordIndex < requiredRegisterCount; logicalWordIndex++)
        {
            int sourceIndex = wordOrder == ModbusWordOrder.HighWordFirst
                ? logicalWordIndex
                : requiredRegisterCount - 1 - logicalWordIndex;
            ushort register = registers[sourceIndex];
            int byteIndex = logicalWordIndex * 2;
            if (byteOrder == ModbusByteOrder.BigEndian)
            {
                destination[byteIndex] = (byte)(register >> 8);
                destination[byteIndex + 1] = (byte)(register & 0x00FF);
            }
            else
            {
                destination[byteIndex] = (byte)(register & 0x00FF);
                destination[byteIndex + 1] = (byte)(register >> 8);
            }
        }
    }

    private static ushort[] ReadOrderedRegisters(
        ReadOnlySpan<byte> logicalBytes,
        int registerCount,
        ModbusWordOrder wordOrder,
        ModbusByteOrder byteOrder)
    {
        ValidateWordOrder(wordOrder);
        ValidateByteOrder(byteOrder);

        ushort[] registers = new ushort[registerCount];
        for (int logicalWordIndex = 0; logicalWordIndex < registerCount; logicalWordIndex++)
        {
            int byteIndex = logicalWordIndex * 2;
            ushort register = byteOrder == ModbusByteOrder.BigEndian
                ? BinaryPrimitives.ReadUInt16BigEndian(logicalBytes.Slice(byteIndex, 2))
                : BinaryPrimitives.ReadUInt16LittleEndian(logicalBytes.Slice(byteIndex, 2));
            int targetIndex = wordOrder == ModbusWordOrder.HighWordFirst
                ? logicalWordIndex
                : registerCount - 1 - logicalWordIndex;
            registers[targetIndex] = register;
        }

        return registers;
    }

    private static ushort ApplyByteOrder(ushort register, ModbusByteOrder byteOrder)
    {
        return byteOrder == ModbusByteOrder.BigEndian
            ? register
            : BinaryPrimitives.ReverseEndianness(register);
    }

    private static void ValidateRegisterCount(ReadOnlySpan<ushort> registers, int requiredRegisterCount)
    {
        if (registers.Length < requiredRegisterCount)
        {
            throw new ArgumentException($"At least {requiredRegisterCount} registers are required.", nameof(registers));
        }
    }

    private static void ValidateByteOrder(ModbusByteOrder byteOrder)
    {
        if (!Enum.IsDefined(typeof(ModbusByteOrder), byteOrder))
        {
            throw new ArgumentOutOfRangeException(nameof(byteOrder), byteOrder, "Byte order must be a defined value.");
        }
    }

    private static void ValidateWordOrder(ModbusWordOrder wordOrder)
    {
        if (!Enum.IsDefined(typeof(ModbusWordOrder), wordOrder))
        {
            throw new ArgumentOutOfRangeException(nameof(wordOrder), wordOrder, "Word order must be a defined value.");
        }
    }
}
