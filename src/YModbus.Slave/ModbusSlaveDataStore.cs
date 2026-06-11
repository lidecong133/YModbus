namespace YModbus.Slave;

public sealed class ModbusSlaveDataStore : IModbusSlaveDataStore
{
    private readonly object _syncRoot = new();
    private readonly bool[] _coils;
    private readonly bool[] _discreteInputs;
    private readonly ushort[] _holdingRegisters;
    private readonly ushort[] _inputRegisters;

    public ModbusSlaveDataStore(int pointCount = 10_000)
    {
        if (pointCount < 1 || pointCount > ushort.MaxValue + 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pointCount), pointCount, "Point count must be in range 1..65536.");
        }

        _coils = new bool[pointCount];
        _discreteInputs = new bool[pointCount];
        _holdingRegisters = new ushort[pointCount];
        _inputRegisters = new ushort[pointCount];
    }

    public int PointCount => _holdingRegisters.Length;

    public event EventHandler<ModbusDataChangedEventArgs>? DataChanged;

    public bool[] ReadCoils(ushort startAddress, ushort quantity)
    {
        lock (_syncRoot)
        {
            ValidateRange(_coils, startAddress, quantity);
            bool[] result = new bool[quantity];
            Array.Copy(_coils, startAddress, result, 0, quantity);
            return result;
        }
    }

    public bool[] ReadDiscreteInputs(ushort startAddress, ushort quantity)
    {
        lock (_syncRoot)
        {
            ValidateRange(_discreteInputs, startAddress, quantity);
            bool[] result = new bool[quantity];
            Array.Copy(_discreteInputs, startAddress, result, 0, quantity);
            return result;
        }
    }

    public ushort[] ReadHoldingRegisters(ushort startAddress, ushort quantity)
    {
        lock (_syncRoot)
        {
            ValidateRange(_holdingRegisters, startAddress, quantity);
            ushort[] result = new ushort[quantity];
            Array.Copy(_holdingRegisters, startAddress, result, 0, quantity);
            return result;
        }
    }

    public ushort[] ReadInputRegisters(ushort startAddress, ushort quantity)
    {
        lock (_syncRoot)
        {
            ValidateRange(_inputRegisters, startAddress, quantity);
            ushort[] result = new ushort[quantity];
            Array.Copy(_inputRegisters, startAddress, result, 0, quantity);
            return result;
        }
    }

    public bool GetCoil(ushort address)
    {
        lock (_syncRoot)
        {
            ValidateRange(_coils, address, 1);
            return _coils[address];
        }
    }

    public bool GetDiscreteInput(ushort address)
    {
        lock (_syncRoot)
        {
            ValidateRange(_discreteInputs, address, 1);
            return _discreteInputs[address];
        }
    }

    public ushort GetHoldingRegister(ushort address)
    {
        lock (_syncRoot)
        {
            ValidateRange(_holdingRegisters, address, 1);
            return _holdingRegisters[address];
        }
    }

    public ushort GetInputRegister(ushort address)
    {
        lock (_syncRoot)
        {
            ValidateRange(_inputRegisters, address, 1);
            return _inputRegisters[address];
        }
    }

    public void SetCoil(ushort address, bool value)
    {
        lock (_syncRoot)
        {
            ValidateRange(_coils, address, 1);
            _coils[address] = value;
        }

        OnDataChanged(ModbusDataArea.Coils, address, 1);
    }

    public void SetDiscreteInput(ushort address, bool value)
    {
        lock (_syncRoot)
        {
            ValidateRange(_discreteInputs, address, 1);
            _discreteInputs[address] = value;
        }

        OnDataChanged(ModbusDataArea.DiscreteInputs, address, 1);
    }

    public void SetHoldingRegister(ushort address, ushort value)
    {
        lock (_syncRoot)
        {
            ValidateRange(_holdingRegisters, address, 1);
            _holdingRegisters[address] = value;
        }

        OnDataChanged(ModbusDataArea.HoldingRegisters, address, 1);
    }

    public void SetInputRegister(ushort address, ushort value)
    {
        lock (_syncRoot)
        {
            ValidateRange(_inputRegisters, address, 1);
            _inputRegisters[address] = value;
        }

        OnDataChanged(ModbusDataArea.InputRegisters, address, 1);
    }

    public void WriteCoils(ushort startAddress, IReadOnlyList<bool> values)
    {
        ThrowHelper.ThrowIfNull(values, nameof(values));
        lock (_syncRoot)
        {
            ValidateRange(_coils, startAddress, values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                _coils[startAddress + i] = values[i];
            }
        }

        OnDataChanged(ModbusDataArea.Coils, startAddress, checked((ushort)values.Count));
    }

    public void WriteHoldingRegisters(ushort startAddress, IReadOnlyList<ushort> values)
    {
        ThrowHelper.ThrowIfNull(values, nameof(values));
        lock (_syncRoot)
        {
            ValidateRange(_holdingRegisters, startAddress, values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                _holdingRegisters[startAddress + i] = values[i];
            }
        }

        OnDataChanged(ModbusDataArea.HoldingRegisters, startAddress, checked((ushort)values.Count));
    }

    public ushort MaskWriteHoldingRegister(ushort address, ushort andMask, ushort orMask)
    {
        ushort result;
        lock (_syncRoot)
        {
            ValidateRange(_holdingRegisters, address, 1);
            ushort current = _holdingRegisters[address];
            result = (ushort)((current & andMask) | (orMask & ~andMask));
            _holdingRegisters[address] = result;
        }

        OnDataChanged(ModbusDataArea.HoldingRegisters, address, 1);
        return result;
    }

    private static void ValidateRange<T>(T[] points, ushort startAddress, int quantity)
    {
        if (quantity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Quantity must be at least 1.");
        }

        if (startAddress >= points.Length || startAddress + quantity > points.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(startAddress), startAddress, "Requested Modbus address range is outside the data store.");
        }
    }

    private void OnDataChanged(ModbusDataArea area, ushort startAddress, ushort quantity)
    {
        DataChanged?.Invoke(this, new ModbusDataChangedEventArgs(area, startAddress, quantity));
    }
}
