using Inventory.Core.Enums;

namespace Inventory.Web.Models;

public sealed record ComputerListItem(
    Guid Id,
    string Hostname,
    string? Fqdn,
    string? Manufacturer,
    string? Model,
    string? SerialNumber,
    string? CurrentUser,
    DirectoryStatus DirectoryStatus,
    ScanResultStatus? LastScanStatus,
    DateTimeOffset? LastScanAt);