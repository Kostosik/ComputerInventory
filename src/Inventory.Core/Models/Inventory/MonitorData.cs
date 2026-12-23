namespace Inventory.Core.Models.Inventory;

public sealed record MonitorData
{
    public required string ComponentKey { get; init; }

    public InventoryValue<string?> Manufacturer { get; init; }

    public InventoryValue<string?> FriendlyName { get; init; }

    public InventoryValue<string?> ProductCode { get; init; }

    public InventoryValue<string?> SerialNumber { get; init; }

    public InventoryValue<int?> YearOfManufacture { get; init; }

    public InventoryValue<int?> WeekOfManufacture { get; init; }

    public InventoryValue<string?> InstanceName { get; init; }

    public InventoryValue<bool?> Active { get; init; }

    public InventoryValue<int?> Width { get; init; }

    public InventoryValue<int?> Height { get; init; }

    public InventoryValue<long?> ConnectionType { get; init; }
}