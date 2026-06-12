using YModbus.Protocol;

namespace YModbus.Abstractions;

/// <summary>
/// Defines high-level Modbus multi-unit client operations that accept the target unit id per call.
/// </summary>
public interface IModbusMultiUnitClient : IAsyncDisposable
{
    /// <summary>
    /// Reads coil values from function code 01.
    /// </summary>
    Task<bool[]> ReadCoilsAsync(byte unitId, ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads discrete input values from function code 02.
    /// </summary>
    Task<bool[]> ReadDiscreteInputsAsync(byte unitId, ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads holding register values from function code 03.
    /// </summary>
    Task<ushort[]> ReadHoldingRegistersAsync(byte unitId, ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads input register values from function code 04.
    /// </summary>
    Task<ushort[]> ReadInputRegistersAsync(byte unitId, ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes one coil value with function code 05.
    /// </summary>
    Task WriteSingleCoilAsync(byte unitId, ushort address, bool value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes one holding register value with function code 06.
    /// </summary>
    Task WriteSingleRegisterAsync(byte unitId, ushort address, ushort value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes multiple coil values with function code 15.
    /// </summary>
    Task WriteMultipleCoilsAsync(byte unitId, ushort startAddress, IReadOnlyList<bool> values, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes multiple holding register values with function code 16.
    /// </summary>
    Task WriteMultipleRegistersAsync(byte unitId, ushort startAddress, IReadOnlyList<ushort> values, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes function code 08 diagnostics.
    /// </summary>
    Task<ModbusDiagnosticsResult> ExecuteDiagnosticsAsync(
        byte unitId,
        ModbusDiagnosticSubFunction subFunction,
        IReadOnlyList<ushort> data,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the communication event counter with function code 11.
    /// </summary>
    Task<ModbusCommunicationEventCounter> GetCommunicationEventCounterAsync(byte unitId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the server id report with function code 17.
    /// </summary>
    Task<ModbusServerIdReport> ReportServerIdAsync(byte unitId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies AND/OR masks to one holding register with function code 22.
    /// </summary>
    Task MaskWriteRegisterAsync(byte unitId, ushort address, ushort andMask, ushort orMask, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes holding registers and reads holding registers in one function code 23 operation.
    /// </summary>
    Task<ushort[]> ReadWriteMultipleRegistersAsync(
        byte unitId,
        ushort readStartAddress,
        ushort readQuantity,
        ushort writeStartAddress,
        IReadOnlyList<ushort> writeValues,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads device identification objects with function code 43 / MEI type 14.
    /// </summary>
    Task<ModbusDeviceIdentificationResult> ReadDeviceIdentificationAsync(
        byte unitId,
        ModbusDeviceIdentificationReadCode readCode = ModbusDeviceIdentificationReadCode.Basic,
        byte objectId = 0,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a custom or vendor-specific function code for the specified unit id.
    /// </summary>
    Task<ModbusResponse> ExecuteCustomAsync(
        byte unitId,
        byte functionCode,
        ReadOnlyMemory<byte> payload = default,
        ModbusRtuResponseReadStrategy? rtuResponseReadStrategy = null,
        CancellationToken cancellationToken = default);
}
