using Inventory.Infrastructure.Windows;
using Inventory.Infrastructure.Windows.Mapping;
using Microsoft.Management.Infrastructure;

namespace Inventory.Collector.Probes;

internal static class MonitorProbe
{
    private const string MonitorNamespace =
        @"root\wmi";

    public static int Run(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine(
                "Usage: --probe monitor <computer-fqdn>");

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
                "WmiMonitorID",
                """
                SELECT InstanceName, Active,
                       ManufacturerName,
                       ProductCodeID,
                       SerialNumberID,
                       UserFriendlyName,
                       WeekOfManufacture,
                       YearOfManufacture
                FROM WmiMonitorID
                """,
                token);

            success &= PrintQuery(
                collector,
                session,
                "WmiMonitorBasicDisplayParams",
                """
                SELECT InstanceName, Active,
                       MaxHorizontalImageSize,
                       MaxVerticalImageSize
                FROM WmiMonitorBasicDisplayParams
                """,
                token);

            success &= PrintQuery(
                collector,
                session,
                "WmiMonitorConnectionParams",
                """
                SELECT InstanceName, Active,
                       VideoOutputTechnology
                FROM WmiMonitorConnectionParams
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
                MonitorNamespace,
                query,
                TimeSpan.FromSeconds(30),
                instance =>
                {
                    count++;

                    Console.WriteLine($"Instance #{count}");

                    foreach (var property in
                             instance.CimInstanceProperties)
                    {
                        var value = property.Value switch
                        {
                            ushort[] characters =>
                                MonitorEdidDecoder.DecodeString(
                                    characters),

                            null => null,

                            _ => property.Value.ToString()
                        };

                        Console.WriteLine(
                            $"{property.Name}: " +
                            $"{value ?? "Unknown"}");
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