namespace Inventory.Core.Models.Inventory;

public sealed record CollectedCategory<T>
{
    public required CategoryResult Result { get; init; }

    public IReadOnlyList<T> Items { get; init; } = [];
}