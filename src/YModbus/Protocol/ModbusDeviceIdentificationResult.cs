using System.Collections.ObjectModel;

namespace YModbus.Protocol;

/// <summary>
/// Represents a decoded response from function code 43 / MEI type 14, Read Device Identification.
/// </summary>
/// <remarks>
/// Device identification objects are keyed by object id. Standard object ids include
/// vendor name, product code, and major/minor revision, while devices may expose
/// additional regular or extended objects.
/// </remarks>
public sealed class ModbusDeviceIdentificationResult
{
    /// <summary>
    /// Initializes a device identification result.
    /// </summary>
    /// <param name="readCode">The read code echoed by the remote unit.</param>
    /// <param name="conformityLevel">The conformity level reported by the remote unit.</param>
    /// <param name="moreFollows">A value indicating whether more objects are available in a follow-up request.</param>
    /// <param name="nextObjectId">The object id to request next when <paramref name="moreFollows"/> is <see langword="true"/>.</param>
    /// <param name="objects">The decoded device identification object values keyed by object id.</param>
    public ModbusDeviceIdentificationResult(
        ModbusDeviceIdentificationReadCode readCode,
        byte conformityLevel,
        bool moreFollows,
        byte nextObjectId,
        IReadOnlyDictionary<byte, string> objects)
    {
        ReadCode = readCode;
        ConformityLevel = conformityLevel;
        MoreFollows = moreFollows;
        NextObjectId = nextObjectId;
        Dictionary<byte, string> copy = new();
        foreach (KeyValuePair<byte, string> pair in objects)
        {
            copy[pair.Key] = pair.Value;
        }

        Objects = new ReadOnlyDictionary<byte, string>(copy);
    }

    /// <summary>
    /// Gets the read code echoed by the remote unit.
    /// </summary>
    public ModbusDeviceIdentificationReadCode ReadCode { get; }

    /// <summary>
    /// Gets the Modbus device identification conformity level reported by the remote unit.
    /// </summary>
    public byte ConformityLevel { get; }

    /// <summary>
    /// Gets a value indicating whether more identification objects are available.
    /// </summary>
    public bool MoreFollows { get; }

    /// <summary>
    /// Gets the next object id to request when <see cref="MoreFollows"/> is <see langword="true"/>.
    /// </summary>
    public byte NextObjectId { get; }

    /// <summary>
    /// Gets the decoded object values keyed by Modbus device identification object id.
    /// </summary>
    public IReadOnlyDictionary<byte, string> Objects { get; }
}
