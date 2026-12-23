using Inventory.Core.Entities;
using Inventory.Core.Enums;

namespace Inventory.Core.Services;

public static class InventoryUpdatePolicy
{
    public static bool HasBaseline(
        Computer computer,
        InventoryCategory category)
    {
        return computer.BaselineCategories.Contains(category);
    }

    public static bool CanUpdate(
        CategoryStatus status)
    {
        return status is
            CategoryStatus.Success or
            CategoryStatus.Partial;
    }

    public static bool CanRemoveMissing(
        InventoryCategory category,
        CategoryStatus status)
    {
        return status == CategoryStatus.Success &&
               category is
                   InventoryCategory.Processor or
                   InventoryCategory.Memory or
                   InventoryCategory.PhysicalDisk or
                   InventoryCategory.LogicalDisk or
                   InventoryCategory.VideoAdapter or
                   InventoryCategory.NetworkAdapter or
                   InventoryCategory.InstalledApplication;
    }

    public static bool CanRecordHistory(
        Computer computer,
        InventoryCategory category,
        CategoryStatus status)
    {
        return CanUpdate(status) &&
               HasBaseline(computer, category) &&
               category != InventoryCategory.CurrentUser;
    }

    public static void EstablishBaseline(
        Computer computer,
        InventoryCategory category,
        CategoryStatus status)
    {
        if (status != CategoryStatus.Success ||
            HasBaseline(computer, category))
        {
            return;
        }

        computer.BaselineCategories =
        [
            .. computer.BaselineCategories,
            category
        ];
    }

    public static void ResetBaseline(
    Computer computer,
    InventoryCategory category)
    {
        computer.BaselineCategories =
            computer.BaselineCategories
                .Where(x => x != category)
                .ToArray();
    }
}