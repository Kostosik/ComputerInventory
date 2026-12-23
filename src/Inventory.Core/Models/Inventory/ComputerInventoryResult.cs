using Inventory.Core.Enums;

namespace Inventory.Core.Models.Inventory;

public sealed record ComputerInventoryResult
{
    public required Guid ComputerId { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public required DateTimeOffset CompletedAt { get; init; }

    public required ScanResultStatus Status { get; init; }

    public string? ErrorMessage { get; init; }

    public CollectedCategory<ComputerData>? Computer
    {
        get;
        init;
    }

    public CollectedCategory<CurrentUserData>? CurrentUser
    {
        get;
        init;
    }

    public CollectedCategory<ProcessorData>? Processors
    {
        get;
        init;
    }

    public CollectedCategory<MemoryModuleData>? MemoryModules
    {
        get;
        init;
    }

    public CollectedCategory<MotherboardData>? Motherboard
    {
        get;
        init;
    }

    public CollectedCategory<BiosData>? Bios
    {
        get;
        init;
    }

    public CollectedCategory<PhysicalDiskData>? PhysicalDisks
    {
        get;
        init;
    }

    public CollectedCategory<LogicalDiskData>? LogicalDisks
    {
        get;
        init;
    }

    public CollectedCategory<VideoAdapterData>? VideoAdapters
    {
        get;
        init;
    }

    public CollectedCategory<MonitorData>? Monitors
    {
        get;
        init;
    }

    public CollectedCategory<OperatingSystemData>? OperatingSystem
    {
        get;
        init;
    }

    public CollectedCategory<NetworkAdapterData>? NetworkAdapters
    {
        get;
        init;
    }

    public CollectedCategory<InstalledApplicationData>? InstalledApplications
    {
        get;
        init;
    }
}