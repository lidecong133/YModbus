using YModbus.Abstractions;
using YModbus.Protocol;

namespace YModbus.Clients;

/// <summary>
/// Provides high-level asynchronous Modbus multi-unit client operations with the target unit id supplied per call.
/// </summary>
/// <remarks>
/// Use this facade when one transport connection is shared across requests to multiple Modbus unit ids.
/// </remarks>
public sealed class ModbusMultiUnitClient : IModbusMultiUnitClient
{
    private readonly IModbusTransport _transport;
    private bool _disposed;

    /// <summary>
    /// Initializes a new multi-unit client over the supplied transport.
    /// </summary>
    /// <param name="transport">The transport that exchanges encoded Modbus frames.</param>
    /// <exception cref="ArgumentNullException"><paramref name="transport"/> is <see langword="null"/>.</exception>
    public ModbusMultiUnitClient(IModbusTransport transport)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
    }

    /// <inheritdoc />
    public Task<bool[]> ReadCoilsAsync(byte unitId, ushort startAddress, ushort quantity, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).ReadCoilsAsync(startAddress, quantity, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool[]> ReadDiscreteInputsAsync(byte unitId, ushort startAddress, ushort quantity, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).ReadDiscreteInputsAsync(startAddress, quantity, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ushort[]> ReadHoldingRegistersAsync(byte unitId, ushort startAddress, ushort quantity, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).ReadHoldingRegistersAsync(startAddress, quantity, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ushort[]> ReadInputRegistersAsync(byte unitId, ushort startAddress, ushort quantity, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).ReadInputRegistersAsync(startAddress, quantity, cancellationToken);
    }

    /// <inheritdoc />
    public Task WriteSingleCoilAsync(byte unitId, ushort address, bool value, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).WriteSingleCoilAsync(address, value, cancellationToken);
    }

    /// <inheritdoc />
    public Task WriteSingleRegisterAsync(byte unitId, ushort address, ushort value, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).WriteSingleRegisterAsync(address, value, cancellationToken);
    }

    /// <inheritdoc />
    public Task WriteMultipleCoilsAsync(byte unitId, ushort startAddress, IReadOnlyList<bool> values, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).WriteMultipleCoilsAsync(startAddress, values, cancellationToken);
    }

    /// <inheritdoc />
    public Task WriteMultipleRegistersAsync(byte unitId, ushort startAddress, IReadOnlyList<ushort> values, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).WriteMultipleRegistersAsync(startAddress, values, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ModbusDiagnosticsResult> ExecuteDiagnosticsAsync(
        byte unitId,
        ModbusDiagnosticSubFunction subFunction,
        IReadOnlyList<ushort> data,
        CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).ExecuteDiagnosticsAsync(subFunction, data, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ModbusCommunicationEventCounter> GetCommunicationEventCounterAsync(byte unitId, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).GetCommunicationEventCounterAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<ModbusServerIdReport> ReportServerIdAsync(byte unitId, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).ReportServerIdAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task MaskWriteRegisterAsync(byte unitId, ushort address, ushort andMask, ushort orMask, CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).MaskWriteRegisterAsync(address, andMask, orMask, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ushort[]> ReadWriteMultipleRegistersAsync(
        byte unitId,
        ushort readStartAddress,
        ushort readQuantity,
        ushort writeStartAddress,
        IReadOnlyList<ushort> writeValues,
        CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).ReadWriteMultipleRegistersAsync(readStartAddress, readQuantity, writeStartAddress, writeValues, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ModbusDeviceIdentificationResult> ReadDeviceIdentificationAsync(
        byte unitId,
        ModbusDeviceIdentificationReadCode readCode = ModbusDeviceIdentificationReadCode.Basic,
        byte objectId = 0,
        CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).ReadDeviceIdentificationAsync(readCode, objectId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ModbusResponse> ExecuteCustomAsync(
        byte unitId,
        byte functionCode,
        ReadOnlyMemory<byte> payload = default,
        ModbusRtuResponseReadStrategy? rtuResponseReadStrategy = null,
        CancellationToken cancellationToken = default)
    {
        return CreateUnitClient(unitId).ExecuteCustomAsync(functionCode, payload, rtuResponseReadStrategy, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return default;
        }

        _disposed = true;
        return _transport.DisposeAsync();
    }

    private ModbusClient CreateUnitClient(byte unitId)
    {
        global::YModbus.ThrowHelper.ThrowIfDisposed(_disposed, this);
        return new ModbusClient(unitId, _transport, leaveTransportOpen: true);
    }
}
