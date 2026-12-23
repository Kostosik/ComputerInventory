namespace Inventory.Core.Entities;

public sealed class VideoAdapter
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid ComputerId { get; init; }

    public required string ComponentKey { get; init; }

    public string? Name { get; set; }

    public string? AdapterCompatibility { get; set; }

    public string? VideoProcessor { get; set; }

    public string? PnpDeviceId { get; set; }

    public string? DriverVersion { get; set; }

    public DateOnly? DriverDate { get; set; }

    public long? AdapterRamBytes { get; set; }

    public Computer Computer { get; set; } = null!;
}