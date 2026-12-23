using Inventory.Core.Enums;
using Inventory.Core.Models;
using Inventory.Core.Models.Inventory;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Infrastructure.Windows.Collectors;

public sealed class MemoryCollector(
    WindowsInventoryCollector collector)
{
    private const string CimNamespace = @"root\cimv2";

    public CollectedCategory<MemoryModuleData> Collect(
     CimSession session,
     TimeSpan timeout,
     CancellationToken cancellationToken = default)
    {
        return collector.CollectMany(
            session,
            InventoryCategory.Memory,
            CimNamespace,
            """
        SELECT Manufacturer, PartNumber,
               SerialNumber, Capacity,
               Speed, ConfiguredClockSpeed,
               SMBIOSMemoryType, FormFactor,
               DeviceLocator, BankLabel
        FROM Win32_PhysicalMemory
        """,
            timeout,
            MapModule,
            x => x.ComponentKey,
            allowEmpty: false,
            cancellationToken: cancellationToken);
    }

    private static MemoryModuleData? MapModule(
        CimInstance instance)
    {
        var deviceLocator = CimPropertyReader.ReadString(
            instance,
            "DeviceLocator");

        var bankLabel = CimPropertyReader.ReadString(
            instance,
            "BankLabel");

        var componentKey = CreateComponentKey(
            deviceLocator,
            bankLabel);

        if (componentKey is null)
        {
            return null;
        }

        return new MemoryModuleData
        {
            ComponentKey = componentKey,

            DeviceLocator = deviceLocator,

            BankLabel = bankLabel,

            Manufacturer = CimPropertyReader.ReadString(
                instance, "Manufacturer"),

            PartNumber = CimPropertyReader.ReadString(
                instance, "PartNumber"),

            SerialNumber = CimPropertyReader.ReadString(
                instance, "SerialNumber"),

            CapacityBytes = ReadCapacity(instance),

            Speed = CimPropertyReader.ReadInt32(
                instance, "Speed"),

            ConfiguredSpeed = CimPropertyReader.ReadInt32(
                instance, "ConfiguredClockSpeed"),

            MemoryType = CimPropertyReader.ReadInt32(
                instance, "SMBIOSMemoryType"),

            FormFactor = CimPropertyReader.ReadInt32(
                instance, "FormFactor")
        };
    }

    private static string? CreateComponentKey(
        InventoryValue<string?> deviceLocator,
        InventoryValue<string?> bankLabel)
    {
        var locator = deviceLocator.IsKnown
            ? deviceLocator.Value?.Trim()
            : null;

        var bank = bankLabel.IsKnown
            ? bankLabel.Value?.Trim()
            : null;

        if (string.IsNullOrWhiteSpace(locator) &&
            string.IsNullOrWhiteSpace(bank))
        {
            return null;
        }

        locator = (locator ?? string.Empty)
            .ToUpperInvariant();

        bank = (bank ?? string.Empty)
            .ToUpperInvariant();

        return $"{locator.Length}:{locator}|" +
               $"{bank.Length}:{bank}";
    }

    private static InventoryValue<long?> ReadCapacity(
        CimInstance instance)
    {
        var capacity = CimPropertyReader.ReadInt64(
            instance,
            "Capacity");

        if (!capacity.IsKnown ||
            capacity.Value is not long bytes ||
            bytes <= 0)
        {
            return InventoryValue<long?>.Unknown;
        }

        return capacity;
    }
}