using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Collector.Scanning;

public sealed class ScanScopePreparer(
    IDbContextFactory<InventoryDbContext> contextFactory,
    DirectoryDiscoveryService directoryDiscovery,
    IConfiguration configuration,
    ILogger<ScanScopePreparer> logger)
{
    public async Task<IReadOnlyList<ScanTarget>> PrepareAsync(
    ScanRun scanRun,
    CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scanRun);

        if (scanRun.Status != ScanRunStatus.Running)
        {
            throw new InvalidOperationException(
                "Scan run must be running.");
        }

        logger.LogInformation(
            "Preparing scan {ScanRunId}. Scope: {ScopeType}",
            scanRun.Id,
            scanRun.Scope.Type);

        switch (scanRun.Scope.Type)
        {
            case ScanScopeType.All:
            case ScanScopeType.OrganizationalUnit:

                await PrepareDirectoryScopeAsync(
                    scanRun,
                    cancellationToken);

                break;

            case ScanScopeType.SelectedComputers:
            case ScanScopeType.SingleComputer:

                await PrepareSelectedComputersAsync(
                    scanRun,
                    cancellationToken);

                break;

            default:

                throw new InvalidOperationException(
                    $"Unsupported scan scope: " +
                    $"{scanRun.Scope.Type}.");
        }

        var targets = await LoadTargetsAsync(
            scanRun.Id,
            cancellationToken);

        logger.LogInformation(
            "Scan {ScanRunId} prepared. " +
            "Targets: {TargetCount}. " +
            "Eligible: {EligibleCount}. " +
            "Skipped: {SkippedCount}",
            scanRun.Id,
            targets.Count,
            targets.Count(x => x.CanScan),
            targets.Count(x => !x.CanScan));

        return targets;
    }

    private async Task PrepareDirectoryScopeAsync(
    ScanRun scanRun,
    CancellationToken cancellationToken)
    {
        var domainController =
            configuration["ActiveDirectory:DomainController"];

        if (string.IsNullOrWhiteSpace(domainController))
        {
            throw new InvalidOperationException(
                "Active Directory domain controller " +
                "is not configured.");
        }

        var searchBase = scanRun.Scope.SearchBaseDn;

        if (scanRun.Scope.Type ==
                ScanScopeType.OrganizationalUnit &&
            string.IsNullOrWhiteSpace(searchBase))
        {
            throw new InvalidOperationException(
                "Organizational unit search base is required.");
        }

        await directoryDiscovery.DiscoverAsync(
            scanRun.Id,
            domainController.Trim(),
            searchBase,
            cancellationToken);
    }

    private async Task PrepareSelectedComputersAsync(
    ScanRun scanRun,
    CancellationToken cancellationToken)
    {
        var computerIds = scanRun.Scope.ComputerIds;

        if (computerIds.Length == 0 ||
            computerIds.Any(x => x == Guid.Empty) ||
            computerIds.Distinct().Count() != computerIds.Length)
        {
            throw new InvalidOperationException(
                "Invalid selected computer identifiers.");
        }

        if (scanRun.Scope.Type == ScanScopeType.SingleComputer &&
            computerIds.Length != 1)
        {
            throw new InvalidOperationException(
                "Single computer scope requires one computer.");
        }

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var isRunning = await context.ScanRuns.AnyAsync(
            x => x.Id == scanRun.Id &&
                 x.Status == ScanRunStatus.Running,
            cancellationToken);

        if (!isRunning)
        {
            throw new InvalidOperationException(
                "Scan run is not running.");
        }

        var hasResults = await context.ScanResults.AnyAsync(
            x => x.ScanRunId == scanRun.Id,
            cancellationToken);

        if (hasResults)
        {
            throw new InvalidOperationException(
                "Scan results have already been initialized.");
        }

        var existingIds = await context.Computers
            .Where(x => computerIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToArrayAsync(cancellationToken);

        if (existingIds.Length != computerIds.Length)
        {
            throw new InvalidOperationException(
                "One or more selected computers do not exist.");
        }

        var results = existingIds.Select(computerId =>
            new ScanResult
            {
                ScanRunId = scanRun.Id,

                ComputerId = computerId,

                Status = ScanResultStatus.Pending,

                CategoryResults =
                [
                    new CategoryResult
                {
                    Category =
                        InventoryCategory.ActiveDirectory,

                    Status = CategoryStatus.NotCollected
                }
                ]
            });

        context.ScanResults.AddRange(results);

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<ScanTarget>> LoadTargetsAsync(
    Guid scanRunId,
    CancellationToken cancellationToken)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        return await context.ScanResults
            .AsNoTracking()
            .Where(x =>
                x.ScanRunId == scanRunId &&
                x.Status == ScanResultStatus.Pending)
            .OrderBy(x => x.Computer.Hostname)
            .ThenBy(x => x.ComputerId)
            .Select(x => new ScanTarget
            {
                ScanResultId = x.Id,

                ComputerId = x.ComputerId,

                Hostname = x.Computer.Hostname,

                Fqdn = x.Computer.Fqdn,

                DirectoryStatus = x.Computer.DirectoryStatus
            })
            .ToListAsync(cancellationToken);
    }
}