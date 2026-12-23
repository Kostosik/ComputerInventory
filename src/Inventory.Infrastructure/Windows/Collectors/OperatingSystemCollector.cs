using Inventory.Core.Enums;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class OperatingSystemCollector(
    WindowsInventoryCollector collector,
    WindowsRegistryReader registryReader)
{
    private const string CimNamespace = @"root\cimv2";

    private const string CurrentVersionKey =
        @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    public CollectedCategory<OperatingSystemData> Collect(
        CimSession session,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var result = collector.CollectSingle(
            session,
            InventoryCategory.OperatingSystem,
            CimNamespace,
            """
            SELECT Caption, Version, BuildNumber,
                   OperatingSystemSKU, OSArchitecture,
                   InstallDate, LastBootUpTime,
                   OSLanguage, ProductType
            FROM Win32_OperatingSystem
            """,
            timeout,
            MapOperatingSystem,
            cancellationToken);

        if (result.Items.Count != 1)
        {
            return result;
        }

        var data = result.Items[0];

        var errors = new List<string>();

        var displayVersion = ReadRegistryValue(
            "DisplayVersion",
            () => ReadRegistryString(
                session,
                "DisplayVersion",
                timeout,
                cancellationToken),
            errors,
            cancellationToken);

        var editionId = ReadRegistryValue(
            "EditionID",
            () => ReadRegistryString(
                session,
                "EditionID",
                timeout,
                cancellationToken),
            errors,
            cancellationToken);

        var ubr = ReadRegistryValue(
            "UBR",
            () => ReadUbr(
                session,
                timeout,
                cancellationToken),
            errors,
            cancellationToken);

        data = data with
        {
            DisplayVersion = displayVersion,

            EditionId = editionId,

            Ubr = ubr
        };

        cancellationToken.ThrowIfCancellationRequested();

        return result with
        {
            Result = result.Result with
            {
                Status = errors.Count == 0
                    ? CategoryStatus.Success
                    : CategoryStatus.Partial,

                ObservedAt = DateTimeOffset.UtcNow,

                ErrorMessage = errors.Count > 0
                    ? string.Join("; ", errors)
                    : null
            },

            Items = [data]
        };
    }

    private static OperatingSystemData MapOperatingSystem(
        CimInstance instance)
    {
        return new OperatingSystemData
        {
            Caption = CimPropertyReader.ReadString(
                instance, "Caption"),

            Version = CimPropertyReader.ReadString(
                instance, "Version"),

            BuildNumber = CimPropertyReader.ReadString(
                instance, "BuildNumber"),

            OperatingSystemSku =
                CimPropertyReader.ReadInt32(
                    instance, "OperatingSystemSKU"),

            Architecture = CimPropertyReader.ReadString(
                instance, "OSArchitecture"),

            InstallDate = CimPropertyReader.ReadDateTime(
                instance, "InstallDate"),

            LastBootUpTime = CimPropertyReader.ReadDateTime(
                instance, "LastBootUpTime"),

            Language = CimPropertyReader.ReadInt32(
                instance, "OSLanguage"),

            ProductType = CimPropertyReader.ReadInt32(
                instance, "ProductType")
        };
    }

    private InventoryValue<string?> ReadRegistryString(
        CimSession session,
        string valueName,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var value = registryReader.ReadString(
            session,
            CurrentVersionKey,
            valueName,
            cancellationToken,
            timeout);

        return string.IsNullOrWhiteSpace(value)
            ? InventoryValue<string?>.Unknown
            : InventoryValue<string?>.Known(value.Trim());
    }

    private InventoryValue<long?> ReadUbr(
        CimSession session,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var value = registryReader.ReadDword(
            session,
            CurrentVersionKey,
            "UBR",
            cancellationToken,
            timeout);

        return value.HasValue
            ? InventoryValue<long?>.Known((long)value.Value)
            : InventoryValue<long?>.Unknown;
    }

    private static InventoryValue<T> ReadRegistryValue<T>(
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