using System.Text;
using YModbus.Protocol;

namespace YModbus.Slave;

public sealed class ModbusReportServerId
{
    public byte ServerId { get; set; } = 1;

    public bool RunIndicatorOn { get; set; } = true;

    public string AdditionalData { get; set; } = "YModbus.Slave";

    public byte[] ToAdditionalBytes()
    {
        byte[] bytes = Encoding.ASCII.GetBytes(AdditionalData);
        if (bytes.Length > ModbusLimits.MaxPduLength - 4)
        {
            throw new ArgumentOutOfRangeException(nameof(AdditionalData), AdditionalData, "Report Server ID additional data is too long.");
        }

        return bytes;
    }
}
