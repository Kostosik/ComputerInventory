using Inventory.Core.Models.Inventory;

namespace Inventory.Core.Services;

public static class InventoryValueUpdater
{
    public static T Resolve<T>(
        T currentValue,
        InventoryValue<T> collectedValue)
    {
        return collectedValue.IsKnown
            ? collectedValue.Value
            : currentValue;
    }
}