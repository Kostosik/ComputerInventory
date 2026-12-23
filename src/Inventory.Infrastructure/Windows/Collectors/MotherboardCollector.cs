using Inventory.Core.Enums;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class MotherboardCollector(
    WindowsInventoryCollector collector)
{
    private const string CimNamespace = @"root\cimv2";

    public CollectedCategory<MotherboardData> Collect(
        CimSession session,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        return collector.CollectSingle(
            session,
            InventoryCategory.Motherboard,
            CimNamespace,
            """
            SELECT Manufacturer, Product,
                   SerialNumber, Version
            FROM Win32_BaseBoard
            """,
            timeout,
            MapMotherboard,
            cancellationToken);
    }

    private static MotherboardData MapMotherboard(
        CimInstance instance)
    {
        return new MotherboardData
        {
            Manufacturer = CimPropertyReader.ReadString(
                instance, "Manufacturer"),

            Product = CimPropertyReader.ReadString(
                instance, "Product"),

            SerialNumber = CimPropertyReader.ReadString(
                instance, "SerialNumber"),

            Version = CimPropertyReader.ReadString(
                instance, "Version")
        };
    }
}