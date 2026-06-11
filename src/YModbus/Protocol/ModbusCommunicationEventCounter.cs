namespace YModbus.Protocol;

/// <summary>
/// Represents the response returned by function code 11, Get Communication Event Counter.
/// </summary>
public sealed class ModbusCommunicationEventCounter
{
    /// <summary>
    /// Initializes a communication event counter result.
    /// </summary>
    /// <param name="status">The remote unit status word.</param>
    /// <param name="eventCount">The communication event count reported by the remote unit.</param>
    public ModbusCommunicationEventCounter(ushort status, ushort eventCount)
    {
        Status = status;
        EventCount = eventCount;
    }

    /// <summary>
    /// Gets the status word returned by the remote unit.
    /// </summary>
    public ushort Status { get; }

    /// <summary>
    /// Gets the number of communication events counted by the remote unit.
    /// </summary>
    public ushort EventCount { get; }

    /// <summary>
    /// Gets a value indicating whether the remote unit reported a nonzero status word.
    /// </summary>
    public bool IsBusy => Status != 0;
}
