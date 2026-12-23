namespace Inventory.Infrastructure.ActiveDirectory;

public sealed record DiscoveredComputer(
    Guid ObjectGuid,
    string Name,
    string? DnsHostName,
    string DistinguishedName,
    bool IsEnabled);