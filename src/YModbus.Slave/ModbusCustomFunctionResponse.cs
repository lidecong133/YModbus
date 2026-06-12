using YModbus.Protocol;

namespace YModbus.Slave;

public sealed class ModbusCustomFunctionResponse
{
    private ModbusCustomFunctionResponse(byte functionCode, byte[] payload, ModbusExceptionCode? exceptionCode)
    {
        FunctionCode = functionCode;
        Payload = payload;
        ExceptionCode = exceptionCode;
    }

    public byte FunctionCode { get; }

    public byte[] Payload { get; }

    public bool IsException => ExceptionCode.HasValue;

    public ModbusExceptionCode? ExceptionCode { get; }

    public static ModbusCustomFunctionResponse Success(byte functionCode, ReadOnlySpan<byte> payload)
    {
        ValidateFunctionCode(functionCode);
        return new ModbusCustomFunctionResponse(functionCode, payload.ToArray(), null);
    }

    public static ModbusCustomFunctionResponse Exception(byte functionCode, ModbusExceptionCode exceptionCode)
    {
        ValidateFunctionCode(functionCode);
        return new ModbusCustomFunctionResponse(functionCode, [(byte)exceptionCode], exceptionCode);
    }

    internal byte[] ToPdu()
    {
        if (ExceptionCode is ModbusExceptionCode exceptionCode)
        {
            return [(byte)(FunctionCode | 0x80), (byte)exceptionCode];
        }

        byte[] pdu = new byte[Payload.Length + 1];
        pdu[0] = FunctionCode;
        Payload.CopyTo(pdu.AsSpan(1));
        return pdu;
    }

    private static void ValidateFunctionCode(byte functionCode)
    {
        if (functionCode is 0 or > 0x7F)
        {
            throw new ArgumentOutOfRangeException(nameof(functionCode), functionCode, "Function code must be in range 1..127.");
        }
    }
}
