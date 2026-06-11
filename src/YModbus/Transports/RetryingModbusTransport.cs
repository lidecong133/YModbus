using YModbus.Abstractions;
using YModbus.Protocol;

namespace YModbus.Transports;

/// <summary>
/// Wraps another transport and retries transient Modbus failures.
/// </summary>
/// <remarks>
/// This transport retries selected failures before returning the final response
/// to the caller. It does not inspect whether the requested function is idempotent,
/// so callers should use retry behavior carefully for write operations.
/// </remarks>
public sealed class RetryingModbusTransport : IModbusTransport
{
    private readonly IModbusTransport _innerTransport;
    private readonly ModbusRetryOptions _options;

    /// <summary>
    /// Initializes a retrying transport wrapper.
    /// </summary>
    /// <param name="innerTransport">The transport that performs the actual frame exchange.</param>
    /// <param name="options">The retry settings to copy for this wrapper.</param>
    /// <exception cref="ArgumentNullException"><paramref name="innerTransport"/> or <paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The retry count or retry delay is negative.</exception>
    public RetryingModbusTransport(IModbusTransport innerTransport, ModbusRetryOptions options)
    {
        _innerTransport = innerTransport ?? throw new ArgumentNullException(nameof(innerTransport));
        _options = options?.Clone() ?? throw new ArgumentNullException(nameof(options));
        _options.Validate();
    }

    /// <inheritdoc />
    public async ValueTask<ModbusResponse> SendAsync(ModbusRequest request, CancellationToken cancellationToken = default)
    {
        global::YModbus.ThrowHelper.ThrowIfNull(request, nameof(request));

        for (int attempt = 0; ; attempt++)
        {
            try
            {
                ModbusResponse response = await _innerTransport.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (attempt < _options.RetryCount && _options.ShouldRetry(response))
                {
                    await DelayBeforeRetryAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                return response;
            }
            catch (ModbusTransportException) when (attempt < _options.RetryCount && _options.RetryOnTransportException)
            {
                await DelayBeforeRetryAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _innerTransport.DisposeAsync();
    }

    private Task DelayBeforeRetryAsync(CancellationToken cancellationToken)
    {
        return _options.RetryDelayMilliseconds == 0
            ? Task.CompletedTask
            : Task.Delay(_options.RetryDelayMilliseconds, cancellationToken);
    }
}
