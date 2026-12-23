using Inventory.Infrastructure.Windows;
using Microsoft.Management.Infrastructure;

namespace Inventory.Collector.Probes;

internal static class StorageProbe
{
    private const string StorageNamespace =
        @"root\Microsoft\Windows\Storage";

    private const string CimNamespace =
        @"root\cimv2";

    public static int Run(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine(
                "Usage: --probe storage <computer-fqdn>");

            return 1;
        }

        try
        {
            var connection = new WindowsConnection();
            var collector = new WindowsInventoryCollector();

            using var cancellation =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(180));

            using var session = connection.Connect(
                args[0],
                TimeSpan.FromSeconds(15));

            var token = cancellation.Token;
            var success = true;

            success &= PrintQuery(
                collector,
                session,
                StorageNamespace,
                "MSFT_PhysicalDisk",
                """
                SELECT FriendlyName, Manufacturer,
                       Model, SerialNumber, UniqueId,
                       Size, MediaType, BusType,
                       FirmwareVersion
                FROM MSFT_PhysicalDisk
                """,
                token);

            success &= PrintQuery(
                collector,
                session,
                StorageNamespace,
                "MSFT_Disk",
                """
                SELECT Number, FriendlyName,
                       Manufacturer, Model,
                       SerialNumber, UniqueId,
                       Size, BusType,
                       PartitionStyle
                FROM MSFT_Disk
                """,
                token);

            success &= PrintQuery(
                collector,
                session,
                CimNamespace,
                "Win32_DiskDrive",
                """
                SELECT DeviceID, Model,
                       Manufacturer, SerialNumber,
                       FirmwareRevision, Size,
                       InterfaceType, MediaType,
                       PNPDeviceID
                FROM Win32_DiskDrive
                """,
                token);

            success &= PrintQuery(
                collector,
                session,
                CimNamespace,
                "Win32_LogicalDisk",
                """
                SELECT DeviceID, VolumeName,
                       VolumeSerialNumber,
                       FileSystem, Size, FreeSpace
                FROM Win32_LogicalDisk
                WHERE DriveType = 3
                """,
                token);

            return success ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);

            return 1;
        }
    }

    private static bool PrintQuery(
        WindowsInventoryCollector collector,
        CimSession session,
        string namespaceName,
        string category,
        string query,
        CancellationToken token)
    {
        Console.WriteLine();
        Console.WriteLine($"=== {category} ===");

        try
        {
            var count = 0;

            collector.Query(
                session,
                namespaceName,
                query,
                TimeSpan.FromSeconds(30),
                instance =>
                {
                    count++;

                    Console.WriteLine($"Instance #{count}");

                    foreach (var property in
                             instance.CimInstanceProperties)
                    {
                        Console.WriteLine(
                            $"{property.Name}: " +
                            $"{property.Value ?? "Unknown"}");
                    }

                    Console.WriteLine();
                },
                token);

            Console.WriteLine($"Instances: {count}");

            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(
                $"{category}: {exception.Message}");

            return false;
        }
    }
}