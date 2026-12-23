using Inventory.Core.Enums;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class MonitorCollector(
    WindowsInventoryCollector collector)
{
    private const string MonitorNamespace = @"root\wmi";

    public CollectedCategory<MonitorData> Collect(
        CimSession session,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var identity = collector.CollectMany(
            session,
            InventoryCategory.Monitor,
            MonitorNamespace,
            """
            SELECT InstanceName, Active,
                   ManufacturerName, UserFriendlyName,
                   ProductCodeID, SerialNumberID,
                   YearOfManufacture, WeekOfManufacture
            FROM WmiMonitorID
            """,
            timeout,
            MapIdentity,
            x => x.ComponentKey,
            allowEmpty: true,
            cancellationToken: cancellationToken);

        if (identity.Items.Count == 0)
        {
            return identity;
        }

        var dimensions = collector.CollectMany(
            session,
            InventoryCategory.Monitor,
            MonitorNamespace,
            """
            SELECT InstanceName,
                   MaxHorizontalImageSize,
                   MaxVerticalImageSize
            FROM WmiMonitorBasicDisplayParams
            """,
            timeout,
            MapDimensions,
            x => x.ComponentKey,
            allowEmpty: true,
            cancellationToken: cancellationToken);

        var connections = collector.CollectMany(
            session,
            InventoryCategory.Monitor,
            MonitorNamespace,
            """
            SELECT InstanceName,
                   VideoOutputTechnology
            FROM WmiMonitorConnectionParams
            """,
            timeout,
            MapConnection,
            x => x.ComponentKey,
            allowEmpty: true,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        var dimensionsByKey = dimensions.Items
            .ToDictionary(
                x => x.ComponentKey,
                StringComparer.OrdinalIgnoreCase);

        var connectionsByKey = connections.Items
            .ToDictionary(
                x => x.ComponentKey,
                StringComparer.OrdinalIgnoreCase);

        var monitors = identity.Items
            .Select(monitor =>
            {
                if (dimensionsByKey.TryGetValue(
                        monitor.ComponentKey,
                        out var dimension))
                {
                    monitor = monitor with
                    {
                        Width = dimension.Width,

                        Height = dimension.Height
                    };
                }

                if (connectionsByKey.TryGetValue(
                        monitor.ComponentKey,
                        out var connection))
                {
                    monitor = monitor with
                    {
                        ConnectionType =
                            connection.ConnectionType
                    };
                }

                return monitor;
            })
            .ToArray();

        var errors = new List<string>();

        AddError(errors, "WmiMonitorID", identity);

        AddError(
            errors,
            "WmiMonitorBasicDisplayParams",
            dimensions);

        AddError(
            errors,
            "WmiMonitorConnectionParams",
            connections);

        return new CollectedCategory<MonitorData>
        {
            Result = identity.Result with
            {
                Status = errors.Count == 0
                    ? CategoryStatus.Success
                    : CategoryStatus.Partial,

                Count = monitors.Length,

                ObservedAt = DateTimeOffset.UtcNow,

                ErrorMessage = errors.Count > 0
                    ? string.Join("; ", errors)
                    : null
            },

            Items = monitors
        };
    }

    private static MonitorData? MapIdentity(
        CimInstance instance)
    {
        var instanceName = CimPropertyReader.ReadString(
            instance, "InstanceName");

        var key = CreateComponentKey(instanceName);

        if (key is null)
        {
            return null;
        }

        return new MonitorData
        {
            ComponentKey = key,

            InstanceName = instanceName,

            Active = CimPropertyReader.ReadBoolean(
                instance, "Active"),

            Manufacturer = ReadEdidString(
                instance, "ManufacturerName"),

            FriendlyName = ReadEdidString(
                instance, "UserFriendlyName"),

            ProductCode = ReadEdidString(
                instance, "ProductCodeID"),

            SerialNumber = ReadEdidString(
                instance, "SerialNumberID"),

            YearOfManufacture =
                CimPropertyReader.ReadInt32(
                    instance, "YearOfManufacture"),

            WeekOfManufacture =
                CimPropertyReader.ReadInt32(
                    instance, "WeekOfManufacture")
        };
    }

    private static MonitorDimensions? MapDimensions(
        CimInstance instance)
    {
        var instanceName = CimPropertyReader.ReadString(
            instance, "InstanceName");

        var key = CreateComponentKey(instanceName);

        if (key is null)
        {
            return null;
        }

        return new MonitorDimensions(
            key,
            ReadDimension(
                instance, "MaxHorizontalImageSize"),
            ReadDimension(
                instance, "MaxVerticalImageSize"));
    }

    private static MonitorConnection? MapConnection(
        CimInstance instance)
    {
        var instanceName = CimPropertyReader.ReadString(
            instance, "InstanceName");

        var key = CreateComponentKey(instanceName);

        if (key is null)
        {
            return null;
        }

        return new MonitorConnection(
            key,
            CimPropertyReader.ReadInt64(
                instance, "VideoOutputTechnology"));
    }

    private static string? CreateComponentKey(
        InventoryValue<string?> instanceName)
    {
        if (!instanceName.IsKnown ||
            string.IsNullOrWhiteSpace(instanceName.Value))
        {
            return null;
        }

        return instanceName.Value.ToUpperInvariant();
    }

    private static InventoryValue<string?> ReadEdidString(
        CimInstance instance,
        string propertyName)
    {
        var value = CimPropertyReader.ReadArray<ushort>(
            instance,
            propertyName);

        if (!value.IsKnown)
        {
            return InventoryValue<string?>.Unknown;
        }

        var decoded = MonitorEdidDecoder.DecodeString(
            value.Value);

        return decoded is null
            ? InventoryValue<string?>.Unknown
            : InventoryValue<string?>.Known(decoded);
    }

    private static InventoryValue<int?> ReadDimension(
        CimInstance instance,
        string propertyName)
    {
        var value = CimPropertyReader.ReadInt32(
            instance,
            propertyName);

        return value.IsKnown && value.Value is > 0
            ? value
            : InventoryValue<int?>.Unknown;
    }

    private static void AddError<T>(
        List<string> errors,
        string source,
        CollectedCategory<T> result)
    {
        if (result.Result.Status == CategoryStatus.Success)
        {
            return;
        }

        errors.Add(
            $"{source}: " +
            (result.Result.ErrorMessage ??
             result.Result.Status.ToString()));
    }

    private sealed record MonitorDimensions(
        string ComponentKey,
        InventoryValue<int?> Width,
        InventoryValue<int?> Height);

    private sealed record MonitorConnection(
        string ComponentKey,
        InventoryValue<long?> ConnectionType);
}