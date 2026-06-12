namespace YModbus.Protocol;

/// <summary>
/// Represents a Modbus protocol violation or a Modbus exception response.
/// </summary>
public sealed class ModbusProtocolException : Exception
{
    /// <summary>
    /// Initializes a protocol exception for a malformed or unexpected response.
    /// </summary>
    /// <param name="message">A message that describes the protocol error.</param>
    public ModbusProtocolException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a protocol exception from a decoded Modbus exception response.
    /// </summary>
    /// <param name="unitId">The unit id that returned the exception response.</param>
    /// <param name="functionCode">The function code associated with the response.</param>
    /// <param name="exceptionCode">The Modbus exception code returned by the remote unit.</param>
    public ModbusProtocolException(byte unitId, ModbusFunctionCode functionCode, ModbusExceptionCode exceptionCode)
        : this(unitId, (byte)functionCode, exceptionCode)
    {
    }

    /// <summary>
    /// Initializes a protocol exception from a decoded Modbus exception response.
    /// </summary>
    /// <param name="unitId">The unit id that returned the exception response.</param>
    /// <param name="functionCode">The raw function code associated with the response.</param>
    /// <param name="exceptionCode">The Modbus exception code returned by the remote unit.</param>
    public ModbusProtocolException(byte unitId, byte functionCode, ModbusExceptionCode exceptionCode)
        : base($"Modbus exception response: unit={unitId}, function={functionCode}, exception={exceptionCode}.")
    {
        UnitId = unitId;
        FunctionCodeValue = functionCode;
        ExceptionCode = exceptionCode;
    }

    /// <summary>
    /// Gets the unit id that returned the Modbus exception response, when available.
    /// </summary>
    public byte? UnitId { get; }

    /// <summary>
    /// Gets the function code associated with the Modbus exception response, when available.
    /// </summary>
    public ModbusFunctionCode? FunctionCode => FunctionCodeValue.HasValue ? (ModbusFunctionCode)FunctionCodeValue.Value : null;

    /// <summary>
    /// Gets the raw function code associated with the Modbus exception response, when available.
    /// </summary>
    public byte? FunctionCodeValue { get; }

    /// <summary>
    /// Gets the Modbus exception code returned by the remote unit, when available.
    /// </summary>
    public ModbusExceptionCode? ExceptionCode { get; }
}
