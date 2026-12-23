using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.ActiveDirectory;

public sealed class ComputerDiscoveryUpdater(
    IDbContextFactory<InventoryDbContext> contextFactory)
{
    public async Task<DirectoryUpdateResult> UpdateAsync(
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

            UpdateComputer(
                computer,
                discovered,
                discovery.ObservedAt,
                directoryStatus);

            UpdateDirectoryInfo(
                computer,
                discovered);

            if (detectMissing)
            {
                computer.DirectoryInfo!.LastDiscoverySearchBaseDn =
                    discovery.SearchBaseDn;
            }
        }

        var missingCount = detectMissing
            ? await MarkMissingAsync(
                context,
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

            computer.DirectoryStatus =
                DirectoryStatus.Missing;

            missingCount++;
        }

        return missingCount;
    }
}