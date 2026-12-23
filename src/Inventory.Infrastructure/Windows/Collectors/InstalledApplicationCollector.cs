using System.Globalization;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Core.Models.Inventory;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class InstalledApplicationCollector(
    WindowsRegistryReader registryReader)
{
    private const string NativePath =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    private const string Wow6432NodePath =
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall";

    public CollectedCategory<InstalledApplicationData> Collect(
        CimSession session,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var applications =
            new List<InstalledApplicationData>();

        var errors = new List<string>();

        var nativeCompleted = CollectSource(
            session,
            NativePath,
            "NATIVE",
            timeout,
            applications,
            errors,
            cancellationToken);

        var wowCompleted = CollectSource(
            session,
            Wow6432NodePath,
            "WOW6432NODE",
            timeout,
            applications,
            errors,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        var status =
            nativeCompleted &&
            wowCompleted &&
            errors.Count == 0
                ? CategoryStatus.Success
                : applications.Count > 0
                    ? CategoryStatus.Partial
                    : CategoryStatus.Failed;

        return new CollectedCategory<InstalledApplicationData>
        {
            Result = new CategoryResult
            {
                Category = InventoryCategory.InstalledApplication,

                Status = status,

                Count = applications.Count,

                ObservedAt = DateTimeOffset.UtcNow,

                ErrorMessage = errors.Count > 0
                    ? string.Join("; ", errors)
                    : null
            },

            Items = applications
                .OrderBy(
                    x => x.ComponentKey,
                    StringComparer.Ordinal)
                .ToArray()
        };
    }

    private bool CollectSource(
        CimSession session,
        string rootPath,
        string source,
        TimeSpan timeout,
        List<InstalledApplicationData> applications,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<string> subKeys;

        try
        {
            subKeys = registryReader.EnumerateSubKeys(
                session,
                rootPath,
                cancellationToken,
                timeout);
        }
        catch (Exception exception)
            when (exception is CimException
                  or InvalidOperationException)
        {
            cancellationToken.ThrowIfCancellationRequested();

            errors.Add(
                $"{source}: {exception.Message}");

            return false;
        }

        var groups = subKeys.GroupBy(
            x => x,
            StringComparer.OrdinalIgnoreCase);

        foreach (var group in groups)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var subKey = group.Key;

            if (string.IsNullOrWhiteSpace(subKey) ||
                group.Count() != 1)
            {
                errors.Add(
                    $"{source}: invalid or duplicate subkey.");

                continue;
            }

            var keyPath = $@"{rootPath}\{subKey}";

            var application = ReadApplication(
                session,
                keyPath,
                source,
                subKey,
                timeout,
                errors,
                cancellationToken);

            if (application is not null)
            {
                applications.Add(application);
            }
        }

        return true;
    }

    private InstalledApplicationData? ReadApplication(
        CimSession session,
        string keyPath,
        string source,
        string subKey,
        TimeSpan timeout,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        var name = ReadValue(
            "DisplayName",
            () => ReadString("DisplayName"),
            errors,
            cancellationToken);

        if (!name.IsKnown ||
            string.IsNullOrWhiteSpace(name.Value))
        {
            return null;
        }

        return new InstalledApplicationData
        {
            ComponentKey =
                $"HKLM:{source}:{subKey.ToUpperInvariant()}",

            Name = name.Value,

            InstallScope = "Machine",

            Source = source,

            UserSid = InventoryValue<string?>.Known(null),

            Version = ReadValue(
                "DisplayVersion",
                () => ReadString("DisplayVersion"),
                errors,
                cancellationToken),

            Publisher = ReadValue(
                "Publisher",
                () => ReadString("Publisher"),
                errors,
                cancellationToken),

            InstallDate = ReadValue(
                "InstallDate",
                () => ParseInstallDate(
                    ReadString("InstallDate")),
                errors,
                cancellationToken),

            EstimatedSizeBytes = ReadValue(
                "EstimatedSize",
                () => ReadEstimatedSize(
                    session,
                    keyPath,
                    timeout,
                    cancellationToken),
                errors,
                cancellationToken),

            InstallLocation = ReadValue(
                "InstallLocation",
                () => ReadString("InstallLocation"),
                errors,
                cancellationToken),

            IsSystemComponent = ReadValue(
                "SystemComponent",
                () => ReadSystemComponent(
                    session,
                    keyPath,
                    timeout,
                    cancellationToken),
                errors,
                cancellationToken),

            ReleaseType = ReadValue(
                "ReleaseType",
                () => ReadString("ReleaseType"),
                errors,
                cancellationToken)
        };

        InventoryValue<string?> ReadString(string valueName)
        {
            var value = registryReader.ReadString(
                session,
                keyPath,
                valueName,
                cancellationToken,
                timeout);

            return string.IsNullOrWhiteSpace(value)
                ? InventoryValue<string?>.Unknown
                : InventoryValue<string?>.Known(value.Trim());
        }
    }

    private InventoryValue<long?> ReadEstimatedSize(
        CimSession session,
        string keyPath,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var value = registryReader.ReadDword(
            session,
            keyPath,
            "EstimatedSize",
            cancellationToken,
            timeout);

        return value is > 0
            ? InventoryValue<long?>.Known(
                (long)value.Value * 1024)
            : InventoryValue<long?>.Unknown;
    }

    private InventoryValue<bool?> ReadSystemComponent(
        CimSession session,
        string keyPath,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var value = registryReader.ReadDword(
            session,
            keyPath,
            "SystemComponent",
            cancellationToken,
            timeout);

        return value switch
        {
            0 => InventoryValue<bool?>.Known(false),

            1 => InventoryValue<bool?>.Known(true),

            _ => InventoryValue<bool?>.Unknown
        };
    }

    private static InventoryValue<DateOnly?> ParseInstallDate(
        InventoryValue<string?> value)
    {
        if (!value.IsKnown ||
            !DateOnly.TryParseExact(
                value.Value,
                "yyyyMMdd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            return InventoryValue<DateOnly?>.Unknown;
        }

        return InventoryValue<DateOnly?>.Known(date);
    }

    private static InventoryValue<T> ReadValue<T>(
        string valueName,
        Func<InventoryValue<T>> read,
        List<string> errors,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return read();
        }
        catch (Exception exception)
            when (exception is CimException
                  or InvalidOperationException)
        {
            cancellationToken.ThrowIfCancellationRequested();

            errors.Add(
                $"{valueName}: {exception.Message}");

            return InventoryValue<T>.Unknown;
        }
    }
}