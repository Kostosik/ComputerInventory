using Inventory.Infrastructure.Windows;
using Microsoft.Management.Infrastructure;

namespace Inventory.Collector.Probes;

internal static class RegistryProbe
{
    private const string UninstallPath =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    private const string Wow64UninstallPath =
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall";

    private const string WindowsVersionPath =
        @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    public static int Run(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine(
                "Usage: --probe registry <computer-fqdn>");

            return 1;
        }

        try
        {
            var connection = new WindowsConnection();
            var registry = new WindowsRegistryReader();

            using var cancellation =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(180));

            using var session = connection.Connect(
                args[0],
                TimeSpan.FromSeconds(15));

            var token = cancellation.Token;

            PrintWindowsVersion(registry, session, token);

            PrintApplications(
                registry,
                session,
                UninstallPath,
                token);

            PrintApplications(
                registry,
                session,
                Wow64UninstallPath,
                token);

            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);

            return 1;
        }
    }

    private static void PrintWindowsVersion(
        WindowsRegistryReader registry,
        CimSession session,
        CancellationToken token)
    {
        Console.WriteLine("=== Windows version ===");

        var displayVersion = registry.ReadString(
            session, WindowsVersionPath,
            "DisplayVersion", token);

        var editionId = registry.ReadString(
            session, WindowsVersionPath,
            "EditionID", token);

        var ubr = registry.ReadDword(
            session, WindowsVersionPath,
            "UBR", token);

        Console.WriteLine(
            $"DisplayVersion: {displayVersion ?? "-"}");

        Console.WriteLine(
            $"EditionID: {editionId ?? "-"}");

        Console.WriteLine(
            $"UBR: {ubr?.ToString() ?? "-"}");
    }

    private static void PrintApplications(
        WindowsRegistryReader registry,
        CimSession session,
        string uninstallPath,
        CancellationToken token)
    {
        Console.WriteLine();
        Console.WriteLine($"=== {uninstallPath} ===");

        var subKeys = registry.EnumerateSubKeys(
            session,
            uninstallPath,
            token);

        var count = 0;

        foreach (var subKey in subKeys)
        {
            token.ThrowIfCancellationRequested();

            var keyPath = $@"{uninstallPath}\{subKey}";

            var name = registry.ReadString(
                session, keyPath, "DisplayName", token);

            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var version = registry.ReadString(
                session, keyPath, "DisplayVersion", token);

            var publisher = registry.ReadString(
                session, keyPath, "Publisher", token);

            var installDate = registry.ReadString(
                session, keyPath, "InstallDate", token);

            var installLocation = registry.ReadString(
                session, keyPath, "InstallLocation", token);

            var estimatedSize = registry.ReadDword(
                session, keyPath, "EstimatedSize", token);

            var systemComponent = registry.ReadDword(
                session, keyPath, "SystemComponent", token);

            var releaseType = registry.ReadString(
                session, keyPath, "ReleaseType", token);

            count++;

            Console.WriteLine();
            Console.WriteLine($"Application #{count}");
            Console.WriteLine($"Registry key: {subKey}");
            Console.WriteLine($"Name: {name}");
            Console.WriteLine($"Version: {version ?? "-"}");
            Console.WriteLine($"Publisher: {publisher ?? "-"}");
            Console.WriteLine($"InstallDate: {installDate ?? "-"}");
            Console.WriteLine($"InstallLocation: {installLocation ?? "-"}");
            Console.WriteLine($"EstimatedSize (KiB): {estimatedSize}");
            Console.WriteLine($"SystemComponent: {systemComponent}");
            Console.WriteLine($"ReleaseType: {releaseType ?? "-"}");
        }

        Console.WriteLine();
        Console.WriteLine($"Registry entries: {subKeys.Count}");
        Console.WriteLine($"Applications: {count}");
    }
}