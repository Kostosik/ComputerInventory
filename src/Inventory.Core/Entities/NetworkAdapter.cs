using Inventory.Core.Models;

namespace Inventory.Core.Entities;

public sealed class NetworkAdapter
{
    public Guid Id { get; init; } = System.Guid.NewGuid();

    public required Guid ComputerId { get; init; }

    public required string ComponentKey { get; init; }

    public string? Name { get; set; }

    public string? Manufacturer { get; set; }

    public string? PnpDeviceId { get; set; }

    public Guid? Guid { get; set; }

    public string? MacAddress { get; set; }

    public int? AdapterType { get; set; }

    public bool? PhysicalAdapter { get; set; }

    public long? Speed { get; set; }

    public int? ConnectionStatus { get; set; }

    public NetworkAddress[]? Addresses { get; set; }

    public string[]? Gateways { get; set; }

    public string[]? DnsServers { get; set; }

    public bool? DhcpEnabled { get; set; }

    public Computer Computer { get; set; } = null!;
}