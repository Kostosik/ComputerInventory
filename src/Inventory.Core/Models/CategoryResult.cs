using Inventory.Core.Enums;

namespace Inventory.Core.Models;

public sealed record CategoryResult
{
    public required InventoryCategory Category { get; init; }

    public required CategoryStatus Status { get; init; }

    public int? Count { get; init; }

    public string? ErrorMessage { get; init; }

    public DateTimeOffset? ObservedAt { get; init; }
}