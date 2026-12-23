using Inventory.Core.Enums;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class BiosCollector(
    WindowsInventoryCollector collector)
{
    private const string CimNamespace = @"root\cimv2";

    public CollectedCategory<BiosData> Collect(
        CimSession session,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        return collector.CollectSingle(
            session,
            InventoryCategory.Bios,
            CimNamespace,
            """
            SELECT Manufacturer, SMBIOSBIOSVersion,
                   ReleaseDate, SerialNumber,
                   SMBIOSMajorVersion, SMBIOSMinorVersion
            FROM Win32_BIOS
            """,
            timeout,
            MapBios,
            cancellationToken);
    }

    private static BiosData MapBios(
        CimInstance instance)
    {
        return new BiosData
        {
            Manufacturer = CimPropertyReader.ReadString(
                instance, "Manufacturer"),

            SmbiosBiosVersion = CimPropertyReader.ReadString(
                instance, "SMBIOSBIOSVersion"),

            ReleaseDate = CimPropertyReader.ReadDateOnly(
                instance, "ReleaseDate"),

            SerialNumber = CimPropertyReader.ReadString(
                instance, "SerialNumber"),

            SmbiosMajorVersion = CimPropertyReader.ReadInt32(
                instance, "SMBIOSMajorVersion"),

            SmbiosMinorVersion = CimPropertyReader.ReadInt32(
                instance, "SMBIOSMinorVersion"),

            FirmwareType = InventoryValue<int?>.Unknown
        };
    }
}