using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class MotherboardConfiguration
    : IEntityTypeConfiguration<Motherboard>
{
    public void Configure(
        EntityTypeBuilder<Motherboard> builder)
    {
        builder.ToTable("Motherboards");

        builder.HasKey(x => x.ComputerId);

        builder.Property(x => x.ComputerId)
            .ValueGeneratedNever();

        builder.HasOne(x => x.Computer)
            .WithOne(x => x.Motherboard)
            .HasForeignKey<Motherboard>(
                x => x.ComputerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}