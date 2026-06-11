using YModbus.Abstractions;
using YModbus.Diagnostics;
using YModbus.Protocol;
using YModbus.Protocol.Frames;

namespace YModbus.Transports;

/// <summary>
/// Implements Modbus ASCII framing with LRC validation over an <see cref="IModbusByteChannel"/>.
/// </summary>
public sealed class ModbusAsciiTransport : IModbusTransport
{
    private readonly IModbusByteChannel _channel;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private bool _disposed;

    /// <summary>
    /// Initializes a Modbus ASCII transport over a byte channel.
    /// </summary>
    /// <param name="channel">The channel used to read and write Modbus ASCII frames.</param>
    /// <exception cref="ArgumentNullException"><paramref name="channel"/> is <see langword="null"/>.</exception>
    public ModbusAsciiTransport(IModbusByteChannel channel)
    {
        _channel = channel ?? throw new ArgumentNullException(nameof(channel));
    }

    /// <summary>
    /// Occurs after a complete ASCII request or response frame is transferred.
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
            byte[] requestFrame = ModbusAsciiFrame.Encode(request.ToUnitFrame());
            _channel.DiscardInput();
            await _channel.WriteAsync(requestFrame, cancellationToken).ConfigureAwait(false);
            RaiseFrameTransferred(ModbusFrameDirection.Sent, requestFrame, "Request");

            if (request.UnitId == ModbusLimits.BroadcastUnitId)
            {
                return ModbusResponse.Success(request.UnitId, request.FunctionCode, request.Payload);
            }

            return await ReadResponseAsync(request, cancellationToken).ConfigureAwait(false);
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

    private async ValueTask<ModbusResponse> ReadResponseAsync(ModbusRequest request, CancellationToken cancellationToken)
    {
        byte[] asciiFrame = await ReadAsciiFrameAsync(cancellationToken).ConfigureAwait(false);
        byte[] binaryFrame = ModbusAsciiFrame.Decode(asciiFrame);
        ModbusAsciiFrame.ValidateLrc(binaryFrame);
        ValidateResponsePrefix(binaryFrame, request);
        RaiseFrameTransferred(ModbusFrameDirection.Received, asciiFrame, "Response");

        byte functionByte = binaryFrame[1];
        bool isException = (functionByte & 0x80) != 0;
        ModbusFunctionCode responseFunction = (ModbusFunctionCode)(isException ? functionByte - 0x80 : functionByte);
        ReadOnlySpan<byte> payload = binaryFrame.AsSpan(2, binaryFrame.Length - 3);

        if (isException)
        {
            if (payload.Length != 1)
            {
                throw new ModbusProtocolException("ASCII exception response must contain exactly one exception code.");
            }

            return ModbusResponse.Exception(request.UnitId, responseFunction, (ModbusExceptionCode)payload[0]);
        }

        return ModbusResponse.Success(request.UnitId, responseFunction, payload);
    }

    private async ValueTask<byte[]> ReadAsciiFrameAsync(CancellationToken cancellationToken)
    {
        byte value;
        do
        {
            value = await ReadByteAsync(cancellationToken).ConfigureAwait(false);
        }
        while (value != ModbusAsciiFrame.StartDelimiter);

        List<byte> frame = new(128) { ModbusAsciiFrame.StartDelimiter };
        while (true)
        {
            value = await ReadByteAsync(cancellationToken).ConfigureAwait(false);
            frame.Add(value);
            if (value == ModbusAsciiFrame.CarriageReturn)
            {
                byte lineFeed = await ReadByteAsync(cancellationToken).ConfigureAwait(false);
                frame.Add(lineFeed);
                if (lineFeed != ModbusAsciiFrame.LineFeed)
                {
                    throw new ModbusProtocolException("ASCII response is not terminated by CRLF.");
                }

                return frame.ToArray();
            }

            if (frame.Count > ModbusAsciiFrame.MaxAsciiDataCharacters + 2)
            {
                throw new ModbusTransportException("ASCII response is longer than the maximum Modbus frame length.");
            }
        }
    }

    private async ValueTask<byte> ReadByteAsync(CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[1];
        int count = await _channel.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        if (count <= 0)
        {
            throw new ModbusTransportException("ASCII channel closed before a complete frame was received.");
        }

        return buffer[0];
    }

    private static void ValidateResponsePrefix(ReadOnlySpan<byte> binaryFrame, ModbusRequest request)
    {
        if (binaryFrame[0] != request.UnitId)
        {
            throw new ModbusProtocolException("ASCII response unit id does not match the request.");
        }

        byte functionByte = binaryFrame[1];
        byte responseFunction = (byte)((functionByte & 0x80) != 0 ? functionByte - 0x80 : functionByte);
        if (responseFunction != (byte)request.FunctionCode)
        {
            throw new ModbusProtocolException("ASCII response function code does not match the request.");
        }
    }

    private void RaiseFrameTransferred(ModbusFrameDirection direction, byte[] frame, string message)
    {
        FrameTransferred?.Invoke(this, new ModbusFrameEventArgs(direction, frame, message));
    }
}
