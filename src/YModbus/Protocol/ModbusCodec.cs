using System.Buffers.Binary;
using System.Text;

namespace YModbus.Protocol;

internal static class ModbusCodec
{
    public static byte[] EncodeAddressAndQuantity(ushort startAddress, ushort quantity)
    {
        byte[] payload = new byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(0, 2), startAddress);
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(2, 2), quantity);
        return payload;
    }

    public static byte[] EncodeSingleCoil(ushort address, bool value)
    {
        byte[] payload = new byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(0, 2), address);
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(2, 2), value ? (ushort)0xFF00 : (ushort)0x0000);
        return payload;
    }

    public static byte[] EncodeSingleRegister(ushort address, ushort value)
    {
        byte[] payload = new byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(0, 2), address);
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(2, 2), value);
        return payload;
    }

    public static byte[] EncodeMultipleCoils(ushort startAddress, IReadOnlyList<bool> values)
    {
        checked
        {
            int byteCount = (values.Count + 7) / 8;
            byte[] payload = new byte[5 + byteCount];
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(0, 2), startAddress);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(2, 2), (ushort)values.Count);
            payload[4] = (byte)byteCount;

            for (int i = 0; i < values.Count; i++)
            {
                if (values[i])
                {
                    payload[5 + (i / 8)] |= (byte)(1 << (i % 8));
                }
            }

            return payload;
        }
    }

    public static byte[] EncodeMultipleRegisters(ushort startAddress, IReadOnlyList<ushort> values)
    {
        checked
        {
            byte byteCount = (byte)(values.Count * 2);
            byte[] payload = new byte[5 + byteCount];
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(0, 2), startAddress);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(2, 2), (ushort)values.Count);
            payload[4] = byteCount;

            for (int i = 0; i < values.Count; i++)
            {
                BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(5 + (i * 2), 2), values[i]);
            }

            return payload;
        }
    }

    public static byte[] EncodeMaskWriteRegister(ushort address, ushort andMask, ushort orMask)
    {
        byte[] payload = new byte[6];
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(0, 2), address);
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(2, 2), andMask);
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(4, 2), orMask);
        return payload;
    }

    public static byte[] EncodeReadWriteMultipleRegisters(
        ushort readStartAddress,
        ushort readQuantity,
        ushort writeStartAddress,
        IReadOnlyList<ushort> writeValues)
    {
        checked
        {
            byte writeByteCount = (byte)(writeValues.Count * 2);
            byte[] payload = new byte[9 + writeByteCount];
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(0, 2), readStartAddress);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(2, 2), readQuantity);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(4, 2), writeStartAddress);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(6, 2), (ushort)writeValues.Count);
            payload[8] = writeByteCount;

            for (int i = 0; i < writeValues.Count; i++)
            {
                BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(9 + (i * 2), 2), writeValues[i]);
            }

            return payload;
        }
    }

    public static byte[] EncodeReadDeviceIdentification(ModbusDeviceIdentificationReadCode readCode, byte objectId)
    {
        return [0x0E, (byte)readCode, objectId];
    }

    public static byte[] EncodeDiagnostics(ModbusDiagnosticSubFunction subFunction, IReadOnlyList<ushort> data)
    {
        checked
        {
            int byteCount = data.Count * 2;
            byte[] payload = new byte[2 + byteCount];
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(0, 2), (ushort)subFunction);

            for (int i = 0; i < data.Count; i++)
            {
                BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(2 + (i * 2), 2), data[i]);
            }

            return payload;
        }
    }

    public static bool[] DecodeBitValues(ReadOnlySpan<byte> payload, ushort quantity)
    {
        EnsurePayloadHasByteCount(payload);
        byte byteCount = payload[0];
        int expectedBytes = (quantity + 7) / 8;
        if (byteCount != expectedBytes || payload.Length < byteCount + 1)
        {
            throw new ModbusProtocolException("Bit response byte count does not match requested quantity.");
        }

        bool[] values = new bool[quantity];
        for (int i = 0; i < quantity; i++)
        {
            int byteIndex = 1 + (i / 8);
            int bitIndex = i % 8;
            values[i] = (payload[byteIndex] & (1 << bitIndex)) != 0;
        }

        return values;
    }

    public static ushort[] DecodeRegisters(ReadOnlySpan<byte> payload, ushort quantity)
    {
        EnsurePayloadHasByteCount(payload);
        int expectedBytes = quantity * 2;
        if (payload[0] != expectedBytes || payload.Length < expectedBytes + 1)
        {
            throw new ModbusProtocolException("Register response byte count does not match requested quantity.");
        }

        ushort[] values = new ushort[quantity];
        for (int i = 0; i < quantity; i++)
        {
            values[i] = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(1 + (i * 2), 2));
        }

        return values;
    }

    public static ModbusDeviceIdentificationResult DecodeDeviceIdentification(ReadOnlySpan<byte> payload)
    {
        const byte meiTypeDeviceIdentification = 0x0E;

        if (payload.Length < 6)
        {
            throw new ModbusProtocolException("Device identification response is too short.");
        }

        if (payload[0] != meiTypeDeviceIdentification)
        {
            throw new ModbusProtocolException("Device identification response MEI type is not valid.");
        }

        ModbusDeviceIdentificationReadCode readCode = (ModbusDeviceIdentificationReadCode)payload[1];
        if (readCode is not (ModbusDeviceIdentificationReadCode.Basic
            or ModbusDeviceIdentificationReadCode.Regular
            or ModbusDeviceIdentificationReadCode.Extended
            or ModbusDeviceIdentificationReadCode.Specific))
        {
            throw new ModbusProtocolException("Device identification response read code is not valid.");
        }

        byte conformityLevel = payload[2];
        bool moreFollows = payload[3] != 0x00;
        byte nextObjectId = payload[4];
        int objectCount = payload[5];
        int offset = 6;
        Dictionary<byte, string> objects = [];

        for (int i = 0; i < objectCount; i++)
        {
            if (offset + 2 > payload.Length)
            {
                throw new ModbusProtocolException("Device identification object header is incomplete.");
            }

            byte objectId = payload[offset++];
            int objectLength = payload[offset++];
            if (offset + objectLength > payload.Length)
            {
                throw new ModbusProtocolException("Device identification object value is incomplete.");
            }

#if NETSTANDARD2_0
            objects[objectId] = Encoding.ASCII.GetString(payload.Slice(offset, objectLength).ToArray());
#else
            objects[objectId] = Encoding.ASCII.GetString(payload.Slice(offset, objectLength));
#endif
            offset += objectLength;
        }

        if (offset != payload.Length)
        {
            throw new ModbusProtocolException("Device identification response contains trailing bytes.");
        }

        return new ModbusDeviceIdentificationResult(readCode, conformityLevel, moreFollows, nextObjectId, objects);
    }

    public static ModbusDiagnosticsResult DecodeDiagnostics(ReadOnlySpan<byte> payload, ModbusDiagnosticSubFunction expectedSubFunction)
    {
        if (payload.Length < 2 || payload.Length % 2 != 0)
        {
            throw new ModbusProtocolException("Diagnostics response payload length is not valid.");
        }

        ModbusDiagnosticSubFunction subFunction = (ModbusDiagnosticSubFunction)BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(0, 2));
        if (subFunction != expectedSubFunction)
        {
            throw new ModbusProtocolException("Diagnostics response sub-function does not match the request.");
        }

        ushort[] data = new ushort[(payload.Length - 2) / 2];
        for (int i = 0; i < data.Length; i++)
        {
            data[i] = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(2 + (i * 2), 2));
        }

        return new ModbusDiagnosticsResult(subFunction, data);
    }

    public static ModbusCommunicationEventCounter DecodeCommunicationEventCounter(ReadOnlySpan<byte> payload)
    {
        if (payload.Length != 4)
        {
            throw new ModbusProtocolException("Communication event counter response requires status and event count.");
        }

        return new ModbusCommunicationEventCounter(
            BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(0, 2)),
            BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(2, 2)));
    }

    public static ModbusServerIdReport DecodeServerIdReport(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 3)
        {
            throw new ModbusProtocolException("Server ID response is too short.");
        }

        int byteCount = payload[0];
        if (byteCount != payload.Length - 1 || byteCount < 2)
        {
            throw new ModbusProtocolException("Server ID response byte count is not valid.");
        }

        byte serverId = payload[1];
        bool runIndicatorOn = payload[2] == 0xFF;
        byte[] additionalData = payload.Slice(3).ToArray();
        return new ModbusServerIdReport(serverId, runIndicatorOn, additionalData);
    }

    public static void ValidateEcho(ReadOnlySpan<byte> actual, ReadOnlySpan<byte> expected)
    {
        if (!actual.SequenceEqual(expected))
        {
            throw new ModbusProtocolException("Write response echo does not match the request.");
        }
    }

    public static void ValidateWriteMultipleEcho(ReadOnlySpan<byte> payload, ushort startAddress, ushort quantity)
    {
        Span<byte> expected = stackalloc byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(expected.Slice(0, 2), startAddress);
        BinaryPrimitives.WriteUInt16BigEndian(expected.Slice(2, 2), quantity);
        ValidateEcho(payload, expected);
    }

    private static void EnsurePayloadHasByteCount(ReadOnlySpan<byte> payload)
    {
        if (payload.IsEmpty)
        {
            throw new ModbusProtocolException("Response payload is empty.");
        }
    }
}
