using Inventory.Core.Enums;
using Inventory.Core.Models;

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

    public CategoryResult[] GetCategoryResults()
    {
        return
        [
            GetResult(InventoryCategory.Computer, Computer),
        GetResult(InventoryCategory.CurrentUser, CurrentUser),
        GetResult(InventoryCategory.Processor, Processors),
        GetResult(InventoryCategory.Memory, MemoryModules),
        GetResult(InventoryCategory.Motherboard, Motherboard),
        GetResult(InventoryCategory.Bios, Bios),
        GetResult(InventoryCategory.PhysicalDisk, PhysicalDisks),
        GetResult(InventoryCategory.LogicalDisk, LogicalDisks),
        GetResult(InventoryCategory.VideoAdapter, VideoAdapters),
        GetResult(InventoryCategory.Monitor, Monitors),
        GetResult(InventoryCategory.OperatingSystem, OperatingSystem),
        GetResult(InventoryCategory.NetworkAdapter, NetworkAdapters),
        GetResult(InventoryCategory.InstalledApplication, InstalledApplications)
        ];
    }

    private static CategoryResult GetResult<T>(
        InventoryCategory category,
        CollectedCategory<T>? collected)
    {
        if (collected is null)
        {
            return new CategoryResult
            {
                Category = category,
                Status = CategoryStatus.NotCollected
            };
        }

        if (collected.Result.Category != category)
        {
            throw new InvalidOperationException(
                $"Unexpected result for category {category}.");
        }

        return collected.Result;
    }
}