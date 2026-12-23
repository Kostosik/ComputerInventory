using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Core.Models.Inventory;
using Inventory.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

public sealed class InventoryUpdater(
    IDbContextFactory<InventoryDbContext> contextFactory)
{
    public async Task<bool> UpdateAsync(
    Guid scanResultId,
    ComputerInventoryResult result,
    CancellationToken cancellationToken = default)
    {
        ValidateResult(result);

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        await using var transaction =
            await context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

        var scanResult = await context.ScanResults
            .Include(x => x.ScanRun)
            .SingleAsync(
                x => x.Id == scanResultId,
                cancellationToken);

        if (scanResult.ComputerId != result.ComputerId)
        {
            throw new InvalidOperationException(
                "Inventory result belongs to another computer.");
        }

        // Повторная обработка завершённого результата.
        if (IsCompleted(scanResult.Status))
        {
            return false;
        }

        if (scanResult.Status != ScanResultStatus.Running)
        {
            throw new InvalidOperationException(
                "Scan result must be running.");
        }

        if (scanResult.ScanRun.Status != ScanRunStatus.Running)
        {
            throw new InvalidOperationException(
                "Scan run must be running.");
        }

        var computer = await LoadComputerAsync(
            context,
            result.ComputerId,
            cancellationToken);

        if (computer.LastScanAt is { } lastScanAt &&
            result.StartedAt < lastScanAt)
        {
            throw new InvalidOperationException(
                "Inventory result is older than current state.");
        }

        var changeContext = new InventoryChangeContext(
            computer.Id,
            scanResult.Id,
            result.CompletedAt);

        var changes = new List<InventoryChange>();

        SingletonInventoryUpdater.Update(
            computer,
            result,
            changeContext,
            changes);

        CollectionInventoryUpdater.Update(
            computer,
            result,
            changeContext,
            changes);

        context.InventoryChanges.AddRange(changes);

        CompleteScanResult(scanResult, result);

        UpdateComputerScanState(computer, result);

        await context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    private static Task<Computer> LoadComputerAsync(
    InventoryDbContext context,
    Guid computerId,
    CancellationToken cancellationToken)
    {
        return context.Computers
            .AsTracking()
            .Include(x => x.Motherboard)
            .Include(x => x.BiosInfo)
            .Include(x => x.OperatingSystem)
            .Include(x => x.Processors)
            .Include(x => x.MemoryModules)
            .Include(x => x.PhysicalDisks)
            .Include(x => x.LogicalDisks)
            .Include(x => x.VideoAdapters)
            .Include(x => x.Monitors)
            .Include(x => x.NetworkAdapters)
            .Include(x => x.InstalledApplications)
            .AsSplitQuery()
            .SingleAsync(
                x => x.Id == computerId,
                cancellationToken);
    }

    private static void CompleteScanResult(
    ScanResult scanResult,
    ComputerInventoryResult result)
    {
        var directoryResult = scanResult.CategoryResults
            .SingleOrDefault(
                x => x.Category ==
                    InventoryCategory.ActiveDirectory);

        directoryResult ??= new CategoryResult
        {
            Category = InventoryCategory.ActiveDirectory,
            Status = CategoryStatus.NotCollected
        };

        scanResult.CategoryResults =
        [
            directoryResult,
        .. result.GetCategoryResults()
        ];

        scanResult.Status = result.Status;

        scanResult.StartedAt ??= result.StartedAt;

        scanResult.CompletedAt = result.CompletedAt;

        scanResult.ErrorMessage = result.ErrorMessage;
    }

    private static void UpdateComputerScanState(
    Computer computer,
    ComputerInventoryResult result)
    {
        computer.LastScanAt = result.CompletedAt;

        computer.LastScanStatus = result.Status;

        if (result.Status == ScanResultStatus.Success)
        {
            computer.LastSuccessfulScanAt =
                result.CompletedAt;
        }
    }

    private static bool IsCompleted(
        ScanResultStatus status)
    {
        return status is
            ScanResultStatus.Success or
            ScanResultStatus.Partial or
            ScanResultStatus.Failed or
            ScanResultStatus.Unreachable or
            ScanResultStatus.Cancelled or
            ScanResultStatus.Skipped;
    }

    private static void ValidateResult(
        ComputerInventoryResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.ComputerId == Guid.Empty)
        {
            throw new ArgumentException(
                "Computer identifier is empty.");
        }

        if (!IsCompleted(result.Status) ||
    result.Status == ScanResultStatus.Skipped)
        {
            throw new ArgumentException(
                "Inventory result is not completed.");
        }

        if (result.StartedAt == default ||
            result.CompletedAt == default ||
            result.CompletedAt < result.StartedAt)
        {
            throw new ArgumentException(
                "Invalid inventory timestamps.");
        }

        if (result.Status == ScanResultStatus.Success &&
            result.GetCategoryResults().Any(
                x => x.Status != CategoryStatus.Success))
        {
            throw new ArgumentException(
                "Successful inventory contains incomplete categories.");
        }
    }
}