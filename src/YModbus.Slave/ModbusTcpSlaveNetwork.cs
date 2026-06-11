using System.Net;
using System.Net.Sockets;
using YModbus.Protocol;
using YModbus.Protocol.Frames;

namespace YModbus.Slave;

/// <summary>
/// Hosts multiple Modbus TCP slave units on one listener and routes requests by Unit ID.
/// </summary>
public sealed class ModbusTcpSlaveNetwork : IAsyncDisposable
{
    private readonly ModbusTcpSlaveNetworkOptions _options;
    private readonly Dictionary<byte, SlaveEntry> _slaves = new();
    private readonly List<Task> _clientTasks = new();
    private TcpListener? _listener;
    private CancellationTokenSource? _serverCancellation;
    private Task? _acceptTask;

    /// <summary>
    /// Initializes a multi-unit Modbus TCP slave network.
    /// </summary>
    public ModbusTcpSlaveNetwork(ModbusTcpSlaveNetworkOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        ValidateOptions(_options);
    }

    /// <summary>
    /// Gets a value indicating whether the listener is running.
    /// </summary>
    public bool IsRunning => _listener is not null;

    /// <summary>
    /// Gets the configured endpoint.
    /// </summary>
    public IPEndPoint EndPoint => new(_options.ListenAddress, _options.Port);

    /// <summary>
    /// Gets the active endpoint, including an assigned ephemeral port when Port is 0.
    /// </summary>
    public IPEndPoint ActiveEndPoint => _listener?.LocalEndpoint is IPEndPoint endpoint ? endpoint : EndPoint;

    /// <summary>
    /// Gets the unit ids currently registered in this network.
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
            if (_slaves.ContainsKey(definition.UnitId))
            {
                throw new InvalidOperationException($"A slave with unit id {definition.UnitId} is already registered.");
            }

            _slaves.Add(definition.UnitId, entry);
        }
    }

    /// <summary>
    /// Removes one slave unit from the network.
    /// </summary>
    public bool RemoveSlave(byte unitId)
    {
        lock (_slaves)
        {
            return _slaves.Remove(unitId);
        }
    }

    /// <summary>
    /// Gets the data store for a registered unit id.
    /// </summary>
    public bool TryGetDataStore(byte unitId, out IModbusSlaveDataStore? dataStore)
    {
        lock (_slaves)
        {
            if (_slaves.TryGetValue(unitId, out SlaveEntry? entry))
            {
                dataStore = entry.DataStore;
                return true;
            }
        }

        dataStore = null;
        return false;
    }

    /// <summary>
    /// Starts listening for Modbus TCP clients.
    /// </summary>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_listener is not null)
        {
            return Task.CompletedTask;
        }

        _serverCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _listener = new TcpListener(_options.ListenAddress, _options.Port);
        _listener.Start();
        _acceptTask = AcceptLoopAsync(_serverCancellation.Token);
        RaiseInformation($"Listening on {_options.ListenAddress}:{_options.Port} with {_slaves.Count} slave unit(s).");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Stops the listener and waits for connected clients to exit.
    /// </summary>
    public async Task StopAsync()
    {
        if (_listener is null)
        {
            return;
        }

        _serverCancellation?.Cancel();
        _listener.Stop();

        if (_acceptTask is not null)
        {
            try
            {
                await _acceptTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (SocketException)
            {
            }
        }

        Task[] clientTasks;
        lock (_clientTasks)
        {
            clientTasks = _clientTasks.ToArray();
        }

        try
        {
            await Task.WhenAll(clientTasks).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }

        _serverCancellation?.Dispose();
        _serverCancellation = null;
        _acceptTask = null;
        _listener = null;
        RaiseInformation("Stopped.");
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
    }

    private async Task AcceptLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
#if NETSTANDARD2_0
                client = await _listener!.AcceptTcpClientAsync().ConfigureAwait(false);
#else
                client = await _listener!.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
#endif
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException)
            {
                break;
            }

            Task task = HandleClientAsync(client, cancellationToken);
            lock (_clientTasks)
            {
                _clientTasks.Add(task);
            }

            _ = task.ContinueWith(
                completedTask =>
                {
                    lock (_clientTasks)
                    {
                        _clientTasks.Remove(completedTask);
                    }
                },
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using (client)
        {
            IPEndPoint? remote = client.Client.RemoteEndPoint as IPEndPoint;
            RaiseInformation($"Client connected: {remote}.");

            NetworkStream stream = client.GetStream();
            byte[] headerBuffer = new byte[MbapHeader.Size];

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    bool hasHeader = await TryReadExactlyAsync(stream, headerBuffer, cancellationToken).ConfigureAwait(false);
                    if (!hasHeader)
                    {
                        break;
                    }

                    MbapHeader header = MbapHeader.Decode(headerBuffer);
                    if (header.ProtocolId != MbapHeader.ModbusProtocolId || header.Length < 2)
                    {
                        RaiseError("Invalid MBAP header.", headerBuffer);
                        break;
                    }

                    byte[] pdu = new byte[header.Length - 1];
                    bool hasPdu = await TryReadExactlyAsync(stream, pdu, cancellationToken).ConfigureAwait(false);
                    if (!hasPdu)
                    {
                        break;
                    }

                    byte[] requestFrame = Combine(headerBuffer, pdu);
                    RaiseTraffic(ModbusTrafficDirection.Received, requestFrame, "Request");

                    SlaveEntry? entry = GetEntry(header.UnitId);
                    byte[] responsePdu;
                    if (entry is null)
                    {
                        responsePdu = BuildExceptionResponse(pdu, ModbusExceptionCode.GatewayTargetDeviceFailedToRespond);
                        RaiseInformation($"No slave registered for unit id {header.UnitId}.");
                    }
                    else
                    {
                        entry.Processor.RecordRequestMessage(header.UnitId);

                        if (entry.Definition.ResponseDelayMilliseconds > 0)
                        {
                            await Task.Delay(entry.Definition.ResponseDelayMilliseconds, cancellationToken).ConfigureAwait(false);
                        }

                        if (entry.Definition.SkipResponse)
                        {
                            entry.Processor.RecordNoResponse();
                            RaiseInformation($"Response skipped for unit id {header.UnitId}.");
                            continue;
                        }

                        responsePdu = BuildEntryResponse(entry, header.UnitId, pdu);
                    }

                    MbapHeader responseHeader = MbapHeader.Create(header.TransactionId, header.UnitId, responsePdu.Length);
                    byte[] responseFrame = new byte[MbapHeader.Size + responsePdu.Length];
                    responseHeader.Encode(responseFrame.AsSpan(0, MbapHeader.Size));
                    responsePdu.CopyTo(responseFrame.AsSpan(MbapHeader.Size));

                    await WriteAllAsync(stream, responseFrame, cancellationToken).ConfigureAwait(false);
                    RaiseTraffic(ModbusTrafficDirection.Sent, responseFrame, "Response");
                }
            }
            catch (IOException exception)
            {
                RaiseError($"Client IO error: {exception.Message}", Array.Empty<byte>());
            }
            catch (SocketException exception)
            {
                RaiseError($"Client socket error: {exception.Message}", Array.Empty<byte>());
            }
            finally
            {
                RaiseInformation($"Client disconnected: {remote}.");
            }
        }
    }

    private static byte[] BuildEntryResponse(SlaveEntry entry, byte unitId, byte[] pdu)
    {
        try
        {
            byte[] responsePdu = entry.Processor.BuildResponse(unitId, pdu);
            entry.Processor.RecordResponseCompletion(pdu, responsePdu);
            return responsePdu;
        }
        catch (ArgumentOutOfRangeException)
        {
            return BuildExceptionResponse(pdu, ModbusExceptionCode.IllegalDataAddress);
        }
        catch (ArgumentException)
        {
            return BuildExceptionResponse(pdu, ModbusExceptionCode.IllegalDataValue);
        }
    }

    private SlaveEntry? GetEntry(byte unitId)
    {
        lock (_slaves)
        {
            _slaves.TryGetValue(unitId, out SlaveEntry? entry);
            return entry;
        }
    }

    private static async Task<bool> TryReadExactlyAsync(NetworkStream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
#if NETSTANDARD2_0
            int count = await stream.ReadAsync(buffer, offset, buffer.Length - offset, cancellationToken).ConfigureAwait(false);
#else
            int count = await stream.ReadAsync(buffer.AsMemory(offset), cancellationToken).ConfigureAwait(false);
#endif
            if (count == 0)
            {
                return offset == 0 ? false : throw new IOException("TCP client closed the connection during a Modbus frame.");
            }

            offset += count;
        }

        return true;
    }

    private static async Task WriteAllAsync(NetworkStream stream, byte[] buffer, CancellationToken cancellationToken)
    {
#if NETSTANDARD2_0
        await stream.WriteAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false);
#else
        await stream.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
#endif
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

    private static void ValidateOptions(ModbusTcpSlaveNetworkOptions options)
    {
        ThrowHelper.ThrowIfNull(options.ListenAddress, nameof(options.ListenAddress));
        if (options.Port < IPEndPoint.MinPort || options.Port > IPEndPoint.MaxPort)
        {
            throw new ArgumentOutOfRangeException(nameof(options.Port), options.Port, "Port must be in range 0..65535.");
        }
    }

    private static void ValidateDefinition(ModbusSlaveDefinition definition)
    {
        ThrowHelper.ThrowIfNull(definition.DeviceIdentification, nameof(definition.DeviceIdentification));
        ThrowHelper.ThrowIfNull(definition.ReportServerId, nameof(definition.ReportServerId));
        if (definition.UnitId is 0 or > ModbusLimits.MaxUnitId)
        {
            throw new ArgumentOutOfRangeException(nameof(definition.UnitId), definition.UnitId, "Unit id must be in range 1..247.");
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
