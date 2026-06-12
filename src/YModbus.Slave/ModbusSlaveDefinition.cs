using YModbus.Protocol;

namespace YModbus.Slave;

/// <summary>
/// Describes one Modbus slave unit hosted by a multi-unit slave network.
/// </summary>
public sealed class ModbusSlaveDefinition : IModbusSlaveOptions
{
    /// <summary>
    /// Gets or sets the Modbus TCP Unit ID for this slave.
    /// </summary>
    public byte UnitId { get; set; } = 1;

    /// <summary>
    /// Gets or sets the Modbus RTU/ASCII Slave ID for this slave.
    /// </summary>
    public byte SlaveId
    {
        get => UnitId;
        set => UnitId = value;
    }

    /// <summary>
    /// Gets or sets the default point count used when no data store is supplied.
    /// </summary>
    public int PointCount { get; set; } = 10_000;

    /// <summary>
    /// Gets or sets a simulated response delay in milliseconds.
    /// </summary>
    public int ResponseDelayMilliseconds { get; set; }

    /// <summary>
    /// Gets or sets whether matching requests should be processed without sending a response.
    /// </summary>
    public bool SkipResponse { get; set; }

    /// <summary>
    /// Gets or sets an exception code that should be returned for every request.
    /// </summary>
    public ModbusExceptionCode? ForcedExceptionCode { get; set; }

    /// <summary>
    /// Gets or sets device-identification values returned by function code 43 / 14.
    /// </summary>
    public ModbusDeviceIdentification DeviceIdentification { get; set; } = new();

    /// <summary>
    /// Gets or sets server-id values returned by function code 17.
    /// </summary>
    public ModbusReportServerId ReportServerId { get; set; } = new();

    public IList<IModbusCustomFunctionHandler> CustomFunctionHandlers { get; } = new List<IModbusCustomFunctionHandler>();

    bool IModbusSlaveOptions.IgnoreUnitId => false;

    bool IModbusSlaveOptions.CorruptChecksum => false;

    IReadOnlyList<IModbusCustomFunctionHandler> IModbusSlaveOptions.CustomFunctionHandlers => (IReadOnlyList<IModbusCustomFunctionHandler>)CustomFunctionHandlers;
}
