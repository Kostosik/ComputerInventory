namespace Inventory.Core.Entities;

public sealed class LogicalDisk
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid ComputerId { get; init; }

    public required string ComponentKey { get; init; }

    public string? DeviceId { get; set; }

    public string? VolumeName { get; set; }

    public string? VolumeSerialNumber { get; set; }

    public string? FileSystem { get; set; }

    public long? SizeBytes { get; set; }

    public long? FreeSpaceBytes { get; set; }

    public Computer Computer { get; set; } = null!;
}