using System.Text.Json;
using Inventory.Core.Enums;

namespace Inventory.Web.Presentation;

public static class ChangeDisplay
{
    public sealed record FieldChange(
        string Name,
        string OldValue,
        string NewValue);

    public static string TypeText(
        InventoryChangeType type)
    {
        return type switch
        {
            InventoryChangeType.Added => "Добавление",
            InventoryChangeType.Modified => "Изменение",
            InventoryChangeType.Removed => "Удаление",
            _ => type.ToString()
        };
    }

    public static string TypeClass(
        InventoryChangeType type)
    {
        return type switch
        {
            InventoryChangeType.Added => "text-success",
            InventoryChangeType.Modified => "text-warning",
            InventoryChangeType.Removed => "text-danger",
            _ => "text-secondary"
        };
    }

    public static IReadOnlyList<FieldChange> GetFields(
        JsonElement? oldValues,
        JsonElement? newValues)
    {
        var oldFields = ReadFields(oldValues);

        var newFields = ReadFields(newValues);

        return oldFields.Keys
            .Union(newFields.Keys, StringComparer.Ordinal)
            .OrderBy(x => x, StringComparer.Ordinal)
            .Select(name => new FieldChange(
                FieldName(name),
                oldFields.TryGetValue(name, out var oldValue)
                    ? FormatValue(name, oldValue)
                    : "—",
                newFields.TryGetValue(name, out var newValue)
                    ? FormatValue(name, newValue)
                    : "—"))
            .ToArray();
    }

    private static Dictionary<string, JsonElement> ReadFields(
        JsonElement? values)
    {
        if (values is not
            { ValueKind: JsonValueKind.Object } element)
        {
            return new Dictionary<string, JsonElement>(
                StringComparer.Ordinal);
        }

        return element.EnumerateObject()
            .ToDictionary(
                x => x.Name,
                x => x.Value,
                StringComparer.Ordinal);
    }

    private static string FormatValue(
        string field,
        JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt64(out var number))
        {
            if (field.EndsWith(
                    "Bytes",
                    StringComparison.OrdinalIgnoreCase) ||
                field.Equals(
                    "L2CacheSize",
                    StringComparison.OrdinalIgnoreCase) ||
                field.Equals(
                    "L3CacheSize",
                    StringComparison.OrdinalIgnoreCase))
            {
                return InventoryDisplay.Bytes(number);
            }

            if (field.Equals(
                    "MaxClockSpeed",
                    StringComparison.OrdinalIgnoreCase))
            {
                return $"{number} МГц";
            }
        }

        return value.ValueKind switch
        {
            JsonValueKind.Null => "Неизвестно",

            JsonValueKind.True => "Да",

            JsonValueKind.False => "Нет",

            JsonValueKind.String =>
                value.GetString() ?? "Неизвестно",

            JsonValueKind.Array =>
                value.GetArrayLength() == 0
                    ? "Нет"
                    : string.Join(
                        ", ",
                        value.EnumerateArray()
                            .Select(x => FormatValue(
                                string.Empty, x))),

            _ => value.GetRawText()
        };
    }

    private static string FieldName(string name)
    {
        return name.ToUpperInvariant() switch
        {
            "HOSTNAME" => "Имя компьютера",
            "FQDN" => "FQDN",
            "DOMAIN" => "Домен",
            "DIRECTORYSTATUS" => "Статус AD",
            "DISTINGUISHEDNAME" => "Distinguished Name",
            "SAMACCOUNTNAME" => "SAM Account Name",
            "DESCRIPTION" => "Описание",
            "MANUFACTURER" => "Производитель",
            "MODEL" => "Модель",
            "NAME" => "Название",
            "FRIENDLYNAME" => "Название устройства",
            "SERIALNUMBER" => "Серийный номер",
            "HARDWAREUUID" => "Аппаратный UUID",
            "PARTNUMBER" => "Part Number",
            "CAPACITYBYTES" => "Объём памяти",
            "SIZEBYTES" => "Объём",
            "ESTIMATEDSIZEBYTES" => "Размер программы",
            "ADAPTERRAMBYTES" => "Видеопамять",
            "MAXCLOCKSPEED" => "Максимальная частота",
            "NUMBEROFCORES" => "Количество ядер",
            "NUMBEROFLOGICALPROCESSORS" =>
                "Логические процессоры",
            "VERSION" => "Версия",
            "DRIVERVERSION" => "Версия драйвера",
            "FIRMWAREVERSION" => "Версия прошивки",
            "BUILDNUMBER" => "Номер сборки",
            "DISPLAYVERSION" => "Версия выпуска",
            "EDITIONID" => "Редакция",
            "PUBLISHER" => "Издатель",
            "INSTALLDATE" => "Дата установки",
            "INSTALLLOCATION" => "Путь установки",
            "MACADDRESS" => "MAC-адрес",
            "ADDRESSES" => "IP-адреса",
            "GATEWAYS" => "Шлюзы",
            "DNSSERVERS" => "DNS-серверы",
            "DHCPENABLED" => "DHCP",
            _ => name
        };
    }
}