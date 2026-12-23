using Inventory.Collector;
using Inventory.Collector.Probes;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.ActiveDirectory;
using Inventory.Collector.Scanning;
using Inventory.Infrastructure.Windows;
using Inventory.Collector.Scheduling;

if (args.Length > 0 && args[0] == "--probe")
{
    if (args.Length < 2)
    {
        Console.Error.WriteLine("Probe name is required.");

        return 1;
    }

    return args[1] switch
    {
        "ldap" => LdapProbe.Run(args[2..]),
        "cim" => CimProbe.Run(args[2..]),
        "registry" => RegistryProbe.Run(args[2..]),
        "storage" => StorageProbe.Run(args[2..]),
        "monitor" => MonitorProbe.Run(args[2..]),
        _ => UnknownProbe()
    };
}

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration
    .GetConnectionString("Inventory")
    ?? throw new InvalidOperationException(
        "Connection string 'Inventory' is not configured.");

builder.Services.AddInventoryPersistence(connectionString);
builder.Services.AddWindowsInventory();

builder.Services.AddSingleton<ActiveDirectoryDiscovery>();
builder.Services.AddSingleton<InventoryUpdater>();
builder.Services.AddSingleton<ComputerDiscoveryUpdater>();

builder.Services.AddSingleton<DirectoryDiscoveryService>();
builder.Services.AddSingleton<ScanScopePreparer>();
builder.Services.AddSingleton<ScanCoordinator>();
builder.Services.AddSingleton<ScanScheduler>();

builder.Services.Configure<HostOptions>(options =>
{
    options.ShutdownTimeout =
        TimeSpan.FromMinutes(5);

    options.BackgroundServiceExceptionBehavior =
        BackgroundServiceExceptionBehavior.StopHost;
});

builder.Services.AddHostedService<Worker>();

var host = builder.Build();

host.Run();

return 0;

static int UnknownProbe()
{
    Console.Error.WriteLine("Unknown probe.");

    return 1;
}