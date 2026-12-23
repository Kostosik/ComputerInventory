using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Infrastructure.Persistence;

public static class PersistenceExtensions
{
    public static IServiceCollection AddInventoryPersistence(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            connectionString);

        services.AddDbContextFactory<InventoryDbContext>(
            options =>
            {
                options.UseNpgsql(connectionString);
            });
        services.AddSingleton<ScanRunQueue>();
        services.AddSingleton<ScanResultManager>();
        return services;
    }
}