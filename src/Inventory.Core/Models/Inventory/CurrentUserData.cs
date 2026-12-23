namespace Inventory.Core.Models.Inventory;

public sealed record CurrentUserData
{
    public InventoryValue<string?> UserName { get; init; }
}