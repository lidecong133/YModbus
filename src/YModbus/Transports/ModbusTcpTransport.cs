using YModbus.Abstractions;
using YModbus.Diagnostics;
using YModbus.Protocol;
using YModbus.Protocol.Frames;

namespace YModbus.Transports;

/// <summary>
/// Implements Modbus TCP framing with MBAP headers over an <see cref="IModbusByteChannel"/>.
/// </summary>
public sealed class ModbusTcpTransport : IModbusTransport
{
    private readonly IModbusByteChannel _channel;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private ushort _nextTransactionId;
    private bool _disposed;

    /// <summary>
    /// Initializes a Modbus TCP transport over a connected byte channel.
    /// </summary>
    /// <param name="channel">The connected channel used to read and write Modbus TCP frames.</param>
    /// <exception cref="ArgumentNullException"><paramref name="channel"/> is <see langword="null"/>.</exception>
    public ModbusTcpTransport(IModbusByteChannel channel)
    {
        _channel = channel ?? throw new ArgumentNullException(nameof(channel));
    }

    /// <summary>
    /// Occurs after a complete TCP request or response frame is transferred.
    /// </summary>
    public event EventHandler<ModbusFrameEventArgs>? FrameTransferred;

    /// <inheritdoc />
    public async ValueTask<ModbusResponse> SendAsync(ModbusRequest request, CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfDisposed(_disposed, this);
        global::YModbus.ThrowHelper.ThrowIfNull(request, nameof(request));

        await _sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ushort transactionId = GetNextTransactionId();
            byte[] requestFrame = BuildFrame(transactionId, request);
            await _channel.WriteAsync(requestFrame, cancellationToken).ConfigureAwait(false);
            RaiseFrameTransferred(ModbusFrameDirection.Sent, requestFrame, "Request");
            return await ReadResponseAsync(transactionId, request, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _disposed = true;
            _sendLock.Dispose();
            _channel.Dispose();
        }

        return default;
    }

    private byte[] BuildFrame(ushort transactionId, ModbusRequest request)
    {
        byte[] pdu = request.ToPdu();
        MbapHeader header = MbapHeader.Create(transactionId, request.UnitId, pdu.Length);
        byte[] frame = new byte[MbapHeader.Size + pdu.Length];
        header.Encode(frame.AsSpan(0, MbapHeader.Size));
        pdu.CopyTo(frame.AsSpan(MbapHeader.Size));
        return frame;
    }

    private async ValueTask<ModbusResponse> ReadResponseAsync(ushort transactionId, ModbusRequest request, CancellationToken cancellationToken)
    {
        byte[] headerBuffer = new byte[MbapHeader.Size];
        await ReadExactlyAsync(headerBuffer, cancellationToken).ConfigureAwait(false);

        MbapHeader header = MbapHeader.Decode(headerBuffer);
        ValidateHeader(header, transactionId, request.UnitId);

        int pduLength = header.Length - 1;
        if (pduLength < 2)
        {
            throw new ModbusTransportException("TCP response PDU is too short.");
        }

        byte[] pdu = new byte[pduLength];
        await ReadExactlyAsync(pdu, cancellationToken).ConfigureAwait(false);
        RaiseFrameTransferred(ModbusFrameDirection.Received, Combine(headerBuffer, pdu), "Response");

        byte functionByte = pdu[0];
        bool isException = (functionByte & 0x80) != 0;
        ModbusFunctionCode responseFunction = (ModbusFunctionCode)(isException ? functionByte - 0x80 : functionByte);
        if (responseFunction != request.FunctionCode)
        {
            throw new ModbusProtocolException("TCP response function code does not match the request.");
        }

        if (isException)
        {
            if (pdu.Length != 2)
            {
                throw new ModbusProtocolException("Exception response must contain exactly one exception code.");
            }

            return ModbusResponse.Exception(header.UnitId, responseFunction, (ModbusExceptionCode)pdu[1]);
        }

        return ModbusResponse.Success(header.UnitId, responseFunction, pdu.AsSpan(1));
    }

    private static byte[] Combine(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        byte[] buffer = new byte[first.Length + second.Length];
        first.CopyTo(buffer);
        second.CopyTo(buffer.AsSpan(first.Length));
        return buffer;
    }

    private async ValueTask ReadExactlyAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int count = await _channel.ReadAsync(buffer.Slice(offset), cancellationToken).ConfigureAwait(false);
            if (count <= 0)
            {
                throw new ModbusTransportException("TCP channel closed before the expected bytes were received.");
            }

            offset += count;
        }
    }

    private static void ValidateHeader(MbapHeader header, ushort transactionId, byte unitId)
    {
        if (header.TransactionId != transactionId)
        {
            throw new ModbusProtocolException("TCP response transaction id does not match the request.");
        }

        if (header.ProtocolId != MbapHeader.ModbusProtocolId)
        {
            throw new ModbusProtocolException("TCP response protocol id is not valid for Modbus.");
        }

        if (header.UnitId != unitId)
        {
            throw new ModbusProtocolException("TCP response unit id does not match the request.");
        }

        if (header.Length < 2)
        {
            throw new ModbusProtocolException("TCP response length is too short.");
        }
    }

    private ushort GetNextTransactionId()
    {
        unchecked
        {
            _nextTransactionId++;
            if (_nextTransactionId == 0)
            {
                _nextTransactionId = 1;
            }

            return _nextTransactionId;
        }
    }

    private void RaiseFrameTransferred(ModbusFrameDirection direction, byte[] frame, string message)
    {
        FrameTransferred?.Invoke(this, new ModbusFrameEventArgs(direction, frame, message));
    }
}
