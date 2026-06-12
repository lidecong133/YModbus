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
    public static ModbusClient CreateRtu(byte slaveId, SerialPort serialPort, ModbusRetryOptions? retryOptions = null, bool leaveOpen = false)
    {
        return ModbusClientFactory.CreateRtu(slaveId, new SerialPortChannel(serialPort, leaveOpen), retryOptions);
    }

    /// <summary>
    /// Creates a multi-unit RTU client over an existing serial port.
    /// </summary>
    public static ModbusMultiUnitClient CreateRtuMultiUnit(SerialPort serialPort, ModbusRetryOptions? retryOptions = null, bool leaveOpen = false)
    {
        return ModbusClientFactory.CreateRtuMultiUnit(new SerialPortChannel(serialPort, leaveOpen), retryOptions);
    }

    /// <summary>
    /// Creates an ASCII client over an existing serial port.
    /// </summary>
    public static ModbusClient CreateAscii(byte slaveId, SerialPort serialPort, ModbusRetryOptions? retryOptions = null, bool leaveOpen = false)
    {
        return ModbusClientFactory.CreateAscii(slaveId, new SerialPortChannel(serialPort, leaveOpen), retryOptions);
    }

    /// <summary>
    /// Creates a multi-unit ASCII client over an existing serial port.
    /// </summary>
    public static ModbusMultiUnitClient CreateAsciiMultiUnit(SerialPort serialPort, ModbusRetryOptions? retryOptions = null, bool leaveOpen = false)
    {
        return ModbusClientFactory.CreateAsciiMultiUnit(new SerialPortChannel(serialPort, leaveOpen), retryOptions);
    }
}
