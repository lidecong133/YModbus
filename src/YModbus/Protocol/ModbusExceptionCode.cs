namespace YModbus.Protocol;

/// <summary>
/// Defines Modbus exception response codes returned by a server or slave device.
/// </summary>
public enum ModbusExceptionCode : byte
{
    /// <summary>The function code is not supported by the remote unit.</summary>
    IllegalFunction = 0x01,
    /// <summary>The requested data address is not valid for the remote unit.</summary>
    IllegalDataAddress = 0x02,
    /// <summary>The request contains a value that is not valid for the addressed item or function.</summary>
    IllegalDataValue = 0x03,
    /// <summary>The remote unit failed while attempting to perform the requested action.</summary>
    ServerDeviceFailure = 0x04,
    /// <summary>The remote unit accepted the request but needs more time to complete it.</summary>
    Acknowledge = 0x05,
    /// <summary>The remote unit is busy and cannot process the request now.</summary>
    ServerDeviceBusy = 0x06,
    /// <summary>The remote unit rejected a programming command.</summary>
    NegativeAcknowledge = 0x07,
    /// <summary>The remote unit detected a memory parity error.</summary>
    MemoryParityError = 0x08,
    /// <summary>A gateway could not allocate or use a path to the target device.</summary>
    GatewayPathUnavailable = 0x0A,
    /// <summary>A gateway could not obtain a response from the target device.</summary>
    GatewayTargetDeviceFailedToRespond = 0x0B
}
