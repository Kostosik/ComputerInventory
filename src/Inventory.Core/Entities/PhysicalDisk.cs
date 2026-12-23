namespace Inventory.Core.Entities;

public sealed class PhysicalDisk
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid ComputerId { get; init; }

    public required string ComponentKey { get; init; }

    public string? FriendlyName { get; set; }

    public string? Manufacturer { get; set; }

    public string? Model { get; set; }

    public string? SerialNumber { get; set; }

    public string? UniqueId { get; set; }

    public long? SizeBytes { get; set; }

    public int? MediaType { get; set; }

    public int? BusType { get; set; }

    public string? FirmwareVersion { get; set; }

    public Computer Computer { get; set; } = null!;
}