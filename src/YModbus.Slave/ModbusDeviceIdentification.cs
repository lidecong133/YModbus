using System.Text;

namespace YModbus.Slave;

public sealed class ModbusDeviceIdentification
{
    public string VendorName { get; set; } = "YModbus";

    public string ProductCode { get; set; } = "YModbus.Slave";

    public string MajorMinorRevision { get; set; } = "1.0";

    public string VendorUrl { get; set; } = "https://example.com/ymodbus";

    public string ProductName { get; set; } = "YModbus TCP Slave";

    public string ModelName { get; set; } = "YModbus Slave Simulator";

    public string UserApplicationName { get; set; } = "YModbus.Slave";

    public IReadOnlyDictionary<byte, byte[]> ToObjectMap()
    {
        Dictionary<byte, byte[]> objects = [];
        Add(objects, 0x00, VendorName);
        Add(objects, 0x01, ProductCode);
        Add(objects, 0x02, MajorMinorRevision);
        Add(objects, 0x03, VendorUrl);
        Add(objects, 0x04, ProductName);
        Add(objects, 0x05, ModelName);
        Add(objects, 0x06, UserApplicationName);
        return objects;
    }

    private static void Add(Dictionary<byte, byte[]> objects, byte id, string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        byte[] bytes = Encoding.ASCII.GetBytes(value);
        if (bytes.Length > byte.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Device identification object value is too long.");
        }

        objects[id] = bytes;
    }
}
