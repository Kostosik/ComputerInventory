using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class VideoAdapterConfiguration
    : IEntityTypeConfiguration<VideoAdapter>
{
    public void Configure(
        EntityTypeBuilder<VideoAdapter> builder)
    {
        builder.ToTable("VideoAdapters");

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
            .WithMany(x => x.VideoAdapters)
            .HasForeignKey(x => x.ComputerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}