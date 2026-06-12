using YModbus.Protocol;

namespace YModbus.Slave;

public sealed class ModbusAsciiSlaveOptions : IModbusSlaveOptions
{
    /// <summary>
    /// Gets or sets the Modbus ASCII slave id.
    /// </summary>
    public byte SlaveId { get; set; } = 1;

    /// <summary>
    /// Gets or sets the identifier alias used by transport-neutral internals. Prefer <see cref="SlaveId"/> in ASCII-facing code.
    /// </summary>
    public byte UnitId
    {
        get => SlaveId;
        set => SlaveId = value;
    }

    /// <summary>
    /// Gets or sets whether the server should process requests without matching the Slave ID.
    /// </summary>
    public bool IgnoreSlaveId { get; set; }

    /// <summary>
    /// Gets or sets the identifier-match alias used by transport-neutral internals. Prefer <see cref="IgnoreSlaveId"/> in ASCII-facing code.
    /// </summary>
    public bool IgnoreUnitId
    {
        get => IgnoreSlaveId;
        set => IgnoreSlaveId = value;
    }

    public int PointCount { get; set; } = 10_000;

    public int ResponseDelayMilliseconds { get; set; }

    public bool SkipResponse { get; set; }

    public ModbusExceptionCode? ForcedExceptionCode { get; set; }

    public bool CorruptChecksum { get; set; }

    public ModbusDeviceIdentification DeviceIdentification { get; set; } = new();

    public ModbusReportServerId ReportServerId { get; set; } = new();

    public IList<IModbusCustomFunctionHandler> CustomFunctionHandlers { get; } = new List<IModbusCustomFunctionHandler>();

    IReadOnlyList<IModbusCustomFunctionHandler> IModbusSlaveOptions.CustomFunctionHandlers => (IReadOnlyList<IModbusCustomFunctionHandler>)CustomFunctionHandlers;
}
