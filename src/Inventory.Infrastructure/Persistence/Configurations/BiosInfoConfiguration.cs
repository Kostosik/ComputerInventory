using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class BiosInfoConfiguration
    : IEntityTypeConfiguration<BiosInfo>
{
    public void Configure(EntityTypeBuilder<BiosInfo> builder)
    {
        builder.ToTable("BiosInfo");

        builder.HasKey(x => x.ComputerId);

        builder.Property(x => x.ComputerId)
            .ValueGeneratedNever();

        builder.HasOne(x => x.Computer)
            .WithOne(x => x.BiosInfo)
            .HasForeignKey<BiosInfo>(
                x => x.ComputerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}