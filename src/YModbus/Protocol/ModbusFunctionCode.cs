namespace YModbus.Protocol;

/// <summary>
/// Defines Modbus function codes supported by the current YModbus client and slave implementation.
/// </summary>
public enum ModbusFunctionCode : byte
{
    /// <summary>Read coils, function code 01.</summary>
    ReadCoils = 0x01,
    /// <summary>Read discrete inputs, function code 02.</summary>
    ReadDiscreteInputs = 0x02,
    /// <summary>Read holding registers, function code 03.</summary>
    ReadHoldingRegisters = 0x03,
    /// <summary>Read input registers, function code 04.</summary>
    ReadInputRegisters = 0x04,
    /// <summary>Write one coil, function code 05.</summary>
    WriteSingleCoil = 0x05,
    /// <summary>Write one holding register, function code 06.</summary>
    WriteSingleRegister = 0x06,
    /// <summary>Diagnostics, function code 08.</summary>
    Diagnostics = 0x08,
    /// <summary>Get communication event counter, function code 11.</summary>
    GetCommunicationEventCounter = 0x0B,
    /// <summary>Write multiple coils, function code 15.</summary>
    WriteMultipleCoils = 0x0F,
    /// <summary>Write multiple holding registers, function code 16.</summary>
    WriteMultipleRegisters = 0x10,
    /// <summary>Report server id, function code 17.</summary>
    ReportServerId = 0x11,
    /// <summary>Mask write one holding register, function code 22.</summary>
    MaskWriteRegister = 0x16,
    /// <summary>Read and write multiple holding registers, function code 23.</summary>
    ReadWriteMultipleRegisters = 0x17,
    /// <summary>Read device identification, function code 43 with MEI type 14.</summary>
    ReadDeviceIdentification = 0x2B
}
