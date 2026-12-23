namespace Inventory.Core.Models.Inventory;

public sealed record ProcessorData
{
    public required string ComponentKey { get; init; }

    public InventoryValue<string?> Name { get; init; }

    public InventoryValue<string?> Manufacturer { get; init; }

    public InventoryValue<string?> DeviceId { get; init; }

    public InventoryValue<string?> ProcessorId { get; init; }

    public InventoryValue<string?> SocketDesignation { get; init; }

    public InventoryValue<int?> NumberOfCores { get; init; }

    public InventoryValue<int?> NumberOfLogicalProcessors { get; init; }

    public InventoryValue<int?> MaxClockSpeed { get; init; }

    public InventoryValue<int?> DataWidth { get; init; }

    public InventoryValue<int?> Architecture { get; init; }

    public InventoryValue<long?> L2CacheSize { get; init; }

    public InventoryValue<long?> L3CacheSize { get; init; }
}