namespace Inventory.Core.Entities;

public sealed class Motherboard
{
    public required Guid ComputerId { get; init; }

    public string? Manufacturer { get; set; }

    public string? Product { get; set; }

    public string? SerialNumber { get; set; }

    public string? Version { get; set; }

    public Computer Computer { get; set; } = null!;
}