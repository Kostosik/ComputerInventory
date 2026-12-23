namespace Inventory.Core.Models.Inventory;

public sealed record BiosData
{
    public InventoryValue<string?> Manufacturer { get; init; }

    public InventoryValue<string?> SmbiosBiosVersion { get; init; }

    public InventoryValue<DateOnly?> ReleaseDate { get; init; }

    public InventoryValue<string?> SerialNumber { get; init; }

    public InventoryValue<int?> SmbiosMajorVersion { get; init; }

    public InventoryValue<int?> SmbiosMinorVersion { get; init; }

    public InventoryValue<int?> FirmwareType { get; init; }
}