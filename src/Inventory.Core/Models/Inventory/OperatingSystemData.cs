namespace Inventory.Core.Models.Inventory;

public sealed record OperatingSystemData
{
    public InventoryValue<string?> Caption { get; init; }

    public InventoryValue<string?> Version { get; init; }

    public InventoryValue<string?> BuildNumber { get; init; }

    public InventoryValue<int?> OperatingSystemSku { get; init; }

    public InventoryValue<string?> Architecture { get; init; }

    public InventoryValue<DateTimeOffset?> InstallDate { get; init; }

    public InventoryValue<DateTimeOffset?> LastBootUpTime { get; init; }

    public InventoryValue<int?> Language { get; init; }

    public InventoryValue<int?> ProductType { get; init; }

    public InventoryValue<string?> DisplayVersion { get; init; }

    public InventoryValue<string?> EditionId { get; init; }

    public InventoryValue<long?> Ubr { get; init; }
}