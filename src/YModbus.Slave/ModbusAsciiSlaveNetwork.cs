using YModbus.Abstractions;
using YModbus.Protocol;
using YModbus.Protocol.Frames;

namespace YModbus.Slave;

/// <summary>
/// Hosts multiple Modbus ASCII slave units on one byte channel and routes requests by Slave ID.
/// </summary>
public sealed class ModbusAsciiSlaveNetwork : IAsyncDisposable
{
    private readonly IModbusByteChannel _channel;
    private readonly bool _leaveOpen;
    private readonly Dictionary<byte, SlaveEntry> _slaves = new();
    private readonly byte[] _readBuffer = new byte[1];
    private CancellationTokenSource? _serverCancellation;
    private Task? _serverTask;
    private bool _disposed;

    /// <summary>
    /// Initializes a multi-unit Modbus ASCII slave network.
    /// </summary>
    public ModbusAsciiSlaveNetwork(IModbusByteChannel channel, bool leaveOpen = false)
    {
        _channel = channel ?? throw new ArgumentNullException(nameof(channel));
        _leaveOpen = leaveOpen;
    }

    /// <summary>
    /// Gets a value indicating whether the ASCII network loop is running.
    /// </summary>
    public bool IsRunning => _serverTask is not null && !_serverTask.IsCompleted;

    /// <summary>
    /// Gets the slave ids currently registered in this network.
    /// </summary>
    public IReadOnlyCollection<byte> SlaveIds => UnitIds;

    /// <summary>
    /// Gets the identifiers currently registered in this network. Prefer <see cref="SlaveIds"/> for ASCII terminology.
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
    /// Starts processing ASCII frames from the byte channel.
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
        RaiseInformation($"ASCII slave network listening on byte channel with {_slaves.Count} unit(s).");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Stops the ASCII network loop.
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
                    RaiseError(exception.Message, asciiFrame);
                    continue;
                }
                catch (ModbusLrcException exception)
                {
                    RaiseError(exception.Message, asciiFrame);
                    continue;
                }

                byte slaveId = binaryFrame[0];
                byte[] pdu = binaryFrame.AsSpan(1, binaryFrame.Length - 2).ToArray();
                RaiseTraffic(ModbusTrafficDirection.Received, asciiFrame, "Request");

                if (slaveId == ModbusLimits.BroadcastSlaveId)
                {
                    ProcessBroadcastRequest(pdu);
                    continue;
                }

                SlaveEntry? entry = GetEntry(slaveId);
                if (entry is null)
                {
                    RaiseInformation($"ASCII request ignored for slave id {slaveId}.");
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
                byte[] responseFrame = BuildAsciiFrame(slaveId, responsePdu);
                await _channel.WriteAsync(responseFrame, cancellationToken).ConfigureAwait(false);
                RaiseTraffic(ModbusTrafficDirection.Sent, responseFrame, "Response");
            }
        }
        catch (IOException exception)
        {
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

    private static byte[] BuildAsciiFrame(byte slaveId, ReadOnlySpan<byte> pdu)
    {
        byte[] unitFrame = new byte[1 + pdu.Length];
        unitFrame[0] = slaveId;
        pdu.CopyTo(unitFrame.AsSpan(1));
        return ModbusAsciiFrame.Encode(unitFrame);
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
