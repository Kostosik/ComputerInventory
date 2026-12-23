using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Collector.Scheduling;

public sealed class ScanScheduler(
    IDbContextFactory<InventoryDbContext> contextFactory,
    ScanRunQueue scanRunQueue,
    ILogger<ScanScheduler> logger)
{
    private DateTime? _lastProcessedSlot;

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

    private async Task<bool> HasScheduledRunAsync(
    DateTimeOffset windowStart,
    DateTimeOffset windowEnd,
    CancellationToken cancellationToken)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync(
                cancellationToken);

        return await context.ScanRuns.AnyAsync(
            x =>
                x.TriggerType == ScanTriggerType.Scheduled &&
                x.CreatedAt >= windowStart &&
                x.CreatedAt < windowEnd,
            cancellationToken);
    }

    public async Task TickAsync(
    CancellationToken cancellationToken = default)
    {
        var settings = await LoadSettingsAsync(
            cancellationToken);

        if (!settings.ScheduleEnabled)
        {
            return;
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            settings.TimeZone);

        var utcNow = DateTimeOffset.UtcNow;

        var localNow = TimeZoneInfo.ConvertTime(
            utcNow,
            timeZone);

        if (localNow.DayOfWeek != settings.ScheduleDay)
        {
            return;
        }

        var scheduledTime = settings.ScheduleTime;

        if (localNow.Hour != scheduledTime.Hour ||
            localNow.Minute != scheduledTime.Minute)
        {
            return;
        }

        var localSlot = new DateTime(
            localNow.Year,
            localNow.Month,
            localNow.Day,
            scheduledTime.Hour,
            scheduledTime.Minute,
            0,
            DateTimeKind.Unspecified);

        if (_lastProcessedSlot == localSlot)
        {
            return;
        }

        var windowStart = new DateTimeOffset(
            localSlot,
            localNow.Offset)
            .ToUniversalTime();

        var windowEnd = windowStart.AddMinutes(1);

        // Учитываем повторяющееся локальное время
        // при переходе на зимнее время.
        if (timeZone.IsAmbiguousTime(localSlot))
        {
            var offsets =
                timeZone.GetAmbiguousTimeOffsets(localSlot);

            windowStart = new DateTimeOffset(
                localSlot,
                offsets.Max())
                .ToUniversalTime();

            windowEnd = new DateTimeOffset(
                localSlot,
                offsets.Min())
                .ToUniversalTime()
                .AddMinutes(1);
        }

        if (await HasScheduledRunAsync(
                windowStart,
                windowEnd,
                cancellationToken))
        {
            _lastProcessedSlot = localSlot;

            return;
        }

        if (await scanRunQueue.HasActiveRunAsync(
                cancellationToken))
        {
            _lastProcessedSlot = localSlot;

            logger.LogInformation(
                "Scheduled scan skipped. " +
                "Another scan is pending or running.");

            return;
        }

        var scope = new ScanScope
        {
            Type = ScanScopeType.All,

            SearchBaseDn = settings.SearchBaseDn,

            ComputerIds = []
        };

        var scanRunId = await scanRunQueue.EnqueueAsync(
            ScanTriggerType.Scheduled,
            scope,
            requestedBy: null,
            cancellationToken: cancellationToken);

        _lastProcessedSlot = localSlot;

        logger.LogInformation(
            "Scheduled scan {ScanRunId} created. " +
            "Scheduled local time: {ScheduledTime}. " +
            "Time zone: {TimeZone}",
            scanRunId,
            localSlot,
            settings.TimeZone);
    }
}