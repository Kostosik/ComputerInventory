namespace Inventory.Core.Models.Inventory;

public sealed record MotherboardData
{
    public InventoryValue<string?> Manufacturer { get; init; }

    public InventoryValue<string?> Product { get; init; }

    public InventoryValue<string?> SerialNumber { get; init; }

    public InventoryValue<string?> Version { get; init; }
}