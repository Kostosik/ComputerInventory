using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class InstalledApplicationConfiguration
    : IEntityTypeConfiguration<InstalledApplication>
{
    public void Configure(
        EntityTypeBuilder<InstalledApplication> builder)
    {
        builder.ToTable("InstalledApplications");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.ComponentKey)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired();

        builder.Property(x => x.InstallScope)
            .IsRequired();

        builder.Property(x => x.Source)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.ComputerId,
            x.ComponentKey
        }).IsUnique();

        builder.HasIndex(x => x.Name);

        builder.HasOne(x => x.Computer)
            .WithMany(x => x.InstalledApplications)
            .HasForeignKey(x => x.ComputerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}