namespace Inventory.Core.Models.Inventory;

public sealed record VideoAdapterData
{
    public required string ComponentKey { get; init; }

    public InventoryValue<string?> Name { get; init; }

    public InventoryValue<string?> AdapterCompatibility { get; init; }

    public InventoryValue<string?> VideoProcessor { get; init; }

    public InventoryValue<string?> PnpDeviceId { get; init; }

    public InventoryValue<string?> DriverVersion { get; init; }

    public InventoryValue<DateOnly?> DriverDate { get; init; }

    public InventoryValue<long?> AdapterRamBytes { get; init; }
}