using Inventory.Core.Enums;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class LogicalDiskCollector(
    WindowsInventoryCollector collector)
{
    private const string CimNamespace = @"root\cimv2";

    public CollectedCategory<LogicalDiskData> Collect(
        CimSession session,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        return collector.CollectMany(
            session,
            InventoryCategory.LogicalDisk,
            CimNamespace,
            """
            SELECT DeviceID, VolumeName,
                   VolumeSerialNumber, FileSystem,
                   Size, FreeSpace
            FROM Win32_LogicalDisk
            WHERE DriveType = 3
            """,
            timeout,
            MapLogicalDisk,
            x => x.ComponentKey,
            allowEmpty: true,
            cancellationToken: cancellationToken);
    }

    private static LogicalDiskData? MapLogicalDisk(
        CimInstance instance)
    {
        var deviceId = CimPropertyReader.ReadString(
            instance, "DeviceID");

        if (!deviceId.IsKnown ||
            string.IsNullOrWhiteSpace(deviceId.Value))
        {
            return null;
        }

        var size = CimPropertyReader.ReadInt64(
            instance, "Size");

        var freeSpace = CimPropertyReader.ReadInt64(
            instance, "FreeSpace");

        if (size.Value is <= 0)
        {
            size = InventoryValue<long?>.Unknown;
        }

        if (freeSpace.Value is < 0)
        {
            freeSpace = InventoryValue<long?>.Unknown;
        }

        if (size.IsKnown &&
            freeSpace.IsKnown &&
            size.Value is long total &&
            freeSpace.Value is long free &&
            free > total)
        {
            freeSpace = InventoryValue<long?>.Unknown;
        }

        return new LogicalDiskData
        {
            ComponentKey =
                deviceId.Value.ToUpperInvariant(),

            DeviceId = deviceId,

            VolumeName =
                CimPropertyReader.ReadNullableString(
                    instance, "VolumeName"),

            VolumeSerialNumber =
                CimPropertyReader.ReadString(
                    instance, "VolumeSerialNumber"),

            FileSystem = CimPropertyReader.ReadString(
                instance, "FileSystem"),

            SizeBytes = size,

            FreeSpaceBytes = freeSpace
        };
    }
}