using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class ProcessorCollector(
    WindowsInventoryCollector collector)
{
    private const string CimNamespace = @"root\cimv2";

    public CollectedCategory<ProcessorData> Collect(
    CimSession session,
    TimeSpan timeout,
    CancellationToken cancellationToken = default)
    {
        return collector.CollectMany(
            session,
            InventoryCategory.Processor,
            CimNamespace,
            """
        SELECT Name, Manufacturer,
               DeviceID, ProcessorId,
               SocketDesignation,
               NumberOfCores,
               NumberOfLogicalProcessors,
               MaxClockSpeed,
               DataWidth, Architecture,
               L2CacheSize, L3CacheSize
        FROM Win32_Processor
        """,
            timeout,
            MapProcessor,
            x => x.ComponentKey,
            allowEmpty: false,
            cancellationToken: cancellationToken);
    }

    private static ProcessorData? MapProcessor(
        CimInstance instance)
    {
        var deviceId = CimPropertyReader.ReadString(
            instance,
            "DeviceID");

        if (!deviceId.IsKnown ||
            string.IsNullOrWhiteSpace(deviceId.Value))
        {
            return null;
        }

        return new ProcessorData
        {
            ComponentKey =
                deviceId.Value.ToUpperInvariant(),

            DeviceId = deviceId,

            Name = CimPropertyReader.ReadString(
                instance, "Name"),

            Manufacturer = CimPropertyReader.ReadString(
                instance, "Manufacturer"),

            ProcessorId = CimPropertyReader.ReadString(
                instance, "ProcessorId"),

            SocketDesignation = CimPropertyReader.ReadString(
                instance, "SocketDesignation"),

            NumberOfCores = CimPropertyReader.ReadInt32(
                instance, "NumberOfCores"),

            NumberOfLogicalProcessors =
                CimPropertyReader.ReadInt32(
                    instance, "NumberOfLogicalProcessors"),

            MaxClockSpeed = CimPropertyReader.ReadInt32(
                instance, "MaxClockSpeed"),

            DataWidth = CimPropertyReader.ReadInt32(
                instance, "DataWidth"),

            Architecture = CimPropertyReader.ReadInt32(
                instance, "Architecture"),

            L2CacheSize = ReadCacheSize(
                instance, "L2CacheSize"),

            L3CacheSize = ReadCacheSize(
                instance, "L3CacheSize")
        };
    }

    private static InventoryValue<long?> ReadCacheSize(
        CimInstance instance,
        string propertyName)
    {
        var value = CimPropertyReader.ReadInt64(
            instance,
            propertyName);

        if (!value.IsKnown ||
            value.Value is not long size ||
            size < 0 ||
            size > long.MaxValue / 1024)
        {
            return InventoryValue<long?>.Unknown;
        }

        return InventoryValue<long?>.Known(size * 1024);
    }
}