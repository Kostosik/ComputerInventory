namespace Inventory.Core.Models;

public sealed record NetworkAddress(
    string Address,
    int? PrefixLength);