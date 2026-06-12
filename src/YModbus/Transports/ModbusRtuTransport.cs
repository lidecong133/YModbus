using YModbus.Abstractions;
using YModbus.Diagnostics;
using YModbus.Protocol;

namespace YModbus.Transports;

/// <summary>
/// Implements Modbus RTU framing with CRC validation over an <see cref="IModbusByteChannel"/>.
/// </summary>
public sealed class ModbusRtuTransport : IModbusTransport
{
    private readonly IModbusByteChannel _channel;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private bool _disposed;

    /// <summary>
    /// Initializes a Modbus RTU transport over a byte channel.
    /// </summary>
    /// <param name="channel">The channel used to read and write binary RTU frames.</param>
    /// <exception cref="ArgumentNullException"><paramref name="channel"/> is <see langword="null"/>.</exception>
    public ModbusRtuTransport(IModbusByteChannel channel)
    {
        _channel = channel ?? throw new ArgumentNullException(nameof(channel));
    }

    /// <summary>
    /// Occurs after a complete RTU request or response frame is transferred.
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
            byte[] requestFrame = BuildFrame(request.ToUnitFrame());
            _channel.DiscardInput();
            await _channel.WriteAsync(requestFrame, cancellationToken).ConfigureAwait(false);
            RaiseFrameTransferred(ModbusFrameDirection.Sent, requestFrame, "Request");

        if (request.UnitId == ModbusLimits.BroadcastUnitId)
        {
            return ModbusResponse.SuccessCustom(request.UnitId, request.FunctionCodeValue, request.Payload);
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

    private static byte[] BuildFrame(ReadOnlySpan<byte> unitFrame)
    {
        byte[] frame = new byte[unitFrame.Length + 2];
        unitFrame.CopyTo(frame);
        ModbusChecksum.WriteCrc(unitFrame, frame.AsSpan(unitFrame.Length, 2));
        return frame;
    }

    private async ValueTask<ModbusResponse> ReadResponseAsync(ModbusRequest request, CancellationToken cancellationToken)
    {
        byte[] prefix = new byte[2];
        await ReadExactlyAsync(prefix, cancellationToken).ConfigureAwait(false);

        ValidateResponsePrefix(prefix, request);
        byte functionByte = prefix[1];
        bool isException = (functionByte & 0x80) != 0;
        if (isException)
        {
            byte[] tail = new byte[3];
            await ReadExactlyAsync(tail, cancellationToken).ConfigureAwait(false);
            byte[] frame = Combine(prefix, tail);
            ValidateCrc(frame);
            RaiseFrameTransferred(ModbusFrameDirection.Received, frame, "Response");
            return ModbusResponse.ExceptionCustom(request.UnitId, request.FunctionCodeValue, (ModbusExceptionCode)tail[0]);
        }

        byte[] payloadWithCrc = await ReadPayloadAndCrcAsync(request, cancellationToken).ConfigureAwait(false);
        byte[] responseFrame = Combine(prefix, payloadWithCrc);
        ValidateCrc(responseFrame);
        RaiseFrameTransferred(ModbusFrameDirection.Received, responseFrame, "Response");
        return ModbusResponse.SuccessCustom(request.UnitId, request.FunctionCodeValue, payloadWithCrc.AsSpan(0, payloadWithCrc.Length - 2));
    }

    private async ValueTask<byte[]> ReadPayloadAndCrcAsync(ModbusRequest request, CancellationToken cancellationToken)
    {
        return request.FunctionCode switch
        {
            ModbusFunctionCode.ReadCoils or
            ModbusFunctionCode.ReadDiscreteInputs or
            ModbusFunctionCode.ReadHoldingRegisters or
            ModbusFunctionCode.ReadInputRegisters or
            ModbusFunctionCode.ReportServerId or
            ModbusFunctionCode.ReadWriteMultipleRegisters => await ReadByteCountPayloadAsync(cancellationToken).ConfigureAwait(false),

            ModbusFunctionCode.WriteSingleCoil or
            ModbusFunctionCode.WriteSingleRegister or
            ModbusFunctionCode.WriteMultipleCoils or
            ModbusFunctionCode.WriteMultipleRegisters => await ReadFixedPayloadAsync(4, cancellationToken).ConfigureAwait(false),

            ModbusFunctionCode.MaskWriteRegister => await ReadFixedPayloadAsync(6, cancellationToken).ConfigureAwait(false),

            ModbusFunctionCode.Diagnostics => await ReadFixedPayloadAsync(request.Payload.Length, cancellationToken).ConfigureAwait(false),

            ModbusFunctionCode.GetCommunicationEventCounter => await ReadFixedPayloadAsync(4, cancellationToken).ConfigureAwait(false),

            ModbusFunctionCode.ReadDeviceIdentification => await ReadDeviceIdentificationPayloadAsync(cancellationToken).ConfigureAwait(false),

            _ when request.RtuResponseReadStrategy is not null => await ReadCustomPayloadAndCrcAsync(request.RtuResponseReadStrategy, cancellationToken).ConfigureAwait(false),

            _ => throw new ModbusProtocolException($"RTU response length is not defined for function code 0x{request.FunctionCodeValue:X2}.")
        };
    }

    private async ValueTask<byte[]> ReadCustomPayloadAndCrcAsync(ModbusRtuResponseReadStrategy strategy, CancellationToken cancellationToken)
    {
        return strategy.Mode switch
        {
            ModbusRtuResponseReadMode.FixedPayloadLength => await ReadFixedPayloadAsync(strategy.FixedPayloadLength, cancellationToken).ConfigureAwait(false),
            ModbusRtuResponseReadMode.ByteCountPrefixedPayload => await ReadByteCountPayloadAsync(cancellationToken).ConfigureAwait(false),
            _ => throw new ModbusProtocolException("Custom RTU response read strategy is not valid.")
        };
    }

    private async ValueTask<byte[]> ReadByteCountPayloadAsync(CancellationToken cancellationToken)
    {
        byte[] byteCountBuffer = new byte[1];
        await ReadExactlyAsync(byteCountBuffer, cancellationToken).ConfigureAwait(false);
        int byteCount = byteCountBuffer[0];
        byte[] payloadWithCrc = new byte[1 + byteCount + 2];
        payloadWithCrc[0] = byteCountBuffer[0];
        await ReadExactlyAsync(payloadWithCrc.AsMemory(1), cancellationToken).ConfigureAwait(false);
        return payloadWithCrc;
    }

    private async ValueTask<byte[]> ReadFixedPayloadAsync(int payloadLength, CancellationToken cancellationToken)
    {
        byte[] payloadWithCrc = new byte[payloadLength + 2];
        await ReadExactlyAsync(payloadWithCrc, cancellationToken).ConfigureAwait(false);
        return payloadWithCrc;
    }

    private async ValueTask<byte[]> ReadDeviceIdentificationPayloadAsync(CancellationToken cancellationToken)
    {
        List<byte> payload = new(capacity: 16);
        byte[] header = new byte[6];
        await ReadExactlyAsync(header, cancellationToken).ConfigureAwait(false);
        payload.AddRange(header);

        int objectCount = header[5];
        for (int i = 0; i < objectCount; i++)
        {
            byte[] objectHeader = new byte[2];
            await ReadExactlyAsync(objectHeader, cancellationToken).ConfigureAwait(false);
            payload.AddRange(objectHeader);

            byte[] objectValue = new byte[objectHeader[1]];
            await ReadExactlyAsync(objectValue, cancellationToken).ConfigureAwait(false);
            payload.AddRange(objectValue);
        }

        byte[] crc = new byte[2];
        await ReadExactlyAsync(crc, cancellationToken).ConfigureAwait(false);
        payload.AddRange(crc);
        return payload.ToArray();
    }

    private async ValueTask ReadExactlyAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int count = await _channel.ReadAsync(buffer.Slice(offset), cancellationToken).ConfigureAwait(false);
            if (count <= 0)
            {
                throw new ModbusTransportException("RTU channel closed before the expected bytes were received.");
            }

            offset += count;
        }
    }

    private static void ValidateResponsePrefix(ReadOnlySpan<byte> prefix, ModbusRequest request)
    {
        if (prefix[0] != request.UnitId)
        {
            throw new ModbusProtocolException("RTU response slave id does not match the request.");
        }

        byte functionByte = prefix[1];
        byte responseFunction = (byte)((functionByte & 0x80) != 0 ? functionByte - 0x80 : functionByte);
        if (responseFunction != request.FunctionCodeValue)
        {
            throw new ModbusProtocolException("RTU response function code does not match the request.");
        }
    }

    private static void ValidateCrc(ReadOnlySpan<byte> frame)
    {
        if (!ModbusChecksum.ValidateCrc(frame))
        {
            throw new ModbusCrcException("RTU response CRC is not valid.");
        }
    }

    private static byte[] Combine(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        byte[] buffer = new byte[first.Length + second.Length];
        first.CopyTo(buffer);
        second.CopyTo(buffer.AsSpan(first.Length));
        return buffer;
    }

    private void RaiseFrameTransferred(ModbusFrameDirection direction, byte[] frame, string message)
    {
        FrameTransferred?.Invoke(this, new ModbusFrameEventArgs(direction, frame, message));
    }
}
