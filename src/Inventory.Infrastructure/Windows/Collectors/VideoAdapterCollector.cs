using Inventory.Core.Enums;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class VideoAdapterCollector(
    WindowsInventoryCollector collector)
{
    private const string CimNamespace = @"root\cimv2";

    public CollectedCategory<VideoAdapterData> Collect(
        CimSession session,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        return collector.CollectMany(
            session,
            InventoryCategory.VideoAdapter,
            CimNamespace,
            """
            SELECT Name, AdapterCompatibility,
                   VideoProcessor, PNPDeviceID,
                   DriverVersion, DriverDate
            FROM Win32_VideoController
            """,
            timeout,
            MapAdapter,
            x => x.ComponentKey,
            allowEmpty: true,
            cancellationToken: cancellationToken);
    }

    private static VideoAdapterData? MapAdapter(
        CimInstance instance)
    {
        var pnpDeviceId = CimPropertyReader.ReadString(
            instance, "PNPDeviceID");

        if (!pnpDeviceId.IsKnown ||
            string.IsNullOrWhiteSpace(pnpDeviceId.Value))
        {
            return null;
        }

        return new VideoAdapterData
        {
            ComponentKey =
                pnpDeviceId.Value.ToUpperInvariant(),

            PnpDeviceId = pnpDeviceId,

            Name = CimPropertyReader.ReadString(
                instance, "Name"),

            AdapterCompatibility =
                CimPropertyReader.ReadString(
                    instance, "AdapterCompatibility"),

            VideoProcessor = CimPropertyReader.ReadString(
                instance, "VideoProcessor"),

            DriverVersion = CimPropertyReader.ReadString(
                instance, "DriverVersion"),

            DriverDate = CimPropertyReader.ReadDateOnly(
                instance, "DriverDate"),

            AdapterRamBytes =
                InventoryValue<long?>.Unknown
        };
    }
}