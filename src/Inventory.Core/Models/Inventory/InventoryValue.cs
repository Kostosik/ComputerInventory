namespace Inventory.Core.Models.Inventory;

public readonly record struct InventoryValue<T>
{
    public bool IsKnown { get; }

    public T Value { get; }

    private InventoryValue(T value)
    {
        IsKnown = true;
        Value = value;
    }

    public static InventoryValue<T> Known(T value)
    {
        return new InventoryValue<T>(value);
    }

    public static InventoryValue<T> Unknown => default;
}