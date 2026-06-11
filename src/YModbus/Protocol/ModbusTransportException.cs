namespace YModbus.Protocol;

/// <summary>
/// Represents a failure in a Modbus transport or its underlying byte channel.
/// </summary>
public sealed class ModbusTransportException : Exception
{
    /// <summary>
    /// Initializes a new transport exception.
    /// </summary>
    /// <param name="message">A message that describes the transport failure.</param>
    public ModbusTransportException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new transport exception with an inner exception.
    /// </summary>
    /// <param name="message">A message that describes the transport failure.</param>
    /// <param name="innerException">The underlying exception that caused the transport failure.</param>
    public ModbusTransportException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
