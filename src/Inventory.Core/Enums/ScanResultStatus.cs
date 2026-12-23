namespace Inventory.Core.Enums;

public enum ScanResultStatus
{
    Pending = 0,
    Running = 1,
    Success = 2,
    Partial = 3,
    Unreachable = 4,
    Failed = 5,
    Cancelled = 6,
    Skipped = 7
}