namespace YModbus.Protocol;

internal static class ModbusGuard
{
    public static void ValidateUnitId(byte unitId)
    {
        if (unitId > ModbusLimits.MaxUnitId)
        {
            throw new ArgumentOutOfRangeException(nameof(unitId), unitId, $"Unit id must be in range 0..{ModbusLimits.MaxUnitId}.");
        }
    }

    public static void ValidateFunctionCode(byte functionCode)
    {
        if (functionCode is 0 or > 0x7F)
        {
            throw new ArgumentOutOfRangeException(nameof(functionCode), functionCode, "Function code must be in range 1..127.");
        }
    }

    public static void ValidateQuantity(int quantity, int maxQuantity, string argumentName)
    {
        if (quantity < 1 || quantity > maxQuantity)
        {
            throw new ArgumentOutOfRangeException(argumentName, quantity, $"Quantity must be in range 1..{maxQuantity}.");
        }
    }

    public static void ValidateAddressRange(ushort startAddress, int quantity, string argumentName)
    {
        if (!ModbusAddressRange.Contains(startAddress, quantity))
        {
            throw new ArgumentOutOfRangeException(argumentName, quantity, $"Address range {startAddress}..{startAddress + (long)quantity - 1} exceeds {ModbusAddressRange.MaxAddress}.");
        }
    }

    public static void ValidateNotNull<T>(T? value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }
    }
}
