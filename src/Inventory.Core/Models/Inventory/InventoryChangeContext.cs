namespace Inventory.Core.Models.Inventory;

public sealed record InventoryChangeContext(
    Guid ComputerId,
    Guid ScanResultId,
    DateTimeOffset DetectedAt);