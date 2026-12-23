namespace Inventory.Core.Models.Inventory;

public sealed record InstalledApplicationData
{
    public required string ComponentKey { get; init; }

    public required string Name { get; init; }

    public InventoryValue<string?> Version { get; init; }

    public InventoryValue<string?> Publisher { get; init; }

    public InventoryValue<DateOnly?> InstallDate { get; init; }

    public InventoryValue<long?> EstimatedSizeBytes { get; init; }

    public InventoryValue<string?> InstallLocation { get; init; }

    public required string InstallScope { get; init; }

    public required string Source { get; init; }

    public InventoryValue<string?> UserSid { get; init; }

    public InventoryValue<bool?> IsSystemComponent { get; init; }

    public InventoryValue<string?> ReleaseType { get; init; }
}