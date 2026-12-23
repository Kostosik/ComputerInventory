using System.Text.Json;
using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models.Inventory;

namespace Inventory.Core.Services;

public static class InventoryChangeDetector
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public static InventoryChange DetectAdded(
        InventoryChangeContext context,
        InventoryCategory category,
        string? componentKey,
        string? componentName,
        IReadOnlyDictionary<string, object?> values)
    {
        return CreateChange(
            context,
            category,
            componentKey,
            componentName,
            InventoryChangeType.Added,
            oldValues: null,
            newValues: Serialize(values));
    }

    public static InventoryChange DetectRemoved(
        InventoryChangeContext context,
        InventoryCategory category,
        string? componentKey,
        string? componentName,
        IReadOnlyDictionary<string, object?> values)
    {
        return CreateChange(
            context,
            category,
            componentKey,
            componentName,
            InventoryChangeType.Removed,
            oldValues: Serialize(values),
            newValues: null);
    }

    public static InventoryChange? DetectModified(
        InventoryChangeContext context,
        InventoryCategory category,
        string? componentKey,
        string? componentName,
        IReadOnlyDictionary<string, object?> oldValues,
        IReadOnlyDictionary<string, object?> newValues)
    {
        if (oldValues.Count != newValues.Count ||
            oldValues.Keys.Any(
                key => !newValues.ContainsKey(key)))
        {
            throw new ArgumentException(
                "Compared inventory fields must match.");
        }

        var changedOldValues =
            new Dictionary<string, JsonElement>();

        var changedNewValues =
            new Dictionary<string, JsonElement>();

        foreach (var (key, oldValue) in oldValues)
        {
            var newValue = newValues[key];

            var oldJson = Serialize(oldValue);

            var newJson = Serialize(newValue);

            if (JsonElement.DeepEquals(oldJson, newJson))
            {
                continue;
            }

            changedOldValues.Add(key, oldJson);

            changedNewValues.Add(key, newJson);
        }

        if (changedOldValues.Count == 0)
        {
            return null;
        }

        return CreateChange(
            context,
            category,
            componentKey,
            componentName,
            InventoryChangeType.Modified,
            Serialize(changedOldValues),
            Serialize(changedNewValues));
    }

    private static InventoryChange CreateChange(
        InventoryChangeContext context,
        InventoryCategory category,
        string? componentKey,
        string? componentName,
        InventoryChangeType changeType,
        JsonElement? oldValues,
        JsonElement? newValues)
    {
        return new InventoryChange
        {
            ComputerId = context.ComputerId,

            ScanResultId = context.ScanResultId,

            DetectedAt = context.DetectedAt,

            Category = category,

            ComponentKey = componentKey,

            ComponentName = componentName,

            ChangeType = changeType,

            OldValues = oldValues,

            NewValues = newValues
        };
    }

    private static JsonElement Serialize<T>(T value)
    {
        return JsonSerializer.SerializeToElement(
            value,
            JsonOptions);
    }
}