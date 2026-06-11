namespace YModbus.Slave;

public sealed class ModbusTrafficEventArgs : EventArgs
{
    public ModbusTrafficEventArgs(ModbusTrafficDirection direction, byte[] frame, string message)
    {
        Direction = direction;
        Frame = frame;
        Message = message;
        Timestamp = DateTimeOffset.Now;
    }

    public DateTimeOffset Timestamp { get; }

    public ModbusTrafficDirection Direction { get; }

    public byte[] Frame { get; }

    public string Message { get; }
}
