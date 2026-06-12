using YModbus.Abstractions;
using YModbus.Protocol;

namespace YModbus.Slave;

public sealed class ModbusRtuSlaveServer : IAsyncDisposable
{
    private readonly IModbusByteChannel _channel;
    private readonly bool _leaveOpen;
    private readonly ModbusRtuSlaveOptions _options;
    private readonly ModbusSlaveRequestProcessor _requestProcessor;
    private CancellationTokenSource? _serverCancellation;
    private Task? _serverTask;
    private bool _disposed;

    public ModbusRtuSlaveServer(IModbusByteChannel channel, ModbusRtuSlaveOptions options, IModbusSlaveDataStore? dataStore = null, bool leaveOpen = false)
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
        RaiseInformation($"RTU slave listening on byte channel, slave id {_options.SlaveId}.");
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
                byte[]? requestFrame = await TryReadRequestFrameAsync(cancellationToken).ConfigureAwait(false);
                if (requestFrame is null)
                {
                    break;
                }

                if (!ModbusChecksum.ValidateCrc(requestFrame))
                {
                    _requestProcessor.RecordBusCommunicationError();
                    RaiseError("Invalid RTU CRC.", requestFrame);
                    continue;
                }

                byte slaveId = requestFrame[0];
                byte[] pdu = requestFrame.AsSpan(1, requestFrame.Length - 3).ToArray();
                RaiseTraffic(ModbusTrafficDirection.Received, requestFrame, "Request");
                _requestProcessor.RecordRequestMessage(slaveId);

                if (!_options.IgnoreSlaveId && slaveId != _options.SlaveId && slaveId != ModbusLimits.BroadcastSlaveId)
                {
                    RaiseInformation($"RTU request ignored for slave id {slaveId}.");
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

                byte[] responseFrame = BuildRtuFrame(slaveId, responsePdu, _options.CorruptChecksum);
                await _channel.WriteAsync(responseFrame, cancellationToken).ConfigureAwait(false);
                RaiseTraffic(ModbusTrafficDirection.Sent, responseFrame, "Response");
            }
        }
        catch (IOException exception)
        {
            _requestProcessor.RecordBusCommunicationError();
            RaiseError($"RTU channel IO error: {exception.Message}", Array.Empty<byte>());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private async Task<byte[]?> TryReadRequestFrameAsync(CancellationToken cancellationToken)
    {
        byte[] prefix = new byte[2];
        bool hasPrefix = await TryReadExactlyAsync(prefix, cancellationToken).ConfigureAwait(false);
        if (!hasPrefix)
        {
            return null;
        }

        byte[] tail = await ReadRequestTailAsync(prefix[1], cancellationToken).ConfigureAwait(false);
        return Combine(prefix, tail);
    }

    private async Task<byte[]> ReadRequestTailAsync(byte function, CancellationToken cancellationToken)
    {
        return function switch
        {
            0x01 or 0x02 or 0x03 or 0x04 or 0x05 or 0x06 or 0x08 => await ReadFixedTailAsync(6, cancellationToken).ConfigureAwait(false),
            0x0B or 0x11 => await ReadFixedTailAsync(2, cancellationToken).ConfigureAwait(false),
            0x0F or 0x10 => await ReadByteCountTailAsync(5, cancellationToken).ConfigureAwait(false),
            0x16 => await ReadFixedTailAsync(8, cancellationToken).ConfigureAwait(false),
            0x17 => await ReadByteCountTailAsync(9, cancellationToken).ConfigureAwait(false),
            0x2B => await ReadFixedTailAsync(5, cancellationToken).ConfigureAwait(false),
            _ when _requestProcessor.TryGetCustomRtuRequestReadStrategy(function, out ModbusRtuRequestReadStrategy strategy) => await ReadCustomTailAsync(strategy, cancellationToken).ConfigureAwait(false),
            _ => await ReadFixedTailAsync(2, cancellationToken).ConfigureAwait(false)
        };
    }

    private async Task<byte[]> ReadCustomTailAsync(ModbusRtuRequestReadStrategy strategy, CancellationToken cancellationToken)
    {
        return strategy.Mode switch
        {
            ModbusRtuRequestReadMode.FixedPayloadLength => await ReadFixedTailAsync(strategy.FixedPayloadLength + 2, cancellationToken).ConfigureAwait(false),
            ModbusRtuRequestReadMode.ByteCountPrefixedPayload => await ReadByteCountTailAsync(strategy.HeaderLengthAfterFunction, cancellationToken).ConfigureAwait(false),
            _ => await ReadFixedTailAsync(2, cancellationToken).ConfigureAwait(false)
        };
    }

    private async Task<byte[]> ReadFixedTailAsync(int length, CancellationToken cancellationToken)
    {
        byte[] tail = new byte[length];
        await ReadExactlyAsync(tail, cancellationToken).ConfigureAwait(false);
        return tail;
    }

    private async Task<byte[]> ReadByteCountTailAsync(int headerLengthAfterFunction, CancellationToken cancellationToken)
    {
        byte[] header = new byte[headerLengthAfterFunction];
        await ReadExactlyAsync(header, cancellationToken).ConfigureAwait(false);

        byte byteCount = header[header.Length - 1];
        byte[] dataAndCrc = new byte[byteCount + 2];
        await ReadExactlyAsync(dataAndCrc, cancellationToken).ConfigureAwait(false);
        return Combine(header, dataAndCrc);
    }

    private async Task<bool> TryReadExactlyAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int count = await _channel.ReadAsync(buffer.Slice(offset), cancellationToken).ConfigureAwait(false);
            if (count <= 0)
            {
                return offset == 0 ? false : throw new IOException("RTU channel closed during a Modbus frame.");
            }

            offset += count;
        }

        return true;
    }

    private async Task ReadExactlyAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        bool completed = await TryReadExactlyAsync(buffer, cancellationToken).ConfigureAwait(false);
        if (!completed)
        {
            throw new IOException("RTU channel closed before a Modbus frame was received.");
        }
    }

    private static byte[] BuildRtuFrame(byte slaveId, ReadOnlySpan<byte> pdu, bool corruptChecksum)
    {
        byte[] frame = new byte[1 + pdu.Length + 2];
        frame[0] = slaveId;
        pdu.CopyTo(frame.AsSpan(1));
        ModbusChecksum.WriteCrc(frame.AsSpan(0, frame.Length - 2), frame.AsSpan(frame.Length - 2, 2));
        if (corruptChecksum)
        {
            frame[frame.Length - 1] ^= 0xFF;
        }

        return frame;
    }

    private static byte[] Combine(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        byte[] buffer = new byte[first.Length + second.Length];
        first.CopyTo(buffer);
        second.CopyTo(buffer.AsSpan(first.Length));
        return buffer;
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

    private static void ValidateOptions(ModbusRtuSlaveOptions options)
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
