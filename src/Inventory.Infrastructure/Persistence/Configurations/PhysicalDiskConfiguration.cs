using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class PhysicalDiskConfiguration
    : IEntityTypeConfiguration<PhysicalDisk>
{
    public void Configure(
        EntityTypeBuilder<PhysicalDisk> builder)
    {
        builder.ToTable("PhysicalDisks");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.ComponentKey)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.ComputerId,
            x.ComponentKey
        }).IsUnique();

        builder.HasOne(x => x.Computer)
            .WithMany(x => x.PhysicalDisks)
            .HasForeignKey(x => x.ComputerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}