using Inventory.Infrastructure.Windows.Collectors;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Infrastructure.Windows;

public static class WindowsInventoryExtensions
{
    public static IServiceCollection AddWindowsInventory(
        this IServiceCollection services)
    {
        services.AddSingleton<WindowsConnection>();

        services.AddSingleton<WindowsInventoryCollector>();

        services.AddSingleton<WindowsRegistryReader>();

        services.AddSingleton<ComputerCollector>();

        services.AddSingleton<ProcessorCollector>();

        services.AddSingleton<MemoryCollector>();

        services.AddSingleton<MotherboardCollector>();

        services.AddSingleton<BiosCollector>();

        services.AddSingleton<PhysicalDiskCollector>();

        services.AddSingleton<LogicalDiskCollector>();

        services.AddSingleton<VideoAdapterCollector>();

        services.AddSingleton<MonitorCollector>();

        services.AddSingleton<OperatingSystemCollector>();

        services.AddSingleton<NetworkAdapterCollector>();

        services.AddSingleton<InstalledApplicationCollector>();

        services.AddSingleton<ComputerInventoryCollector>();

        return services;
    }
}