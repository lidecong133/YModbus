using System.Net;
using YModbus.Protocol;

namespace YModbus.Slave;

public sealed class ModbusTcpSlaveOptions : IModbusSlaveOptions
{
    public IPAddress ListenAddress { get; set; } = IPAddress.Loopback;

    public int Port { get; set; } = 502;

    public byte UnitId { get; set; } = 1;

    public bool IgnoreUnitId { get; set; }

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
