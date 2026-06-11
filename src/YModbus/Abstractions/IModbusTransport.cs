using YModbus.Protocol;

namespace YModbus.Abstractions;

/// <summary>
/// Sends Modbus request messages over a concrete frame transport.
/// </summary>
public interface IModbusTransport : IAsyncDisposable
{
    /// <summary>
    /// Sends a Modbus request and waits for the corresponding response.
    /// </summary>
    /// <param name="request">The request to encode and send.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous send operation.</param>
    /// <returns>The decoded Modbus response returned by the remote endpoint.</returns>
    /// <exception cref="ModbusProtocolException">The remote response is a Modbus exception response or violates protocol rules.</exception>
    /// <exception cref="ModbusTransportException">The underlying channel closes or does not provide the expected bytes.</exception>
    ValueTask<ModbusResponse> SendAsync(ModbusRequest request, CancellationToken cancellationToken = default);
}
