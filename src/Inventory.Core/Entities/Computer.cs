using Inventory.Core.Enums;

namespace Inventory.Core.Entities;

public sealed class Computer
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid AdObjectGuid { get; init; }

    public required string Hostname { get; set; }

    public string? Fqdn { get; set; }

    public string? Domain { get; set; }

    public string? Manufacturer { get; set; }

    public string? Model { get; set; }

    public string? SerialNumber { get; set; }

    public Guid? HardwareUuid { get; set; }

    public string? SystemType { get; set; }

    public int[]? ChassisTypes { get; set; }

    public string? CurrentUser { get; set; }

    public DateTimeOffset? CurrentUserObservedAt { get; set; }

    public required DateTimeOffset FirstDiscoveredAt { get; init; }

    public required DateTimeOffset LastDiscoveredAt { get; set; }

    public DateTimeOffset? LastScanAt { get; set; }

    public DateTimeOffset? LastSuccessfulScanAt { get; set; }

    public ScanResultStatus? LastScanStatus { get; set; }

    public InventoryCategory[] BaselineCategories { get; set; } = [];

    public required DirectoryStatus DirectoryStatus { get; set; }

    public ComputerDirectoryInfo? DirectoryInfo { get; set; }

    public Motherboard? Motherboard { get; set; }

    public BiosInfo? BiosInfo { get; set; }

    public OperatingSystemInfo? OperatingSystem { get; set; }

    public ICollection<Processor> Processors { get; } = [];

    public ICollection<MemoryModule> MemoryModules { get; } = [];

    public ICollection<PhysicalDisk> PhysicalDisks { get; } = [];

    public ICollection<LogicalDisk> LogicalDisks { get; } = [];

    public ICollection<VideoAdapter> VideoAdapters { get; } = [];

    public ICollection<ComputerMonitor> Monitors { get; } = [];

    public ICollection<NetworkAdapter> NetworkAdapters { get; } = [];

    public ICollection<InstalledApplication> InstalledApplications { get; } = [];

    public ICollection<ScanResult> ScanResults { get; } = [];

    public ICollection<InventoryChange> InventoryChanges { get; } = [];
}