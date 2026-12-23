namespace Inventory.Core.Models.Inventory;

public sealed record LogicalDiskData
{
    public required string ComponentKey { get; init; }

    public InventoryValue<string?> DeviceId { get; init; }

    public InventoryValue<string?> VolumeName { get; init; }

    public InventoryValue<string?> VolumeSerialNumber { get; init; }

    public InventoryValue<string?> FileSystem { get; init; }

    public InventoryValue<long?> SizeBytes { get; init; }

    public InventoryValue<long?> FreeSpaceBytes { get; init; }
}