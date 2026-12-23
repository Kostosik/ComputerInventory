using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Collectors;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows;

public sealed class ComputerInventoryCollector(
    WindowsConnection connection,
    ComputerCollector computerCollector,
    ProcessorCollector processorCollector,
    MemoryCollector memoryCollector,
    MotherboardCollector motherboardCollector,
    BiosCollector biosCollector,
    PhysicalDiskCollector physicalDiskCollector,
    LogicalDiskCollector logicalDiskCollector,
    VideoAdapterCollector videoAdapterCollector,
    MonitorCollector monitorCollector,
    OperatingSystemCollector operatingSystemCollector,
    NetworkAdapterCollector networkAdapterCollector,
    InstalledApplicationCollector installedApplicationCollector)
{
    public ComputerInventoryResult Collect(
        Guid computerId,
        string computerName,
        TimeSpan connectionTimeout,
        TimeSpan queryTimeout,
        TimeSpan computerTimeout,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(computerName);

        var result = new ComputerInventoryResult
        {
            ComputerId = computerId,

            StartedAt = DateTimeOffset.UtcNow,

            CompletedAt = default,

            Status = ScanResultStatus.Running
        };

        using var timeoutSource =
            new CancellationTokenSource(computerTimeout);

        using var linkedSource =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken,
                timeoutSource.Token);

        var token = linkedSource.Token;

        try
        {
            token.ThrowIfCancellationRequested();

            using var session = connection.Connect(
                computerName,
                connectionTimeout);

            token.ThrowIfCancellationRequested();

            var computer = computerCollector.Collect(
                session, queryTimeout, token);

            result = result with
            {
                Computer = computer.Computer,

                CurrentUser = computer.CurrentUser
            };

            result = result with
            {
                Processors = processorCollector.Collect(
                    session, queryTimeout, token)
            };

            result = result with
            {
                MemoryModules = memoryCollector.Collect(
                    session, queryTimeout, token)
            };

            result = result with
            {
                Motherboard = motherboardCollector.Collect(
                    session, queryTimeout, token)
            };

            result = result with
            {
                Bios = biosCollector.Collect(
                    session, queryTimeout, token)
            };

            result = result with
            {
                PhysicalDisks = physicalDiskCollector.Collect(
                    session, queryTimeout, token)
            };

            result = result with
            {
                LogicalDisks = logicalDiskCollector.Collect(
                    session, queryTimeout, token)
            };

            result = result with
            {
                VideoAdapters = videoAdapterCollector.Collect(
                    session, queryTimeout, token)
            };

            result = result with
            {
                Monitors = monitorCollector.Collect(
                    session, queryTimeout, token)
            };

            result = result with
            {
                OperatingSystem = operatingSystemCollector.Collect(
                    session, queryTimeout, token)
            };

            result = result with
            {
                NetworkAdapters = networkAdapterCollector.Collect(
                    session, queryTimeout, token)
            };

            result = result with
            {
                InstalledApplications =
                    installedApplicationCollector.Collect(
                        session, queryTimeout, token)
            };

            token.ThrowIfCancellationRequested();

            return Complete(result);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return result with
            {
                Status = ScanResultStatus.Cancelled,

                CompletedAt = DateTimeOffset.UtcNow,

                ErrorMessage = "Inventory collection cancelled."
            };
        }
        catch (OperationCanceledException)
            when (timeoutSource.IsCancellationRequested)
        {
            return Complete(
                result,
                "Computer inventory timeout exceeded.");
        }
        catch (CimException exception)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return result with
                {
                    Status = ScanResultStatus.Cancelled,

                    CompletedAt = DateTimeOffset.UtcNow,

                    ErrorMessage = "Inventory collection cancelled."
                };
            }

            return Complete(
                result,
                timeoutSource.IsCancellationRequested
                    ? "Computer inventory timeout exceeded."
                    : exception.Message);
        }
    }

    private static ComputerInventoryResult Complete(
        ComputerInventoryResult result,
        string? errorMessage = null)
    {
        var categories = GetCategoryResults(result);

        var hasData = categories.Any(
            x => x?.Status is
                CategoryStatus.Success or
                CategoryStatus.Partial);

        var allSuccessful = categories.All(
            x => x?.Status == CategoryStatus.Success);

        var status =
            allSuccessful && errorMessage is null
                ? ScanResultStatus.Success
                : hasData
                    ? ScanResultStatus.Partial
                    : ScanResultStatus.Failed;

        return result with
        {
            Status = status,

            CompletedAt = DateTimeOffset.UtcNow,

            ErrorMessage = errorMessage
        };
    }

    private static CategoryResult?[] GetCategoryResults(
        ComputerInventoryResult result)
    {
        return
        [
            result.Computer?.Result,
            result.CurrentUser?.Result,
            result.Processors?.Result,
            result.MemoryModules?.Result,
            result.Motherboard?.Result,
            result.Bios?.Result,
            result.PhysicalDisks?.Result,
            result.LogicalDisks?.Result,
            result.VideoAdapters?.Result,
            result.Monitors?.Result,
            result.OperatingSystem?.Result,
            result.NetworkAdapters?.Result,
            result.InstalledApplications?.Result
        ];
    }
}