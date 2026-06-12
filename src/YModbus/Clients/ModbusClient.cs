using YModbus.Abstractions;
using YModbus.Protocol;

namespace YModbus.Clients;

/// <summary>
/// Provides high-level asynchronous Modbus client operations for one configured unit id.
/// </summary>
/// <remarks>
/// A client is transport-agnostic. The supplied <see cref="IModbusTransport"/> decides
/// whether requests are exchanged as TCP, RTU, ASCII, or another custom transport.
/// </remarks>
public sealed class ModbusClient : IModbusClient
{
    private readonly IModbusTransport _transport;
    private readonly bool _leaveTransportOpen;

    /// <summary>
    /// Initializes a new client for one Modbus unit id over the supplied transport.
    /// </summary>
    /// <param name="unitId">The unit id used for every request sent by this client.</param>
    /// <param name="transport">The transport that exchanges encoded Modbus frames.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="unitId"/> exceeds the maximum Modbus unit id.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="transport"/> is <see langword="null"/>.</exception>
    public ModbusClient(byte unitId, IModbusTransport transport)
        : this(unitId, transport, leaveTransportOpen: false)
    {
    }

    internal ModbusClient(byte unitId, IModbusTransport transport, bool leaveTransportOpen)
    {
        ModbusGuard.ValidateUnitId(unitId);
        UnitId = unitId;
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _leaveTransportOpen = leaveTransportOpen;
    }

    /// <inheritdoc />
    public byte UnitId { get; }

    /// <inheritdoc />
    public async Task<bool[]> ReadCoilsAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default)
    {
        ModbusGuard.ValidateQuantity(quantity, ModbusLimits.MaxReadBits, nameof(quantity));
        ModbusGuard.ValidateAddressRange(startAddress, quantity, nameof(quantity));
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.ReadCoils, ModbusCodec.EncodeAddressAndQuantity(startAddress, quantity));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        return ModbusCodec.DecodeBitValues(response.Payload, quantity);
    }

    /// <inheritdoc />
    public async Task<bool[]> ReadDiscreteInputsAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default)
    {
        ModbusGuard.ValidateQuantity(quantity, ModbusLimits.MaxReadBits, nameof(quantity));
        ModbusGuard.ValidateAddressRange(startAddress, quantity, nameof(quantity));
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.ReadDiscreteInputs, ModbusCodec.EncodeAddressAndQuantity(startAddress, quantity));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        return ModbusCodec.DecodeBitValues(response.Payload, quantity);
    }

    /// <inheritdoc />
    public async Task<ushort[]> ReadHoldingRegistersAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default)
    {
        ModbusGuard.ValidateQuantity(quantity, ModbusLimits.MaxReadRegisters, nameof(quantity));
        ModbusGuard.ValidateAddressRange(startAddress, quantity, nameof(quantity));
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.ReadHoldingRegisters, ModbusCodec.EncodeAddressAndQuantity(startAddress, quantity));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        return ModbusCodec.DecodeRegisters(response.Payload, quantity);
    }

    /// <inheritdoc />
    public async Task<ushort[]> ReadInputRegistersAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default)
    {
        ModbusGuard.ValidateQuantity(quantity, ModbusLimits.MaxReadRegisters, nameof(quantity));
        ModbusGuard.ValidateAddressRange(startAddress, quantity, nameof(quantity));
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.ReadInputRegisters, ModbusCodec.EncodeAddressAndQuantity(startAddress, quantity));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        return ModbusCodec.DecodeRegisters(response.Payload, quantity);
    }

    /// <inheritdoc />
    public async Task WriteSingleCoilAsync(ushort address, bool value, CancellationToken cancellationToken = default)
    {
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.WriteSingleCoil, ModbusCodec.EncodeSingleCoil(address, value));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        ModbusCodec.ValidateEcho(response.Payload, request.Payload);
    }

    /// <inheritdoc />
    public async Task WriteSingleRegisterAsync(ushort address, ushort value, CancellationToken cancellationToken = default)
    {
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.WriteSingleRegister, ModbusCodec.EncodeSingleRegister(address, value));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        ModbusCodec.ValidateEcho(response.Payload, request.Payload);
    }

    /// <inheritdoc />
    public async Task WriteMultipleCoilsAsync(ushort startAddress, IReadOnlyList<bool> values, CancellationToken cancellationToken = default)
    {
        ModbusGuard.ValidateNotNull(values);
        ModbusGuard.ValidateQuantity(values.Count, ModbusLimits.MaxWriteCoils, nameof(values));
        ModbusGuard.ValidateAddressRange(startAddress, values.Count, nameof(values));
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.WriteMultipleCoils, ModbusCodec.EncodeMultipleCoils(startAddress, values));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        ModbusCodec.ValidateWriteMultipleEcho(response.Payload, startAddress, checked((ushort)values.Count));
    }

    /// <inheritdoc />
    public async Task WriteMultipleRegistersAsync(ushort startAddress, IReadOnlyList<ushort> values, CancellationToken cancellationToken = default)
    {
        ModbusGuard.ValidateNotNull(values);
        ModbusGuard.ValidateQuantity(values.Count, ModbusLimits.MaxWriteRegisters, nameof(values));
        ModbusGuard.ValidateAddressRange(startAddress, values.Count, nameof(values));
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.WriteMultipleRegisters, ModbusCodec.EncodeMultipleRegisters(startAddress, values));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        ModbusCodec.ValidateWriteMultipleEcho(response.Payload, startAddress, checked((ushort)values.Count));
    }

    /// <inheritdoc />
    public async Task<ModbusDiagnosticsResult> ExecuteDiagnosticsAsync(
        ModbusDiagnosticSubFunction subFunction,
        IReadOnlyList<ushort> data,
        CancellationToken cancellationToken = default)
    {
        ModbusGuard.ValidateNotNull(data);
        if (data.Count > ModbusLimits.MaxDiagnosticDataWords)
        {
            throw new ArgumentOutOfRangeException(nameof(data), data.Count, $"Diagnostics data must contain 0..{ModbusLimits.MaxDiagnosticDataWords} words.");
        }

        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.Diagnostics, ModbusCodec.EncodeDiagnostics(subFunction, data));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        return ModbusCodec.DecodeDiagnostics(response.Payload, subFunction);
    }

    /// <inheritdoc />
    public async Task<ModbusCommunicationEventCounter> GetCommunicationEventCounterAsync(CancellationToken cancellationToken = default)
    {
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.GetCommunicationEventCounter, []);
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        return ModbusCodec.DecodeCommunicationEventCounter(response.Payload);
    }

    /// <inheritdoc />
    public async Task<ModbusServerIdReport> ReportServerIdAsync(CancellationToken cancellationToken = default)
    {
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.ReportServerId, []);
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        return ModbusCodec.DecodeServerIdReport(response.Payload);
    }

    /// <inheritdoc />
    public async Task MaskWriteRegisterAsync(ushort address, ushort andMask, ushort orMask, CancellationToken cancellationToken = default)
    {
        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.MaskWriteRegister, ModbusCodec.EncodeMaskWriteRegister(address, andMask, orMask));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        ModbusCodec.ValidateEcho(response.Payload, request.Payload);
    }

    /// <inheritdoc />
    public async Task<ushort[]> ReadWriteMultipleRegistersAsync(
        ushort readStartAddress,
        ushort readQuantity,
        ushort writeStartAddress,
        IReadOnlyList<ushort> writeValues,
        CancellationToken cancellationToken = default)
    {
        ModbusGuard.ValidateQuantity(readQuantity, ModbusLimits.MaxReadRegisters, nameof(readQuantity));
        ModbusGuard.ValidateAddressRange(readStartAddress, readQuantity, nameof(readQuantity));
        ModbusGuard.ValidateNotNull(writeValues);
        ModbusGuard.ValidateQuantity(writeValues.Count, ModbusLimits.MaxReadWriteMultipleWriteRegisters, nameof(writeValues));
        ModbusGuard.ValidateAddressRange(writeStartAddress, writeValues.Count, nameof(writeValues));

        ModbusRequest request = ModbusRequest.Create(
            UnitId,
            ModbusFunctionCode.ReadWriteMultipleRegisters,
            ModbusCodec.EncodeReadWriteMultipleRegisters(readStartAddress, readQuantity, writeStartAddress, writeValues));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        return ModbusCodec.DecodeRegisters(response.Payload, readQuantity);
    }

    /// <inheritdoc />
    public async Task<ModbusDeviceIdentificationResult> ReadDeviceIdentificationAsync(
        ModbusDeviceIdentificationReadCode readCode = ModbusDeviceIdentificationReadCode.Basic,
        byte objectId = 0,
        CancellationToken cancellationToken = default)
    {
        if (readCode is not (ModbusDeviceIdentificationReadCode.Basic
            or ModbusDeviceIdentificationReadCode.Regular
            or ModbusDeviceIdentificationReadCode.Extended
            or ModbusDeviceIdentificationReadCode.Specific))
        {
            throw new ArgumentOutOfRangeException(nameof(readCode), readCode, "Read code is not valid for device identification.");
        }

        ModbusRequest request = ModbusRequest.Create(UnitId, ModbusFunctionCode.ReadDeviceIdentification, ModbusCodec.EncodeReadDeviceIdentification(readCode, objectId));
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();

        ModbusDeviceIdentificationResult result = ModbusCodec.DecodeDeviceIdentification(response.Payload);
        if (result.ReadCode != readCode)
        {
            throw new ModbusProtocolException("Device identification response read code does not match the request.");
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<ModbusResponse> ExecuteCustomAsync(
        byte functionCode,
        ReadOnlyMemory<byte> payload = default,
        ModbusRtuResponseReadStrategy? rtuResponseReadStrategy = null,
        CancellationToken cancellationToken = default)
    {
        ModbusRequest request = ModbusRequest.CreateCustom(UnitId, functionCode, payload.Span, rtuResponseReadStrategy);
        ModbusResponse response = await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.ThrowIfException();
        return response;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        if (_leaveTransportOpen)
        {
            return default;
        }

        return _transport.DisposeAsync();
    }
}
