using System.IO.Ports;
using YModbus.Abstractions;

namespace YModbus.Serial;

public sealed class SerialPortChannel : IModbusByteChannel
{
    private readonly bool _leaveOpen;

    public SerialPortChannel(SerialPort serialPort, bool leaveOpen = false)
    {
        Port = serialPort ?? throw new ArgumentNullException(nameof(serialPort));
        _leaveOpen = leaveOpen;
    }

    public SerialPort Port { get; }

    public int ReadTimeout
    {
        get => Port.ReadTimeout;
        set => Port.ReadTimeout = value;
    }

    public int WriteTimeout
    {
        get => Port.WriteTimeout;
        set => Port.WriteTimeout = value;
    }

    public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
#if NETSTANDARD2_0
        byte[] temporary = buffer.ToArray();
        int count = await Port.BaseStream.ReadAsync(temporary, 0, temporary.Length, cancellationToken).ConfigureAwait(false);
        temporary.AsSpan(0, count).CopyTo(buffer.Span);
        return count;
#else
        return await Port.BaseStream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
#endif
    }

    public async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
#if NETSTANDARD2_0
        byte[] temporary = buffer.ToArray();
        await Port.BaseStream.WriteAsync(temporary, 0, temporary.Length, cancellationToken).ConfigureAwait(false);
#else
        await Port.BaseStream.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
#endif
    }

    public void DiscardInput()
    {
        Port.DiscardInBuffer();
    }

    public void Dispose()
    {
        if (!_leaveOpen)
        {
            Port.Dispose();
        }
    }
}
