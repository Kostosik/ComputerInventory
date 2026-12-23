using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;

namespace Inventory.Infrastructure.Persistence;

public sealed class ScanRunQueue(
    IDbContextFactory<InventoryDbContext> contextFactory)
{
    public async Task<Guid> EnqueueAsync(
    ScanTriggerType triggerType,
    ScanScope scope,
    string? requestedBy,
    CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (!Enum.IsDefined(triggerType))
        {
            throw new ArgumentOutOfRangeException(
                nameof(triggerType));
        }

        ValidateScope(scope);

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var scanRun = new ScanRun
        {
            TriggerType = triggerType,

            Status = ScanRunStatus.Pending,

            Scope = scope with
            {
                SearchBaseDn = scope.SearchBaseDn?.Trim(),
                ComputerIds = scope.ComputerIds.ToArray()
            },

            RequestedBy = requestedBy,

            CreatedAt = DateTimeOffset.UtcNow
        };

        context.ScanRuns.Add(scanRun);

        await context.SaveChangesAsync(cancellationToken);

        return scanRun.Id;
    }

    private static void ValidateScope(ScanScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope.ComputerIds);

        if (scope.ComputerIds.Any(x => x == Guid.Empty))
        {
            throw new ArgumentException(
                "Computer identifier is empty.");
        }

        if (scope.ComputerIds.Distinct().Count() !=
            scope.ComputerIds.Length)
        {
            throw new ArgumentException(
                "Duplicate computer identifiers.");
        }

        var valid = scope.Type switch
        {
            ScanScopeType.All =>
                scope.ComputerIds.Length == 0,

            ScanScopeType.OrganizationalUnit =>
                !string.IsNullOrWhiteSpace(scope.SearchBaseDn) &&
                scope.ComputerIds.Length == 0,

            ScanScopeType.SelectedComputers =>
                scope.ComputerIds.Length > 0 &&
                string.IsNullOrWhiteSpace(scope.SearchBaseDn),

            ScanScopeType.SingleComputer =>
                scope.ComputerIds.Length == 1 &&
                string.IsNullOrWhiteSpace(scope.SearchBaseDn),

            _ => false
        };

        if (!valid)
        {
            throw new ArgumentException(
                $"Invalid scan scope: {scope.Type}.");
        }
    }

    public async Task<ScanRun?> TryClaimNextAsync(
    CancellationToken cancellationToken = default)
    {
        await CancelRequestedPendingRunsAsync(
    cancellationToken);

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var hasRunning = await context.ScanRuns.AnyAsync(
            x => x.Status == ScanRunStatus.Running,
            cancellationToken);

        if (hasRunning)
        {
            return null;
        }

        var candidateId = await context.ScanRuns
            .Where(x =>
                x.Status == ScanRunStatus.Pending &&
                x.CancellationRequestedAt == null)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (candidateId is null)
        {
            return null;
        }

        var startedAt = DateTimeOffset.UtcNow;

        try
        {
            var affected = await context.ScanRuns
                .Where(x =>
                    x.Id == candidateId.Value &&
                    x.Status == ScanRunStatus.Pending &&
                    x.CancellationRequestedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            x => x.Status,
                            ScanRunStatus.Running)
                        .SetProperty(
                            x => x.StartedAt,
                            startedAt),
                    cancellationToken);

            if (affected == 0)
            {
                return null;
            }
        }
        catch (PostgresException exception)
            when (
                exception.SqlState ==
                    PostgresErrorCodes.UniqueViolation &&
                exception.ConstraintName ==
                    "UX_ScanRuns_SingleRunning")
        {
            return null;
        }

        return await context.ScanRuns
            .AsNoTracking()
            .SingleAsync(
                x => x.Id == candidateId.Value,
                cancellationToken);
    }

    public async Task<bool> HasActiveRunAsync(
    CancellationToken cancellationToken = default)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        return await context.ScanRuns.AnyAsync(
            x => x.Status == ScanRunStatus.Pending ||
                 x.Status == ScanRunStatus.Running,
            cancellationToken);
    }

    public async Task<bool> CompleteAsync(
    Guid scanRunId,
    ScanRunStatus status,
    string? errorMessage = null,
    CancellationToken cancellationToken = default)
    {
        if (status is not (
            ScanRunStatus.Completed or
            ScanRunStatus.Failed or
            ScanRunStatus.Cancelled))
        {
            throw new ArgumentOutOfRangeException(
                nameof(status));
        }

        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        await using var transaction =
            await context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var scanRun = await context.ScanRuns
            .SingleOrDefaultAsync(
                x => x.Id == scanRunId &&
                     x.Status == ScanRunStatus.Running,
                cancellationToken);

        if (scanRun is null)
        {
            return false;
        }

        if (status == ScanRunStatus.Completed &&
            scanRun.CancellationRequestedAt != null)
        {
            status = ScanRunStatus.Cancelled;

            errorMessage = "Scan cancellation requested.";
        }

        var unfinishedResults = await context.ScanResults
            .Where(x =>
                x.ScanRunId == scanRunId &&
                (x.Status == ScanResultStatus.Pending ||
                 x.Status == ScanResultStatus.Running))
            .ToListAsync(cancellationToken);

        if (status == ScanRunStatus.Completed &&
            unfinishedResults.Count > 0)
        {
            throw new InvalidOperationException(
                "Scan contains unfinished results.");
        }

        var completedAt = DateTimeOffset.UtcNow;

        foreach (var result in unfinishedResults)
        {
            result.Status =
                status == ScanRunStatus.Cancelled
                    ? ScanResultStatus.Cancelled
                    : ScanResultStatus.Failed;

            result.CompletedAt = completedAt;

            result.ErrorMessage =
                errorMessage ?? "Scan interrupted.";

            result.CategoryResults =
                ScanResultManager.CompleteCategories(
                    result.CategoryResults);
        }

        scanRun.Status = status;

        scanRun.CompletedAt = completedAt;

        scanRun.ErrorMessage = errorMessage;

        await context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task<int> RecoverInterruptedRunsAsync(
    CancellationToken cancellationToken = default)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var interruptedIds = await context.ScanRuns
            .Where(x => x.Status == ScanRunStatus.Running)
            .Select(x => x.Id)
            .ToArrayAsync(cancellationToken);

        var recoveredCount = 0;

        foreach (var scanRunId in interruptedIds)
        {
            var recovered = await CompleteAsync(
                scanRunId,
                ScanRunStatus.Failed,
                "Collector stopped before scan completion.",
                cancellationToken);

            if (recovered)
            {
                recoveredCount++;
            }
        }

        return recoveredCount;
    }

    public async Task<bool> RequestCancellationAsync(
    Guid scanRunId,
    CancellationToken cancellationToken = default)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var requestedAt = DateTimeOffset.UtcNow;

        var affected = await context.ScanRuns
            .Where(x =>
                x.Id == scanRunId &&
                (x.Status == ScanRunStatus.Pending ||
                 x.Status == ScanRunStatus.Running) &&
                x.CancellationRequestedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.CancellationRequestedAt,
                        requestedAt),
                cancellationToken);

        return affected == 1;
    }

    public async Task<bool> IsCancellationRequestedAsync(
    Guid scanRunId,
    CancellationToken cancellationToken = default)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        return await context.ScanRuns.AnyAsync(
            x => x.Id == scanRunId &&
                 x.CancellationRequestedAt != null,
            cancellationToken);
    }

    public async Task<int> CancelRequestedPendingRunsAsync(
    CancellationToken cancellationToken = default)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        var completedAt = DateTimeOffset.UtcNow;

        return await context.ScanRuns
            .Where(x =>
                x.Status == ScanRunStatus.Pending &&
                x.CancellationRequestedAt != null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        ScanRunStatus.Cancelled)
                    .SetProperty(
                        x => x.CompletedAt,
                        completedAt)
                    .SetProperty(
                        x => x.ErrorMessage,
                        "Scan cancelled before start."),
                cancellationToken);
    }
}