using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Windows;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Collector.Scanning;

public sealed class ScanCoordinator(
    IDbContextFactory<InventoryDbContext> contextFactory,
    ScanRunQueue scanRunQueue,
    ScanScopePreparer scopePreparer,
    ScanResultManager resultManager,
    ComputerInventoryCollector inventoryCollector,
    InventoryUpdater inventoryUpdater,
    IConfiguration configuration,
    ILogger<ScanCoordinator> logger)
{
    private async Task<InventorySettings> LoadSettingsAsync(
    CancellationToken cancellationToken)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        return await context.InventorySettings
            .AsNoTracking()
            .SingleAsync(
                x => x.Id == InventorySettings.SingletonId,
                cancellationToken);
    }

    public async Task ExecuteAsync(
    ScanRun scanRun,
    CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scanRun);

        if (scanRun.Status != ScanRunStatus.Running)
        {
            throw new InvalidOperationException(
                "Scan run must be running.");
        }

        using var scanSource =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        using var monitorSource =
            new CancellationTokenSource();

        var monitorTask = MonitorCancellationAsync(
            scanRun.Id,
            scanSource,
            monitorSource.Token);

        var executionTask = ExecuteCoreAsync(
            scanRun,
            scanSource.Token);

        var finalStatus = ScanRunStatus.Completed;

        string? errorMessage = null;

        try
        {
            var first = await Task.WhenAny(
                executionTask,
                monitorTask);

            if (first == monitorTask)
            {
                // Если монитор завершился с ошибкой,
                // исключение попадёт в catch.
                await monitorTask;
            }

            await executionTask;

            scanSource.Token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException)
            when (scanSource.IsCancellationRequested)
        {
            finalStatus = ScanRunStatus.Cancelled;

            errorMessage = "Scan cancelled.";
        }
        catch (Exception exception)
        {
            finalStatus = ScanRunStatus.Failed;

            errorMessage = exception.Message;

            logger.LogError(
                exception,
                "Scan {ScanRunId} failed.",
                scanRun.Id);
        }
        finally
        {
            await scanSource.CancelAsync();

            await monitorSource.CancelAsync();

            try
            {
                await executionTask;
            }
            catch
            {
                // Ошибка выполнения уже обработана
                // либо выполнение было остановлено.
            }

            try
            {
                await monitorTask;
            }
            catch (OperationCanceledException)
                when (monitorSource.IsCancellationRequested)
            {
                // Штатная остановка монитора.
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Cancellation monitor failed for scan {ScanRunId}.",
                    scanRun.Id);

                finalStatus = ScanRunStatus.Failed;

                errorMessage = exception.Message;
            }
        }

        using var completionSource =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        var completed = await scanRunQueue.CompleteAsync(
            scanRun.Id,
            finalStatus,
            errorMessage,
            completionSource.Token);

        if (!completed)
        {
            throw new InvalidOperationException(
                "Scan run could not be finalized.");
        }

        logger.LogInformation(
            "Scan {ScanRunId} finalized.",
            scanRun.Id);
    }

    private async Task ScanComputerAsync(
    ScanTarget target,
    InventorySettings settings,
    CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!target.CanScan)
        {
            await SkipComputerAsync(
                target,
                cancellationToken);

            return;
        }

        var started = await resultManager.TryStartAsync(
            target.ScanResultId,
            cancellationToken);

        if (!started)
        {
            throw new InvalidOperationException(
                $"Could not start scan result " +
                $"{target.ScanResultId}.");
        }

        logger.LogInformation(
            "Scanning computer {Hostname} ({Fqdn})",
            target.Hostname,
            target.Fqdn);

        try
        {
            var result = inventoryCollector.Collect(
                target.ComputerId,
                target.Fqdn!,
                TimeSpan.FromSeconds(
                    settings.ConnectionTimeout),
                TimeSpan.FromSeconds(
                    settings.QueryTimeout),
                TimeSpan.FromSeconds(
                    settings.ComputerTimeout),
                cancellationToken);

            using var persistenceSource =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(30));

            var applied = await inventoryUpdater.UpdateAsync(
                target.ScanResultId,
                result,
                persistenceSource.Token);

            if (!applied)
            {
                throw new InvalidOperationException(
                    "Inventory result was already completed.");
            }

            logger.LogInformation(
                "Computer {Hostname} completed. Status: {Status}",
                target.Hostname,
                result.Status);
        }
        catch (Exception exception)
        {
            await HandleComputerFailureAsync(
                target,
                exception);
        }
    }

    private async Task SkipComputerAsync(
    ScanTarget target,
    CancellationToken cancellationToken)
    {
        var reason = target.DirectoryStatus switch
        {
            DirectoryStatus.Disabled =>
                "Computer account is disabled.",

            DirectoryStatus.Missing =>
                "Computer is missing from Active Directory scope.",

            _ =>
                "Computer FQDN is not available."
        };

        var skipped = await resultManager.SkipAsync(
            target.ScanResultId,
            reason,
            cancellationToken);

        if (!skipped)
        {
            throw new InvalidOperationException(
                $"Could not skip scan result " +
                $"{target.ScanResultId}.");
        }

        logger.LogInformation(
            "Computer {Hostname} skipped. Reason: {Reason}",
            target.Hostname,
            reason);
    }

    private async Task HandleComputerFailureAsync(
    ScanTarget target,
    Exception exception)
    {
        logger.LogError(
            exception,
            "Inventory collection or persistence failed " +
            "for computer {Hostname}",
            target.Hostname);

        using var failureSource =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        var failed = await resultManager.FailAsync(
            target.ScanResultId,
            exception.Message,
            failureSource.Token);

        if (!failed)
        {
            throw new InvalidOperationException(
                $"Could not finalize failed scan result " +
                $"{target.ScanResultId}.",
                exception);
        }
    }

    private async Task MonitorCancellationAsync(
    Guid scanRunId,
    CancellationTokenSource scanSource,
    CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(5));

        while (!cancellationToken.IsCancellationRequested)
        {
            var requested =
                await scanRunQueue.IsCancellationRequestedAsync(
                    scanRunId,
                    cancellationToken);

            if (requested)
            {
                logger.LogInformation(
                    "Cancellation requested for scan {ScanRunId}",
                    scanRunId);

                await scanSource.CancelAsync();

                return;
            }

            if (!await timer.WaitForNextTickAsync(
                    cancellationToken))
            {
                return;
            }
        }
    }

    private async Task ExecuteCoreAsync(
    ScanRun scanRun,
    CancellationToken cancellationToken)
    {
        var settings = await LoadSettingsAsync(
            cancellationToken);

        var targets = await scopePreparer.PrepareAsync(
            scanRun,
            cancellationToken);

        var maxTargets = configuration.GetValue<int?>(
    "Scanning:MaxTargetsPerRun");

        if (maxTargets is <= 0)
        {
            throw new InvalidOperationException(
                "MaxTargetsPerRun must be positive.");
        }

        if (maxTargets.HasValue &&
            targets.Count > maxTargets.Value)
        {
            throw new InvalidOperationException(
                $"Scan target limit exceeded. " +
                $"Targets: {targets.Count}. " +
                $"Limit: {maxTargets.Value}.");
        }

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism =
                settings.MaxConcurrency,

            CancellationToken =
                cancellationToken
        };

        await Parallel.ForEachAsync(
            targets,
            options,
            async (target, token) =>
            {
                await ScanComputerAsync(
                    target,
                    settings,
                    token);
            });

        cancellationToken.ThrowIfCancellationRequested();

        logger.LogInformation(
            "Scan {ScanRunId} processed {TargetCount} targets.",
            scanRun.Id,
            targets.Count);
    }
}