using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Inventory.Core.Models.Inventory;
using Inventory.Core.Services;

namespace Inventory.Infrastructure.ActiveDirectory;

public sealed class ComputerDiscoveryUpdater(
    IDbContextFactory<InventoryDbContext> contextFactory)
{
    public async Task<DirectoryUpdateResult> UpdateAsync(
        Guid scanRunId,
        DirectoryDiscoveryResult discovery,
        bool detectMissing,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(discovery);

        cancellationToken.ThrowIfCancellationRequested();

        var discoveredGuids = discovery.Computers
            .Select(x => x.ObjectGuid)
            .ToArray();

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        // Проверяем состояние сканирования.
        var scanRun = await context.ScanRuns
            .SingleAsync(
                x => x.Id == scanRunId,
                cancellationToken);

        if (scanRun.Status != ScanRunStatus.Running)
        {
            throw new InvalidOperationException(
                "Directory discovery requires a running scan.");
        }

        // Проверяем, не было ли обнаружение уже выполнено.
        if (await context.ScanResults.AnyAsync(
                x => x.ScanRunId == scanRunId,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Scan results have already been initialized.");
        }

        // Существующий код.
        var existingComputers = await context.Computers
            .Include(x => x.DirectoryInfo)
            .Where(x => discoveredGuids.Contains(x.AdObjectGuid))
            .ToDictionaryAsync(
                x => x.AdObjectGuid,
                cancellationToken);

        var createdCount = 0;
        var existingCount = 0;
        var activeCount = 0;
        var disabledCount = 0;

        foreach (var discovered in discovery.Computers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var directoryStatus = discovered.IsEnabled
                ? DirectoryStatus.Active
                : DirectoryStatus.Disabled;

            if (discovered.IsEnabled)
            {
                activeCount++;
            }
            else
            {
                disabledCount++;
            }

            if (!existingComputers.TryGetValue(
                    discovered.ObjectGuid,
                    out var computer))
            {
                computer = new Computer
                {
                    AdObjectGuid = discovered.ObjectGuid,

                    Hostname = discovered.Name,

                    FirstDiscoveredAt = discovery.ObservedAt,

                    LastDiscoveredAt = discovery.ObservedAt,

                    DirectoryStatus = directoryStatus
                };

                context.Computers.Add(computer);

                existingComputers.Add(
                    discovered.ObjectGuid,
                    computer);

                createdCount++;
            }
            else
            {
                existingCount++;
            }

            var scanResult = CreateScanResult(
                context,
                scanRunId,
                computer,
                discovery.ObservedAt,
                CategoryStatus.Success,
                missing: false);

            var changeContext = new InventoryChangeContext(
                computer.Id,
                scanResult.Id,
                discovery.ObservedAt);

            var change = DirectoryInventoryUpdater.Update(
                computer,
                discovered,
                changeContext,
                completeDiscovery: true);

            if (change is not null)
            {
                context.InventoryChanges.Add(change);
            }

            if (detectMissing)
            {
                computer.DirectoryInfo!.LastDiscoverySearchBaseDn =
                    discovery.SearchBaseDn;
            }
        }

        var missingCount = detectMissing
            ? await MarkMissingAsync(
                context,
                scanRunId,
                discovery,
                discoveredGuids,
                cancellationToken)
            : 0;

        await context.SaveChangesAsync(cancellationToken);

        return new DirectoryUpdateResult
        {
            DiscoveredCount = discovery.Computers.Count,

            CreatedCount = createdCount,

            ExistingCount = existingCount,

            ActiveCount = activeCount,

            DisabledCount = disabledCount,

            MissingCount = missingCount
        };
    }

    private static void UpdateComputer(
        Computer computer,
        DiscoveredComputer discovered,
        DateTimeOffset observedAt,
        DirectoryStatus directoryStatus)
    {
        computer.Hostname = discovered.Name;

        computer.Fqdn = discovered.DnsHostName;

        computer.LastDiscoveredAt = observedAt;

        computer.DirectoryStatus = directoryStatus;
    }

    private static void UpdateDirectoryInfo(
        Computer computer,
        DiscoveredComputer discovered)
    {
        computer.DirectoryInfo ??= new ComputerDirectoryInfo
        {
            ComputerId = computer.Id,

            Computer = computer,

            DistinguishedName = discovered.DistinguishedName
        };

        var directoryInfo = computer.DirectoryInfo;

        directoryInfo.DistinguishedName =
            discovered.DistinguishedName;

        directoryInfo.SamAccountName =
            discovered.SamAccountName;

        directoryInfo.Description =
            discovered.Description;

        directoryInfo.UserAccountControl =
            discovered.UserAccountControl;

        directoryInfo.OperatingSystem =
            discovered.OperatingSystem;

        directoryInfo.OperatingSystemVersion =
            discovered.OperatingSystemVersion;

        directoryInfo.CreatedAt =
            discovered.CreatedAt;

        directoryInfo.ChangedAt =
            discovered.ChangedAt;

        directoryInfo.LastLogonTimestamp =
            discovered.LastLogonTimestamp;
    }

    private static async Task<int> MarkMissingAsync(
        InventoryDbContext context,
        Guid scanRunId,
        DirectoryDiscoveryResult discovery,
        Guid[] discoveredGuids,
        CancellationToken cancellationToken)
    {
        var candidates = await context.Computers
            .Include(x => x.DirectoryInfo)
            .Where(x =>
                x.DirectoryStatus != DirectoryStatus.Missing &&
                x.DirectoryInfo != null &&
                x.DirectoryInfo.LastDiscoverySearchBaseDn != null &&
                !discoveredGuids.Contains(x.AdObjectGuid))
            .ToListAsync(cancellationToken);

        var missingCount = 0;

        foreach (var computer in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var previousSearchBase =
                computer.DirectoryInfo!
                    .LastDiscoverySearchBaseDn;

            if (!string.Equals(
                    previousSearchBase,
                    discovery.SearchBaseDn,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (computer.LastDiscoveredAt > discovery.ObservedAt)
            {
                continue;
            }

            var scanResult = CreateScanResult(
                context,
                scanRunId,
                computer,
                discovery.ObservedAt,
                CategoryStatus.Success,
                missing: true);

            var changeContext = new InventoryChangeContext(
                computer.Id,
                scanResult.Id,
                discovery.ObservedAt);

            var change = DirectoryInventoryUpdater.MarkMissing(
                computer,
                changeContext);

            if (change is not null)
            {
                context.InventoryChanges.Add(change);
            }

            missingCount++;
        }

        return missingCount;
    }

    private static ScanResult CreateScanResult(
    InventoryDbContext context,
    Guid scanRunId,
    Computer computer,
    DateTimeOffset observedAt,
    CategoryStatus categoryStatus,
    bool missing)
    {
        var result = new ScanResult
        {
            ScanRunId = scanRunId,

            ComputerId = computer.Id,

            Computer = computer,

            Status = ScanResultStatus.Pending,

            CategoryResults =
            [
                new CategoryResult
            {
                Category =
                    InventoryCategory.ActiveDirectory,

                Status = categoryStatus,

                Count = missing ? 0 : 1,

                ObservedAt = observedAt
            }
            ]
        };

        context.ScanResults.Add(result);

        return result;
    }
}