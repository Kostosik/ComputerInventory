using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class ComputerCollector(
    WindowsInventoryCollector collector)
{
    private const string CimNamespace = @"root\cimv2";

    public (
        CollectedCategory<ComputerData> Computer,
        CollectedCategory<CurrentUserData> CurrentUser)
        Collect(
            CimSession session,
            TimeSpan timeout,
            CancellationToken cancellationToken = default)
    {
        var data = new ComputerData();

        var currentUser = new CurrentUserData();

        var errors = new List<string>();

        var systemCollected = false;

        var userObservedAt = DateTimeOffset.UtcNow;

        string? userError = null;

        // ComputerSystem

        var systemError = TryQuerySingle(
            session,
            """
            SELECT Name, Domain, Manufacturer,
                   Model, SystemType, UserName
            FROM Win32_ComputerSystem
            """,
            timeout,
            instance =>
            {
                data = data with
                {
                    Hostname = CimPropertyReader.ReadString(
                        instance, "Name"),

                    Domain = CimPropertyReader.ReadString(
                        instance, "Domain"),

                    Manufacturer = CimPropertyReader.ReadString(
                        instance, "Manufacturer"),

                    Model = CimPropertyReader.ReadString(
                        instance, "Model"),

                    SystemType = CimPropertyReader.ReadString(
                        instance, "SystemType")
                };

                currentUser = new CurrentUserData
                {
                    UserName =
                        CimPropertyReader.ReadNullableString(
                            instance, "UserName")
                };

                userObservedAt = DateTimeOffset.UtcNow;
            },
            cancellationToken);

        if (systemError is null)
        {
            systemCollected = true;

            if (!currentUser.UserName.IsKnown)
            {
                userError = "UserName is unavailable.";
            }
        }
        else
        {
            errors.Add($"ComputerSystem: {systemError}");

            userError = systemError;

            data = new ComputerData();

            currentUser = new CurrentUserData();
        }

        // ComputerSystemProduct

        var productError = TryQuerySingle(
            session,
            """
            SELECT UUID, IdentifyingNumber
            FROM Win32_ComputerSystemProduct
            """,
            timeout,
            instance =>
            {
                data = data with
                {
                    HardwareUuid = NormalizeHardwareUuid(
                        CimPropertyReader.ReadGuid(
                            instance, "UUID")),

                    SerialNumber = NormalizeSerialNumber(
                        CimPropertyReader.ReadString(
                            instance, "IdentifyingNumber"))
                };
            },
            cancellationToken);

        if (productError is not null)
        {
            errors.Add(
                $"ComputerSystemProduct: {productError}");

            data = data with
            {
                HardwareUuid =
                    InventoryValue<Guid?>.Unknown,

                SerialNumber =
                    InventoryValue<string?>.Unknown
            };
        }

        // BIOS — резервный источник серийного номера

        if (!data.SerialNumber.IsKnown)
        {
            var biosError = TryQuerySingle(
                session,
                """
                SELECT SerialNumber
                FROM Win32_BIOS
                """,
                timeout,
                instance =>
                {
                    data = data with
                    {
                        SerialNumber = NormalizeSerialNumber(
                            CimPropertyReader.ReadString(
                                instance, "SerialNumber"))
                    };
                },
                cancellationToken);

            if (biosError is not null)
            {
                errors.Add($"BIOS: {biosError}");

                data = data with
                {
                    SerialNumber =
                        InventoryValue<string?>.Unknown
                };
            }
        }

        // SystemEnclosure

        var enclosureError = TryQuerySingle(
            session,
            """
            SELECT ChassisTypes
            FROM Win32_SystemEnclosure
            """,
            timeout,
            instance =>
            {
                var chassisTypes =
                    CimPropertyReader.ReadArray<ushort>(
                        instance, "ChassisTypes");

                if (chassisTypes.IsKnown &&
                    chassisTypes.Value is not null)
                {
                    data = data with
                    {
                        ChassisTypes =
                            InventoryValue<int[]?>.Known(
                                chassisTypes.Value
                                    .Select(x => (int)x)
                                    .Distinct()
                                    .OrderBy(x => x)
                                    .ToArray())
                    };
                }
            },
            cancellationToken);

        if (enclosureError is not null)
        {
            errors.Add(
                $"SystemEnclosure: {enclosureError}");

            data = data with
            {
                ChassisTypes =
                    InventoryValue<int[]?>.Unknown
            };
        }

        cancellationToken.ThrowIfCancellationRequested();

        return (
            CreateComputerResult(
                data,
                systemCollected,
                errors),

            CreateCurrentUserResult(
                currentUser,
                userError,
                userObservedAt)
        );
    }

    private string? TryQuerySingle(
        CimSession session,
        string query,
        TimeSpan timeout,
        Action<CimInstance> map,
        CancellationToken cancellationToken)
    {
        try
        {
            var count = 0;

            collector.Query(
                session,
                CimNamespace,
                query,
                timeout,
                instance =>
                {
                    count++;

                    if (count == 1)
                    {
                        map(instance);
                    }
                },
                cancellationToken);

            return count switch
            {
                0 => "No instances returned.",
                1 => null,
                _ => "Multiple instances returned."
            };
        }
        catch (CimException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return exception.Message;
        }
    }

    private static CollectedCategory<ComputerData>
        CreateComputerResult(
            ComputerData data,
            bool systemCollected,
            List<string> errors)
    {
        var hasData =
            data.Hostname.IsKnown ||
            data.Domain.IsKnown ||
            data.Manufacturer.IsKnown ||
            data.Model.IsKnown ||
            data.SerialNumber.IsKnown ||
            data.HardwareUuid.IsKnown ||
            data.SystemType.IsKnown ||
            data.ChassisTypes.IsKnown;

        var isComplete =
            systemCollected &&
            errors.Count == 0 &&
            data.Hostname.IsKnown;

        var status = !hasData
            ? CategoryStatus.Failed
            : isComplete
                ? CategoryStatus.Success
                : CategoryStatus.Partial;

        if (!isComplete && errors.Count == 0)
        {
            errors.Add(
                "One or more computer properties are unavailable.");
        }

        return new CollectedCategory<ComputerData>
        {
            Result = new CategoryResult
            {
                Category = InventoryCategory.Computer,

                Status = status,

                Count = hasData ? 1 : 0,

                ObservedAt = DateTimeOffset.UtcNow,

                ErrorMessage = errors.Count > 0
                    ? string.Join("; ", errors)
                    : null
            },

            Items = hasData ? [data] : []
        };
    }

    private static CollectedCategory<CurrentUserData>
        CreateCurrentUserResult(
            CurrentUserData data,
            string? error,
            DateTimeOffset observedAt)
    {
        var success =
            error is null && data.UserName.IsKnown;

        return new CollectedCategory<CurrentUserData>
        {
            Result = new CategoryResult
            {
                Category = InventoryCategory.CurrentUser,

                Status = success
                    ? CategoryStatus.Success
                    : CategoryStatus.Failed,

                Count = success ? 1 : 0,

                ObservedAt = observedAt,

                ErrorMessage = error
            },

            Items = success ? [data] : []
        };
    }

    private static InventoryValue<Guid?> NormalizeHardwareUuid(
        InventoryValue<Guid?> value)
    {
        if (!value.IsKnown ||
            value.Value is not Guid guid ||
            guid == Guid.Empty ||
            guid == Guid.Parse(
                "FFFFFFFF-FFFF-FFFF-FFFF-FFFFFFFFFFFF"))
        {
            return InventoryValue<Guid?>.Unknown;
        }

        return value;
    }

    private static InventoryValue<string?> NormalizeSerialNumber(
        InventoryValue<string?> value)
    {
        if (!value.IsKnown ||
            string.IsNullOrWhiteSpace(value.Value))
        {
            return InventoryValue<string?>.Unknown;
        }

        var serialNumber = value.Value.Trim();

        return serialNumber.ToUpperInvariant() switch
        {
            "TO BE FILLED BY O.E.M." =>
                InventoryValue<string?>.Unknown,

            "DEFAULT STRING" =>
                InventoryValue<string?>.Unknown,

            "SYSTEM SERIAL NUMBER" =>
                InventoryValue<string?>.Unknown,

            "UNKNOWN" =>
                InventoryValue<string?>.Unknown,

            _ => InventoryValue<string?>.Known(serialNumber)
        };
    }
}