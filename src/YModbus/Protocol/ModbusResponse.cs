namespace YModbus.Protocol;

/// <summary>
/// Represents a Modbus response after transport-level validation.
/// </summary>
public sealed class ModbusResponse
{
    private ModbusResponse(byte unitId, byte functionCode, byte[] payload, ModbusExceptionCode? exceptionCode)
    {
        UnitId = unitId;
        FunctionCodeValue = functionCode;
        Payload = payload;
        ExceptionCode = exceptionCode;
    }

    /// <summary>
    /// Gets the responding unit id.
    /// </summary>
    public byte UnitId { get; }

    /// <summary>
    /// Gets the response function code without the exception bit.
    /// </summary>
    public ModbusFunctionCode FunctionCode => (ModbusFunctionCode)FunctionCodeValue;

    /// <summary>
    /// Gets the raw response function code value without the exception bit. This value may represent a custom function code.
    /// </summary>
    public byte FunctionCodeValue { get; }

    /// <summary>
    /// Gets the response payload without the function code or unit id.
    /// </summary>
    public byte[] Payload { get; }

    /// <summary>
    /// Gets a value indicating whether this response is a Modbus exception response.
    /// </summary>
    public bool IsException => ExceptionCode.HasValue;

    /// <summary>
    /// Gets the Modbus exception code when <see cref="IsException"/> is true.
    /// </summary>
    public ModbusExceptionCode? ExceptionCode { get; }

    /// <summary>
    /// Creates a successful Modbus response.
    /// </summary>
    /// <param name="unitId">The unit id that returned the response.</param>
    /// <param name="functionCode">The function code associated with the response.</param>
    /// <param name="payload">The function-specific response payload, excluding the function code and unit id.</param>
    /// <returns>A successful response object that owns a copy of <paramref name="payload"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="unitId"/> exceeds the maximum Modbus unit id.</exception>
    public static ModbusResponse Success(byte unitId, ModbusFunctionCode functionCode, ReadOnlySpan<byte> payload)
    {
        return SuccessCustom(unitId, (byte)functionCode, payload);
    }

    /// <summary>
    /// Creates a successful Modbus response for a custom or vendor-specific function code.
    /// </summary>
    /// <param name="unitId">The unit id that returned the response.</param>
    /// <param name="functionCode">The raw Modbus function code in range 1..127.</param>
    /// <param name="payload">The function-specific response payload, excluding the function code and unit id.</param>
    /// <returns>A successful response object that owns a copy of <paramref name="payload"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="unitId"/> or <paramref name="functionCode"/> is outside the Modbus protocol range.</exception>
    public static ModbusResponse SuccessCustom(byte unitId, byte functionCode, ReadOnlySpan<byte> payload)
    {
        ModbusGuard.ValidateUnitId(unitId);
        ModbusGuard.ValidateFunctionCode(functionCode);
        return new ModbusResponse(unitId, functionCode, payload.ToArray(), null);
    }

    /// <summary>
    /// Creates a Modbus exception response.
    /// </summary>
    /// <param name="unitId">The unit id that returned the exception response.</param>
    /// <param name="functionCode">The function code associated with the response.</param>
    /// <param name="exceptionCode">The Modbus exception code returned by the remote unit.</param>
    /// <returns>A response object whose <see cref="IsException"/> property is <see langword="true"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="unitId"/> exceeds the maximum Modbus unit id.</exception>
    public static ModbusResponse Exception(byte unitId, ModbusFunctionCode functionCode, ModbusExceptionCode exceptionCode)
    {
        return ExceptionCustom(unitId, (byte)functionCode, exceptionCode);
    }

    /// <summary>
    /// Creates a Modbus exception response for a custom or vendor-specific function code.
    /// </summary>
    /// <param name="unitId">The unit id that returned the exception response.</param>
    /// <param name="functionCode">The raw Modbus function code in range 1..127.</param>
    /// <param name="exceptionCode">The Modbus exception code returned by the remote unit.</param>
    /// <returns>A response object whose <see cref="IsException"/> property is <see langword="true"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="unitId"/> or <paramref name="functionCode"/> is outside the Modbus protocol range.</exception>
    public static ModbusResponse ExceptionCustom(byte unitId, byte functionCode, ModbusExceptionCode exceptionCode)
    {
        ModbusGuard.ValidateUnitId(unitId);
        ModbusGuard.ValidateFunctionCode(functionCode);
        return new ModbusResponse(unitId, functionCode, [(byte)exceptionCode], exceptionCode);
    }

    /// <summary>
    /// Throws <see cref="ModbusProtocolException"/> when this response is a Modbus exception response.
    /// </summary>
    /// <exception cref="ModbusProtocolException">This response represents a Modbus exception response.</exception>
    public void ThrowIfException()
    {
        if (ExceptionCode is { } exceptionCode)
        {
            throw new ModbusProtocolException(UnitId, FunctionCodeValue, exceptionCode);
        }
    }
}
