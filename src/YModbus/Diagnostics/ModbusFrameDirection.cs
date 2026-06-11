namespace YModbus.Diagnostics;

/// <summary>
/// Indicates whether a diagnostic frame was sent or received by a transport.
/// </summary>
public enum ModbusFrameDirection
{
    /// <summary>The frame was sent to the remote endpoint.</summary>
    Sent,
    /// <summary>The frame was received from the remote endpoint.</summary>
    Received
}
