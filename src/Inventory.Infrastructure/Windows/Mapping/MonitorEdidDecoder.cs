namespace Inventory.Infrastructure.Windows.Mapping;

public static class MonitorEdidDecoder
{
    public static string? DecodeString(ushort[]? values)
    {
        if (values is null || values.Length == 0)
        {
            return null;
        }

        var characters = values
            .TakeWhile(value => value != 0)
            .Select(value => (char)value)
            .ToArray();

        var result = new string(characters).Trim();

        return string.IsNullOrWhiteSpace(result)
            ? null
            : result;
    }
}