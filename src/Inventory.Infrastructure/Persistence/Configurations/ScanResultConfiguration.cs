using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class ScanResultConfiguration
    : IEntityTypeConfiguration<ScanResult>
{
    public void Configure(EntityTypeBuilder<ScanResult> builder)
    {
        builder.ToTable("ScanResults");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.CategoryResults)
            .HasJsonbConversion()
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.ScanRunId,
            x.ComputerId
        }).IsUnique();

        builder.HasIndex(x => new
        {
            x.ComputerId,
            x.CompletedAt
        });

        builder.HasAlternateKey(x => new
        {
            x.Id,
            x.ComputerId
        });

        builder.HasOne(x => x.ScanRun)
            .WithMany(x => x.Results)
            .HasForeignKey(x => x.ScanRunId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Computer)
            .WithMany(x => x.ScanResults)
            .HasForeignKey(x => x.ComputerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}