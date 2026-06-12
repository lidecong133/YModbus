using YModbus.Abstractions;
using YModbus.Protocol;
using YModbus.Protocol.Frames;

namespace YModbus.Slave;

public sealed class ModbusAsciiSlaveServer : IAsyncDisposable
{
    private readonly IModbusByteChannel _channel;
    private readonly bool _leaveOpen;
    private readonly ModbusAsciiSlaveOptions _options;
    private readonly ModbusSlaveRequestProcessor _requestProcessor;
    private CancellationTokenSource? _serverCancellation;
    private Task? _serverTask;
    private bool _disposed;

    public ModbusAsciiSlaveServer(IModbusByteChannel channel, ModbusAsciiSlaveOptions options, IModbusSlaveDataStore? dataStore = null, bool leaveOpen = false)
    {
        _channel = channel ?? throw new ArgumentNullException(nameof(channel));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        ValidateOptions(_options);
        _leaveOpen = leaveOpen;
        DataStore = dataStore ?? new ModbusSlaveDataStore(_options.PointCount);
        _requestProcessor = new ModbusSlaveRequestProcessor(_options, DataStore);
    }

    public IModbusSlaveDataStore DataStore { get; }

    public bool IsRunning => _serverTask is not null && !_serverTask.IsCompleted;

    public event EventHandler<ModbusTrafficEventArgs>? Traffic;

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        ThrowHelper.ThrowIfDisposed(_disposed, this);

        if (IsRunning)
        {
            return Task.CompletedTask;
        }

        _serverCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _serverTask = ServeAsync(_serverCancellation.Token);
        RaiseInformation($"ASCII slave listening on byte channel, slave id {_options.SlaveId}.");
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        if (_serverTask is null)
        {
            return;
        }

        _serverCancellation?.Cancel();
        try
        {
            await _serverTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }

        _serverCancellation?.Dispose();
        _serverCancellation = null;
        _serverTask = null;
        RaiseInformation("Stopped.");
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await StopAsync().ConfigureAwait(false);
        if (!_leaveOpen)
        {
            _channel.Dispose();
        }
    }

    private async Task ServeAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                byte[]? asciiFrame = await TryReadAsciiFrameAsync(cancellationToken).ConfigureAwait(false);
                if (asciiFrame is null)
                {
                    break;
                }

                byte[] binaryFrame;
                try
                {
                    binaryFrame = ModbusAsciiFrame.Decode(asciiFrame);
                    ModbusAsciiFrame.ValidateLrc(binaryFrame);
                }
                catch (ModbusProtocolException exception)
                {
                    _requestProcessor.RecordBusCommunicationError();
                    RaiseError(exception.Message, asciiFrame);
                    continue;
                }
                catch (ModbusLrcException exception)
                {
                    _requestProcessor.RecordBusCommunicationError();
                    RaiseError(exception.Message, asciiFrame);
                    continue;
                }

                byte slaveId = binaryFrame[0];
                byte[] pdu = binaryFrame.AsSpan(1, binaryFrame.Length - 2).ToArray();
                RaiseTraffic(ModbusTrafficDirection.Received, asciiFrame, "Request");
                _requestProcessor.RecordRequestMessage(slaveId);

                if (!_options.IgnoreSlaveId && slaveId != _options.SlaveId && slaveId != ModbusLimits.BroadcastSlaveId)
                {
                    RaiseInformation($"ASCII request ignored for slave id {slaveId}.");
                    continue;
                }

                if (_options.ResponseDelayMilliseconds > 0)
                {
                    await Task.Delay(_options.ResponseDelayMilliseconds, cancellationToken).ConfigureAwait(false);
                }

                byte[] responsePdu = _requestProcessor.BuildResponse(slaveId, pdu);
                _requestProcessor.RecordResponseCompletion(pdu, responsePdu);

                if (slaveId == ModbusLimits.BroadcastSlaveId)
                {
                    RaiseInformation("Broadcast request processed without response.");
                    continue;
                }

                if (_options.SkipResponse)
                {
                    _requestProcessor.RecordNoResponse();
                    RaiseInformation("Response skipped by simulation setting.");
                    continue;
                }

                byte[] responseFrame = BuildAsciiFrame(slaveId, responsePdu, _options.CorruptChecksum);
                await _channel.WriteAsync(responseFrame, cancellationToken).ConfigureAwait(false);
                RaiseTraffic(ModbusTrafficDirection.Sent, responseFrame, "Response");
            }
        }
        catch (IOException exception)
        {
            _requestProcessor.RecordBusCommunicationError();
            RaiseError($"ASCII channel IO error: {exception.Message}", Array.Empty<byte>());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private async Task<byte[]?> TryReadAsciiFrameAsync(CancellationToken cancellationToken)
    {
        byte value;
        do
        {
            int count = await ReadByteAsync(cancellationToken).ConfigureAwait(false);
            if (count <= 0)
            {
                return null;
            }

            value = _readBuffer[0];
        }
        while (value != ModbusAsciiFrame.StartDelimiter);

        List<byte> frame = new(128) { ModbusAsciiFrame.StartDelimiter };
        while (true)
        {
            value = await ReadRequiredByteAsync(cancellationToken).ConfigureAwait(false);
            frame.Add(value);
            if (value == ModbusAsciiFrame.CarriageReturn)
            {
                byte lineFeed = await ReadRequiredByteAsync(cancellationToken).ConfigureAwait(false);
                frame.Add(lineFeed);
                if (lineFeed != ModbusAsciiFrame.LineFeed)
                {
                    throw new IOException("ASCII frame is not terminated by CRLF.");
                }

                return frame.ToArray();
            }

            if (frame.Count > ModbusAsciiFrame.MaxAsciiDataCharacters + 2)
            {
                throw new IOException("ASCII frame is longer than the maximum Modbus frame length.");
            }
        }
    }

    private readonly byte[] _readBuffer = new byte[1];

    private async ValueTask<int> ReadByteAsync(CancellationToken cancellationToken)
    {
        return await _channel.ReadAsync(_readBuffer, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask<byte> ReadRequiredByteAsync(CancellationToken cancellationToken)
    {
        int count = await ReadByteAsync(cancellationToken).ConfigureAwait(false);
        if (count <= 0)
        {
            throw new IOException("ASCII channel closed before a complete frame was received.");
        }

        return _readBuffer[0];
    }

    private static byte[] BuildAsciiFrame(byte slaveId, ReadOnlySpan<byte> pdu, bool corruptChecksum)
    {
        byte[] unitFrame = new byte[1 + pdu.Length + 1];
        unitFrame[0] = slaveId;
        pdu.CopyTo(unitFrame.AsSpan(1));
        unitFrame[unitFrame.Length - 1] = ModbusChecksum.ComputeLrc(unitFrame.AsSpan(0, unitFrame.Length - 1));
        if (corruptChecksum)
        {
            unitFrame[unitFrame.Length - 1] ^= 0xFF;
        }

        return EncodeAsciiFrameWithLrc(unitFrame);
    }

    private static byte[] EncodeAsciiFrameWithLrc(ReadOnlySpan<byte> unitFrameWithLrc)
    {
        byte[] frame = new byte[1 + (unitFrameWithLrc.Length * 2) + 2];
        frame[0] = ModbusAsciiFrame.StartDelimiter;
        int offset = 1;
        for (int i = 0; i < unitFrameWithLrc.Length; i++)
        {
            WriteAsciiHexByte(unitFrameWithLrc[i], frame.AsSpan(offset, 2));
            offset += 2;
        }

        frame[offset++] = ModbusAsciiFrame.CarriageReturn;
        frame[offset] = ModbusAsciiFrame.LineFeed;
        return frame;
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

    private void RaiseTraffic(ModbusTrafficDirection direction, byte[] frame, string message)
    {
        Traffic?.Invoke(this, new ModbusTrafficEventArgs(direction, frame, message));
    }

    private void RaiseInformation(string message)
    {
        RaiseTraffic(ModbusTrafficDirection.Information, Array.Empty<byte>(), message);
    }

    private void RaiseError(string message, byte[] frame)
    {
        RaiseTraffic(ModbusTrafficDirection.Error, frame, message);
    }

    private static void ValidateOptions(ModbusAsciiSlaveOptions options)
    {
        ThrowHelper.ThrowIfNull(options.DeviceIdentification, nameof(options.DeviceIdentification));
        ThrowHelper.ThrowIfNull(options.ReportServerId, nameof(options.ReportServerId));
        if (options.SlaveId > ModbusLimits.MaxSlaveId)
        {
            throw new ArgumentOutOfRangeException(nameof(options.SlaveId), options.SlaveId, "Slave id must be in range 0..247.");
        }

        if (options.PointCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options.PointCount), options.PointCount, "Point count must be greater than zero.");
        }

        if (options.ResponseDelayMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options.ResponseDelayMilliseconds), options.ResponseDelayMilliseconds, "Response delay must not be negative.");
        }

        if (options.ForcedExceptionCode is ModbusExceptionCode exceptionCode && !Enum.IsDefined(typeof(ModbusExceptionCode), exceptionCode))
        {
            throw new ArgumentOutOfRangeException(nameof(options.ForcedExceptionCode), options.ForcedExceptionCode, "Forced exception code must be a defined Modbus exception code.");
        }
    }
}
