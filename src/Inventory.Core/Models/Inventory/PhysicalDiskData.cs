namespace Inventory.Core.Models.Inventory;

public sealed record PhysicalDiskData
{
    public required string ComponentKey { get; init; }

    public InventoryValue<string?> FriendlyName { get; init; }

    public InventoryValue<string?> Manufacturer { get; init; }

    public InventoryValue<string?> Model { get; init; }

    public InventoryValue<string?> SerialNumber { get; init; }

    public InventoryValue<string?> UniqueId { get; init; }

    public InventoryValue<long?> SizeBytes { get; init; }

    public InventoryValue<int?> MediaType { get; init; }

    public InventoryValue<int?> BusType { get; init; }

    public InventoryValue<string?> FirmwareVersion { get; init; }
}