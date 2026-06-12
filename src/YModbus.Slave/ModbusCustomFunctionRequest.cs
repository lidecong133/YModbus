namespace YModbus.Slave;

public sealed class ModbusCustomFunctionRequest
{
    public ModbusCustomFunctionRequest(byte unitId, byte functionCode, ReadOnlySpan<byte> payload)
    {
        UnitId = unitId;
        FunctionCode = functionCode;
        Payload = payload.ToArray();
    }

    public byte UnitId { get; }

    public byte SlaveId => UnitId;

    public byte FunctionCode { get; }

    public byte[] Payload { get; }
}
