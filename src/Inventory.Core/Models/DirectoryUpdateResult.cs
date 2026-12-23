namespace Inventory.Core.Models;

public sealed record DirectoryUpdateResult
{
    public required int DiscoveredCount { get; init; }

    public required int CreatedCount { get; init; }

    public required int ExistingCount { get; init; }

    public required int ActiveCount { get; init; }

    public required int DisabledCount { get; init; }

    public required int MissingCount { get; init; }
}