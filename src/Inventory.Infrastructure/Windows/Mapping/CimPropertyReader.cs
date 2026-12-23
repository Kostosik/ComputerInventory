using Inventory.Core.Models.Inventory;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Mapping;

public static class CimPropertyReader
{
    public static InventoryValue<string?> ReadString(
        CimInstance instance,
        string propertyName)
    {
        if (ReadRaw(instance, propertyName) is not string value)
        {
            return InventoryValue<string?>.Unknown;
        }

        value = value.Trim();

        return string.IsNullOrWhiteSpace(value)
            ? InventoryValue<string?>.Unknown
            : InventoryValue<string?>.Known(value);
    }

    public static InventoryValue<int?> ReadInt32(
        CimInstance instance,
        string propertyName)
    {
        var value = ReadInt64(instance, propertyName);

        if (!value.IsKnown ||
            value.Value is not long number ||
            number < int.MinValue ||
            number > int.MaxValue)
        {
            return InventoryValue<int?>.Unknown;
        }

        return InventoryValue<int?>.Known((int)number);
    }

    public static InventoryValue<long?> ReadInt64(
        CimInstance instance,
        string propertyName)
    {
        var value = ReadRaw(instance, propertyName);

        long? result = value switch
        {
            sbyte number => number,
            byte number => number,
            short number => number,
            ushort number => number,
            int number => number,
            uint number => number,
            long number => number,

            ulong number when number <= long.MaxValue
                => (long)number,

            _ => null
        };

        return result.HasValue
            ? InventoryValue<long?>.Known(result)
            : InventoryValue<long?>.Unknown;
    }

    public static InventoryValue<bool?> ReadBoolean(
        CimInstance instance,
        string propertyName)
    {
        return ReadRaw(instance, propertyName) is bool value
            ? InventoryValue<bool?>.Known(value)
            : InventoryValue<bool?>.Unknown;
    }

    public static InventoryValue<Guid?> ReadGuid(
        CimInstance instance,
        string propertyName)
    {
        var value = ReadString(instance, propertyName);

        if (!value.IsKnown ||
            !Guid.TryParse(value.Value, out var guid) ||
            guid == Guid.Empty)
        {
            return InventoryValue<Guid?>.Unknown;
        }

        return InventoryValue<Guid?>.Known(guid);
    }

    public static InventoryValue<DateTimeOffset?> ReadDateTime(
        CimInstance instance,
        string propertyName)
    {
        var value = ReadRaw(instance, propertyName);

        DateTimeOffset? result = value switch
        {
            DateTimeOffset dateTime
                => dateTime.ToUniversalTime(),

            DateTime dateTime
                when dateTime.Kind != DateTimeKind.Unspecified
                => new DateTimeOffset(dateTime)
                    .ToUniversalTime(),

            _ => null
        };

        return result.HasValue
            ? InventoryValue<DateTimeOffset?>.Known(result)
            : InventoryValue<DateTimeOffset?>.Unknown;
    }

    public static InventoryValue<DateOnly?> ReadDateOnly(
        CimInstance instance,
        string propertyName)
    {
        var value = ReadRaw(instance, propertyName);

        DateOnly? result = value switch
        {
            DateTime dateTime
                => DateOnly.FromDateTime(dateTime),

            DateTimeOffset dateTime
                => DateOnly.FromDateTime(dateTime.DateTime),

            _ => null
        };

        return result.HasValue
            ? InventoryValue<DateOnly?>.Known(result)
            : InventoryValue<DateOnly?>.Unknown;
    }

    public static InventoryValue<T[]?> ReadArray<T>(
        CimInstance instance,
        string propertyName)
    {
        return ReadRaw(instance, propertyName) is T[] values
            ? InventoryValue<T[]?>.Known(values.ToArray())
            : InventoryValue<T[]?>.Unknown;
    }

    public static bool HasProperty(
        CimInstance instance,
        string propertyName)
    {
        return instance.CimInstanceProperties[propertyName]
            is not null;
    }

    private static object? ReadRaw(
        CimInstance instance,
        string propertyName)
    {
        return instance.CimInstanceProperties[propertyName]
            ?.Value;
    }

    public static InventoryValue<string?> ReadNullableString(
    CimInstance instance,
    string propertyName)
    {
        var property =
            instance.CimInstanceProperties[propertyName];

        if (property is null)
        {
            return InventoryValue<string?>.Unknown;
        }

        if (property.Value is null)
        {
            return InventoryValue<string?>.Known(null);
        }

        if (property.Value is not string value)
        {
            return InventoryValue<string?>.Unknown;
        }

        value = value.Trim();

        return InventoryValue<string?>.Known(
            string.IsNullOrWhiteSpace(value)
                ? null
                : value);
    }
}