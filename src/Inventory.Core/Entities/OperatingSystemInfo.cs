namespace Inventory.Core.Entities;

public sealed class OperatingSystemInfo
{
    public required Guid ComputerId { get; init; }

    public string? Caption { get; set; }

    public string? Version { get; set; }

    public string? BuildNumber { get; set; }

    public int? OperatingSystemSku { get; set; }

    public string? Architecture { get; set; }

    public DateTimeOffset? InstallDate { get; set; }

    public DateTimeOffset? LastBootUpTime { get; set; }

    public int? Language { get; set; }

    public int? ProductType { get; set; }

    public string? DisplayVersion { get; set; }

    public string? EditionId { get; set; }

    public long? Ubr { get; set; }

    public Computer Computer { get; set; } = null!;
}