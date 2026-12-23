using System.ComponentModel.DataAnnotations;

namespace Inventory.Web.Models;

public sealed class InventorySettingsInput
{
    [StringLength(4096)]
    public string? SearchBaseDn { get; set; }

    public bool ScheduleEnabled { get; set; }

    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek ScheduleDay { get; set; } =
        DayOfWeek.Monday;

    public TimeOnly ScheduleTime { get; set; } =
        new(10, 0);

    [Required]
    public string TimeZone { get; set; } = "UTC";

    [Range(1, 32,
        ErrorMessage =
            "Количество одновременных компьютеров: от 1 до 32.")]
    public int MaxConcurrency { get; set; } = 6;

    [Range(1, 120,
        ErrorMessage =
            "Тайм-аут подключения: от 1 до 120 секунд.")]
    public int ConnectionTimeout { get; set; } = 15;

    [Range(1, 300,
        ErrorMessage =
            "Тайм-аут запроса: от 1 до 300 секунд.")]
    public int QueryTimeout { get; set; } = 30;

    [Range(10, 1800,
        ErrorMessage =
            "Тайм-аут компьютера: от 10 до 1800 секунд.")]
    public int ComputerTimeout { get; set; } = 180;
}