namespace Inventory.Core.Models.Inventory;

public sealed record ComputerData
{
    public InventoryValue<string?> Hostname { get; init; }

    public InventoryValue<string?> Domain { get; init; }

    public InventoryValue<string?> Manufacturer { get; init; }

    public InventoryValue<string?> Model { get; init; }

    public InventoryValue<string?> SerialNumber { get; init; }

    public InventoryValue<Guid?> HardwareUuid { get; init; }

    public InventoryValue<string?> SystemType { get; init; }

    public InventoryValue<int[]?> ChassisTypes { get; init; }
}