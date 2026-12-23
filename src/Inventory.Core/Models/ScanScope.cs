using Inventory.Core.Enums;

namespace Inventory.Core.Models;

public sealed record ScanScope
{
    public required ScanScopeType Type { get; init; }

    public string? SearchBaseDn { get; init; }

    public Guid[] ComputerIds { get; init; } = [];
}