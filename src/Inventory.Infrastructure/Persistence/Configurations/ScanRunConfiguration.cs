using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class ScanRunConfiguration
    : IEntityTypeConfiguration<ScanRun>
{
    public void Configure(EntityTypeBuilder<ScanRun> builder)
    {
        builder.ToTable("ScanRuns");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Scope)
            .HasJsonbConversion()
            .IsRequired();

        builder.HasIndex(x => x.CreatedAt);

        builder.HasIndex(x => new
        {
            x.Status,
            x.CreatedAt
        });

        builder.HasIndex(x => x.Status)
            .IsUnique()
            .HasFilter("\"Status\" = 1")
            .HasDatabaseName("UX_ScanRuns_SingleRunning");
    }
}