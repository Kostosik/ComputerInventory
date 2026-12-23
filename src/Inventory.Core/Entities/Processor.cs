namespace Inventory.Core.Entities;

public sealed class Processor
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid ComputerId { get; init; }

    public required string ComponentKey { get; init; }

    public string? Name { get; set; }

    public string? Manufacturer { get; set; }

    public string? DeviceId { get; set; }

    public string? ProcessorId { get; set; }

    public string? SocketDesignation { get; set; }

    public int? NumberOfCores { get; set; }

    public int? NumberOfLogicalProcessors { get; set; }

    public int? MaxClockSpeed { get; set; }

    public int? DataWidth { get; set; }

    public int? Architecture { get; set; }

    public long? L2CacheSize { get; set; }

    public long? L3CacheSize { get; set; }

    public Computer Computer { get; set; } = null!;
}