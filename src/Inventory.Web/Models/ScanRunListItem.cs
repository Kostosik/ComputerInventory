using Inventory.Core.Enums;
using Inventory.Core.Models;

namespace Inventory.Web.Models;

public sealed record ScanRunListItem(
    Guid Id,
    ScanTriggerType TriggerType,
    ScanRunStatus Status,
    ScanScope Scope,
    string? RequestedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancellationRequestedAt,
    int TotalCount,
    int FinishedCount);