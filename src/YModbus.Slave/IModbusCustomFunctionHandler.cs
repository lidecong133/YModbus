using YModbus.Protocol;

namespace YModbus.Slave;

public interface IModbusCustomFunctionHandler
{
    byte FunctionCode { get; }

    ModbusRtuRequestReadStrategy RtuRequestReadStrategy { get; }

    ModbusCustomFunctionResponse HandleRequest(ModbusCustomFunctionRequest request, IModbusSlaveDataStore dataStore);
}
