namespace Inventory.Core.Entities;

public sealed class InstalledApplication
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid ComputerId { get; init; }

    public required string ComponentKey { get; init; }

    public required string Name { get; set; }

    public string? Version { get; set; }

    public string? Publisher { get; set; }

    public DateOnly? InstallDate { get; set; }

    public long? EstimatedSizeBytes { get; set; }

    public string? InstallLocation { get; set; }

    public required string InstallScope { get; set; }

    public required string Source { get; set; }

    public string? UserSid { get; set; }

    public bool? IsSystemComponent { get; set; }

    public string? ReleaseType { get; set; }

    public Computer Computer { get; set; } = null!;
}