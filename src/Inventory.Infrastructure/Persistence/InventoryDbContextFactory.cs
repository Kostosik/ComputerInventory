using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Inventory.Infrastructure.Persistence;

public sealed class InventoryDbContextFactory
    : IDesignTimeDbContextFactory<InventoryDbContext>
{
    public InventoryDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "INVENTORY_MIGRATION_CONNECTION");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Environment variable " +
                "'INVENTORY_MIGRATION_CONNECTION' " +
                "is not configured.");
        }

        var options =
            new DbContextOptionsBuilder<InventoryDbContext>()
                .UseNpgsql(connectionString)
                .Options;

        return new InventoryDbContext(options);
    }
}