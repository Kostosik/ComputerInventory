namespace Inventory.Core.Entities;

public sealed class ComputerMonitor
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid ComputerId { get; init; }

    public required string ComponentKey { get; init; }

    public string? Manufacturer { get; set; }

    public string? FriendlyName { get; set; }

    public string? ProductCode { get; set; }

    public string? SerialNumber { get; set; }

    public int? YearOfManufacture { get; set; }

    public int? WeekOfManufacture { get; set; }

    public string? InstanceName { get; set; }

    public bool? Active { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public long? ConnectionType { get; set; }

    public Computer Computer { get; set; } = null!;
}