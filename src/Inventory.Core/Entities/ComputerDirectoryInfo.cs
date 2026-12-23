namespace Inventory.Core.Entities;

public sealed class ComputerDirectoryInfo
{
    public required Guid ComputerId { get; init; }

    public required string DistinguishedName { get; set; }

    public string? LastDiscoverySearchBaseDn { get; set; }

    public string? SamAccountName { get; set; }

    public string? Description { get; set; }

    public int? UserAccountControl { get; set; }

    public string? OperatingSystem { get; set; }

    public string? OperatingSystemVersion { get; set; }

    public DateTimeOffset? CreatedAt { get; set; }

    public DateTimeOffset? ChangedAt { get; set; }

    public DateTimeOffset? LastLogonTimestamp { get; set; }

    public Computer Computer { get; set; } = null!;

    
}