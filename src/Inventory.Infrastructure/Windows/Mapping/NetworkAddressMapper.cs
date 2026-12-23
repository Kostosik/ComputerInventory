using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Inventory.Core.Models;
using Inventory.Core.Models.Inventory;

namespace Inventory.Infrastructure.Windows.Mapping;

public static class NetworkAddressMapper
{
    public static InventoryValue<string?> NormalizeMacAddress(
        InventoryValue<string?> value)
    {
        if (!value.IsKnown ||
            string.IsNullOrWhiteSpace(value.Value))
        {
            return InventoryValue<string?>.Unknown;
        }

        if (!PhysicalAddress.TryParse(
                value.Value,
                out var address))
        {
            return InventoryValue<string?>.Unknown;
        }

        var bytes = address.GetAddressBytes();

        if (bytes.Length != 6 ||
            bytes.All(x => x == 0))
        {
            return InventoryValue<string?>.Unknown;
        }

        var normalized = string.Join(
            ":",
            bytes.Select(x => x.ToString("X2")));

        return InventoryValue<string?>.Known(normalized);
    }

    public static InventoryValue<NetworkAddress[]> MapAddresses(
        InventoryValue<string[]> addresses,
        InventoryValue<string[]> subnets)
    {
        if (!addresses.IsKnown ||
            addresses.Value is null)
        {
            return InventoryValue<NetworkAddress[]>.Unknown;
        }

        var result = new List<NetworkAddress>();

        for (var i = 0; i < addresses.Value.Length; i++)
        {
            if (!IPAddress.TryParse(
                    addresses.Value[i],
                    out var address))
            {
                return InventoryValue<NetworkAddress[]>.Unknown;
            }

            int? prefixLength = null;

            if (subnets.IsKnown &&
                subnets.Value is not null &&
                i < subnets.Value.Length)
            {
                prefixLength = ParsePrefixLength(
                    address.AddressFamily,
                    subnets.Value[i]);
            }

            result.Add(new NetworkAddress(
                address.ToString(),
                prefixLength));
        }

        return InventoryValue<NetworkAddress[]>.Known(
            result
                .Distinct()
                .OrderBy(
                    x => x.Address,
                    StringComparer.Ordinal)
                .ThenBy(x => x.PrefixLength)
                .ToArray());
    }

    public static InventoryValue<string[]> NormalizeAddresses(
        InventoryValue<string[]> values,
        bool preserveOrder)
    {
        if (!values.IsKnown ||
            values.Value is null)
        {
            return InventoryValue<string[]>.Unknown;
        }

        var result = new List<string>();

        foreach (var value in values.Value)
        {
            if (!IPAddress.TryParse(value, out var address))
            {
                return InventoryValue<string[]>.Unknown;
            }

            result.Add(address.ToString());
        }

        IEnumerable<string> normalized =
            result.Distinct(StringComparer.Ordinal);

        if (!preserveOrder)
        {
            normalized = normalized.OrderBy(
                x => x,
                StringComparer.Ordinal);
        }

        return InventoryValue<string[]>.Known(
            normalized.ToArray());
    }

    private static int? ParsePrefixLength(
        AddressFamily addressFamily,
        string? subnet)
    {
        if (string.IsNullOrWhiteSpace(subnet))
        {
            return null;
        }

        var maxPrefixLength =
            addressFamily == AddressFamily.InterNetwork
                ? 32
                : 128;

        if (int.TryParse(subnet, out var prefixLength))
        {
            return prefixLength >= 0 &&
                   prefixLength <= maxPrefixLength
                ? prefixLength
                : null;
        }

        if (!IPAddress.TryParse(subnet, out var mask) ||
            mask.AddressFamily != addressFamily)
        {
            return null;
        }

        var count = 0;

        var zeroFound = false;

        foreach (var value in mask.GetAddressBytes())
        {
            for (var bit = 7; bit >= 0; bit--)
            {
                var isSet = (value & (1 << bit)) != 0;

                if (!isSet)
                {
                    zeroFound = true;

                    continue;
                }

                if (zeroFound)
                {
                    return null;
                }

                count++;
            }
        }

        return count;
    }
}