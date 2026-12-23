using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class ProcessorConfiguration
    : IEntityTypeConfiguration<Processor>
{
    public void Configure(EntityTypeBuilder<Processor> builder)
    {
        builder.ToTable("Processors");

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
            .WithMany(x => x.Processors)
            .HasForeignKey(x => x.ComputerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}