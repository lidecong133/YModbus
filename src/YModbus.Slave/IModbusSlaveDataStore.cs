namespace YModbus.Slave;

/// <summary>
/// Exposes the four standard Modbus data areas used by slave/server implementations.
/// </summary>
public interface IModbusSlaveDataStore
{
    /// <summary>
    /// Gets the configured number of points in each data area.
    /// </summary>
    int PointCount { get; }

    /// <summary>
    /// Occurs when writable data changes.
    /// </summary>
    event EventHandler<ModbusDataChangedEventArgs>? DataChanged;

    bool[] ReadCoils(ushort startAddress, ushort quantity);

    bool[] ReadDiscreteInputs(ushort startAddress, ushort quantity);

    ushort[] ReadHoldingRegisters(ushort startAddress, ushort quantity);

    ushort[] ReadInputRegisters(ushort startAddress, ushort quantity);

    bool GetCoil(ushort address);

    bool GetDiscreteInput(ushort address);

    ushort GetHoldingRegister(ushort address);

    ushort GetInputRegister(ushort address);

    void SetCoil(ushort address, bool value);

    void SetDiscreteInput(ushort address, bool value);

    void SetHoldingRegister(ushort address, ushort value);

    void SetInputRegister(ushort address, ushort value);

    void WriteCoils(ushort startAddress, IReadOnlyList<bool> values);

    void WriteHoldingRegisters(ushort startAddress, IReadOnlyList<ushort> values);

    ushort MaskWriteHoldingRegister(ushort address, ushort andMask, ushort orMask);
}
