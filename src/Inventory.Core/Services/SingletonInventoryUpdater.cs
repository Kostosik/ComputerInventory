using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models.Inventory;

using static Inventory.Core.Services.InventoryValueUpdater;

namespace Inventory.Core.Services;

public static class SingletonInventoryUpdater
{
    private static T? GetData<T>(
    CollectedCategory<T>? collected,
    InventoryCategory category)
    where T : class
    {
        if (collected is null)
        {
            return null;
        }

        if (collected.Result.Category != category)
        {
            throw new InvalidOperationException(
                $"Unexpected inventory category: " +
                $"{collected.Result.Category}.");
        }

        if (!InventoryUpdatePolicy.CanUpdate(
                collected.Result.Status))
        {
            return null;
        }

        if (collected.Items.Count != 1)
        {
            throw new InvalidOperationException(
                $"Category {category} must contain " +
                "exactly one item.");
        }

        return collected.Items[0];
    }

    private static void CompleteCategory(
    Computer computer,
    InventoryChangeContext context,
    InventoryCategory category,
    CategoryStatus status,
    string? componentName,
    IReadOnlyDictionary<string, object?>? oldValues,
    IReadOnlyDictionary<string, object?> newValues,
    ICollection<InventoryChange> changes)
    {
        if (InventoryUpdatePolicy.CanRecordHistory(
                computer,
                category,
                status))
        {
            var change = oldValues is null
                ? InventoryChangeDetector.DetectAdded(
                    context,
                    category,
                    componentKey: null,
                    componentName,
                    newValues)
                : InventoryChangeDetector.DetectModified(
                    context,
                    category,
                    componentKey: null,
                    componentName,
                    oldValues,
                    newValues);

            if (change is not null)
            {
                changes.Add(change);
            }
        }

        InventoryUpdatePolicy.EstablishBaseline(
            computer,
            category,
            status);
    }

    public static void UpdateComputer(
    Computer computer,
    CollectedCategory<ComputerData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        const InventoryCategory category =
            InventoryCategory.Computer;

        var data = GetData(collected, category);

        if (data is null)
        {
            return;
        }

        var oldValues = CaptureComputer(computer);

        computer.Domain =
            Resolve(computer.Domain, data.Domain);

        computer.Manufacturer =
            Resolve(computer.Manufacturer, data.Manufacturer);

        computer.Model =
            Resolve(computer.Model, data.Model);

        computer.SerialNumber =
            Resolve(computer.SerialNumber, data.SerialNumber);

        computer.HardwareUuid =
            Resolve(computer.HardwareUuid, data.HardwareUuid);

        computer.SystemType =
            Resolve(computer.SystemType, data.SystemType);

        computer.ChassisTypes =
            Resolve(computer.ChassisTypes, data.ChassisTypes);

        CompleteCategory(
            computer,
            context,
            category,
            collected!.Result.Status,
            computer.Hostname,
            oldValues,
            CaptureComputer(computer),
            changes);
    }

    private static Dictionary<string, object?> CaptureComputer(
    Computer computer)
    {
        return new()
        {
            [nameof(computer.Domain)] =
                computer.Domain,

            [nameof(computer.Manufacturer)] =
                computer.Manufacturer,

            [nameof(computer.Model)] =
                computer.Model,

            [nameof(computer.SerialNumber)] =
                computer.SerialNumber,

            [nameof(computer.HardwareUuid)] =
                computer.HardwareUuid,

            [nameof(computer.SystemType)] =
                computer.SystemType,

            [nameof(computer.ChassisTypes)] =
                computer.ChassisTypes
        };
    }

    public static void UpdateCurrentUser(
    Computer computer,
    CollectedCategory<CurrentUserData>? collected)
    {
        const InventoryCategory category =
            InventoryCategory.CurrentUser;

        var data = GetData(collected, category);

        if (data is null || !data.UserName.IsKnown)
        {
            return;
        }

        computer.CurrentUser = data.UserName.Value;

        computer.CurrentUserObservedAt =
            collected!.Result.ObservedAt;

        InventoryUpdatePolicy.EstablishBaseline(
            computer,
            category,
            collected.Result.Status);
    }

    public static void UpdateMotherboard(
    Computer computer,
    CollectedCategory<MotherboardData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        const InventoryCategory category =
            InventoryCategory.Motherboard;

        var data = GetData(collected, category);

        if (data is null)
        {
            return;
        }

        var oldValues = computer.Motherboard is { } existing
            ? CaptureMotherboard(existing)
            : null;

        var entity = computer.Motherboard ??= new Motherboard
        {
            ComputerId = computer.Id,
            Computer = computer
        };

        entity.Manufacturer =
            Resolve(entity.Manufacturer, data.Manufacturer);

        entity.Product =
            Resolve(entity.Product, data.Product);

        entity.SerialNumber =
            Resolve(entity.SerialNumber, data.SerialNumber);

        entity.Version =
            Resolve(entity.Version, data.Version);

        CompleteCategory(
            computer,
            context,
            category,
            collected!.Result.Status,
            entity.Product ?? "Motherboard",
            oldValues,
            CaptureMotherboard(entity),
            changes);
    }

    private static Dictionary<string, object?> CaptureMotherboard(
    Motherboard entity)
    {
        return new()
        {
            [nameof(entity.Manufacturer)] =
                entity.Manufacturer,

            [nameof(entity.Product)] =
                entity.Product,

            [nameof(entity.SerialNumber)] =
                entity.SerialNumber,

            [nameof(entity.Version)] =
                entity.Version
        };
    }

    public static void UpdateBios(
    Computer computer,
    CollectedCategory<BiosData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        const InventoryCategory category =
            InventoryCategory.Bios;

        var data = GetData(collected, category);

        if (data is null)
        {
            return;
        }

        var oldValues = computer.BiosInfo is { } existing
            ? CaptureBios(existing)
            : null;

        var entity = computer.BiosInfo ??= new BiosInfo
        {
            ComputerId = computer.Id,
            Computer = computer
        };

        entity.Manufacturer =
            Resolve(entity.Manufacturer, data.Manufacturer);

        entity.SmbiosBiosVersion =
            Resolve(
                entity.SmbiosBiosVersion,
                data.SmbiosBiosVersion);

        entity.ReleaseDate =
            Resolve(entity.ReleaseDate, data.ReleaseDate);

        entity.SerialNumber =
            Resolve(entity.SerialNumber, data.SerialNumber);

        entity.SmbiosMajorVersion =
            Resolve(
                entity.SmbiosMajorVersion,
                data.SmbiosMajorVersion);

        entity.SmbiosMinorVersion =
            Resolve(
                entity.SmbiosMinorVersion,
                data.SmbiosMinorVersion);

        entity.FirmwareType =
            Resolve(entity.FirmwareType, data.FirmwareType);

        CompleteCategory(
            computer,
            context,
            category,
            collected!.Result.Status,
            "BIOS",
            oldValues,
            CaptureBios(entity),
            changes);
    }

    private static Dictionary<string, object?> CaptureBios(
    BiosInfo entity)
    {
        return new()
        {
            [nameof(entity.Manufacturer)] =
                entity.Manufacturer,

            [nameof(entity.SmbiosBiosVersion)] =
                entity.SmbiosBiosVersion,

            [nameof(entity.ReleaseDate)] =
                entity.ReleaseDate,

            [nameof(entity.SerialNumber)] =
                entity.SerialNumber,

            [nameof(entity.SmbiosMajorVersion)] =
                entity.SmbiosMajorVersion,

            [nameof(entity.SmbiosMinorVersion)] =
                entity.SmbiosMinorVersion,

            [nameof(entity.FirmwareType)] =
                entity.FirmwareType
        };
    }

    public static void UpdateOperatingSystem(
    Computer computer,
    CollectedCategory<OperatingSystemData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        const InventoryCategory category =
            InventoryCategory.OperatingSystem;

        var data = GetData(collected, category);

        if (data is null)
        {
            return;
        }

        var oldValues = computer.OperatingSystem is { } existing
            ? CaptureOperatingSystem(existing)
            : null;

        var entity = computer.OperatingSystem ??=
            new OperatingSystemInfo
            {
                ComputerId = computer.Id,
                Computer = computer
            };

        entity.Caption =
            Resolve(entity.Caption, data.Caption);

        entity.Version =
            Resolve(entity.Version, data.Version);

        entity.BuildNumber =
            Resolve(entity.BuildNumber, data.BuildNumber);

        entity.OperatingSystemSku =
            Resolve(
                entity.OperatingSystemSku,
                data.OperatingSystemSku);

        entity.Architecture =
            Resolve(entity.Architecture, data.Architecture);

        entity.InstallDate =
            Resolve(entity.InstallDate, data.InstallDate);

        entity.LastBootUpTime =
            Resolve(entity.LastBootUpTime, data.LastBootUpTime);

        entity.Language =
            Resolve(entity.Language, data.Language);

        entity.ProductType =
            Resolve(entity.ProductType, data.ProductType);

        entity.DisplayVersion =
            Resolve(entity.DisplayVersion, data.DisplayVersion);

        entity.EditionId =
            Resolve(entity.EditionId, data.EditionId);

        entity.Ubr =
            Resolve(entity.Ubr, data.Ubr);

        CompleteCategory(
            computer,
            context,
            category,
            collected!.Result.Status,
            entity.Caption ?? "Operating system",
            oldValues,
            CaptureOperatingSystem(entity),
            changes);
    }

    private static Dictionary<string, object?>
    CaptureOperatingSystem(OperatingSystemInfo entity)
    {
        return new()
        {
            [nameof(entity.Caption)] =
                entity.Caption,

            [nameof(entity.Version)] =
                entity.Version,

            [nameof(entity.BuildNumber)] =
                entity.BuildNumber,

            [nameof(entity.OperatingSystemSku)] =
                entity.OperatingSystemSku,

            [nameof(entity.Architecture)] =
                entity.Architecture,

            [nameof(entity.InstallDate)] =
                entity.InstallDate,

            [nameof(entity.Language)] =
                entity.Language,

            [nameof(entity.ProductType)] =
                entity.ProductType,

            [nameof(entity.DisplayVersion)] =
                entity.DisplayVersion,

            [nameof(entity.EditionId)] =
                entity.EditionId,

            [nameof(entity.Ubr)] =
                entity.Ubr
        };
    }

    public static void Update(
    Computer computer,
    ComputerInventoryResult result,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        if (computer.Id != result.ComputerId ||
            computer.Id != context.ComputerId)
        {
            throw new InvalidOperationException(
                "Inventory result belongs to another computer.");
        }

        UpdateComputer(
            computer,
            result.Computer,
            context,
            changes);

        UpdateCurrentUser(
            computer,
            result.CurrentUser);

        UpdateMotherboard(
            computer,
            result.Motherboard,
            context,
            changes);

        UpdateBios(
            computer,
            result.Bios,
            context,
            changes);

        UpdateOperatingSystem(
            computer,
            result.OperatingSystem,
            context,
            changes);
    }
}