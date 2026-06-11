using System.Net;
using System.Net.Sockets;
using YModbus.Protocol;
using YModbus.Protocol.Frames;

namespace YModbus.Slave;

public sealed class ModbusTcpSlaveServer : IAsyncDisposable
{
    private readonly ModbusTcpSlaveOptions _options;
    private readonly ModbusSlaveRequestProcessor _requestProcessor;
    private readonly List<Task> _clientTasks = [];
    private TcpListener? _listener;
    private CancellationTokenSource? _serverCancellation;
    private Task? _acceptTask;

    public ModbusTcpSlaveServer(ModbusTcpSlaveOptions options, IModbusSlaveDataStore? dataStore = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        ValidateOptions(_options);
        DataStore = dataStore ?? new ModbusSlaveDataStore(_options.PointCount);
        _requestProcessor = new ModbusSlaveRequestProcessor(_options, DataStore);
    }

    public IModbusSlaveDataStore DataStore { get; }

    public bool IsRunning => _listener is not null;

    public IPEndPoint EndPoint => new(_options.ListenAddress, _options.Port);

    public IPEndPoint ActiveEndPoint => _listener?.LocalEndpoint is IPEndPoint endpoint ? endpoint : EndPoint;

    public event EventHandler<ModbusTrafficEventArgs>? Traffic;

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
        RaiseInformation($"Listening on {_options.ListenAddress}:{_options.Port}, unit id {_options.UnitId}.");
        return Task.CompletedTask;
    }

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
                        _requestProcessor.RecordBusCommunicationError();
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
                    _requestProcessor.RecordRequestMessage(header.UnitId);

                    if (_options.ResponseDelayMilliseconds > 0)
                    {
                        await Task.Delay(_options.ResponseDelayMilliseconds, cancellationToken).ConfigureAwait(false);
                    }

                    if (_options.SkipResponse)
                    {
                        _requestProcessor.RecordNoResponse();
                        RaiseInformation("Response skipped by simulation setting.");
                        continue;
                    }

                    byte[] responsePdu = _requestProcessor.BuildResponse(header.UnitId, pdu);
                    _requestProcessor.RecordResponseCompletion(pdu, responsePdu);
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

    private static async Task<bool> TryReadExactlyAsync(NetworkStream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
#if NETSTANDARD2_0
            int count = await stream.ReadAsync(buffer, offset, buffer.Length - offset, cancellationToken).ConfigureAwait(false);
#else
            int count = await stream.ReadAsync(new Memory<byte>(buffer, offset, buffer.Length - offset), cancellationToken).ConfigureAwait(false);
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

    private static void ValidateOptions(ModbusTcpSlaveOptions options)
    {
        ThrowHelper.ThrowIfNull(options.ListenAddress, nameof(options.ListenAddress));
        ThrowHelper.ThrowIfNull(options.DeviceIdentification, nameof(options.DeviceIdentification));
        ThrowHelper.ThrowIfNull(options.ReportServerId, nameof(options.ReportServerId));
        if (options.Port < IPEndPoint.MinPort || options.Port > IPEndPoint.MaxPort)
        {
            throw new ArgumentOutOfRangeException(nameof(options.Port), options.Port, "Port must be in range 0..65535.");
        }

        if (options.UnitId > ModbusLimits.MaxUnitId)
        {
            throw new ArgumentOutOfRangeException(nameof(options.UnitId), options.UnitId, "Unit id must be in range 0..247.");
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
