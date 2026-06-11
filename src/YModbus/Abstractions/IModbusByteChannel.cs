namespace YModbus.Abstractions;

/// <summary>
/// Represents the byte-oriented channel used by Modbus frame transports.
/// </summary>
public interface IModbusByteChannel : IDisposable
{
    /// <summary>
    /// Gets or sets the underlying channel read timeout in milliseconds.
    /// </summary>
    int ReadTimeout { get; set; }

    /// <summary>
    /// Gets or sets the underlying channel write timeout in milliseconds.
    /// </summary>
    int WriteTimeout { get; set; }

    /// <summary>
    /// Reads bytes from the channel into <paramref name="buffer"/>.
    /// </summary>
    /// <param name="buffer">The destination buffer that receives bytes from the channel.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous read operation.</param>
    /// <returns>The number of bytes read. A value of zero indicates that no bytes were available or the channel closed.</returns>
    ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes all bytes from <paramref name="buffer"/> to the channel.
    /// </summary>
    /// <param name="buffer">The bytes to write to the channel.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous write operation.</param>
    ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default);

    /// <summary>
    /// Discards bytes already buffered by the underlying input channel when supported.
    /// </summary>
    void DiscardInput();
}
