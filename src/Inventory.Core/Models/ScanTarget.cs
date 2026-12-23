using Inventory.Core.Enums;

namespace Inventory.Core.Models;

public sealed record ScanTarget
{
    public required Guid ScanResultId { get; init; }

    public required Guid ComputerId { get; init; }

    public required string Hostname { get; init; }

    public string? Fqdn { get; init; }

    public required DirectoryStatus DirectoryStatus
    {
        get;
        init;
    }

    public bool CanScan =>
        DirectoryStatus == DirectoryStatus.Active &&
        !string.IsNullOrWhiteSpace(Fqdn);
}