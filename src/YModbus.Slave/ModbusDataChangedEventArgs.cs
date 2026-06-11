namespace YModbus.Slave;

public sealed class ModbusDataChangedEventArgs : EventArgs
{
    public ModbusDataChangedEventArgs(ModbusDataArea area, ushort startAddress, ushort quantity)
    {
        Area = area;
        StartAddress = startAddress;
        Quantity = quantity;
    }

    public ModbusDataArea Area { get; }

    public ushort StartAddress { get; }

    public ushort Quantity { get; }
}
