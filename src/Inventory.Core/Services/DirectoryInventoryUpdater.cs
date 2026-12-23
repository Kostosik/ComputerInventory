using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Core.Models.Inventory;

namespace Inventory.Core.Services;

public static class DirectoryInventoryUpdater
{
    private const InventoryCategory Category =
        InventoryCategory.ActiveDirectory;

    public static InventoryChange? Update(
        Computer computer,
        DiscoveredComputer discovered,
        InventoryChangeContext context,
        bool completeDiscovery)
    {
        if (computer.Id != context.ComputerId ||
            computer.AdObjectGuid != discovered.ObjectGuid)
        {
            throw new InvalidOperationException(
                "Directory result belongs to another computer.");
        }

        var status = completeDiscovery
            ? CategoryStatus.Success
            : CategoryStatus.Partial;

        var oldValues = CaptureValues(computer);

        computer.Hostname = discovered.Name;

        computer.Fqdn = discovered.DnsHostName;

        computer.LastDiscoveredAt = context.DetectedAt;

        computer.DirectoryStatus = discovered.IsEnabled
            ? DirectoryStatus.Active
            : DirectoryStatus.Disabled;

        var info = computer.DirectoryInfo ??=
            new ComputerDirectoryInfo
            {
                ComputerId = computer.Id,
                Computer = computer,
                DistinguishedName =
                    discovered.DistinguishedName
            };

        info.DistinguishedName =
            discovered.DistinguishedName;

        info.SamAccountName =
            discovered.SamAccountName;

        info.Description =
            discovered.Description;

        info.UserAccountControl =
            discovered.UserAccountControl;

        info.OperatingSystem =
            discovered.OperatingSystem;

        info.OperatingSystemVersion =
            discovered.OperatingSystemVersion;

        info.CreatedAt =
            discovered.CreatedAt;

        info.ChangedAt =
            discovered.ChangedAt;

        info.LastLogonTimestamp =
            discovered.LastLogonTimestamp;

        var change = DetectChange(
            computer,
            context,
            status,
            oldValues);

        InventoryUpdatePolicy.EstablishBaseline(
            computer,
            Category,
            status);

        return change;
    }

    public static InventoryChange? MarkMissing(
        Computer computer,
        InventoryChangeContext context)
    {
        if (computer.Id != context.ComputerId)
        {
            throw new InvalidOperationException(
                "Directory context belongs to another computer.");
        }

        if (computer.DirectoryStatus ==
            DirectoryStatus.Missing)
        {
            return null;
        }

        var oldValues = CaptureValues(computer);

        computer.DirectoryStatus =
            DirectoryStatus.Missing;

        return DetectChange(
            computer,
            context,
            CategoryStatus.Success,
            oldValues);
    }

    private static InventoryChange? DetectChange(
        Computer computer,
        InventoryChangeContext context,
        CategoryStatus status,
        IReadOnlyDictionary<string, object?> oldValues)
    {
        if (!InventoryUpdatePolicy.CanRecordHistory(
                computer,
                Category,
                status))
        {
            return null;
        }

        return InventoryChangeDetector.DetectModified(
            context,
            Category,
            componentKey: null,
            componentName: computer.Hostname,
            oldValues,
            CaptureValues(computer));
    }

    private static Dictionary<string, object?> CaptureValues(
        Computer computer)
    {
        var info = computer.DirectoryInfo;

        return new()
        {
            [nameof(computer.Hostname)] =
                computer.Hostname,

            [nameof(computer.Fqdn)] =
                computer.Fqdn,

            [nameof(computer.DirectoryStatus)] =
                computer.DirectoryStatus.ToString(),

            [nameof(ComputerDirectoryInfo.DistinguishedName)] =
                info?.DistinguishedName,

            [nameof(ComputerDirectoryInfo.SamAccountName)] =
                info?.SamAccountName,

            [nameof(ComputerDirectoryInfo.Description)] =
                info?.Description,

            [nameof(ComputerDirectoryInfo.UserAccountControl)] =
                info?.UserAccountControl,

            [nameof(ComputerDirectoryInfo.OperatingSystem)] =
                info?.OperatingSystem,

            [nameof(ComputerDirectoryInfo.OperatingSystemVersion)] =
                info?.OperatingSystemVersion,

            [nameof(ComputerDirectoryInfo.CreatedAt)] =
                info?.CreatedAt
        };
    }
}