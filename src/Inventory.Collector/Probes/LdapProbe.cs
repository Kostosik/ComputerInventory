using Inventory.Infrastructure.ActiveDirectory;

namespace Inventory.Collector.Probes;

internal static class LdapProbe
{
    public static int Run(string[] args)
    {
        if (args.Length is < 1 or > 2)
        {
            Console.Error.WriteLine(
                "Usage: --probe ldap <domain-controller> [search-base]");

            return 1;
        }

        try
        {
            var discovery = new ActiveDirectoryDiscovery();

            var result = discovery.Discover(
                args[0],
                args.Length == 2 ? args[1] : null);

            var computers = result.Computers;

            Console.WriteLine(
                $"Search base: {result.SearchBaseDn}");

            Console.WriteLine(
                $"Observed at: {result.ObservedAt:O}");

            Console.WriteLine();

            foreach (var computer in computers.OrderBy(x => x.Name))
            {
                Console.WriteLine(
                    $"{computer.ObjectGuid} | " +
                    $"{computer.Name} | " +
                    $"{computer.DnsHostName ?? "-"} | " +
                    $"{(computer.IsEnabled ? "Enabled" : "Disabled")}");

                Console.WriteLine(
                    $"  DN: {computer.DistinguishedName}");

                Console.WriteLine(
                    $"  Description: {computer.Description ?? "-"}");

                Console.WriteLine(
                    $"  OS: {computer.OperatingSystem ?? "-"}");

                Console.WriteLine(
                    $"  OS version: {computer.OperatingSystemVersion ?? "-"}");

                Console.WriteLine(
                    $"  Last logon: " +
                    $"{computer.LastLogonTimestamp?.ToString("O") ?? "-"}");
            }

            Console.WriteLine();
            Console.WriteLine($"Total: {computers.Count}");
            Console.WriteLine(
                $"Enabled: {computers.Count(x => x.IsEnabled)}");
            Console.WriteLine(
                $"Disabled: {computers.Count(x => !x.IsEnabled)}");
            Console.WriteLine(
                $"Without DNS: {computers.Count(x => string.IsNullOrWhiteSpace(x.DnsHostName))}");

            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }
}