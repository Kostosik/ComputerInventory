using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class ComputerConfiguration
    : IEntityTypeConfiguration<Computer>
{
    public void Configure(EntityTypeBuilder<Computer> builder)
    {
        builder.ToTable("Computers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.AdObjectGuid)
            .IsRequired();

        builder.Property(x => x.Hostname)
            .IsRequired();

        builder.HasIndex(x => x.AdObjectGuid)
            .IsUnique();

        builder.HasIndex(x => x.Hostname);

        builder.Property(x => x.BaselineCategories)
    .HasColumnType("integer[]")
    .HasDefaultValueSql("ARRAY[]::integer[]")
    .IsRequired();

        builder.HasIndex(x => x.LastScanStatus);

        builder.HasIndex(x => x.DirectoryStatus);
    }
}