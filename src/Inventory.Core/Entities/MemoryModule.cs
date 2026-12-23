namespace Inventory.Core.Entities;

public sealed class MemoryModule
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid ComputerId { get; init; }

    public required string ComponentKey { get; init; }

    public string? Manufacturer { get; set; }

    public string? PartNumber { get; set; }

    public string? SerialNumber { get; set; }

    public long? CapacityBytes { get; set; }

    public int? Speed { get; set; }

    public int? ConfiguredSpeed { get; set; }

    public int? MemoryType { get; set; }

    public int? FormFactor { get; set; }

    public string? DeviceLocator { get; set; }

    public string? BankLabel { get; set; }

    public Computer Computer { get; set; } = null!;
}