using System.Globalization;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class NetworkAdapterCollector(
    WindowsInventoryCollector collector)
{
    private const string CimNamespace = @"root\cimv2";

    public CollectedCategory<NetworkAdapterData> Collect(
        CimSession session,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var adapters = collector.CollectMany(
            session,
            InventoryCategory.NetworkAdapter,
            CimNamespace,
            """
            SELECT Index, GUID, Name, Manufacturer,
                   PNPDeviceID, MACAddress, AdapterTypeID,
                   PhysicalAdapter, Speed,
                   NetConnectionStatus
            FROM Win32_NetworkAdapter
            WHERE GUID IS NOT NULL
            """,
            timeout,
            MapAdapter,
            x => x.Data.ComponentKey,
            allowEmpty: true,
            cancellationToken: cancellationToken);

        if (adapters.Items.Count == 0)
        {
            return new CollectedCategory<NetworkAdapterData>
            {
                Result = adapters.Result
            };
        }

        var configurations = collector.CollectMany(
            session,
            InventoryCategory.NetworkAdapter,
            CimNamespace,
            """
            SELECT Index, IPEnabled, IPAddress, IPSubnet,
                   DefaultIPGateway, DNSServerSearchOrder,
                   DHCPEnabled
            FROM Win32_NetworkAdapterConfiguration
            """,
            timeout,
            MapConfiguration,
            x => x.Index.ToString(
                CultureInfo.InvariantCulture),
            allowEmpty: true,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        var configurationsByIndex = configurations.Items
            .ToDictionary(x => x.Index);

        var duplicateIndexes = adapters.Items
            .Where(x => x.Index.HasValue)
            .GroupBy(x => x.Index!.Value)
            .Where(x => x.Count() > 1)
            .Select(x => x.Key)
            .ToHashSet();

        var result = new List<NetworkAdapterData>();

        var errors = new List<string>();

        AddError(
            errors,
            "Win32_NetworkAdapter",
            adapters);

        AddError(
            errors,
            "Win32_NetworkAdapterConfiguration",
            configurations);

        foreach (var adapter in adapters.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var data = adapter.Data;

            if (adapter.Index is int index &&
                !duplicateIndexes.Contains(index) &&
                configurationsByIndex.TryGetValue(
                    index,
                    out var configuration))
            {
                data = data with
                {
                    Addresses = configuration.Addresses,

                    Gateways = configuration.Gateways,

                    DnsServers = configuration.DnsServers,

                    DhcpEnabled = configuration.DhcpEnabled
                };
            }
            else
            {
                errors.Add(
                    $"Configuration unavailable: " +
                    $"{data.ComponentKey}.");
            }

            result.Add(data);
        }

        return new CollectedCategory<NetworkAdapterData>
        {
            Result = adapters.Result with
            {
                Status = errors.Count == 0
                    ? CategoryStatus.Success
                    : CategoryStatus.Partial,

                Count = result.Count,

                ObservedAt = DateTimeOffset.UtcNow,

                ErrorMessage = errors.Count > 0
                    ? string.Join("; ", errors)
                    : null
            },

            Items = result.ToArray()
        };
    }

    private static AdapterEntry? MapAdapter(
        CimInstance instance)
    {
        var guid = CimPropertyReader.ReadGuid(
            instance, "GUID");

        if (!guid.IsKnown ||
            guid.Value is not Guid adapterGuid ||
            adapterGuid == Guid.Empty)
        {
            return null;
        }

        var index = CimPropertyReader.ReadInt32(
            instance, "Index");

        var speed = CimPropertyReader.ReadInt64(
            instance, "Speed");

        if (speed.Value is <= 0)
        {
            speed = InventoryValue<long?>.Unknown;
        }

        var data = new NetworkAdapterData
        {
            ComponentKey = adapterGuid.ToString("D"),

            Guid = guid,

            Name = CimPropertyReader.ReadString(
                instance, "Name"),

            Manufacturer = CimPropertyReader.ReadString(
                instance, "Manufacturer"),

            PnpDeviceId = CimPropertyReader.ReadString(
                instance, "PNPDeviceID"),

            MacAddress =
                NetworkAddressMapper.NormalizeMacAddress(
                    CimPropertyReader.ReadString(
                        instance, "MACAddress")),

            AdapterType = CimPropertyReader.ReadInt32(
                instance, "AdapterTypeID"),

            PhysicalAdapter = CimPropertyReader.ReadBoolean(
                instance, "PhysicalAdapter"),

            Speed = speed,

            ConnectionStatus = CimPropertyReader.ReadInt32(
                instance, "NetConnectionStatus")
        };

        return new AdapterEntry(
            index.IsKnown ? index.Value : null,
            data);
    }

    private static ConfigurationEntry? MapConfiguration(
        CimInstance instance)
    {
        var index = CimPropertyReader.ReadInt32(
            instance, "Index");

        if (!index.IsKnown ||
            index.Value is not int indexValue ||
            indexValue < 0)
        {
            return null;
        }

        var addresses = NetworkAddressMapper.MapAddresses(
            CimPropertyReader.ReadArray<string>(
                instance, "IPAddress"),
            CimPropertyReader.ReadArray<string>(
                instance, "IPSubnet"));

        var gateways = NetworkAddressMapper.NormalizeAddresses(
            CimPropertyReader.ReadArray<string>(
                instance, "DefaultIPGateway"),
            preserveOrder: false);

        var dnsServers = NetworkAddressMapper.NormalizeAddresses(
            CimPropertyReader.ReadArray<string>(
                instance, "DNSServerSearchOrder"),
            preserveOrder: true);

        return new ConfigurationEntry(
            indexValue,
            ToNullableArray(addresses),
            ToNullableArray(gateways),
            ToNullableArray(dnsServers),
            CimPropertyReader.ReadBoolean(
                instance, "DHCPEnabled"));
    }

    private static InventoryValue<T[]?> ToNullableArray<T>(
        InventoryValue<T[]> value)
    {
        return value.IsKnown
            ? InventoryValue<T[]?>.Known(value.Value)
            : InventoryValue<T[]?>.Unknown;
    }

    private static void AddError<T>(
        List<string> errors,
        string source,
        CollectedCategory<T> result)
    {
        if (result.Result.Status == CategoryStatus.Success)
        {
            return;
        }

        errors.Add(
            $"{source}: " +
            (result.Result.ErrorMessage ??
             result.Result.Status.ToString()));
    }

    private sealed record AdapterEntry(
        int? Index,
        NetworkAdapterData Data);

    private sealed record ConfigurationEntry(
        int Index,
        InventoryValue<NetworkAddress[]?> Addresses,
        InventoryValue<string[]?> Gateways,
        InventoryValue<string[]?> DnsServers,
        InventoryValue<bool?> DhcpEnabled);
}