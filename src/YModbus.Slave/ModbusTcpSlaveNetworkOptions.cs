using System.Net;

namespace YModbus.Slave;

/// <summary>
/// Configures the listener used by a multi-unit Modbus TCP slave network.
/// </summary>
public sealed class ModbusTcpSlaveNetworkOptions
{
    /// <summary>
    /// Gets or sets the local address to listen on.
    /// </summary>
    public IPAddress ListenAddress { get; set; } = IPAddress.Loopback;

    /// <summary>
    /// Gets or sets the local TCP port to listen on.
    /// </summary>
    public int Port { get; set; } = 502;
}
