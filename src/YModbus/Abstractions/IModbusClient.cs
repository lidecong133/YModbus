using YModbus.Protocol;

namespace YModbus.Abstractions;

/// <summary>
/// Defines high-level Modbus client operations for a single unit id.
/// </summary>
public interface IModbusClient : IAsyncDisposable
{
    /// <summary>
    /// Gets the Modbus unit id used by this client.
    /// </summary>
    byte UnitId { get; }

    /// <summary>
    /// Reads coil values from function code 01.
    /// </summary>
    /// <param name="startAddress">The zero-based coil address to start reading from.</param>
    /// <param name="quantity">The number of coils to read. The value must be within the Modbus protocol limit.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>An array containing one Boolean value per coil, ordered by increasing address.</returns>
    Task<bool[]> ReadCoilsAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads discrete input values from function code 02.
    /// </summary>
    /// <param name="startAddress">The zero-based discrete input address to start reading from.</param>
    /// <param name="quantity">The number of discrete inputs to read. The value must be within the Modbus protocol limit.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>An array containing one Boolean value per discrete input, ordered by increasing address.</returns>
    Task<bool[]> ReadDiscreteInputsAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads holding register values from function code 03.
    /// </summary>
    /// <param name="startAddress">The zero-based holding register address to start reading from.</param>
    /// <param name="quantity">The number of holding registers to read. The value must be within the Modbus protocol limit.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>An array containing one 16-bit register value per holding register, ordered by increasing address.</returns>
    Task<ushort[]> ReadHoldingRegistersAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads input register values from function code 04.
    /// </summary>
    /// <param name="startAddress">The zero-based input register address to start reading from.</param>
    /// <param name="quantity">The number of input registers to read. The value must be within the Modbus protocol limit.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>An array containing one 16-bit register value per input register, ordered by increasing address.</returns>
    Task<ushort[]> ReadInputRegistersAsync(ushort startAddress, ushort quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes one coil value with function code 05.
    /// </summary>
    /// <param name="address">The zero-based coil address to write.</param>
    /// <param name="value">The coil value to write.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    Task WriteSingleCoilAsync(ushort address, bool value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes one holding register value with function code 06.
    /// </summary>
    /// <param name="address">The zero-based holding register address to write.</param>
    /// <param name="value">The 16-bit register value to write.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    Task WriteSingleRegisterAsync(ushort address, ushort value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes multiple coil values with function code 15.
    /// </summary>
    /// <param name="startAddress">The zero-based coil address to start writing to.</param>
    /// <param name="values">The coil values to write, ordered by increasing address.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    Task WriteMultipleCoilsAsync(ushort startAddress, IReadOnlyList<bool> values, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes multiple holding register values with function code 16.
    /// </summary>
    /// <param name="startAddress">The zero-based holding register address to start writing to.</param>
    /// <param name="values">The 16-bit register values to write, ordered by increasing address.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    Task WriteMultipleRegistersAsync(ushort startAddress, IReadOnlyList<ushort> values, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes function code 08 diagnostics.
    /// </summary>
    /// <param name="subFunction">The diagnostics sub-function to execute.</param>
    /// <param name="data">The diagnostics data words sent with the request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>The diagnostics sub-function and response data returned by the remote unit.</returns>
    Task<ModbusDiagnosticsResult> ExecuteDiagnosticsAsync(
        ModbusDiagnosticSubFunction subFunction,
        IReadOnlyList<ushort> data,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the communication event counter with function code 11.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>The remote unit status and communication event count.</returns>
    Task<ModbusCommunicationEventCounter> GetCommunicationEventCounterAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the server id report with function code 17.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>The server id, run indicator, and additional server-specific data.</returns>
    Task<ModbusServerIdReport> ReportServerIdAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies AND/OR masks to one holding register with function code 22.
    /// </summary>
    /// <param name="address">The zero-based holding register address to modify.</param>
    /// <param name="andMask">The mask applied with a bitwise AND operation.</param>
    /// <param name="orMask">The mask applied with a bitwise OR operation.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    Task MaskWriteRegisterAsync(ushort address, ushort andMask, ushort orMask, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes holding registers and reads holding registers in one function code 23 operation.
    /// </summary>
    /// <param name="readStartAddress">The zero-based holding register address to start reading from.</param>
    /// <param name="readQuantity">The number of holding registers to read.</param>
    /// <param name="writeStartAddress">The zero-based holding register address to start writing to.</param>
    /// <param name="writeValues">The holding register values to write before the read result is returned.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>The holding register values read by the operation, ordered by increasing address.</returns>
    Task<ushort[]> ReadWriteMultipleRegistersAsync(
        ushort readStartAddress,
        ushort readQuantity,
        ushort writeStartAddress,
        IReadOnlyList<ushort> writeValues,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads device identification objects with function code 43 / MEI type 14.
    /// </summary>
    /// <param name="readCode">The device identification category or specific-object mode to request.</param>
    /// <param name="objectId">The first object id to read, or the specific object id when <paramref name="readCode"/> is <see cref="ModbusDeviceIdentificationReadCode.Specific"/>.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>The decoded device identification response.</returns>
    Task<ModbusDeviceIdentificationResult> ReadDeviceIdentificationAsync(
        ModbusDeviceIdentificationReadCode readCode = ModbusDeviceIdentificationReadCode.Basic,
        byte objectId = 0,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a custom or vendor-specific function code for this client's configured unit id.
    /// </summary>
    /// <param name="functionCode">The raw Modbus function code in range 1..127.</param>
    /// <param name="payload">The function-specific request payload, excluding the function code and unit id.</param>
    /// <param name="rtuResponseReadStrategy">Optional RTU response length information for custom function codes.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>The successful response returned by the remote unit.</returns>
    /// <exception cref="ModbusProtocolException">The remote unit returns a Modbus exception response or a malformed response.</exception>
    Task<ModbusResponse> ExecuteCustomAsync(
        byte functionCode,
        ReadOnlyMemory<byte> payload = default,
        ModbusRtuResponseReadStrategy? rtuResponseReadStrategy = null,
        CancellationToken cancellationToken = default);
}
