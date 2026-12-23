using Inventory.Core.Enums;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class PhysicalDiskCollector(
    WindowsInventoryCollector collector)
{
    private const string StorageNamespace =
        @"root\Microsoft\Windows\Storage";

    private const string CimNamespace =
        @"root\cimv2";

    public CollectedCategory<PhysicalDiskData> Collect(
        CimSession session,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var primary = collector.CollectMany(
            session,
            InventoryCategory.PhysicalDisk,
            StorageNamespace,
            """
            SELECT DeviceId, FriendlyName,
                   Manufacturer, Model,
                   SerialNumber, UniqueId,
                   Size, MediaType, BusType,
                   FirmwareVersion
            FROM MSFT_PhysicalDisk
            """,
            timeout,
            MapPhysicalDisk,
            x => x.ComponentKey,
            allowEmpty: false,
            cancellationToken: cancellationToken);

        if (primary.Items.Count > 0)
        {
            return primary;
        }

        var secondary = collector.CollectMany(
            session,
            InventoryCategory.PhysicalDisk,
            StorageNamespace,
            """
            SELECT Number, FriendlyName,
                   Manufacturer, Model,
                   SerialNumber, UniqueId,
                   Size, BusType
            FROM MSFT_Disk
            """,
            timeout,
            MapStorageDisk,
            x => x.ComponentKey,
            allowEmpty: false,
            cancellationToken: cancellationToken);

        if (secondary.Items.Count > 0)
        {
            return MarkFallback(
                secondary,
                "MSFT_Disk",
                primary.Result.ErrorMessage);
        }

        var fallback = collector.CollectMany(
            session,
            InventoryCategory.PhysicalDisk,
            CimNamespace,
            """
            SELECT DeviceID, Model,
                   Manufacturer, SerialNumber,
                   FirmwareRevision, Size
            FROM Win32_DiskDrive
            """,
            timeout,
            MapLegacyDisk,
            x => x.ComponentKey,
            allowEmpty: false,
            cancellationToken: cancellationToken);

        return MarkFallback(
            fallback,
            "Win32_DiskDrive",
            primary.Result.ErrorMessage,
            secondary.Result.ErrorMessage);
    }

    private static PhysicalDiskData? MapPhysicalDisk(
        CimInstance instance)
    {
        var uniqueId = CimPropertyReader.ReadString(
            instance, "UniqueId");

        var deviceId = CimPropertyReader.ReadString(
            instance, "DeviceId");

        var key = CreateComponentKey(
            "PHYSICAL",
            uniqueId.Value,
            deviceId.Value);

        if (key is null)
        {
            return null;
        }

        return new PhysicalDiskData
        {
            ComponentKey = key,

            UniqueId = uniqueId,

            FriendlyName = CimPropertyReader.ReadString(
                instance, "FriendlyName"),

            Manufacturer = CimPropertyReader.ReadString(
                instance, "Manufacturer"),

            Model = CimPropertyReader.ReadString(
                instance, "Model"),

            SerialNumber = CimPropertyReader.ReadString(
                instance, "SerialNumber"),

            SizeBytes = ReadSize(instance),

            MediaType = CimPropertyReader.ReadInt32(
                instance, "MediaType"),

            BusType = CimPropertyReader.ReadInt32(
                instance, "BusType"),

            FirmwareVersion = CimPropertyReader.ReadString(
                instance, "FirmwareVersion")
        };
    }

    private static PhysicalDiskData? MapStorageDisk(
        CimInstance instance)
    {
        var uniqueId = CimPropertyReader.ReadString(
            instance, "UniqueId");

        var number = CimPropertyReader.ReadInt32(
            instance, "Number");

        var key = CreateComponentKey(
            "STORAGE",
            uniqueId.Value,
            number.IsKnown
                ? number.Value?.ToString(
                    System.Globalization.CultureInfo.InvariantCulture)
                : null);

        if (key is null)
        {
            return null;
        }

        return new PhysicalDiskData
        {
            ComponentKey = key,

            UniqueId = uniqueId,

            FriendlyName = CimPropertyReader.ReadString(
                instance, "FriendlyName"),

            Manufacturer = CimPropertyReader.ReadString(
                instance, "Manufacturer"),

            Model = CimPropertyReader.ReadString(
                instance, "Model"),

            SerialNumber = CimPropertyReader.ReadString(
                instance, "SerialNumber"),

            SizeBytes = ReadSize(instance),

            BusType = CimPropertyReader.ReadInt32(
                instance, "BusType")
        };
    }

    private static PhysicalDiskData? MapLegacyDisk(
        CimInstance instance)
    {
        var deviceId = CimPropertyReader.ReadString(
            instance, "DeviceID");

        var key = CreateComponentKey(
            "LEGACY",
            null,
            deviceId.Value);

        if (key is null)
        {
            return null;
        }

        var model = CimPropertyReader.ReadString(
            instance, "Model");

        return new PhysicalDiskData
        {
            ComponentKey = key,

            FriendlyName = model,

            Model = model,

            Manufacturer = CimPropertyReader.ReadString(
                instance, "Manufacturer"),

            SerialNumber = CimPropertyReader.ReadString(
                instance, "SerialNumber"),

            SizeBytes = ReadSize(instance),

            FirmwareVersion = CimPropertyReader.ReadString(
                instance, "FirmwareRevision")
        };
    }

    private static string? CreateComponentKey(
        string source,
        string? uniqueId,
        string? deviceId)
    {
        if (!string.IsNullOrWhiteSpace(uniqueId))
        {
            return $"{source}:UID:" +
                   uniqueId.Trim().ToUpperInvariant();
        }

        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            return $"{source}:DEVICE:" +
                   deviceId.Trim().ToUpperInvariant();
        }

        return null;
    }

    private static InventoryValue<long?> ReadSize(
        CimInstance instance)
    {
        var size = CimPropertyReader.ReadInt64(
            instance, "Size");

        return size.IsKnown &&
               size.Value is long bytes &&
               bytes > 0
            ? size
            : InventoryValue<long?>.Unknown;
    }

    private static CollectedCategory<PhysicalDiskData>
        MarkFallback(
            CollectedCategory<PhysicalDiskData> result,
            string source,
            params string?[] previousErrors)
    {
        var errors = new List<string>
        {
            $"Fallback source: {source}."
        };

        errors.AddRange(
            previousErrors.OfType<string>()
                .Where(x => !string.IsNullOrWhiteSpace(x)));

        if (!string.IsNullOrWhiteSpace(
                result.Result.ErrorMessage))
        {
            errors.Add(result.Result.ErrorMessage);
        }

        return result with
        {
            Result = result.Result with
            {
                Status = result.Items.Count > 0
                    ? CategoryStatus.Partial
                    : CategoryStatus.Failed,

                ErrorMessage = string.Join("; ", errors)
            }
        };
    }
}