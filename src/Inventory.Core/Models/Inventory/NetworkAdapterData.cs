namespace Inventory.Core.Models.Inventory;

public sealed record NetworkAdapterData
{
    public required string ComponentKey { get; init; }

    public InventoryValue<string?> Name { get; init; }

    public InventoryValue<string?> Manufacturer { get; init; }

    public InventoryValue<string?> PnpDeviceId { get; init; }

    public InventoryValue<Guid?> Guid { get; init; }

    public InventoryValue<string?> MacAddress { get; init; }

    public InventoryValue<int?> AdapterType { get; init; }

    public InventoryValue<bool?> PhysicalAdapter { get; init; }

    public InventoryValue<long?> Speed { get; init; }

    public InventoryValue<int?> ConnectionStatus { get; init; }

    public InventoryValue<NetworkAddress[]?> Addresses { get; init; }

    public InventoryValue<string[]?> Gateways { get; init; }

    public InventoryValue<string[]?> DnsServers { get; init; }

    public InventoryValue<bool?> DhcpEnabled { get; init; }
}