using System.Text.Json;
using Inventory.Core.Enums;

namespace Inventory.Web.Models;

public sealed record InventoryChangeListItem(
    Guid Id,
    Guid ComputerId,
    string Hostname,
    Guid ScanRunId,
    DateTimeOffset DetectedAt,
    InventoryCategory Category,
    string? ComponentKey,
    string? ComponentName,
    InventoryChangeType ChangeType,
    JsonElement? OldValues,
    JsonElement? NewValues);