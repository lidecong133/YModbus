using System.Net.Sockets;
using YModbus.Abstractions;

namespace YModbus.Transports;

/// <summary>
/// Adapts a connected <see cref="TcpClient"/> to the YModbus byte-channel abstraction.
/// </summary>
public sealed class TcpClientChannel : IModbusByteChannel
{
    private readonly bool _leaveOpen;

    /// <summary>
    /// Initializes an adapter for a connected TCP client.
    /// </summary>
    /// <param name="tcpClient">The connected TCP client to adapt.</param>
    /// <param name="leaveOpen">Whether disposing this adapter should leave <paramref name="tcpClient"/> open.</param>
    /// <exception cref="ArgumentNullException"><paramref name="tcpClient"/> is <see langword="null"/>.</exception>
    public TcpClientChannel(TcpClient tcpClient, bool leaveOpen = false)
    {
        Client = tcpClient ?? throw new ArgumentNullException(nameof(tcpClient));
        _leaveOpen = leaveOpen;
    }

    /// <summary>
    /// Gets the wrapped TCP client.
    /// </summary>
    public TcpClient Client { get; }

    /// <inheritdoc />
    public int ReadTimeout
    {
        get => Client.ReceiveTimeout;
        set => Client.ReceiveTimeout = value;
    }

    /// <inheritdoc />
    public int WriteTimeout
    {
        get => Client.SendTimeout;
        set => Client.SendTimeout = value;
    }

    /// <inheritdoc />
    public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
#if NETSTANDARD2_0
        byte[] temporary = buffer.ToArray();
        int count = await Client.GetStream().ReadAsync(temporary, 0, temporary.Length, cancellationToken).ConfigureAwait(false);
        temporary.AsSpan(0, count).CopyTo(buffer.Span);
        return count;
#else
        return await Client.GetStream().ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
#endif
    }

    /// <inheritdoc />
    public async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
#if NETSTANDARD2_0
        byte[] temporary = buffer.ToArray();
        await Client.GetStream().WriteAsync(temporary, 0, temporary.Length, cancellationToken).ConfigureAwait(false);
#else
        await Client.GetStream().WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
#endif
    }

    /// <inheritdoc />
    public void DiscardInput()
    {
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (!_leaveOpen)
        {
            Client.Dispose();
        }
    }
}
