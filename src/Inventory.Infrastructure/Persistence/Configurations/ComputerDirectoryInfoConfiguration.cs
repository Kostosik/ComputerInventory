using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class ComputerDirectoryInfoConfiguration
    : IEntityTypeConfiguration<ComputerDirectoryInfo>
{
    public void Configure(
        EntityTypeBuilder<ComputerDirectoryInfo> builder)
    {
        builder.ToTable("ComputerDirectoryInfo");

        builder.HasKey(x => x.ComputerId);

        builder.Property(x => x.ComputerId)
            .ValueGeneratedNever();

        builder.Property(x => x.DistinguishedName)
            .IsRequired();

        builder.HasOne(x => x.Computer)
            .WithOne(x => x.DirectoryInfo)
            .HasForeignKey<ComputerDirectoryInfo>(
                x => x.ComputerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}