using Microsoft.Management.Infrastructure;
using Microsoft.Management.Infrastructure.Options;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Core.Models.Inventory;

namespace Inventory.Infrastructure.Windows;

public sealed class WindowsInventoryCollector
{
    public void Query(
        CimSession session,
        string namespaceName,
        string query,
        TimeSpan timeout,
        Action<CimInstance> processInstance,
        CancellationToken cancellationToken = default)
    {
        using var options = new CimOperationOptions
        {
            Timeout = timeout,
            CancellationToken = cancellationToken
        };

        var instances = session.QueryInstances(
            namespaceName,
            "WQL",
            query,
            options);

        foreach (var instance in instances)
        {
            using (instance)
            {
                cancellationToken.ThrowIfCancellationRequested();

                processInstance(instance);
            }
        }
    }

    public CollectedCategory<T> CollectSingle<T>(
    CimSession session,
    InventoryCategory category,
    string namespaceName,
    string query,
    TimeSpan timeout,
    Func<CimInstance, T> map,
    CancellationToken cancellationToken = default)
    where T : class
    {
        T? item = null;

        var count = 0;

        string? error = null;

        try
        {
            Query(
                session,
                namespaceName,
                query,
                timeout,
                instance =>
                {
                    count++;

                    if (count == 1)
                    {
                        item = map(instance);
                    }
                },
                cancellationToken);

            error = count switch
            {
                0 => "No instances returned.",
                1 when item is null => "No valid data returned.",
                1 => null,
                _ => "Multiple instances returned."
            };
        }
        catch (CimException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();

            error = exception.Message;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var success = error is null && item is not null;

        return new CollectedCategory<T>
        {
            Result = new CategoryResult
            {
                Category = category,

                Status = success
                    ? CategoryStatus.Success
                    : CategoryStatus.Failed,

                Count = success ? 1 : 0,

                ObservedAt = DateTimeOffset.UtcNow,

                ErrorMessage = error
            },

            Items = success ? [item!] : []
        };
    }

    public CollectedCategory<T> CollectMany<T>(
    CimSession session,
    InventoryCategory category,
    string namespaceName,
    string query,
    TimeSpan timeout,
    Func<CimInstance, T?> map,
    Func<T, string> getKey,
    bool allowEmpty,
    CancellationToken cancellationToken = default)
    where T : class
    {
        var items = new Dictionary<string, T>(
            StringComparer.OrdinalIgnoreCase);

        var duplicateKeys = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var errors = new List<string>();

        var queryCompleted = false;

        try
        {
            Query(
                session,
                namespaceName,
                query,
                timeout,
                instance =>
                {
                    var item = map(instance);

                    if (item is null)
                    {
                        errors.Add(
                            "Component identity is unavailable.");

                        return;
                    }

                    var key = getKey(item);

                    if (string.IsNullOrWhiteSpace(key))
                    {
                        errors.Add(
                            "Component key is unavailable.");

                        return;
                    }

                    if (duplicateKeys.Contains(key))
                    {
                        return;
                    }

                    if (!items.TryAdd(key, item))
                    {
                        items.Remove(key);

                        duplicateKeys.Add(key);

                        errors.Add(
                            $"Duplicate component key: {key}.");
                    }
                },
                cancellationToken);

            queryCompleted = true;
        }
        catch (CimException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();

            errors.Add(exception.Message);
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (queryCompleted &&
            items.Count == 0 &&
            errors.Count == 0 &&
            !allowEmpty)
        {
            errors.Add("No instances returned.");
        }

        var status =
            queryCompleted && errors.Count == 0
                ? CategoryStatus.Success
                : items.Count > 0
                    ? CategoryStatus.Partial
                    : CategoryStatus.Failed;

        return new CollectedCategory<T>
        {
            Result = new CategoryResult
            {
                Category = category,

                Status = status,

                Count = items.Count,

                ObservedAt = DateTimeOffset.UtcNow,

                ErrorMessage = errors.Count > 0
                    ? string.Join("; ", errors)
                    : null
            },

            Items = items.Values
                .OrderBy(
                    getKey,
                    StringComparer.Ordinal)
                .ToArray()
        };
    }
}