namespace Inventory.Core.Entities;

public sealed class BiosInfo
{
    public required Guid ComputerId { get; init; }

    public string? Manufacturer { get; set; }

    public string? SmbiosBiosVersion { get; set; }

    public DateOnly? ReleaseDate { get; set; }

    public string? SerialNumber { get; set; }

    public int? SmbiosMajorVersion { get; set; }

    public int? SmbiosMinorVersion { get; set; }

    public int? FirmwareType { get; set; }

    public Computer Computer { get; set; } = null!;
}