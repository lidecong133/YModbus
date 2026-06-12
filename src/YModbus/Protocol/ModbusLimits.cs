namespace YModbus.Protocol;

/// <summary>
/// Defines protocol-level Modbus limits used for client-side validation.
/// </summary>
/// <remarks>
/// These limits are derived from the standard Modbus PDU size and function-specific
/// quantity constraints. They are exposed so applications can validate user input
/// before creating requests.
/// </remarks>
public static class ModbusLimits
{
    /// <summary>The broadcast unit id used by serial write operations.</summary>
    public const byte BroadcastUnitId = 0;
    /// <summary>The broadcast slave id used by Modbus RTU/ASCII write operations.</summary>
    public const byte BroadcastSlaveId = BroadcastUnitId;
    /// <summary>The maximum normal Modbus unit id.</summary>
    public const byte MaxUnitId = 247;
    /// <summary>The maximum normal Modbus RTU/ASCII slave id.</summary>
    public const byte MaxSlaveId = MaxUnitId;
    /// <summary>The maximum number of coils or discrete inputs that can be read in one request.</summary>
    public const ushort MaxReadBits = 2_000;
    /// <summary>The maximum number of registers that can be read in one request.</summary>
    public const ushort MaxReadRegisters = 125;
    /// <summary>The maximum number of coils that can be written in one request.</summary>
    public const ushort MaxWriteCoils = 1_968;
    /// <summary>The maximum number of registers that can be written in one request.</summary>
    public const ushort MaxWriteRegisters = 123;
    /// <summary>The maximum number of write registers allowed by function code 23.</summary>
    public const ushort MaxReadWriteMultipleWriteRegisters = 121;
    /// <summary>The maximum number of diagnostic data words accepted by this implementation.</summary>
    public const ushort MaxDiagnosticDataWords = 125;
    /// <summary>The maximum Modbus protocol data unit length in bytes.</summary>
    public const int MaxPduLength = 253;
}
