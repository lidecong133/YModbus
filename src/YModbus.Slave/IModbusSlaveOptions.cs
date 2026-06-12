using YModbus.Protocol;

namespace YModbus.Slave;

internal interface IModbusSlaveOptions
{
    byte UnitId { get; }

    bool IgnoreUnitId { get; }

    ModbusExceptionCode? ForcedExceptionCode { get; }

    bool CorruptChecksum { get; }

    ModbusDeviceIdentification DeviceIdentification { get; }

    ModbusReportServerId ReportServerId { get; }

    IReadOnlyList<IModbusCustomFunctionHandler> CustomFunctionHandlers { get; }
}
