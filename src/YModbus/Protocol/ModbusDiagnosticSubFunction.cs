namespace YModbus.Protocol;

/// <summary>
/// Defines standard diagnostics sub-functions for Modbus function code 08.
/// </summary>
public enum ModbusDiagnosticSubFunction : ushort
{
    /// <summary>Returns the request data unchanged.</summary>
    ReturnQueryData = 0x0000,
    /// <summary>Restarts or clears the remote communication option, depending on request data.</summary>
    RestartCommunicationsOption = 0x0001,
    /// <summary>Returns the remote diagnostic register.</summary>
    ReturnDiagnosticRegister = 0x0002,
    /// <summary>Clears counters and the diagnostic register.</summary>
    ClearCountersAndDiagnosticRegister = 0x000A,
    /// <summary>Returns the bus message count.</summary>
    ReturnBusMessageCount = 0x000B,
    /// <summary>Returns the bus communication error count.</summary>
    ReturnBusCommunicationErrorCount = 0x000C,
    /// <summary>Returns the bus exception error count.</summary>
    ReturnBusExceptionErrorCount = 0x000D,
    /// <summary>Returns the server message count.</summary>
    ReturnServerMessageCount = 0x000E,
    /// <summary>Returns the server no-response count.</summary>
    ReturnServerNoResponseCount = 0x000F,
    /// <summary>Returns the server negative-acknowledge count.</summary>
    ReturnServerNegativeAcknowledgeCount = 0x0010,
    /// <summary>Returns the server busy count.</summary>
    ReturnServerBusyCount = 0x0011,
    /// <summary>Returns the bus character overrun count.</summary>
    ReturnBusCharacterOverrunCount = 0x0012,
    /// <summary>Clears the overrun counter and flag.</summary>
    ClearOverrunCounterAndFlag = 0x0014
}
