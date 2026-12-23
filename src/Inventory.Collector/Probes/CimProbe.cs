using Inventory.Infrastructure.Windows;
using Microsoft.Management.Infrastructure;

namespace Inventory.Collector.Probes;

internal static class CimProbe
{
    private const string CimNamespace = @"root\cimv2";

    public static int Run(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine(
                "Usage: --probe cim <computer-fqdn>");

            return 1;
        }

        var computerName = args[0];

        try
        {
            var connection = new WindowsConnection();
            var collector = new WindowsInventoryCollector();

            using var cancellation =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(180));

            using var session = connection.Connect(
                computerName,
                TimeSpan.FromSeconds(15));

            Console.WriteLine($"Computer: {computerName}");

            var success = true;

            success &= PrintCategory(
                collector,
                session,
                "Processor",
                """
                SELECT Name, Manufacturer,
                       NumberOfCores,
                       NumberOfLogicalProcessors,
                       MaxClockSpeed
                FROM Win32_Processor
                """,
                cancellation.Token);

            success &= PrintCategory(
                collector,
                session,
                "Memory",
                """
                SELECT Manufacturer, PartNumber,
                       SerialNumber, Capacity,
                       Speed, DeviceLocator, BankLabel
                FROM Win32_PhysicalMemory
                """,
                cancellation.Token);

            success &= PrintCategory(
                collector,
                session,
                "Operating system",
                """
                SELECT Caption, Version, BuildNumber,
                       OSArchitecture, InstallDate,
                       LastBootUpTime
                FROM Win32_OperatingSystem
                """,
                cancellation.Token);

            return success ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);

            return 1;
        }
    }

    private static bool PrintCategory(
        WindowsInventoryCollector collector,
        CimSession session,
        string category,
        string query,
        CancellationToken cancellationToken)
    {
        Console.WriteLine();
        Console.WriteLine($"=== {category} ===");

        try
        {
            var count = 0;

            collector.Query(
                session,
                CimNamespace,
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
                cancellationToken);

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