using Inventory.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

internal sealed class InventorySettingsConfiguration
    : IEntityTypeConfiguration<InventorySettings>
{
    public void Configure(
        EntityTypeBuilder<InventorySettings> builder)
    {
        builder.ToTable("InventorySettings", table =>
        {
            table.HasCheckConstraint(
                "CK_InventorySettings_Singleton",
                "\"Id\" = 1");

            table.HasCheckConstraint(
                "CK_InventorySettings_ScheduleDay",
                "\"ScheduleDay\" BETWEEN 0 AND 6");

            table.HasCheckConstraint(
                "CK_InventorySettings_MaxConcurrency",
                "\"MaxConcurrency\" > 0");

            table.HasCheckConstraint(
                "CK_InventorySettings_Timeouts",
                """
                "ConnectionTimeout" > 0
                AND "QueryTimeout" > 0
                AND "ComputerTimeout" > 0
                """);
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.TimeZone)
            .IsRequired();

        builder.HasData(new InventorySettings
        {
            Id = InventorySettings.SingletonId,
            ScheduleEnabled = false,
            ScheduleDay = DayOfWeek.Monday,
            ScheduleTime = new TimeOnly(10, 0),
            TimeZone = "UTC",
            MaxConcurrency = 6,
            ConnectionTimeout = 15,
            QueryTimeout = 30,
            ComputerTimeout = 180
        });
    }
}