namespace Inventory.Core.Models;

public sealed record DirectoryDiscoveryResult
{
    public required string SearchBaseDn { get; init; }

    public required DateTimeOffset ObservedAt { get; init; }

    public required IReadOnlyList<DiscoveredComputer>
        Computers
    { get; init; }
}