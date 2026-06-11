using System.Buffers.Binary;

namespace YModbus.Protocol.Frames;

/// <summary>
/// Represents the seven-byte Modbus Application Protocol header used by Modbus TCP frames.
/// </summary>
/// <param name="TransactionId">The transaction identifier used to match a response to a request.</param>
/// <param name="ProtocolId">The protocol identifier. Modbus TCP uses <see cref="ModbusProtocolId"/>.</param>
/// <param name="Length">The number of bytes after the protocol-id field, including unit id and PDU bytes.</param>
/// <param name="UnitId">The Modbus unit id carried by the TCP frame.</param>
public readonly record struct MbapHeader(ushort TransactionId, ushort ProtocolId, ushort Length, byte UnitId)
{
    /// <summary>
    /// Gets the MBAP header size in bytes.
    /// </summary>
    public const int Size = 7;

    /// <summary>
    /// Gets the Modbus TCP protocol identifier value.
    /// </summary>
    public const ushort ModbusProtocolId = 0;

    /// <summary>
    /// Creates a Modbus TCP MBAP header for a request or response PDU.
    /// </summary>
    /// <param name="transactionId">The transaction identifier to write into the header.</param>
    /// <param name="unitId">The Modbus unit id to write into the header.</param>
    /// <param name="pduLength">The length of the PDU, including the function code byte.</param>
    /// <returns>A header whose length field includes the unit id byte plus <paramref name="pduLength"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="unitId"/> or <paramref name="pduLength"/> is outside the valid Modbus TCP range.</exception>
    public static MbapHeader Create(ushort transactionId, byte unitId, int pduLength)
    {
        ModbusGuard.ValidateUnitId(unitId);

        if (pduLength < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pduLength), pduLength, "PDU length must include at least a function code.");
        }

        int length = checked(pduLength + 1);
        if (length > ushort.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(pduLength), pduLength, "TCP frame payload is too large.");
        }

        return new MbapHeader(transactionId, ModbusProtocolId, (ushort)length, unitId);
    }

    /// <summary>
    /// Decodes an MBAP header from a seven-byte span.
    /// </summary>
    /// <param name="source">The bytes containing the MBAP header.</param>
    /// <returns>The decoded MBAP header.</returns>
    /// <exception cref="ModbusTransportException"><paramref name="source"/> contains fewer than seven bytes.</exception>
    public static MbapHeader Decode(ReadOnlySpan<byte> source)
    {
        if (source.Length < Size)
        {
            throw new ModbusTransportException("MBAP header requires 7 bytes.");
        }

        return new MbapHeader(
            BinaryPrimitives.ReadUInt16BigEndian(source.Slice(0, 2)),
            BinaryPrimitives.ReadUInt16BigEndian(source.Slice(2, 2)),
            BinaryPrimitives.ReadUInt16BigEndian(source.Slice(4, 2)),
            source[6]);
    }

    /// <summary>
    /// Encodes this header into a destination span.
    /// </summary>
    /// <param name="destination">The destination span that receives the seven header bytes.</param>
    /// <exception cref="ArgumentException"><paramref name="destination"/> contains fewer than seven bytes.</exception>
    public void Encode(Span<byte> destination)
    {
        if (destination.Length < Size)
        {
            throw new ArgumentException("Destination buffer is too small for MBAP header.", nameof(destination));
        }

        BinaryPrimitives.WriteUInt16BigEndian(destination.Slice(0, 2), TransactionId);
        BinaryPrimitives.WriteUInt16BigEndian(destination.Slice(2, 2), ProtocolId);
        BinaryPrimitives.WriteUInt16BigEndian(destination.Slice(4, 2), Length);
        destination[6] = UnitId;
    }
}
