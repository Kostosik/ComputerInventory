using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

public sealed class ScanResultManager(
    IDbContextFactory<InventoryDbContext> contextFactory)
{
    public async Task<bool> TryStartAsync(
    Guid scanResultId,
    CancellationToken cancellationToken = default)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var startedAt = DateTimeOffset.UtcNow;

        var affected = await context.ScanResults
            .Where(x =>
                x.Id == scanResultId &&
                x.Status == ScanResultStatus.Pending &&
                x.ScanRun.Status == ScanRunStatus.Running)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        ScanResultStatus.Running)
                    .SetProperty(
                        x => x.StartedAt,
                        startedAt),
                cancellationToken);

        return affected == 1;
    }

    internal static CategoryResult[] CompleteCategories(
        CategoryResult[] existing)
    {
        var byCategory = existing.ToDictionary(
            x => x.Category);

        return Enum.GetValues<InventoryCategory>()
            .Select(category =>
                byCategory.TryGetValue(
                    category,
                    out var result)
                    ? result
                    : new CategoryResult
                    {
                        Category = category,
                        Status = CategoryStatus.NotCollected
                    })
            .ToArray();
    }

    private async Task<bool> FinishWithoutInventoryAsync(
    Guid scanResultId,
    ScanResultStatus expectedStatus,
    ScanResultStatus finalStatus,
    string reason,
    CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var scanResult = await context.ScanResults
            .AsNoTracking()
            .Where(x =>
                x.Id == scanResultId &&
                x.Status == expectedStatus &&
                x.ScanRun.Status == ScanRunStatus.Running)
            .SingleOrDefaultAsync(cancellationToken);

        if (scanResult is null)
        {
            return false;
        }

        var categories = CompleteCategories(
            scanResult.CategoryResults);

        var completedAt = DateTimeOffset.UtcNow;

        var affected = await context.ScanResults
            .Where(x =>
                x.Id == scanResultId &&
                x.Status == expectedStatus &&
                x.ScanRun.Status == ScanRunStatus.Running)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        finalStatus)
                    .SetProperty(
                        x => x.CompletedAt,
                        completedAt)
                    .SetProperty(
                        x => x.ErrorMessage,
                        reason)
                    .SetProperty(
                        x => x.CategoryResults,
                        categories),
                cancellationToken);

        return affected == 1;
    }

    public Task<bool> SkipAsync(
    Guid scanResultId,
    string reason,
    CancellationToken cancellationToken = default)
    {
        return FinishWithoutInventoryAsync(
            scanResultId,
            ScanResultStatus.Pending,
            ScanResultStatus.Skipped,
            reason,
            cancellationToken);
    }

    public Task<bool> FailAsync(
    Guid scanResultId,
    string reason,
    CancellationToken cancellationToken = default)
    {
        return FinishWithoutInventoryAsync(
            scanResultId,
            ScanResultStatus.Running,
            ScanResultStatus.Failed,
            reason,
            cancellationToken);
    }

    public Task<bool> CancelPendingAsync(
    Guid scanResultId,
    CancellationToken cancellationToken = default)
    {
        return FinishWithoutInventoryAsync(
            scanResultId,
            ScanResultStatus.Pending,
            ScanResultStatus.Cancelled,
            "Inventory collection cancelled before start.",
            cancellationToken);
    }
}