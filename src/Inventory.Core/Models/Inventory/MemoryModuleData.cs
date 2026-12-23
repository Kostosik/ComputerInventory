namespace Inventory.Core.Models.Inventory;

public sealed record MemoryModuleData
{
    public required string ComponentKey { get; init; }

    public InventoryValue<string?> Manufacturer { get; init; }

    public InventoryValue<string?> PartNumber { get; init; }

    public InventoryValue<string?> SerialNumber { get; init; }

    public InventoryValue<long?> CapacityBytes { get; init; }

    public InventoryValue<int?> Speed { get; init; }

    public InventoryValue<int?> ConfiguredSpeed { get; init; }

    public InventoryValue<int?> MemoryType { get; init; }

    public InventoryValue<int?> FormFactor { get; init; }

    public InventoryValue<string?> DeviceLocator { get; init; }

    public InventoryValue<string?> BankLabel { get; init; }
}