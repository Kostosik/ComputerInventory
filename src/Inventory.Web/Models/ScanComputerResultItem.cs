using Inventory.Core.Enums;
using Inventory.Core.Models;

namespace Inventory.Web.Models;

public sealed record ScanComputerResultItem(
    Guid ComputerId,
    string Hostname,
    string? Fqdn,
    ScanResultStatus Status,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    string? ErrorMessage,
    CategoryResult[] CategoryResults);