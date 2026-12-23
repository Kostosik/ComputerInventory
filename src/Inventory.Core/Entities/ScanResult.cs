using Inventory.Core.Enums;
using Inventory.Core.Models;

namespace Inventory.Core.Entities;

public sealed class ScanResult
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid ScanRunId { get; init; }

    public required Guid ComputerId { get; init; }

    public ScanResultStatus Status { get; set; } =
        ScanResultStatus.Pending;

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public string? ErrorMessage { get; set; }

    public CategoryResult[] CategoryResults { get; set; } = [];

    public ScanRun ScanRun { get; set; } = null!;

    public Computer Computer { get; set; } = null!;

    public ICollection<InventoryChange> Changes { get; } = [];
}