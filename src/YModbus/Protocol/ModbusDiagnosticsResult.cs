namespace YModbus.Protocol;

/// <summary>
/// Represents the response returned by Modbus diagnostics function code 08.
/// </summary>
public sealed class ModbusDiagnosticsResult
{
    /// <summary>
    /// Initializes a diagnostics response result.
    /// </summary>
    /// <param name="subFunction">The diagnostics sub-function echoed by the remote unit.</param>
    /// <param name="data">The diagnostics data words returned by the remote unit.</param>
    public ModbusDiagnosticsResult(ModbusDiagnosticSubFunction subFunction, ushort[] data)
    {
        SubFunction = subFunction;
        Data = data.ToArray();
    }

    /// <summary>
    /// Gets the diagnostics sub-function echoed by the remote unit.
    /// </summary>
    public ModbusDiagnosticSubFunction SubFunction { get; }

    /// <summary>
    /// Gets a copy of the diagnostics data words returned by the remote unit.
    /// </summary>
    public ushort[] Data { get; }
}
