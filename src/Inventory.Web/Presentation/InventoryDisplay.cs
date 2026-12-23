using Inventory.Core.Enums;

namespace Inventory.Web.Presentation;

public static class InventoryDisplay
{
    public static string Value(object? value)
    {
        return value switch
        {
            null => "—",

            string text when
                string.IsNullOrWhiteSpace(text) => "—",

            bool boolean => boolean ? "Да" : "Нет",

            DateTimeOffset date =>
                date.ToUniversalTime()
                    .ToString("dd.MM.yyyy HH:mm 'UTC'"),

            DateOnly date =>
                date.ToString("dd.MM.yyyy"),

            _ => value.ToString() ?? "—"
        };
    }

    public static string Bytes(long? bytes)
    {
        if (bytes is null || bytes < 0)
        {
            return "—";
        }

        string[] units =
        [
            "Б", "КиБ", "МиБ", "ГиБ", "ТиБ"
        ];

        double size = bytes.Value;

        var index = 0;

        while (size >= 1024 &&
               index < units.Length - 1)
        {
            size /= 1024;

            index++;
        }

        return $"{size:0.##} {units[index]}";
    }

    public static string Frequency(int? mhz)
    {
        return mhz.HasValue
            ? $"{mhz.Value} МГц"
            : "—";
    }

    public static string LinkSpeed(long? bitsPerSecond)
    {
        return bitsPerSecond.HasValue
            ? $"{bitsPerSecond.Value / 1_000_000d:0.##} Мбит/с"
            : "—";
    }

    public static string CategoryName(
        InventoryCategory category)
    {
        return category switch
        {
            InventoryCategory.Computer =>
                "Общие сведения",

            InventoryCategory.ActiveDirectory =>
                "Active Directory",

            InventoryCategory.Processor =>
                "Процессоры",

            InventoryCategory.Memory =>
                "Оперативная память",

            InventoryCategory.Motherboard =>
                "Материнская плата",

            InventoryCategory.PhysicalDisk =>
                "Физические диски",

            InventoryCategory.LogicalDisk =>
                "Логические диски",

            InventoryCategory.VideoAdapter =>
                "Видеоадаптеры",

            InventoryCategory.Monitor =>
                "Мониторы",

            InventoryCategory.Bios =>
                "BIOS",

            InventoryCategory.OperatingSystem =>
                "Операционная система",

            InventoryCategory.NetworkAdapter =>
                "Сетевые адаптеры",

            InventoryCategory.InstalledApplication =>
                "Установленные программы",

            InventoryCategory.CurrentUser =>
                "Текущий пользователь",

            _ => category.ToString()
        };
    }

    public static string DiskMediaType(int? mediaType)
    {
        return mediaType switch
        {
            3 => "HDD",
            4 => "SSD",
            5 => "SCM",
            _ => "Тип неизвестен"
        };
    }

    public static string JoinValues(params string?[] values)
    {
        var result = string.Join(" ",
            values.Where(x => !string.IsNullOrWhiteSpace(x)));

        return string.IsNullOrWhiteSpace(result)
            ? "—"
            : result;
    }
}