namespace Inventory.Core.Models;

public sealed record DiscoveredComputer
{
    public required Guid ObjectGuid { get; init; }

    public required string Name { get; init; }

    public string? DnsHostName { get; init; }

    public required string DistinguishedName { get; init; }

    public string? SamAccountName { get; init; }

    public string? Description { get; init; }

    public required int UserAccountControl { get; init; }

    public string? OperatingSystem { get; init; }

    public string? OperatingSystemVersion { get; init; }

    public DateTimeOffset? CreatedAt { get; init; }

    public DateTimeOffset? ChangedAt { get; init; }

    public DateTimeOffset? LastLogonTimestamp { get; init; }

    public bool IsEnabled =>
        (UserAccountControl & 0x0002) == 0;
}