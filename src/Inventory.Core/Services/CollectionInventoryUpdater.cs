using Inventory.Core.Entities;
using Inventory.Core.Enums;
using Inventory.Core.Models.Inventory;

using static Inventory.Core.Services.InventoryValueUpdater;

namespace Inventory.Core.Services;

public static class CollectionInventoryUpdater
{

    private static void UpdateCollection<TEntity, TData>(
    Computer computer,
    InventoryCategory category,
    ICollection<TEntity> entities,
    CollectedCategory<TData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes,
    Func<TEntity, string> getEntityKey,
    Func<TData, string> getDataKey,
    Func<TData, TEntity> createEntity,
    Action<TEntity, TData> applyData,
    Func<TEntity, string?> getComponentName,
    Func<TEntity, Dictionary<string, object?>> captureValues)
    where TEntity : class
    where TData : class
    {
        if (collected is null)
        {
            return;
        }

        if (collected.Result.Category != category)
        {
            throw new InvalidOperationException(
                $"Unexpected inventory category: " +
                $"{collected.Result.Category}.");
        }

        var status = collected.Result.Status;

        if (!InventoryUpdatePolicy.CanUpdate(status))
        {
            return;
        }

        var existingByKey = entities.ToDictionary(
            getEntityKey,
            StringComparer.OrdinalIgnoreCase);

        var collectedByKey = collected.Items.ToDictionary(
            getDataKey,
            StringComparer.OrdinalIgnoreCase);

        if (collectedByKey.Keys.Any(string.IsNullOrWhiteSpace) ||
            existingByKey.Keys.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException(
                $"Invalid component key in category {category}.");
        }

        var recordHistory =
            InventoryUpdatePolicy.CanRecordHistory(
                computer,
                category,
                status);

        foreach (var (key, data) in collectedByKey)
        {
            if (existingByKey.TryGetValue(key, out var entity))
            {
                var oldValues = recordHistory
                    ? captureValues(entity)
                    : null;

                applyData(entity, data);

                if (recordHistory)
                {
                    var change =
                        InventoryChangeDetector.DetectModified(
                            context,
                            category,
                            getEntityKey(entity),
                            getComponentName(entity),
                            oldValues!,
                            captureValues(entity));

                    if (change is not null)
                    {
                        changes.Add(change);
                    }
                }
            }
            else
            {
                entity = createEntity(data);

                applyData(entity, data);

                entities.Add(entity);

                if (recordHistory)
                {
                    changes.Add(
                        InventoryChangeDetector.DetectAdded(
                            context,
                            category,
                            getEntityKey(entity),
                            getComponentName(entity),
                            captureValues(entity)));
                }
            }
        }

        if (InventoryUpdatePolicy.CanRemoveMissing(
                category,
                status))
        {
            foreach (var (key, entity) in existingByKey)
            {
                if (collectedByKey.ContainsKey(key))
                {
                    continue;
                }

                if (recordHistory)
                {
                    changes.Add(
                        InventoryChangeDetector.DetectRemoved(
                            context,
                            category,
                            getEntityKey(entity),
                            getComponentName(entity),
                            captureValues(entity)));
                }

                entities.Remove(entity);
            }
        }

        InventoryUpdatePolicy.EstablishBaseline(
            computer,
            category,
            status);
    }

    public static void UpdateProcessors(
    Computer computer,
    CollectedCategory<ProcessorData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        UpdateCollection(
            computer,
            InventoryCategory.Processor,
            computer.Processors,
            collected,
            context,
            changes,
            entity => entity.ComponentKey,
            data => data.ComponentKey,
            data => new Processor
            {
                ComputerId = computer.Id,
                Computer = computer,
                ComponentKey = data.ComponentKey
            },
            ApplyProcessor,
            entity => entity.Name ?? entity.DeviceId,
            CaptureProcessor);
    }

    private static void ApplyProcessor(
    Processor entity,
    ProcessorData data)
    {
        entity.Name = Resolve(entity.Name, data.Name);

        entity.Manufacturer =
            Resolve(entity.Manufacturer, data.Manufacturer);

        entity.DeviceId =
            Resolve(entity.DeviceId, data.DeviceId);

        entity.ProcessorId =
            Resolve(entity.ProcessorId, data.ProcessorId);

        entity.SocketDesignation =
            Resolve(entity.SocketDesignation, data.SocketDesignation);

        entity.NumberOfCores =
            Resolve(entity.NumberOfCores, data.NumberOfCores);

        entity.NumberOfLogicalProcessors =
            Resolve(
                entity.NumberOfLogicalProcessors,
                data.NumberOfLogicalProcessors);

        entity.MaxClockSpeed =
            Resolve(entity.MaxClockSpeed, data.MaxClockSpeed);

        entity.DataWidth =
            Resolve(entity.DataWidth, data.DataWidth);

        entity.Architecture =
            Resolve(entity.Architecture, data.Architecture);

        entity.L2CacheSize =
            Resolve(entity.L2CacheSize, data.L2CacheSize);

        entity.L3CacheSize =
            Resolve(entity.L3CacheSize, data.L3CacheSize);
    }

    private static Dictionary<string, object?> CaptureProcessor(
    Processor entity)
    {
        return new()
        {
            [nameof(entity.Name)] = entity.Name,
            [nameof(entity.Manufacturer)] = entity.Manufacturer,
            [nameof(entity.DeviceId)] = entity.DeviceId,
            [nameof(entity.ProcessorId)] = entity.ProcessorId,
            [nameof(entity.SocketDesignation)] = entity.SocketDesignation,
            [nameof(entity.NumberOfCores)] = entity.NumberOfCores,
            [nameof(entity.NumberOfLogicalProcessors)] =
                entity.NumberOfLogicalProcessors,
            [nameof(entity.MaxClockSpeed)] = entity.MaxClockSpeed,
            [nameof(entity.DataWidth)] = entity.DataWidth,
            [nameof(entity.Architecture)] = entity.Architecture,
            [nameof(entity.L2CacheSize)] = entity.L2CacheSize,
            [nameof(entity.L3CacheSize)] = entity.L3CacheSize
        };
    }

    public static void UpdateMemoryModules(
    Computer computer,
    CollectedCategory<MemoryModuleData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        UpdateCollection(
            computer,
            InventoryCategory.Memory,
            computer.MemoryModules,
            collected,
            context,
            changes,
            entity => entity.ComponentKey,
            data => data.ComponentKey,
            data => new MemoryModule
            {
                ComputerId = computer.Id,
                Computer = computer,
                ComponentKey = data.ComponentKey
            },
            ApplyMemoryModule,
            entity => entity.DeviceLocator ?? entity.PartNumber,
            CaptureMemoryModule);
    }

    private static void ApplyMemoryModule(
    MemoryModule entity,
    MemoryModuleData data)
    {
        entity.Manufacturer =
            Resolve(entity.Manufacturer, data.Manufacturer);

        entity.PartNumber =
            Resolve(entity.PartNumber, data.PartNumber);

        entity.SerialNumber =
            Resolve(entity.SerialNumber, data.SerialNumber);

        entity.CapacityBytes =
            Resolve(entity.CapacityBytes, data.CapacityBytes);

        entity.Speed =
            Resolve(entity.Speed, data.Speed);

        entity.ConfiguredSpeed =
            Resolve(entity.ConfiguredSpeed, data.ConfiguredSpeed);

        entity.MemoryType =
            Resolve(entity.MemoryType, data.MemoryType);

        entity.FormFactor =
            Resolve(entity.FormFactor, data.FormFactor);

        entity.DeviceLocator =
            Resolve(entity.DeviceLocator, data.DeviceLocator);

        entity.BankLabel =
            Resolve(entity.BankLabel, data.BankLabel);
    }

    private static Dictionary<string, object?> CaptureMemoryModule(
    MemoryModule entity)
    {
        return new()
        {
            [nameof(entity.Manufacturer)] = entity.Manufacturer,
            [nameof(entity.PartNumber)] = entity.PartNumber,
            [nameof(entity.SerialNumber)] = entity.SerialNumber,
            [nameof(entity.CapacityBytes)] = entity.CapacityBytes,
            [nameof(entity.Speed)] = entity.Speed,
            [nameof(entity.ConfiguredSpeed)] = entity.ConfiguredSpeed,
            [nameof(entity.MemoryType)] = entity.MemoryType,
            [nameof(entity.FormFactor)] = entity.FormFactor,
            [nameof(entity.DeviceLocator)] = entity.DeviceLocator,
            [nameof(entity.BankLabel)] = entity.BankLabel
        };
    }

    public static void UpdateLogicalDisks(
    Computer computer,
    CollectedCategory<LogicalDiskData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        UpdateCollection(
            computer,
            InventoryCategory.LogicalDisk,
            computer.LogicalDisks,
            collected,
            context,
            changes,
            entity => entity.ComponentKey,
            data => data.ComponentKey,
            data => new LogicalDisk
            {
                ComputerId = computer.Id,
                Computer = computer,
                ComponentKey = data.ComponentKey
            },
            ApplyLogicalDisk,
            entity => entity.DeviceId,
            CaptureLogicalDisk);
    }

    private static void ApplyLogicalDisk(
    LogicalDisk entity,
    LogicalDiskData data)
    {
        entity.DeviceId =
            Resolve(entity.DeviceId, data.DeviceId);

        entity.VolumeName =
            Resolve(entity.VolumeName, data.VolumeName);

        entity.VolumeSerialNumber =
            Resolve(entity.VolumeSerialNumber, data.VolumeSerialNumber);

        entity.FileSystem =
            Resolve(entity.FileSystem, data.FileSystem);

        entity.SizeBytes =
            Resolve(entity.SizeBytes, data.SizeBytes);

        entity.FreeSpaceBytes =
            Resolve(entity.FreeSpaceBytes, data.FreeSpaceBytes);
    }

    private static Dictionary<string, object?> CaptureLogicalDisk(
    LogicalDisk entity)
    {
        return new()
        {
            [nameof(entity.DeviceId)] = entity.DeviceId,
            [nameof(entity.VolumeName)] = entity.VolumeName,
            [nameof(entity.VolumeSerialNumber)] = entity.VolumeSerialNumber,
            [nameof(entity.FileSystem)] = entity.FileSystem,
            [nameof(entity.SizeBytes)] = entity.SizeBytes
        };
    }

    public static void UpdateVideoAdapters(
    Computer computer,
    CollectedCategory<VideoAdapterData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        UpdateCollection(
            computer,
            InventoryCategory.VideoAdapter,
            computer.VideoAdapters,
            collected,
            context,
            changes,
            entity => entity.ComponentKey,
            data => data.ComponentKey,
            data => new VideoAdapter
            {
                ComputerId = computer.Id,
                Computer = computer,
                ComponentKey = data.ComponentKey
            },
            ApplyVideoAdapter,
            entity => entity.Name,
            CaptureVideoAdapter);
    }

    private static void ApplyVideoAdapter(
    VideoAdapter entity,
    VideoAdapterData data)
    {
        entity.Name =
            Resolve(entity.Name, data.Name);

        entity.AdapterCompatibility =
            Resolve(
                entity.AdapterCompatibility,
                data.AdapterCompatibility);

        entity.VideoProcessor =
            Resolve(entity.VideoProcessor, data.VideoProcessor);

        entity.PnpDeviceId =
            Resolve(entity.PnpDeviceId, data.PnpDeviceId);

        entity.DriverVersion =
            Resolve(entity.DriverVersion, data.DriverVersion);

        entity.DriverDate =
            Resolve(entity.DriverDate, data.DriverDate);

        entity.AdapterRamBytes =
            Resolve(entity.AdapterRamBytes, data.AdapterRamBytes);
    }

    private static Dictionary<string, object?> CaptureVideoAdapter(
    VideoAdapter entity)
    {
        return new()
        {
            [nameof(entity.Name)] = entity.Name,
            [nameof(entity.AdapterCompatibility)] =
                entity.AdapterCompatibility,
            [nameof(entity.VideoProcessor)] = entity.VideoProcessor,
            [nameof(entity.PnpDeviceId)] = entity.PnpDeviceId,
            [nameof(entity.DriverVersion)] = entity.DriverVersion,
            [nameof(entity.DriverDate)] = entity.DriverDate,
            [nameof(entity.AdapterRamBytes)] = entity.AdapterRamBytes
        };
    }

    public static void UpdateNetworkAdapters(
    Computer computer,
    CollectedCategory<NetworkAdapterData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        UpdateCollection(
            computer,
            InventoryCategory.NetworkAdapter,
            computer.NetworkAdapters,
            collected,
            context,
            changes,
            entity => entity.ComponentKey,
            data => data.ComponentKey,
            data => new NetworkAdapter
            {
                ComputerId = computer.Id,
                Computer = computer,
                ComponentKey = data.ComponentKey
            },
            ApplyNetworkAdapter,
            entity => entity.Name ?? entity.MacAddress,
            CaptureNetworkAdapter);
    }

    private static void ApplyNetworkAdapter(
    NetworkAdapter entity,
    NetworkAdapterData data)
    {
        entity.Name =
            Resolve(entity.Name, data.Name);

        entity.Manufacturer =
            Resolve(entity.Manufacturer, data.Manufacturer);

        entity.PnpDeviceId =
            Resolve(entity.PnpDeviceId, data.PnpDeviceId);

        entity.Guid =
            Resolve(entity.Guid, data.Guid);

        entity.MacAddress =
            Resolve(entity.MacAddress, data.MacAddress);

        entity.AdapterType =
            Resolve(entity.AdapterType, data.AdapterType);

        entity.PhysicalAdapter =
            Resolve(entity.PhysicalAdapter, data.PhysicalAdapter);

        entity.Speed =
            Resolve(entity.Speed, data.Speed);

        entity.ConnectionStatus =
            Resolve(entity.ConnectionStatus, data.ConnectionStatus);

        entity.Addresses =
            Resolve(entity.Addresses, data.Addresses);

        entity.Gateways =
            Resolve(entity.Gateways, data.Gateways);

        entity.DnsServers =
            Resolve(entity.DnsServers, data.DnsServers);

        entity.DhcpEnabled =
            Resolve(entity.DhcpEnabled, data.DhcpEnabled);
    }

    private static Dictionary<string, object?> CaptureNetworkAdapter(
    NetworkAdapter entity)
    {
        return new()
        {
            [nameof(entity.Name)] = entity.Name,
            [nameof(entity.Manufacturer)] = entity.Manufacturer,
            [nameof(entity.PnpDeviceId)] = entity.PnpDeviceId,
            [nameof(entity.Guid)] = entity.Guid,
            [nameof(entity.MacAddress)] = entity.MacAddress,
            [nameof(entity.AdapterType)] = entity.AdapterType,
            [nameof(entity.PhysicalAdapter)] = entity.PhysicalAdapter,
            [nameof(entity.Addresses)] = entity.Addresses,
            [nameof(entity.Gateways)] = entity.Gateways,
            [nameof(entity.DnsServers)] = entity.DnsServers,
            [nameof(entity.DhcpEnabled)] = entity.DhcpEnabled
        };
    }

    public static void Update(
        Computer computer,
        ComputerInventoryResult result,
        InventoryChangeContext context,
        ICollection<InventoryChange> changes)
    {
        if (computer.Id != result.ComputerId ||
            computer.Id != context.ComputerId)
        {
            throw new InvalidOperationException(
                "Inventory result belongs to another computer.");
        }

        UpdateProcessors(
            computer, result.Processors, context, changes);

        UpdateMemoryModules(
            computer, result.MemoryModules, context, changes);

        UpdatePhysicalDisks(
            computer, result.PhysicalDisks, context, changes);

        UpdateLogicalDisks(
            computer, result.LogicalDisks, context, changes);

        UpdateVideoAdapters(
            computer, result.VideoAdapters, context, changes);

        UpdateMonitors(
            computer, result.Monitors, context, changes);

        UpdateNetworkAdapters(
            computer, result.NetworkAdapters, context, changes);

        UpdateInstalledApplications(
            computer, result.InstalledApplications, context, changes);
    }

    private static string GetPhysicalDiskSource(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "Physical disk component key is empty.");
        }

        var separator = key.IndexOf(':');

        if (separator <= 0)
        {
            throw new InvalidOperationException(
                $"Invalid physical disk key: {key}.");
        }

        var source = key[..separator].ToUpperInvariant();

        return source switch
        {
            "PHYSICAL" => source,
            "STORAGE" => source,
            "LEGACY" => source,

            _ => throw new InvalidOperationException(
                $"Unknown physical disk source: {source}.")
        };
    }

    public static void UpdatePhysicalDisks(
    Computer computer,
    CollectedCategory<PhysicalDiskData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        const InventoryCategory category =
            InventoryCategory.PhysicalDisk;

        if (collected is null)
        {
            return;
        }

        if (collected.Result.Category != category)
        {
            throw new InvalidOperationException(
                "Unexpected physical disk category.");
        }

        var status = collected.Result.Status;

        if (!InventoryUpdatePolicy.CanUpdate(status))
        {
            return;
        }

        if (collected.Items.Count == 0)
        {
            throw new InvalidOperationException(
                "Physical disk result contains no items.");
        }

        var incomingSources = collected.Items
            .Select(x => GetPhysicalDiskSource(x.ComponentKey))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (incomingSources.Length != 1)
        {
            throw new InvalidOperationException(
                "Mixed physical disk sources are not supported.");
        }

        // Проверяем ключи до изменения текущего состояния.
        _ = collected.Items.ToDictionary(
            x => x.ComponentKey,
            StringComparer.OrdinalIgnoreCase);

        var incomingSource = incomingSources[0];

        var sourceChanged = computer.PhysicalDisks.Any(
            x => GetPhysicalDiskSource(x.ComponentKey)
                 != incomingSource);

        if (sourceChanged)
        {
            if (status != CategoryStatus.Success)
            {
                return;
            }

            computer.PhysicalDisks.Clear();

            InventoryUpdatePolicy.ResetBaseline(
                computer,
                category);
        }

        UpdateCollection(
            computer,
            category,
            computer.PhysicalDisks,
            collected,
            context,
            changes,
            entity => entity.ComponentKey,
            data => data.ComponentKey,
            data => new PhysicalDisk
            {
                ComputerId = computer.Id,
                Computer = computer,
                ComponentKey = data.ComponentKey
            },
            ApplyPhysicalDisk,
            entity => entity.FriendlyName ?? entity.Model,
            CapturePhysicalDisk);
    }

    private static void ApplyPhysicalDisk(
    PhysicalDisk entity,
    PhysicalDiskData data)
    {
        entity.FriendlyName =
            Resolve(entity.FriendlyName, data.FriendlyName);

        entity.Manufacturer =
            Resolve(entity.Manufacturer, data.Manufacturer);

        entity.Model =
            Resolve(entity.Model, data.Model);

        entity.SerialNumber =
            Resolve(entity.SerialNumber, data.SerialNumber);

        entity.UniqueId =
            Resolve(entity.UniqueId, data.UniqueId);

        entity.SizeBytes =
            Resolve(entity.SizeBytes, data.SizeBytes);

        entity.MediaType =
            Resolve(entity.MediaType, data.MediaType);

        entity.BusType =
            Resolve(entity.BusType, data.BusType);

        entity.FirmwareVersion =
            Resolve(entity.FirmwareVersion, data.FirmwareVersion);
    }

    private static Dictionary<string, object?> CapturePhysicalDisk(
    PhysicalDisk entity)
    {
        return new()
        {
            [nameof(entity.FriendlyName)] = entity.FriendlyName,
            [nameof(entity.Manufacturer)] = entity.Manufacturer,
            [nameof(entity.Model)] = entity.Model,
            [nameof(entity.SerialNumber)] = entity.SerialNumber,
            [nameof(entity.UniqueId)] = entity.UniqueId,
            [nameof(entity.SizeBytes)] = entity.SizeBytes,
            [nameof(entity.MediaType)] = entity.MediaType,
            [nameof(entity.BusType)] = entity.BusType,
            [nameof(entity.FirmwareVersion)] = entity.FirmwareVersion
        };
    }

    public static void UpdateMonitors(
    Computer computer,
    CollectedCategory<MonitorData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        UpdateCollection(
            computer,
            InventoryCategory.Monitor,
            computer.Monitors,
            collected,
            context,
            changes,
            entity => entity.ComponentKey,
            data => data.ComponentKey,
            data => new ComputerMonitor
            {
                ComputerId = computer.Id,
                Computer = computer,
                ComponentKey = data.ComponentKey
            },
            ApplyMonitor,
            entity => entity.FriendlyName ?? entity.ProductCode,
            CaptureMonitor);
    }

    private static void ApplyMonitor(
    ComputerMonitor entity,
    MonitorData data)
    {
        entity.Manufacturer =
            Resolve(entity.Manufacturer, data.Manufacturer);

        entity.FriendlyName =
            Resolve(entity.FriendlyName, data.FriendlyName);

        entity.ProductCode =
            Resolve(entity.ProductCode, data.ProductCode);

        entity.SerialNumber =
            Resolve(entity.SerialNumber, data.SerialNumber);

        entity.YearOfManufacture =
            Resolve(
                entity.YearOfManufacture,
                data.YearOfManufacture);

        entity.WeekOfManufacture =
            Resolve(
                entity.WeekOfManufacture,
                data.WeekOfManufacture);

        entity.InstanceName =
            Resolve(entity.InstanceName, data.InstanceName);

        entity.Active =
            Resolve(entity.Active, data.Active);

        entity.Width =
            Resolve(entity.Width, data.Width);

        entity.Height =
            Resolve(entity.Height, data.Height);

        entity.ConnectionType =
            Resolve(entity.ConnectionType, data.ConnectionType);
    }

    private static Dictionary<string, object?> CaptureMonitor(
    ComputerMonitor entity)
    {
        return new()
        {
            [nameof(entity.Manufacturer)] = entity.Manufacturer,
            [nameof(entity.FriendlyName)] = entity.FriendlyName,
            [nameof(entity.ProductCode)] = entity.ProductCode,
            [nameof(entity.SerialNumber)] = entity.SerialNumber,
            [nameof(entity.YearOfManufacture)] =
                entity.YearOfManufacture,
            [nameof(entity.WeekOfManufacture)] =
                entity.WeekOfManufacture,
            [nameof(entity.InstanceName)] = entity.InstanceName,
            [nameof(entity.Width)] = entity.Width,
            [nameof(entity.Height)] = entity.Height,
            [nameof(entity.ConnectionType)] = entity.ConnectionType
        };
    }

    public static void UpdateInstalledApplications(
    Computer computer,
    CollectedCategory<InstalledApplicationData>? collected,
    InventoryChangeContext context,
    ICollection<InventoryChange> changes)
    {
        UpdateCollection(
            computer,
            InventoryCategory.InstalledApplication,
            computer.InstalledApplications,
            collected,
            context,
            changes,
            entity => entity.ComponentKey,
            data => data.ComponentKey,
            data => new InstalledApplication
            {
                ComputerId = computer.Id,
                Computer = computer,
                ComponentKey = data.ComponentKey,
                Name = data.Name,
                InstallScope = data.InstallScope,
                Source = data.Source
            },
            ApplyInstalledApplication,
            entity => entity.Name,
            CaptureInstalledApplication);
    }

    private static void ApplyInstalledApplication(
    InstalledApplication entity,
    InstalledApplicationData data)
    {
        entity.Name = data.Name;

        entity.InstallScope = data.InstallScope;

        entity.Source = data.Source;

        entity.Version =
            Resolve(entity.Version, data.Version);

        entity.Publisher =
            Resolve(entity.Publisher, data.Publisher);

        entity.InstallDate =
            Resolve(entity.InstallDate, data.InstallDate);

        entity.EstimatedSizeBytes =
            Resolve(
                entity.EstimatedSizeBytes,
                data.EstimatedSizeBytes);

        entity.InstallLocation =
            Resolve(
                entity.InstallLocation,
                data.InstallLocation);

        entity.UserSid =
            Resolve(entity.UserSid, data.UserSid);

        entity.IsSystemComponent =
            Resolve(
                entity.IsSystemComponent,
                data.IsSystemComponent);

        entity.ReleaseType =
            Resolve(entity.ReleaseType, data.ReleaseType);
    }

    private static Dictionary<string, object?>
    CaptureInstalledApplication(InstalledApplication entity)
    {
        return new()
        {
            [nameof(entity.Name)] = entity.Name,
            [nameof(entity.Version)] = entity.Version,
            [nameof(entity.Publisher)] = entity.Publisher,
            [nameof(entity.InstallDate)] = entity.InstallDate,
            [nameof(entity.EstimatedSizeBytes)] =
                entity.EstimatedSizeBytes,
            [nameof(entity.InstallLocation)] =
                entity.InstallLocation,
            [nameof(entity.InstallScope)] = entity.InstallScope,
            [nameof(entity.Source)] = entity.Source,
            [nameof(entity.UserSid)] = entity.UserSid,
            [nameof(entity.IsSystemComponent)] =
                entity.IsSystemComponent,
            [nameof(entity.ReleaseType)] = entity.ReleaseType
        };
    }
}