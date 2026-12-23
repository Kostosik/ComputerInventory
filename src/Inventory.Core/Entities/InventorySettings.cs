namespace Inventory.Core.Entities;

public sealed class InventorySettings
{
    public const int SingletonId = 1;

    public int Id { get; init; } = SingletonId;

    public string? SearchBaseDn { get; set; }

    public bool ScheduleEnabled { get; set; }

    public DayOfWeek ScheduleDay { get; set; } =
        DayOfWeek.Monday;

    public TimeOnly ScheduleTime { get; set; } =
        new(10, 0);

    public string TimeZone { get; set; } = "UTC";

    public int MaxConcurrency { get; set; } = 6;

    public int ConnectionTimeout { get; set; } = 15;

    public int QueryTimeout { get; set; } = 30;

    public int ComputerTimeout { get; set; } = 180;
}