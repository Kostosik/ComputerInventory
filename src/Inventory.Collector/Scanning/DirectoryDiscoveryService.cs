using Inventory.Core.Models;
using Inventory.Infrastructure.ActiveDirectory;

namespace Inventory.Collector.Scanning;

public sealed class DirectoryDiscoveryService(
    ActiveDirectoryDiscovery discovery,
    ComputerDiscoveryUpdater updater,
    ILogger<DirectoryDiscoveryService> logger)
{
    public async Task<DirectoryUpdateResult> DiscoverAsync(
        Guid scanRunId,
        string domainController,
        string? searchBase,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            domainController);

        cancellationToken.ThrowIfCancellationRequested();

        logger.LogInformation(
            "Starting Active Directory discovery. " +
            "Domain controller: {DomainController}. " +
            "Search base: {SearchBase}",
            domainController,
            searchBase ?? "(default naming context)");

        var discoveryResult = discovery.Discover(
            domainController,
            searchBase,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        logger.LogInformation(
            "Active Directory discovery completed. " +
            "Search base: {SearchBase}. " +
            "Computers: {ComputerCount}",
            discoveryResult.SearchBaseDn,
            discoveryResult.Computers.Count);

        var updateResult = await updater.UpdateAsync(
            scanRunId,
            discoveryResult,
            detectMissing: true,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Directory inventory updated. " +
            "Discovered: {DiscoveredCount}. " +
            "Created: {CreatedCount}. " +
            "Existing: {ExistingCount}. " +
            "Active: {ActiveCount}. " +
            "Disabled: {DisabledCount}. " +
            "Missing: {MissingCount}",
            updateResult.DiscoveredCount,
            updateResult.CreatedCount,
            updateResult.ExistingCount,
            updateResult.ActiveCount,
            updateResult.DisabledCount,
            updateResult.MissingCount);

        return updateResult;
    }
}