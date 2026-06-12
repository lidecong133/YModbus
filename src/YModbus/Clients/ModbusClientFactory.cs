using System.Net.Sockets;
using YModbus.Abstractions;
using YModbus.Transports;

namespace YModbus.Clients;

/// <summary>
/// Provides convenient factory methods for common Modbus client transports.
/// </summary>
/// <remarks>
/// Use this class when application code does not need to assemble transport
/// objects directly. Factory methods can optionally wrap the transport with
/// retry behavior through <see cref="ModbusRetryOptions"/>.
/// </remarks>
public static class ModbusClientFactory
{
    /// <summary>
    /// Creates a client over an existing transport.
    /// </summary>
    /// <param name="unitId">The target Modbus unit id for all requests sent by the client.</param>
    /// <param name="transport">The transport used to encode and exchange Modbus frames.</param>
    /// <param name="retryOptions">Optional retry behavior. Pass <see langword="null"/> to send each request once.</param>
    /// <returns>A Modbus client that owns the supplied transport.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="transport"/> is <see langword="null"/>.</exception>
    public static ModbusClient Create(byte unitId, IModbusTransport transport, ModbusRetryOptions? retryOptions = null)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(transport, nameof(transport));
        return new ModbusClient(unitId, ApplyRetry(transport, retryOptions));
    }

    /// <summary>
    /// Creates a multi-unit client over an existing transport.
    /// </summary>
    /// <param name="transport">The transport used to encode and exchange Modbus frames.</param>
    /// <param name="retryOptions">Optional retry behavior. Pass <see langword="null"/> to send each request once.</param>
    /// <returns>A Modbus multi-unit client that owns the supplied transport.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="transport"/> is <see langword="null"/>.</exception>
    public static ModbusMultiUnitClient CreateMultiUnit(IModbusTransport transport, ModbusRetryOptions? retryOptions = null)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(transport, nameof(transport));
        return new ModbusMultiUnitClient(ApplyRetry(transport, retryOptions));
    }

    /// <summary>
    /// Creates a client over an existing connected TCP client.
    /// </summary>
    /// <param name="unitId">The target Modbus unit id for all requests sent by the client.</param>
    /// <param name="tcpClient">A connected TCP client.</param>
    /// <param name="retryOptions">Optional retry behavior. Pass <see langword="null"/> to send each request once.</param>
    /// <param name="leaveOpen">Whether disposing the created client should leave <paramref name="tcpClient"/> open.</param>
    /// <returns>A Modbus TCP client using the supplied TCP connection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tcpClient"/> is <see langword="null"/>.</exception>
    public static ModbusClient CreateTcp(byte unitId, TcpClient tcpClient, ModbusRetryOptions? retryOptions = null, bool leaveOpen = false)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(tcpClient, nameof(tcpClient));
        return Create(unitId, new ModbusTcpTransport(new TcpClientChannel(tcpClient, leaveOpen)), retryOptions);
    }

    /// <summary>
    /// Creates a multi-unit client over an existing connected TCP client.
    /// </summary>
    /// <param name="tcpClient">A connected TCP client.</param>
    /// <param name="retryOptions">Optional retry behavior. Pass <see langword="null"/> to send each request once.</param>
    /// <param name="leaveOpen">Whether disposing the created multi-unit client should leave <paramref name="tcpClient"/> open.</param>
    /// <returns>A Modbus TCP multi-unit client using the supplied TCP connection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tcpClient"/> is <see langword="null"/>.</exception>
    public static ModbusMultiUnitClient CreateTcpMultiUnit(TcpClient tcpClient, ModbusRetryOptions? retryOptions = null, bool leaveOpen = false)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(tcpClient, nameof(tcpClient));
        return CreateMultiUnit(new ModbusTcpTransport(new TcpClientChannel(tcpClient, leaveOpen)), retryOptions);
    }

    /// <summary>
    /// Connects to a Modbus TCP endpoint and creates a client.
    /// </summary>
    /// <param name="host">The DNS name or IP address of the Modbus TCP endpoint.</param>
    /// <param name="port">The TCP port used by the Modbus TCP endpoint.</param>
    /// <param name="unitId">The target Modbus unit id for all requests sent by the client.</param>
    /// <param name="retryOptions">Optional retry behavior. Pass <see langword="null"/> to send each request once.</param>
    /// <param name="readTimeoutMilliseconds">Optional socket receive timeout in milliseconds.</param>
    /// <param name="writeTimeoutMilliseconds">Optional socket send timeout in milliseconds.</param>
    /// <param name="cancellationToken">A token used to cancel the connection attempt.</param>
    /// <returns>A connected Modbus TCP client.</returns>
    /// <exception cref="ArgumentException"><paramref name="host"/> is empty or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="port"/> is outside the TCP port range.</exception>
    public static async Task<ModbusClient> CreateTcpAsync(
        string host,
        int port,
        byte unitId = 1,
        ModbusRetryOptions? retryOptions = null,
        int? readTimeoutMilliseconds = null,
        int? writeTimeoutMilliseconds = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new ArgumentException("Host must not be empty.", nameof(host));
        }

        if (port < 0 || port > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(port), port, "Port must be in range 0..65535.");
        }

        TcpClient tcpClient = new();
        try
        {
#if NETSTANDARD2_0
            using (cancellationToken.Register(static state => ((TcpClient)state!).Dispose(), tcpClient))
            {
                await tcpClient.ConnectAsync(host, port).ConfigureAwait(false);
            }
#else
            await tcpClient.ConnectAsync(host, port, cancellationToken).ConfigureAwait(false);
#endif
            if (readTimeoutMilliseconds.HasValue)
            {
                tcpClient.ReceiveTimeout = readTimeoutMilliseconds.Value;
            }

            if (writeTimeoutMilliseconds.HasValue)
            {
                tcpClient.SendTimeout = writeTimeoutMilliseconds.Value;
            }

            return CreateTcp(unitId, tcpClient, retryOptions);
        }
        catch
        {
            tcpClient.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Connects to a Modbus TCP endpoint and creates a multi-unit client.
    /// </summary>
    /// <param name="host">The DNS name or IP address of the Modbus TCP endpoint.</param>
    /// <param name="port">The TCP port used by the Modbus TCP endpoint.</param>
    /// <param name="retryOptions">Optional retry behavior. Pass <see langword="null"/> to send each request once.</param>
    /// <param name="readTimeoutMilliseconds">Optional socket receive timeout in milliseconds.</param>
    /// <param name="writeTimeoutMilliseconds">Optional socket send timeout in milliseconds.</param>
    /// <param name="cancellationToken">A token used to cancel the connection attempt.</param>
    /// <returns>A connected Modbus TCP multi-unit client.</returns>
    /// <exception cref="ArgumentException"><paramref name="host"/> is empty or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="port"/> is outside the TCP port range.</exception>
    public static async Task<ModbusMultiUnitClient> CreateTcpMultiUnitAsync(
        string host,
        int port,
        ModbusRetryOptions? retryOptions = null,
        int? readTimeoutMilliseconds = null,
        int? writeTimeoutMilliseconds = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new ArgumentException("Host must not be empty.", nameof(host));
        }

        if (port < 0 || port > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(port), port, "Port must be in range 0..65535.");
        }

        TcpClient tcpClient = new();
        try
        {
#if NETSTANDARD2_0
            using (cancellationToken.Register(static state => ((TcpClient)state!).Dispose(), tcpClient))
            {
                await tcpClient.ConnectAsync(host, port).ConfigureAwait(false);
            }
#else
            await tcpClient.ConnectAsync(host, port, cancellationToken).ConfigureAwait(false);
#endif
            if (readTimeoutMilliseconds.HasValue)
            {
                tcpClient.ReceiveTimeout = readTimeoutMilliseconds.Value;
            }

            if (writeTimeoutMilliseconds.HasValue)
            {
                tcpClient.SendTimeout = writeTimeoutMilliseconds.Value;
            }

            return CreateTcpMultiUnit(tcpClient, retryOptions);
        }
        catch
        {
            tcpClient.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Creates an RTU client over an existing byte channel.
    /// </summary>
    /// <param name="slaveId">The target Modbus RTU slave id for all requests sent by the client.</param>
    /// <param name="channel">The byte channel that carries binary RTU frames.</param>
    /// <param name="retryOptions">Optional retry behavior. Pass <see langword="null"/> to send each request once.</param>
    /// <returns>A Modbus RTU client that owns the supplied channel.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="channel"/> is <see langword="null"/>.</exception>
    public static ModbusClient CreateRtu(byte slaveId, IModbusByteChannel channel, ModbusRetryOptions? retryOptions = null)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(channel, nameof(channel));
        return Create(slaveId, new ModbusRtuTransport(channel), retryOptions);
    }

    /// <summary>
    /// Creates a multi-unit RTU client over an existing byte channel.
    /// </summary>
    /// <param name="channel">The byte channel that carries binary RTU frames.</param>
    /// <param name="retryOptions">Optional retry behavior. Pass <see langword="null"/> to send each request once.</param>
    /// <returns>A Modbus RTU multi-unit client that owns the supplied channel.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="channel"/> is <see langword="null"/>.</exception>
    public static ModbusMultiUnitClient CreateRtuMultiUnit(IModbusByteChannel channel, ModbusRetryOptions? retryOptions = null)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(channel, nameof(channel));
        return CreateMultiUnit(new ModbusRtuTransport(channel), retryOptions);
    }

    /// <summary>
    /// Creates an ASCII client over an existing byte channel.
    /// </summary>
    /// <param name="slaveId">The target Modbus ASCII slave id for all requests sent by the client.</param>
    /// <param name="channel">The byte channel that carries Modbus ASCII frames.</param>
    /// <param name="retryOptions">Optional retry behavior. Pass <see langword="null"/> to send each request once.</param>
    /// <returns>A Modbus ASCII client that owns the supplied channel.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="channel"/> is <see langword="null"/>.</exception>
    public static ModbusClient CreateAscii(byte slaveId, IModbusByteChannel channel, ModbusRetryOptions? retryOptions = null)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(channel, nameof(channel));
        return Create(slaveId, new ModbusAsciiTransport(channel), retryOptions);
    }

    /// <summary>
    /// Creates a multi-unit ASCII client over an existing byte channel.
    /// </summary>
    /// <param name="channel">The byte channel that carries Modbus ASCII frames.</param>
    /// <param name="retryOptions">Optional retry behavior. Pass <see langword="null"/> to send each request once.</param>
    /// <returns>A Modbus ASCII multi-unit client that owns the supplied channel.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="channel"/> is <see langword="null"/>.</exception>
    public static ModbusMultiUnitClient CreateAsciiMultiUnit(IModbusByteChannel channel, ModbusRetryOptions? retryOptions = null)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(channel, nameof(channel));
        return CreateMultiUnit(new ModbusAsciiTransport(channel), retryOptions);
    }

    private static IModbusTransport ApplyRetry(IModbusTransport transport, ModbusRetryOptions? retryOptions)
    {
        if (retryOptions is null || retryOptions.RetryCount == 0)
        {
            return transport;
        }

        return new RetryingModbusTransport(transport, retryOptions);
    }
}
