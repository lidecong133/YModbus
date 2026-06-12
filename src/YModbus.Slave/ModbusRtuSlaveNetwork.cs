using YModbus.Abstractions;
using YModbus.Protocol;

namespace YModbus.Slave;

/// <summary>
/// Hosts multiple Modbus RTU slave units on one byte channel and routes requests by Slave ID.
/// </summary>
public sealed class ModbusRtuSlaveNetwork : IAsyncDisposable
{
    private readonly IModbusByteChannel _channel;
    private readonly bool _leaveOpen;
    private readonly Dictionary<byte, SlaveEntry> _slaves = new();
    private CancellationTokenSource? _serverCancellation;
    private Task? _serverTask;
    private bool _disposed;

    /// <summary>
    /// Initializes a multi-unit Modbus RTU slave network.
    /// </summary>
    public ModbusRtuSlaveNetwork(IModbusByteChannel channel, bool leaveOpen = false)
    {
        _channel = channel ?? throw new ArgumentNullException(nameof(channel));
        _leaveOpen = leaveOpen;
    }

    /// <summary>
    /// Gets a value indicating whether the RTU network loop is running.
    /// </summary>
    public bool IsRunning => _serverTask is not null && !_serverTask.IsCompleted;

    /// <summary>
    /// Gets the slave ids currently registered in this network.
    /// </summary>
    public IReadOnlyCollection<byte> SlaveIds => UnitIds;

    /// <summary>
    /// Gets the identifiers currently registered in this network. Prefer <see cref="SlaveIds"/> for RTU terminology.
    /// </summary>
    public IReadOnlyCollection<byte> UnitIds
    {
        get
        {
            lock (_slaves)
            {
                return _slaves.Keys.OrderBy(static unitId => unitId).ToArray();
            }
        }
    }

    /// <summary>
    /// Occurs when the network emits traffic or diagnostic information.
    /// </summary>
    public event EventHandler<ModbusTrafficEventArgs>? Traffic;

    /// <summary>
    /// Adds one slave unit to the network.
    /// </summary>
    public void AddSlave(ModbusSlaveDefinition definition, IModbusSlaveDataStore? dataStore = null)
    {
        ThrowHelper.ThrowIfNull(definition, nameof(definition));
        ValidateDefinition(definition);

        IModbusSlaveDataStore effectiveStore = dataStore ?? new ModbusSlaveDataStore(definition.PointCount);
        SlaveEntry entry = new(definition, effectiveStore);

        lock (_slaves)
        {
            if (_slaves.ContainsKey(definition.SlaveId))
            {
                throw new InvalidOperationException($"A slave with slave id {definition.SlaveId} is already registered.");
            }

            _slaves.Add(definition.SlaveId, entry);
        }
    }

    /// <summary>
    /// Removes one slave unit from the network.
    /// </summary>
    public bool RemoveSlave(byte slaveId)
    {
        lock (_slaves)
        {
            return _slaves.Remove(slaveId);
        }
    }

    /// <summary>
    /// Gets the data store for a registered slave id.
    /// </summary>
    public bool TryGetDataStore(byte slaveId, out IModbusSlaveDataStore? dataStore)
    {
        lock (_slaves)
        {
            if (_slaves.TryGetValue(slaveId, out SlaveEntry? entry))
            {
                dataStore = entry.DataStore;
                return true;
            }
        }

        dataStore = null;
        return false;
    }

    /// <summary>
    /// Starts processing RTU frames from the byte channel.
    /// </summary>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        ThrowHelper.ThrowIfDisposed(_disposed, this);

        if (IsRunning)
        {
            return Task.CompletedTask;
        }

        _serverCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _serverTask = ServeAsync(_serverCancellation.Token);
        RaiseInformation($"RTU slave network listening on byte channel with {_slaves.Count} unit(s).");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Stops the RTU network loop.
    /// </summary>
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

    /// <inheritdoc />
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
                    RaiseError("Invalid RTU CRC.", requestFrame);
                    continue;
                }

                byte slaveId = requestFrame[0];
                byte[] pdu = requestFrame.AsSpan(1, requestFrame.Length - 3).ToArray();
                RaiseTraffic(ModbusTrafficDirection.Received, requestFrame, "Request");

                if (slaveId == ModbusLimits.BroadcastSlaveId)
                {
                    ProcessBroadcastRequest(pdu);
                    continue;
                }

                SlaveEntry? entry = GetEntry(slaveId);
                if (entry is null)
                {
                    RaiseInformation($"RTU request ignored for slave id {slaveId}.");
                    continue;
                }

                entry.Processor.RecordRequestMessage(slaveId);

                if (entry.Definition.ResponseDelayMilliseconds > 0)
                {
                    await Task.Delay(entry.Definition.ResponseDelayMilliseconds, cancellationToken).ConfigureAwait(false);
                }

                if (entry.Definition.SkipResponse)
                {
                    entry.Processor.RecordNoResponse();
                    RaiseInformation($"Response skipped for slave id {slaveId}.");
                    continue;
                }

                byte[] responsePdu = BuildEntryResponse(entry, slaveId, pdu);
                byte[] responseFrame = BuildRtuFrame(slaveId, responsePdu);
                await _channel.WriteAsync(responseFrame, cancellationToken).ConfigureAwait(false);
                RaiseTraffic(ModbusTrafficDirection.Sent, responseFrame, "Response");
            }
        }
        catch (IOException exception)
        {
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

        byte[] tail = await ReadRequestTailAsync(prefix[0], prefix[1], cancellationToken).ConfigureAwait(false);
        return Combine(prefix, tail);
    }

    private async Task<byte[]> ReadRequestTailAsync(byte slaveId, byte function, CancellationToken cancellationToken)
    {
        return function switch
        {
            0x01 or 0x02 or 0x03 or 0x04 or 0x05 or 0x06 or 0x08 => await ReadFixedTailAsync(6, cancellationToken).ConfigureAwait(false),
            0x0B or 0x11 => await ReadFixedTailAsync(2, cancellationToken).ConfigureAwait(false),
            0x0F or 0x10 => await ReadByteCountTailAsync(5, cancellationToken).ConfigureAwait(false),
            0x16 => await ReadFixedTailAsync(8, cancellationToken).ConfigureAwait(false),
            0x17 => await ReadByteCountTailAsync(9, cancellationToken).ConfigureAwait(false),
            0x2B => await ReadFixedTailAsync(5, cancellationToken).ConfigureAwait(false),
            _ when TryGetCustomRtuRequestReadStrategy(slaveId, function, out ModbusRtuRequestReadStrategy strategy) => await ReadCustomTailAsync(strategy, cancellationToken).ConfigureAwait(false),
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

    private bool TryGetCustomRtuRequestReadStrategy(byte slaveId, byte function, out ModbusRtuRequestReadStrategy strategy)
    {
        if (slaveId == ModbusLimits.BroadcastSlaveId)
        {
            foreach (SlaveEntry entry in SnapshotEntries())
            {
                if (entry.Processor.TryGetCustomRtuRequestReadStrategy(function, out strategy))
                {
                    return true;
                }
            }
        }
        else if (GetEntry(slaveId) is SlaveEntry entry && entry.Processor.TryGetCustomRtuRequestReadStrategy(function, out strategy))
        {
            return true;
        }

        strategy = null!;
        return false;
    }

    private void ProcessBroadcastRequest(byte[] pdu)
    {
        SlaveEntry[] entries = SnapshotEntries();
        foreach (SlaveEntry entry in entries)
        {
            entry.Processor.RecordRequestMessage(ModbusLimits.BroadcastSlaveId);
            _ = BuildEntryResponse(entry, ModbusLimits.BroadcastSlaveId, pdu);
        }

        RaiseInformation($"Broadcast request processed by {entries.Length} slave unit(s) without response.");
    }

    private static byte[] BuildEntryResponse(SlaveEntry entry, byte slaveId, byte[] pdu)
    {
        byte[] responsePdu;
        try
        {
            responsePdu = entry.Processor.BuildResponse(slaveId, pdu);
        }
        catch (ArgumentOutOfRangeException)
        {
            responsePdu = BuildExceptionResponse(pdu, ModbusExceptionCode.IllegalDataAddress);
        }
        catch (ArgumentException)
        {
            responsePdu = BuildExceptionResponse(pdu, ModbusExceptionCode.IllegalDataValue);
        }

        entry.Processor.RecordResponseCompletion(pdu, responsePdu);
        return responsePdu;
    }

    private SlaveEntry? GetEntry(byte slaveId)
    {
        lock (_slaves)
        {
            _slaves.TryGetValue(slaveId, out SlaveEntry? entry);
            return entry;
        }
    }

    private SlaveEntry[] SnapshotEntries()
    {
        lock (_slaves)
        {
            return _slaves.Values.ToArray();
        }
    }

    private static byte[] BuildRtuFrame(byte slaveId, ReadOnlySpan<byte> pdu)
    {
        byte[] frame = new byte[1 + pdu.Length + 2];
        frame[0] = slaveId;
        pdu.CopyTo(frame.AsSpan(1));
        ModbusChecksum.WriteCrc(frame.AsSpan(0, frame.Length - 2), frame.AsSpan(frame.Length - 2, 2));
        return frame;
    }

    private static byte[] Combine(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        byte[] buffer = new byte[first.Length + second.Length];
        first.CopyTo(buffer);
        second.CopyTo(buffer.AsSpan(first.Length));
        return buffer;
    }

    private static byte[] BuildExceptionResponse(ReadOnlySpan<byte> pdu, ModbusExceptionCode exceptionCode)
    {
        byte function = pdu.IsEmpty ? (byte)0 : pdu[0];
        return new[] { (byte)(function | 0x80), (byte)exceptionCode };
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

    private static void ValidateDefinition(ModbusSlaveDefinition definition)
    {
        ThrowHelper.ThrowIfNull(definition.DeviceIdentification, nameof(definition.DeviceIdentification));
        ThrowHelper.ThrowIfNull(definition.ReportServerId, nameof(definition.ReportServerId));
        if (definition.SlaveId is 0 or > ModbusLimits.MaxSlaveId)
        {
            throw new ArgumentOutOfRangeException(nameof(definition.SlaveId), definition.SlaveId, "Slave id must be in range 1..247.");
        }

        if (definition.PointCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(definition.PointCount), definition.PointCount, "Point count must be greater than zero.");
        }

        if (definition.ResponseDelayMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(definition.ResponseDelayMilliseconds), definition.ResponseDelayMilliseconds, "Response delay must not be negative.");
        }

        if (definition.ForcedExceptionCode is ModbusExceptionCode exceptionCode && !Enum.IsDefined(typeof(ModbusExceptionCode), exceptionCode))
        {
            throw new ArgumentOutOfRangeException(nameof(definition.ForcedExceptionCode), definition.ForcedExceptionCode, "Forced exception code must be a defined Modbus exception code.");
        }
    }

    private sealed class SlaveEntry
    {
        public SlaveEntry(ModbusSlaveDefinition definition, IModbusSlaveDataStore dataStore)
        {
            Definition = definition;
            DataStore = dataStore;
            Processor = new ModbusSlaveRequestProcessor(definition, dataStore);
        }

        public ModbusSlaveDefinition Definition { get; }

        public IModbusSlaveDataStore DataStore { get; }

        public ModbusSlaveRequestProcessor Processor { get; }
    }
}
