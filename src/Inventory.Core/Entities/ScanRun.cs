using Inventory.Core.Enums;
using Inventory.Core.Models;

namespace Inventory.Core.Entities;

public sealed class ScanRun
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required ScanTriggerType TriggerType { get; init; }

    public ScanRunStatus Status { get; set; } =
        ScanRunStatus.Pending;

    public DateTimeOffset CreatedAt { get; init; } =
        DateTimeOffset.UtcNow;

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public DateTimeOffset? CancellationRequestedAt { get; set; }

    public string? RequestedBy { get; init; }

    public required ScanScope Scope { get; init; }

    public string? ErrorMessage { get; set; }

    public ICollection<ScanResult> Results { get; } = [];
}