using System.Buffers.Binary;
using YModbus.Protocol;

namespace YModbus.Slave;

internal sealed class ModbusSlaveRequestProcessor
{
    private readonly IModbusSlaveOptions _options;
    private readonly object _diagnosticsSyncRoot = new();
    private ushort _eventCount;
    private ushort _busMessageCount;
    private ushort _busCommunicationErrorCount;
    private ushort _busExceptionErrorCount;
    private ushort _serverMessageCount;
    private ushort _serverNoResponseCount;
    private ushort _serverNegativeAcknowledgeCount;
    private ushort _serverBusyCount;
    private ushort _busCharacterOverrunCount;
    private readonly IReadOnlyDictionary<byte, IModbusCustomFunctionHandler> _customFunctionHandlers;

    public ModbusSlaveRequestProcessor(IModbusSlaveOptions options, IModbusSlaveDataStore dataStore)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        DataStore = dataStore ?? throw new ArgumentNullException(nameof(dataStore));
        _customFunctionHandlers = BuildCustomFunctionHandlers(_options.CustomFunctionHandlers);
    }

    public IModbusSlaveDataStore DataStore { get; }

    public bool TryGetCustomRtuRequestReadStrategy(byte functionCode, out ModbusRtuRequestReadStrategy strategy)
    {
        if (_customFunctionHandlers.TryGetValue(functionCode, out IModbusCustomFunctionHandler? handler))
        {
            strategy = handler.RtuRequestReadStrategy;
            return true;
        }

        strategy = null!;
        return false;
    }

    public byte[] BuildResponse(byte unitId, ReadOnlySpan<byte> pdu)
    {
        if (_options.ForcedExceptionCode is ModbusExceptionCode exceptionCode)
        {
            byte function = pdu.IsEmpty ? (byte)0 : pdu[0];
            return BuildExceptionResponse(function, exceptionCode);
        }

        return HandleRequest(unitId, pdu);
    }

    public void RecordRequestMessage(byte unitId)
    {
        lock (_diagnosticsSyncRoot)
        {
            _busMessageCount = IncrementCounter(_busMessageCount);
            if (_options.IgnoreUnitId || unitId == _options.UnitId || unitId == ModbusLimits.BroadcastUnitId)
            {
                _serverMessageCount = IncrementCounter(_serverMessageCount);
            }
        }
    }

    public void RecordResponseCompletion(ReadOnlySpan<byte> requestPdu, ReadOnlySpan<byte> responsePdu)
    {
        if (requestPdu.IsEmpty || responsePdu.IsEmpty)
        {
            return;
        }

        if ((responsePdu[0] & 0x80) != 0)
        {
            RecordExceptionResponse(responsePdu);
            return;
        }

        if (IsClearCountersDiagnostic(requestPdu))
        {
            ClearDiagnosticCounters();
            return;
        }

        if (IsClearOverrunDiagnostic(requestPdu))
        {
            ClearOverrunCounter();
        }

        if (!IsCommunicationEventCounterRequest(requestPdu))
        {
            lock (_diagnosticsSyncRoot)
            {
                _eventCount = IncrementCounter(_eventCount);
            }
        }
    }

    public void RecordNoResponse()
    {
        lock (_diagnosticsSyncRoot)
        {
            _serverNoResponseCount = IncrementCounter(_serverNoResponseCount);
        }
    }

    public void RecordBusCommunicationError()
    {
        lock (_diagnosticsSyncRoot)
        {
            _busCommunicationErrorCount = IncrementCounter(_busCommunicationErrorCount);
        }
    }

    private byte[] HandleRequest(byte unitId, ReadOnlySpan<byte> pdu)
    {
        if (pdu.IsEmpty)
        {
            return BuildExceptionResponse(0, ModbusExceptionCode.IllegalDataValue);
        }

        byte function = pdu[0];
        if (!_options.IgnoreUnitId && unitId != _options.UnitId && unitId != ModbusLimits.BroadcastUnitId)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataAddress);
        }

        try
        {
            return function switch
            {
                0x01 => HandleReadBits(function, pdu, DataStore.ReadCoils),
                0x02 => HandleReadBits(function, pdu, DataStore.ReadDiscreteInputs),
                0x03 => HandleReadRegisters(function, pdu, DataStore.ReadHoldingRegisters),
                0x04 => HandleReadRegisters(function, pdu, DataStore.ReadInputRegisters),
                0x05 => HandleWriteSingleCoil(function, pdu),
                0x06 => HandleWriteSingleRegister(function, pdu),
                0x08 => HandleDiagnostics(function, pdu),
                0x0B => HandleGetCommunicationEventCounter(function, pdu),
                0x0F => HandleWriteMultipleCoils(function, pdu),
                0x10 => HandleWriteMultipleRegisters(function, pdu),
                0x11 => HandleReportServerId(function, pdu),
                0x16 => HandleMaskWriteRegister(function, pdu),
                0x17 => HandleReadWriteMultipleRegisters(function, pdu),
                0x2B => HandleReadDeviceIdentification(function, pdu),
                _ => HandleCustomFunction(unitId, function, pdu)
            };
        }
        catch (ArgumentOutOfRangeException)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataAddress);
        }
        catch (ArgumentException)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }
        catch (InvalidOperationException)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.ServerDeviceFailure);
        }
    }

    private byte[] HandleCustomFunction(byte unitId, byte function, ReadOnlySpan<byte> pdu)
    {
        if (!_customFunctionHandlers.TryGetValue(function, out IModbusCustomFunctionHandler? handler))
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalFunction);
        }

        ModbusCustomFunctionRequest request = new(unitId, function, pdu.Slice(1));
        ModbusCustomFunctionResponse response = handler.HandleRequest(request, DataStore)
            ?? throw new InvalidOperationException("Custom function handler returned no response.");

        if (response.FunctionCode != function)
        {
            throw new ArgumentException("Custom function response function code must match the request function code.", nameof(response));
        }

        return response.ToPdu();
    }

    private static byte[] HandleReadBits(byte function, ReadOnlySpan<byte> pdu, Func<ushort, ushort, bool[]> read)
    {
        if (pdu.Length != 5)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort startAddress = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(1, 2));
        ushort quantity = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(3, 2));
        if (quantity < 1 || quantity > ModbusLimits.MaxReadBits)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        bool[] values = read(startAddress, quantity);
        byte byteCount = checked((byte)((quantity + 7) / 8));
        byte[] response = new byte[2 + byteCount];
        response[0] = function;
        response[1] = byteCount;

        for (int i = 0; i < quantity; i++)
        {
            if (values[i])
            {
                response[2 + (i / 8)] |= (byte)(1 << (i % 8));
            }
        }

        return response;
    }

    private static byte[] HandleReadRegisters(byte function, ReadOnlySpan<byte> pdu, Func<ushort, ushort, ushort[]> read)
    {
        if (pdu.Length != 5)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort startAddress = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(1, 2));
        ushort quantity = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(3, 2));
        if (quantity < 1 || quantity > ModbusLimits.MaxReadRegisters)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort[] values = read(startAddress, quantity);
        byte byteCount = checked((byte)(quantity * 2));
        byte[] response = new byte[2 + byteCount];
        response[0] = function;
        response[1] = byteCount;
        for (int i = 0; i < values.Length; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(2 + (i * 2), 2), values[i]);
        }

        return response;
    }

    private byte[] HandleWriteSingleCoil(byte function, ReadOnlySpan<byte> pdu)
    {
        if (pdu.Length != 5)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort address = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(1, 2));
        ushort rawValue = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(3, 2));
        if (rawValue is not 0x0000 and not 0xFF00)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        DataStore.SetCoil(address, rawValue == 0xFF00);
        return pdu.ToArray();
    }

    private byte[] HandleWriteSingleRegister(byte function, ReadOnlySpan<byte> pdu)
    {
        if (pdu.Length != 5)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort address = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(1, 2));
        ushort value = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(3, 2));
        DataStore.SetHoldingRegister(address, value);
        return pdu.ToArray();
    }

    private byte[] HandleDiagnostics(byte function, ReadOnlySpan<byte> pdu)
    {
        if (pdu.Length < 3 || pdu.Length % 2 == 0)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ModbusDiagnosticSubFunction subFunction = (ModbusDiagnosticSubFunction)BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(1, 2));
        ReadOnlySpan<byte> dataBytes = pdu.Slice(3);
        ushort dataWord = dataBytes.Length >= 2 ? BinaryPrimitives.ReadUInt16BigEndian(dataBytes.Slice(0, 2)) : (ushort)0;

        return subFunction switch
        {
            ModbusDiagnosticSubFunction.ReturnQueryData => pdu.ToArray(),
            ModbusDiagnosticSubFunction.RestartCommunicationsOption when pdu.Length == 5 && dataWord is 0x0000 or 0xFF00 => pdu.ToArray(),
            ModbusDiagnosticSubFunction.ReturnDiagnosticRegister when pdu.Length == 5 && dataWord == 0x0000 => BuildDiagnosticsSingleWordResponse(function, subFunction, 0),
            ModbusDiagnosticSubFunction.ClearCountersAndDiagnosticRegister when pdu.Length == 5 && dataWord == 0x0000 => pdu.ToArray(),
            ModbusDiagnosticSubFunction.ReturnBusMessageCount when pdu.Length == 5 && dataWord == 0x0000 => BuildDiagnosticsSingleWordResponse(function, subFunction, GetBusMessageCount()),
            ModbusDiagnosticSubFunction.ReturnBusCommunicationErrorCount when pdu.Length == 5 && dataWord == 0x0000 => BuildDiagnosticsSingleWordResponse(function, subFunction, GetBusCommunicationErrorCount()),
            ModbusDiagnosticSubFunction.ReturnBusExceptionErrorCount when pdu.Length == 5 && dataWord == 0x0000 => BuildDiagnosticsSingleWordResponse(function, subFunction, GetBusExceptionErrorCount()),
            ModbusDiagnosticSubFunction.ReturnServerMessageCount when pdu.Length == 5 && dataWord == 0x0000 => BuildDiagnosticsSingleWordResponse(function, subFunction, GetServerMessageCount()),
            ModbusDiagnosticSubFunction.ReturnServerNoResponseCount when pdu.Length == 5 && dataWord == 0x0000 => BuildDiagnosticsSingleWordResponse(function, subFunction, GetServerNoResponseCount()),
            ModbusDiagnosticSubFunction.ReturnServerNegativeAcknowledgeCount when pdu.Length == 5 && dataWord == 0x0000 => BuildDiagnosticsSingleWordResponse(function, subFunction, GetServerNegativeAcknowledgeCount()),
            ModbusDiagnosticSubFunction.ReturnServerBusyCount when pdu.Length == 5 && dataWord == 0x0000 => BuildDiagnosticsSingleWordResponse(function, subFunction, GetServerBusyCount()),
            ModbusDiagnosticSubFunction.ReturnBusCharacterOverrunCount when pdu.Length == 5 && dataWord == 0x0000 => BuildDiagnosticsSingleWordResponse(function, subFunction, GetBusCharacterOverrunCount()),
            ModbusDiagnosticSubFunction.ClearOverrunCounterAndFlag when pdu.Length == 5 && dataWord == 0x0000 => pdu.ToArray(),
            ModbusDiagnosticSubFunction.RestartCommunicationsOption or
                ModbusDiagnosticSubFunction.ReturnDiagnosticRegister or
                ModbusDiagnosticSubFunction.ClearCountersAndDiagnosticRegister or
                ModbusDiagnosticSubFunction.ReturnBusMessageCount or
                ModbusDiagnosticSubFunction.ReturnBusCommunicationErrorCount or
                ModbusDiagnosticSubFunction.ReturnBusExceptionErrorCount or
                ModbusDiagnosticSubFunction.ReturnServerMessageCount or
                ModbusDiagnosticSubFunction.ReturnServerNoResponseCount or
                ModbusDiagnosticSubFunction.ReturnServerNegativeAcknowledgeCount or
                ModbusDiagnosticSubFunction.ReturnServerBusyCount or
                ModbusDiagnosticSubFunction.ReturnBusCharacterOverrunCount or
                ModbusDiagnosticSubFunction.ClearOverrunCounterAndFlag => BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue),
            _ => BuildExceptionResponse(function, ModbusExceptionCode.IllegalFunction)
        };
    }

    private byte[] HandleGetCommunicationEventCounter(byte function, ReadOnlySpan<byte> pdu)
    {
        if (pdu.Length != 1)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        byte[] response = new byte[5];
        response[0] = function;
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(1, 2), 0);
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(3, 2), GetEventCount());
        return response;
    }

    private byte[] HandleWriteMultipleCoils(byte function, ReadOnlySpan<byte> pdu)
    {
        if (pdu.Length < 6)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort startAddress = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(1, 2));
        ushort quantity = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(3, 2));
        byte byteCount = pdu[5];
        if (quantity < 1 || quantity > ModbusLimits.MaxWriteCoils || byteCount != (quantity + 7) / 8 || pdu.Length != 6 + byteCount)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        bool[] values = new bool[quantity];
        for (int i = 0; i < quantity; i++)
        {
            values[i] = (pdu[6 + (i / 8)] & (1 << (i % 8))) != 0;
        }

        DataStore.WriteCoils(startAddress, values);
        return BuildWriteMultipleEcho(function, startAddress, quantity);
    }

    private byte[] HandleWriteMultipleRegisters(byte function, ReadOnlySpan<byte> pdu)
    {
        if (pdu.Length < 6)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort startAddress = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(1, 2));
        ushort quantity = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(3, 2));
        byte byteCount = pdu[5];
        if (quantity < 1 || quantity > ModbusLimits.MaxWriteRegisters || byteCount != quantity * 2 || pdu.Length != 6 + byteCount)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort[] values = new ushort[quantity];
        for (int i = 0; i < quantity; i++)
        {
            values[i] = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(6 + (i * 2), 2));
        }

        DataStore.WriteHoldingRegisters(startAddress, values);
        return BuildWriteMultipleEcho(function, startAddress, quantity);
    }

    private byte[] HandleReportServerId(byte function, ReadOnlySpan<byte> pdu)
    {
        if (pdu.Length != 1)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        byte[] additionalData = _options.ReportServerId.ToAdditionalBytes();
        byte byteCount = checked((byte)(2 + additionalData.Length));
        byte[] response = new byte[2 + byteCount];
        response[0] = function;
        response[1] = byteCount;
        response[2] = _options.ReportServerId.ServerId;
        response[3] = _options.ReportServerId.RunIndicatorOn ? (byte)0xFF : (byte)0x00;
        additionalData.CopyTo(response.AsSpan(4));
        return response;
    }

    private byte[] HandleMaskWriteRegister(byte function, ReadOnlySpan<byte> pdu)
    {
        if (pdu.Length != 7)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort address = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(1, 2));
        ushort andMask = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(3, 2));
        ushort orMask = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(5, 2));
        _ = DataStore.MaskWriteHoldingRegister(address, andMask, orMask);
        return pdu.ToArray();
    }

    private byte[] HandleReadWriteMultipleRegisters(byte function, ReadOnlySpan<byte> pdu)
    {
        if (pdu.Length < 10)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort readStartAddress = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(1, 2));
        ushort readQuantity = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(3, 2));
        ushort writeStartAddress = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(5, 2));
        ushort writeQuantity = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(7, 2));
        byte writeByteCount = pdu[9];

        if (readQuantity < 1 ||
            readQuantity > ModbusLimits.MaxReadRegisters ||
            writeQuantity < 1 ||
            writeQuantity > ModbusLimits.MaxReadWriteMultipleWriteRegisters ||
            writeByteCount != writeQuantity * 2 ||
            pdu.Length != 10 + writeByteCount)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        ushort[] writeValues = new ushort[writeQuantity];
        for (int i = 0; i < writeQuantity; i++)
        {
            writeValues[i] = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(10 + (i * 2), 2));
        }

        DataStore.WriteHoldingRegisters(writeStartAddress, writeValues);
        ushort[] readValues = DataStore.ReadHoldingRegisters(readStartAddress, readQuantity);
        byte readByteCount = checked((byte)(readQuantity * 2));
        byte[] response = new byte[2 + readByteCount];
        response[0] = function;
        response[1] = readByteCount;
        for (int i = 0; i < readValues.Length; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(2 + (i * 2), 2), readValues[i]);
        }

        return response;
    }

    private byte[] HandleReadDeviceIdentification(byte function, ReadOnlySpan<byte> pdu)
    {
        const byte meiTypeDeviceIdentification = 0x0E;
        const byte basicStreamAccess = 0x01;
        const byte regularStreamAccess = 0x02;
        const byte extendedStreamAccess = 0x03;
        const byte individualAccess = 0x04;
        const byte regularAndIndividualConformity = 0x82;

        if (pdu.Length != 4 || pdu[1] != meiTypeDeviceIdentification)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        byte readDeviceIdCode = pdu[2];
        byte objectId = pdu[3];
        if (readDeviceIdCode is not (basicStreamAccess or regularStreamAccess or extendedStreamAccess or individualAccess))
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataValue);
        }

        IReadOnlyDictionary<byte, byte[]> objectMap = _options.DeviceIdentification.ToObjectMap();
        List<KeyValuePair<byte, byte[]>> selectedObjects = SelectDeviceIdentificationObjects(objectMap, readDeviceIdCode, objectId);
        if (readDeviceIdCode == individualAccess && selectedObjects.Count == 0)
        {
            return BuildExceptionResponse(function, ModbusExceptionCode.IllegalDataAddress);
        }

        return BuildDeviceIdentificationResponse(
            function,
            meiTypeDeviceIdentification,
            readDeviceIdCode,
            regularAndIndividualConformity,
            selectedObjects);
    }

    private static List<KeyValuePair<byte, byte[]>> SelectDeviceIdentificationObjects(
        IReadOnlyDictionary<byte, byte[]> objectMap,
        byte readDeviceIdCode,
        byte objectId)
    {
        IEnumerable<KeyValuePair<byte, byte[]>> orderedObjects = objectMap.OrderBy(pair => pair.Key);
        return readDeviceIdCode switch
        {
            0x01 => orderedObjects.Where(pair => pair.Key <= 0x02 && pair.Key >= objectId).ToList(),
            0x02 or 0x03 => orderedObjects.Where(pair => pair.Key >= objectId).ToList(),
            0x04 => orderedObjects.Where(pair => pair.Key == objectId).ToList(),
            _ => []
        };
    }

    private static byte[] BuildDeviceIdentificationResponse(
        byte function,
        byte meiType,
        byte readDeviceIdCode,
        byte conformityLevel,
        List<KeyValuePair<byte, byte[]>> selectedObjects)
    {
        List<byte> response = [function, meiType, readDeviceIdCode, conformityLevel, 0x00, 0x00, 0x00];
        byte nextObjectId = 0;

        foreach (KeyValuePair<byte, byte[]> entry in selectedObjects)
        {
            int objectLength = 2 + entry.Value.Length;
            if (response.Count + objectLength > ModbusLimits.MaxPduLength)
            {
                response[4] = 0xFF;
                response[5] = entry.Key;
                nextObjectId = entry.Key;
                break;
            }

            response.Add(entry.Key);
            response.Add((byte)entry.Value.Length);
            response.AddRange(entry.Value);
            response[6]++;
        }

        if (nextObjectId == 0 && response[4] == 0x00)
        {
            response[5] = 0x00;
        }

        return [.. response];
    }

    private static byte[] BuildDiagnosticsSingleWordResponse(byte function, ModbusDiagnosticSubFunction subFunction, ushort value)
    {
        byte[] response = new byte[5];
        response[0] = function;
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(1, 2), (ushort)subFunction);
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(3, 2), value);
        return response;
    }

    private void RecordExceptionResponse(ReadOnlySpan<byte> responsePdu)
    {
        lock (_diagnosticsSyncRoot)
        {
            _busExceptionErrorCount = IncrementCounter(_busExceptionErrorCount);
            if (responsePdu.Length >= 2)
            {
                ModbusExceptionCode exceptionCode = (ModbusExceptionCode)responsePdu[1];
                if (exceptionCode == ModbusExceptionCode.NegativeAcknowledge)
                {
                    _serverNegativeAcknowledgeCount = IncrementCounter(_serverNegativeAcknowledgeCount);
                }
                else if (exceptionCode == ModbusExceptionCode.ServerDeviceBusy)
                {
                    _serverBusyCount = IncrementCounter(_serverBusyCount);
                }
            }
        }
    }

    private void ClearDiagnosticCounters()
    {
        lock (_diagnosticsSyncRoot)
        {
            _eventCount = 0;
            _busMessageCount = 0;
            _busCommunicationErrorCount = 0;
            _busExceptionErrorCount = 0;
            _serverMessageCount = 0;
            _serverNoResponseCount = 0;
            _serverNegativeAcknowledgeCount = 0;
            _serverBusyCount = 0;
            _busCharacterOverrunCount = 0;
        }
    }

    private void ClearOverrunCounter()
    {
        lock (_diagnosticsSyncRoot)
        {
            _busCharacterOverrunCount = 0;
        }
    }

    private ushort GetEventCount()
    {
        lock (_diagnosticsSyncRoot)
        {
            return _eventCount;
        }
    }

    private ushort GetBusMessageCount()
    {
        lock (_diagnosticsSyncRoot)
        {
            return _busMessageCount;
        }
    }

    private ushort GetBusCommunicationErrorCount()
    {
        lock (_diagnosticsSyncRoot)
        {
            return _busCommunicationErrorCount;
        }
    }

    private ushort GetBusExceptionErrorCount()
    {
        lock (_diagnosticsSyncRoot)
        {
            return _busExceptionErrorCount;
        }
    }

    private ushort GetServerMessageCount()
    {
        lock (_diagnosticsSyncRoot)
        {
            return _serverMessageCount;
        }
    }

    private ushort GetServerNoResponseCount()
    {
        lock (_diagnosticsSyncRoot)
        {
            return _serverNoResponseCount;
        }
    }

    private ushort GetServerNegativeAcknowledgeCount()
    {
        lock (_diagnosticsSyncRoot)
        {
            return _serverNegativeAcknowledgeCount;
        }
    }

    private ushort GetServerBusyCount()
    {
        lock (_diagnosticsSyncRoot)
        {
            return _serverBusyCount;
        }
    }

    private ushort GetBusCharacterOverrunCount()
    {
        lock (_diagnosticsSyncRoot)
        {
            return _busCharacterOverrunCount;
        }
    }

    private static bool IsCommunicationEventCounterRequest(ReadOnlySpan<byte> requestPdu)
    {
        return requestPdu.Length >= 1 && requestPdu[0] == 0x0B;
    }

    private static bool IsClearCountersDiagnostic(ReadOnlySpan<byte> requestPdu)
    {
        if (requestPdu.Length < 3 || requestPdu[0] != 0x08)
        {
            return false;
        }

        ModbusDiagnosticSubFunction subFunction = (ModbusDiagnosticSubFunction)BinaryPrimitives.ReadUInt16BigEndian(requestPdu.Slice(1, 2));
        return subFunction is ModbusDiagnosticSubFunction.RestartCommunicationsOption or ModbusDiagnosticSubFunction.ClearCountersAndDiagnosticRegister;
    }

    private static bool IsClearOverrunDiagnostic(ReadOnlySpan<byte> requestPdu)
    {
        if (requestPdu.Length < 3 || requestPdu[0] != 0x08)
        {
            return false;
        }

        ModbusDiagnosticSubFunction subFunction = (ModbusDiagnosticSubFunction)BinaryPrimitives.ReadUInt16BigEndian(requestPdu.Slice(1, 2));
        return subFunction == ModbusDiagnosticSubFunction.ClearOverrunCounterAndFlag;
    }

    private static ushort IncrementCounter(ushort value)
    {
        unchecked
        {
            return (ushort)(value + 1);
        }
    }

    private static byte[] BuildWriteMultipleEcho(byte function, ushort startAddress, ushort quantity)
    {
        byte[] response = new byte[5];
        response[0] = function;
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(1, 2), startAddress);
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(3, 2), quantity);
        return response;
    }

    private static byte[] BuildExceptionResponse(byte function, ModbusExceptionCode exceptionCode)
    {
        return [(byte)(function | 0x80), (byte)exceptionCode];
    }

    private static IReadOnlyDictionary<byte, IModbusCustomFunctionHandler> BuildCustomFunctionHandlers(IReadOnlyList<IModbusCustomFunctionHandler> handlers)
    {
        Dictionary<byte, IModbusCustomFunctionHandler> result = new();
        for (int i = 0; i < handlers.Count; i++)
        {
            IModbusCustomFunctionHandler handler = handlers[i] ?? throw new ArgumentException("Custom function handler collection cannot contain null values.", nameof(handlers));
            ValidateCustomFunctionCode(handler.FunctionCode);

            if (IsBuiltInFunctionCode(handler.FunctionCode))
            {
                throw new ArgumentException($"Function code 0x{handler.FunctionCode:X2} is built in and cannot be registered as a custom handler.", nameof(handlers));
            }

            if (handler.RtuRequestReadStrategy is null)
            {
                throw new ArgumentException($"Custom function handler 0x{handler.FunctionCode:X2} must provide an RTU request read strategy.", nameof(handlers));
            }

            if (result.ContainsKey(handler.FunctionCode))
            {
                throw new ArgumentException($"Custom function handler 0x{handler.FunctionCode:X2} is registered more than once.", nameof(handlers));
            }

            result.Add(handler.FunctionCode, handler);
        }

        return result;
    }

    private static void ValidateCustomFunctionCode(byte functionCode)
    {
        if (functionCode is 0 or > 0x7F)
        {
            throw new ArgumentOutOfRangeException(nameof(functionCode), functionCode, "Function code must be in range 1..127.");
        }
    }

    private static bool IsBuiltInFunctionCode(byte functionCode)
    {
        return functionCode is 0x01 or 0x02 or 0x03 or 0x04 or 0x05 or 0x06 or 0x08 or 0x0B or 0x0F or 0x10 or 0x11 or 0x16 or 0x17 or 0x2B;
    }
}
