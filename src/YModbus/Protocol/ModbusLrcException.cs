namespace YModbus.Protocol;

/// <summary>
/// Represents a Modbus ASCII LRC validation failure.
/// </summary>
public sealed class ModbusLrcException : Exception
{
    /// <summary>
    /// Initializes a new LRC validation exception.
    /// </summary>
    /// <param name="message">A message that describes the validation failure.</param>
    public ModbusLrcException(string message)
        : base(message)
    {
    }
}
