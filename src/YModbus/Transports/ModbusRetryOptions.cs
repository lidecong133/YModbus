using YModbus.Protocol;

namespace YModbus.Transports;

/// <summary>
/// Configures retry behavior for transient Modbus transport and slave-busy failures.
/// </summary>
/// <remarks>
/// Retry settings are copied when a retrying transport is created, so later
/// changes to an options instance do not affect existing clients. Retries are
/// only applied when a client or transport is explicitly created with these options.
/// </remarks>
public sealed class ModbusRetryOptions
{
    /// <summary>
    /// Gets or sets the number of retry attempts after the initial request.
    /// </summary>
    /// <remarks>
    /// A value of 0 disables retry behavior. A value of 2 means one initial
    /// request plus up to two additional attempts.
    /// </remarks>
    public int RetryCount { get; set; }

    /// <summary>
    /// Gets or sets the delay between retry attempts in milliseconds.
    /// </summary>
    /// <remarks>
    /// Use 0 for immediate retries. Negative values are rejected when the retrying
    /// transport is constructed.
    /// </remarks>
    public int RetryDelayMilliseconds { get; set; } = 100;

    /// <summary>
    /// Gets or sets whether transport-level failures should be retried.
    /// </summary>
    public bool RetryOnTransportException { get; set; } = true;

    /// <summary>
    /// Gets or sets whether Modbus exception code 05 should be retried.
    /// </summary>
    public bool RetryOnAcknowledge { get; set; } = true;

    /// <summary>
    /// Gets or sets whether Modbus exception code 06 should be retried.
    /// </summary>
    public bool RetryOnServerDeviceBusy { get; set; } = true;

    /// <summary>
    /// Gets or sets whether Modbus exception code 0B should be retried.
    /// </summary>
    public bool RetryOnGatewayTargetDeviceFailedToRespond { get; set; } = true;

    internal ModbusRetryOptions Clone()
    {
        return new ModbusRetryOptions
        {
            RetryCount = RetryCount,
            RetryDelayMilliseconds = RetryDelayMilliseconds,
            RetryOnTransportException = RetryOnTransportException,
            RetryOnAcknowledge = RetryOnAcknowledge,
            RetryOnServerDeviceBusy = RetryOnServerDeviceBusy,
            RetryOnGatewayTargetDeviceFailedToRespond = RetryOnGatewayTargetDeviceFailedToRespond
        };
    }

    internal void Validate()
    {
        if (RetryCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(RetryCount), RetryCount, "Retry count must not be negative.");
        }

        if (RetryDelayMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(RetryDelayMilliseconds), RetryDelayMilliseconds, "Retry delay must not be negative.");
        }
    }

    internal bool ShouldRetry(ModbusResponse response)
    {
        return response.ExceptionCode switch
        {
            ModbusExceptionCode.Acknowledge => RetryOnAcknowledge,
            ModbusExceptionCode.ServerDeviceBusy => RetryOnServerDeviceBusy,
            ModbusExceptionCode.GatewayTargetDeviceFailedToRespond => RetryOnGatewayTargetDeviceFailedToRespond,
            _ => false
        };
    }
}
