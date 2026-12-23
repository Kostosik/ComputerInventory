using Inventory.Core.Enums;

namespace Inventory.Web.Presentation;

public static class StatusDisplay
{
    public static string DirectoryText(
        DirectoryStatus status)
    {
        return status switch
        {
            DirectoryStatus.Active => "Активен",
            DirectoryStatus.Disabled => "Отключён",
            DirectoryStatus.Missing => "Отсутствует",
            _ => "Неизвестно"
        };
    }

    public static string DirectoryClass(
        DirectoryStatus status)
    {
        return status switch
        {
            DirectoryStatus.Active => "text-success",
            DirectoryStatus.Disabled => "text-secondary",
            DirectoryStatus.Missing => "text-warning",
            _ => "text-secondary"
        };
    }

    public static string ScanText(
        ScanResultStatus? status)
    {
        return status switch
        {
            null => "Не выполнялся",
            ScanResultStatus.Pending => "Ожидает",
            ScanResultStatus.Running => "Выполняется",
            ScanResultStatus.Success => "Успешно",
            ScanResultStatus.Partial => "Частично",
            ScanResultStatus.Unreachable => "Недоступен",
            ScanResultStatus.Failed => "Ошибка",
            ScanResultStatus.Cancelled => "Отменён",
            ScanResultStatus.Skipped => "Пропущен",
            _ => "Неизвестно"
        };
    }

    public static string ScanClass(
        ScanResultStatus? status)
    {
        return status switch
        {
            ScanResultStatus.Success => "text-success",
            ScanResultStatus.Partial => "text-warning",
            ScanResultStatus.Failed => "text-danger",
            ScanResultStatus.Unreachable => "text-danger",
            ScanResultStatus.Running => "text-primary",
            _ => "text-secondary"
        };
    }

    public static string CategoryText(CategoryStatus status)
    {
        return status switch
        {
            CategoryStatus.Success => "Успешно",
            CategoryStatus.Partial => "Частично",
            CategoryStatus.Failed => "Ошибка",
            CategoryStatus.Unsupported => "Не поддерживается",
            CategoryStatus.NotCollected => "Не собиралось",
            _ => "Неизвестно"
        };
    }

    public static string CategoryClass(CategoryStatus status)
    {
        return status switch
        {
            CategoryStatus.Success => "text-success",
            CategoryStatus.Partial => "text-warning",
            CategoryStatus.Failed => "text-danger",
            _ => "text-secondary"
        };
    }
}