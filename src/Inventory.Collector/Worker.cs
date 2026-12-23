using Inventory.Collector.Scanning;
using Inventory.Collector.Scheduling;
using Inventory.Infrastructure.Persistence;

namespace Inventory.Collector;

public sealed class Worker(
    ScanRunQueue scanRunQueue,
    ScanCoordinator scanCoordinator,
    ScanScheduler scanScheduler,
    ILogger<Worker> logger)
    : BackgroundService
{
    private static readonly TimeSpan PollInterval =
        TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        logger.LogInformation("Inventory Collector started.");

        try
        {
            var recoveredCount =
                await scanRunQueue.RecoverInterruptedRunsAsync(
                    stoppingToken);

            logger.LogInformation(
                "Recovered interrupted scans: {Count}",
                recoveredCount);

            using var workerSource =
                CancellationTokenSource.CreateLinkedTokenSource(
                    stoppingToken);

            var queueTask =
                ProcessQueueAsync(workerSource.Token);

            var schedulerTask =
                ProcessScheduleAsync(workerSource.Token);

            await Task.WhenAny(
                queueTask,
                schedulerTask);

            await workerSource.CancelAsync();

            await Task.WhenAll(
                queueTask,
                schedulerTask);
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Штатная остановка Collector.
        }
        catch (Exception exception)
        {
            logger.LogCritical(
                exception,
                "Inventory Collector stopped due to a critical error.");

            throw;
        }
        finally
        {
            logger.LogInformation(
                "Inventory Collector stopped.");
        }
    }

    private async Task ProcessQueueAsync(
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var scanRun =
                await scanRunQueue.TryClaimNextAsync(
                    cancellationToken);

            if (scanRun is null)
            {
                await Task.Delay(
                    PollInterval,
                    cancellationToken);

                continue;
            }

            logger.LogInformation(
                "Scan {ScanRunId} claimed. Trigger: {TriggerType}",
                scanRun.Id,
                scanRun.TriggerType);

            await scanCoordinator.ExecuteAsync(
                scanRun,
                cancellationToken);
        }
    }

    private async Task ProcessScheduleAsync(
        CancellationToken cancellationToken)
    {
        using var timer =
            new PeriodicTimer(PollInterval);

        do
        {
            cancellationToken.ThrowIfCancellationRequested();

            await scanRunQueue
                .CancelRequestedPendingRunsAsync(
                    cancellationToken);

            try
            {
                await scanScheduler.TickAsync(
                    cancellationToken);
            }
            catch (TimeZoneNotFoundException exception)
            {
                logger.LogError(
                    exception,
                    "Invalid schedule time zone.");
            }
            catch (InvalidTimeZoneException exception)
            {
                logger.LogError(
                    exception,
                    "Invalid schedule time zone.");
            }
        }
        while (await timer.WaitForNextTickAsync(
            cancellationToken));
    }
}