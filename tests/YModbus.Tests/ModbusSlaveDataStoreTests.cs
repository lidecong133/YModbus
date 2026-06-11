using YModbus.Slave;

namespace YModbus.Tests;

public sealed class ModbusSlaveDataStoreTests
{
    [Fact]
    public void HoldingRegisters_ReadBackWrittenValues()
    {
        ModbusSlaveDataStore store = new(pointCount: 16);

        store.WriteHoldingRegisters(2, [0x1234, 0xABCD]);

        Assert.Equal([0x1234, 0xABCD], store.ReadHoldingRegisters(2, 2));
    }

    [Fact]
    public void DataAreas_DoNotShareStorage()
    {
        ModbusSlaveDataStore store = new(pointCount: 8);

        store.SetCoil(0, true);
        store.SetDiscreteInput(0, false);
        store.SetHoldingRegister(0, 11);
        store.SetInputRegister(0, 22);

        Assert.True(store.GetCoil(0));
        Assert.False(store.GetDiscreteInput(0));
        Assert.Equal(11, store.GetHoldingRegister(0));
        Assert.Equal(22, store.GetInputRegister(0));
    }

    [Fact]
    public void Read_RejectsOutOfRangeAddress()
    {
        ModbusSlaveDataStore store = new(pointCount: 4);

        Assert.Throws<ArgumentOutOfRangeException>(() => store.ReadCoils(3, 2));
    }
}
