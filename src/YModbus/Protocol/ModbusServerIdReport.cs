using System.Text;

namespace YModbus.Protocol;

/// <summary>
/// Represents the response returned by function code 17, Report Server ID.
/// </summary>
public sealed class ModbusServerIdReport
{
    /// <summary>
    /// Initializes a server id report.
    /// </summary>
    /// <param name="serverId">The server id byte returned by the remote unit.</param>
    /// <param name="runIndicatorOn">A value indicating whether the remote unit reports its run indicator as on.</param>
    /// <param name="additionalData">Additional server-specific bytes returned after the run indicator.</param>
    public ModbusServerIdReport(byte serverId, bool runIndicatorOn, byte[] additionalData)
    {
        ServerId = serverId;
        RunIndicatorOn = runIndicatorOn;
        AdditionalData = additionalData.ToArray();
    }

    /// <summary>
    /// Gets the server id byte returned by the remote unit.
    /// </summary>
    public byte ServerId { get; }

    /// <summary>
    /// Gets a value indicating whether the remote unit reports its run indicator as on.
    /// </summary>
    public bool RunIndicatorOn { get; }

    /// <summary>
    /// Gets the additional server-specific bytes included in the report.
    /// </summary>
    public byte[] AdditionalData { get; }

    /// <summary>
    /// Gets <see cref="AdditionalData"/> decoded as ASCII text.
    /// </summary>
    public string AdditionalDataText => Encoding.ASCII.GetString(AdditionalData);
}
