namespace YModbus.Abstractions;

/// <summary>
/// Receives diagnostic messages emitted by higher-level YModbus components.
/// </summary>
/// <remarks>
/// The core library does not require a logger. Applications can implement this
/// interface when they want to bridge YModbus diagnostics into their own logging
/// framework, user interface, or test output.
/// </remarks>
public interface IModbusLogger
{
    /// <summary>
    /// Writes a very detailed diagnostic message.
    /// </summary>
    /// <param name="message">The diagnostic message text.</param>
    void Trace(string message);

    /// <summary>
    /// Writes a debugging message useful during development or troubleshooting.
    /// </summary>
    /// <param name="message">The diagnostic message text.</param>
    void Debug(string message);

    /// <summary>
    /// Writes an informational message about normal operation.
    /// </summary>
    /// <param name="message">The diagnostic message text.</param>
    void Information(string message);

    /// <summary>
    /// Writes a warning message for a recoverable or suspicious condition.
    /// </summary>
    /// <param name="message">The diagnostic message text.</param>
    void Warning(string message);

    /// <summary>
    /// Writes an error message and optional exception details.
    /// </summary>
    /// <param name="message">The diagnostic message text.</param>
    /// <param name="exception">The exception associated with the error, or <see langword="null"/> when no exception is available.</param>
    void Error(string message, Exception? exception = null);
}
