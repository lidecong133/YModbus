namespace YModbus.Diagnostics;

/// <summary>
/// Provides diagnostic information about a complete Modbus frame transferred by a transport.
/// </summary>
public sealed class ModbusFrameEventArgs : EventArgs
{
    /// <summary>
    /// Initializes frame diagnostic event data.
    /// </summary>
    /// <param name="direction">Whether the frame was sent or received.</param>
    /// <param name="frame">The complete frame bytes associated with the event.</param>
    /// <param name="message">A short human-readable description of the event.</param>
    public ModbusFrameEventArgs(ModbusFrameDirection direction, byte[] frame, string message)
    {
        Direction = direction;
        Frame = frame;
        Message = message;
        Timestamp = DateTimeOffset.Now;
    }

    /// <summary>
    /// Gets the local timestamp when the frame event was created.
    /// </summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>
    /// Gets whether the frame was sent or received.
    /// </summary>
    public ModbusFrameDirection Direction { get; }

    /// <summary>
    /// Gets the complete frame bytes.
    /// </summary>
    public byte[] Frame { get; }

    /// <summary>
    /// Gets a short diagnostic message for the frame.
    /// </summary>
    public string Message { get; }
}
