namespace YModbus.Protocol;

/// <summary>
/// Represents a Modbus request before it is encoded by a transport.
/// </summary>
public sealed class ModbusRequest
{
    private ModbusRequest(byte unitId, byte functionCode, byte[] payload, ModbusRtuResponseReadStrategy? rtuResponseReadStrategy)
    {
        UnitId = unitId;
        FunctionCodeValue = functionCode;
        Payload = payload;
        RtuResponseReadStrategy = rtuResponseReadStrategy;
    }

    /// <summary>
    /// Gets the target unit id.
    /// </summary>
    public byte UnitId { get; }

    /// <summary>
    /// Gets the Modbus function code.
    /// </summary>
    public ModbusFunctionCode FunctionCode => (ModbusFunctionCode)FunctionCodeValue;

    /// <summary>
    /// Gets the raw Modbus function code value. This value may represent a custom function code.
    /// </summary>
    public byte FunctionCodeValue { get; }

    /// <summary>
    /// Gets the request payload without the function code or unit id.
    /// </summary>
    public byte[] Payload { get; }

    /// <summary>
    /// Gets the optional RTU response read strategy used when the function code has no built-in response length rule.
    /// </summary>
    public ModbusRtuResponseReadStrategy? RtuResponseReadStrategy { get; }

    /// <summary>
    /// Creates a request from a unit id, function code, and function-specific payload.
    /// </summary>
    /// <param name="unitId">The target Modbus unit id. Use 0 only for serial broadcast write requests.</param>
    /// <param name="functionCode">The Modbus function code to execute.</param>
    /// <param name="payload">The function-specific request payload, excluding the function code and unit id.</param>
    /// <returns>A request object that owns a copy of <paramref name="payload"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="unitId"/> exceeds the maximum Modbus unit id.</exception>
    public static ModbusRequest Create(byte unitId, ModbusFunctionCode functionCode, ReadOnlySpan<byte> payload)
    {
        return CreateCustom(unitId, (byte)functionCode, payload);
    }

    /// <summary>
    /// Creates a request for a custom or vendor-specific function code.
    /// </summary>
    /// <param name="unitId">The target Modbus unit id. Use 0 only for serial broadcast write requests.</param>
    /// <param name="functionCode">The raw Modbus function code in range 1..127.</param>
    /// <param name="payload">The function-specific request payload, excluding the function code and unit id.</param>
    /// <param name="rtuResponseReadStrategy">Optional RTU response length information for custom function codes.</param>
    /// <returns>A request object that owns a copy of <paramref name="payload"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="unitId"/> or <paramref name="functionCode"/> is outside the Modbus protocol range.</exception>
    public static ModbusRequest CreateCustom(
        byte unitId,
        byte functionCode,
        ReadOnlySpan<byte> payload,
        ModbusRtuResponseReadStrategy? rtuResponseReadStrategy = null)
    {
        ModbusGuard.ValidateUnitId(unitId);
        ModbusGuard.ValidateFunctionCode(functionCode);
        return new ModbusRequest(unitId, functionCode, payload.ToArray(), rtuResponseReadStrategy);
    }

    /// <summary>
    /// Encodes the request as a protocol data unit: function code plus payload.
    /// </summary>
    /// <returns>A new byte array containing the function code followed by the request payload.</returns>
    public byte[] ToPdu()
    {
        byte[] buffer = new byte[Payload.Length + 1];
        buffer[0] = FunctionCodeValue;
        Payload.CopyTo(buffer.AsSpan(1));
        return buffer;
    }

    /// <summary>
    /// Encodes the request as a unit frame: unit id plus protocol data unit.
    /// </summary>
    /// <returns>A new byte array containing the unit id, function code, and request payload.</returns>
    public byte[] ToUnitFrame()
    {
        byte[] pdu = ToPdu();
        byte[] buffer = new byte[pdu.Length + 1];
        buffer[0] = UnitId;
        pdu.CopyTo(buffer.AsSpan(1));
        return buffer;
    }
}
