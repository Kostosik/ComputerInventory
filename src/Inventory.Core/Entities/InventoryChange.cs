using System.Text.Json;
using Inventory.Core.Enums;

namespace Inventory.Core.Entities;

public sealed class InventoryChange
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid ComputerId { get; init; }

    public required Guid ScanResultId { get; init; }

    public required DateTimeOffset DetectedAt { get; init; }

    public required InventoryCategory Category { get; init; }

    public string? ComponentKey { get; init; }

    public string? ComponentName { get; init; }

    public required InventoryChangeType ChangeType { get; init; }

    public JsonElement? OldValues { get; init; }

    public JsonElement? NewValues { get; init; }

    public Computer Computer { get; set; } = null!;

    public ScanResult ScanResult { get; set; } = null!;
}