using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class InventoryChangeConfiguration
    : IEntityTypeConfiguration<InventoryChange>
{
    public void Configure(
        EntityTypeBuilder<InventoryChange> builder)
    {
        builder.ToTable("InventoryChanges");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.OldValues)
            .HasColumnType("jsonb");

        builder.Property(x => x.NewValues)
            .HasColumnType("jsonb");

        builder.HasIndex(x => new
        {
            x.ComputerId,
            x.DetectedAt
        });

        builder.HasIndex(x => x.DetectedAt);

        builder.HasIndex(x => new
        {
            x.ScanResultId,
            x.Category,
            x.ComponentKey
        })
        .IsUnique()
        .AreNullsDistinct(false);

        builder.HasOne(x => x.Computer)
            .WithMany(x => x.InventoryChanges)
            .HasForeignKey(x => x.ComputerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ScanResult)
            .WithMany(x => x.Changes)
            .HasForeignKey(x => new
            {
                x.ScanResultId,
                x.ComputerId
            })
            .HasPrincipalKey(x => new
            {
                x.Id,
                x.ComputerId
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}