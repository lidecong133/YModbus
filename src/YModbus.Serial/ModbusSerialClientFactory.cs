using System.IO.Ports;
using YModbus.Clients;
using YModbus.Transports;

namespace YModbus.Serial;

/// <summary>
/// Provides convenient factory methods for SerialPort-backed Modbus clients.
/// </summary>
public static class ModbusSerialClientFactory
{
    /// <summary>
    /// Creates an RTU client over an existing serial port.
    /// </summary>
    public static ModbusClient CreateRtu(byte unitId, SerialPort serialPort, ModbusRetryOptions? retryOptions = null, bool leaveOpen = false)
    {
        return ModbusClientFactory.CreateRtu(unitId, new SerialPortChannel(serialPort, leaveOpen), retryOptions);
    }

    /// <summary>
    /// Creates an ASCII client over an existing serial port.
    /// </summary>
    public static ModbusClient CreateAscii(byte unitId, SerialPort serialPort, ModbusRetryOptions? retryOptions = null, bool leaveOpen = false)
    {
        return ModbusClientFactory.CreateAscii(unitId, new SerialPortChannel(serialPort, leaveOpen), retryOptions);
    }
}
