using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

public sealed class InventoryDbContext(
    DbContextOptions<InventoryDbContext> options)
    : DbContext(options)
{
    public DbSet<Computer> Computers => Set<Computer>();

    public DbSet<ComputerDirectoryInfo> ComputerDirectoryInfo =>
        Set<ComputerDirectoryInfo>();

    public DbSet<Processor> Processors => Set<Processor>();

    public DbSet<MemoryModule> MemoryModules => Set<MemoryModule>();

    public DbSet<Motherboard> Motherboards => Set<Motherboard>();

    public DbSet<PhysicalDisk> PhysicalDisks => Set<PhysicalDisk>();

    public DbSet<LogicalDisk> LogicalDisks => Set<LogicalDisk>();

    public DbSet<VideoAdapter> VideoAdapters => Set<VideoAdapter>();

    public DbSet<ComputerMonitor> Monitors =>
        Set<ComputerMonitor>();

    public DbSet<BiosInfo> BiosInfo => Set<BiosInfo>();

    public DbSet<OperatingSystemInfo> OperatingSystems =>
        Set<OperatingSystemInfo>();

    public DbSet<NetworkAdapter> NetworkAdapters =>
        Set<NetworkAdapter>();

    public DbSet<InstalledApplication> InstalledApplications =>
        Set<InstalledApplication>();

    public DbSet<InventoryChange> InventoryChanges =>
        Set<InventoryChange>();

    public DbSet<ScanRun> ScanRuns => Set<ScanRun>();

    public DbSet<ScanResult> ScanResults => Set<ScanResult>();

    public DbSet<InventorySettings> InventorySettings =>
        Set<InventorySettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(InventoryDbContext).Assembly);
    }
}