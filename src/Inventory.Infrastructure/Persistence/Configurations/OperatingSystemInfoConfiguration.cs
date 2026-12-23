using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class OperatingSystemInfoConfiguration
    : IEntityTypeConfiguration<OperatingSystemInfo>
{
    public void Configure(
        EntityTypeBuilder<OperatingSystemInfo> builder)
    {
        builder.ToTable("OperatingSystems");

        builder.HasKey(x => x.ComputerId);

        builder.Property(x => x.ComputerId)
            .ValueGeneratedNever();

        builder.HasOne(x => x.Computer)
            .WithOne(x => x.OperatingSystem)
            .HasForeignKey<OperatingSystemInfo>(
                x => x.ComputerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}