namespace YModbus.Protocol;

/// <summary>
/// Represents a Modbus RTU CRC validation failure.
/// </summary>
public sealed class ModbusCrcException : Exception
{
    /// <summary>
    /// Initializes a new CRC validation exception.
    /// </summary>
    /// <param name="message">A message that describes the validation failure.</param>
    public ModbusCrcException(string message)
        : base(message)
    {
    }
}
