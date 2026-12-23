using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class NetworkAdapterConfiguration
    : IEntityTypeConfiguration<NetworkAdapter>
{
    public void Configure(
        EntityTypeBuilder<NetworkAdapter> builder)
    {
        builder.ToTable("NetworkAdapters");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.ComponentKey)
            .IsRequired();

        builder.Property(x => x.Addresses)
            .HasJsonbConversion();

        builder.Property(x => x.Gateways)
            .HasColumnType("text[]");

        builder.Property(x => x.DnsServers)
            .HasColumnType("text[]");

        builder.HasIndex(x => new
        {
            x.ComputerId,
            x.ComponentKey
        }).IsUnique();

        builder.HasOne(x => x.Computer)
            .WithMany(x => x.NetworkAdapters)
            .HasForeignKey(x => x.ComputerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}