using Microsoft.Management.Infrastructure;
using Microsoft.Management.Infrastructure.Options;

namespace Inventory.Infrastructure.Windows;

public sealed class WindowsInventoryCollector
{
    public void Query(
        CimSession session,
        string namespaceName,
        string query,
        TimeSpan timeout,
        Action<CimInstance> processInstance,
        CancellationToken cancellationToken = default)
    {
        using var options = new CimOperationOptions
        {
            Timeout = timeout,
            CancellationToken = cancellationToken
        };

        var instances = session.QueryInstances(
            namespaceName,
            "WQL",
            query,
            options);

        foreach (var instance in instances)
        {
            using (instance)
            {
                cancellationToken.ThrowIfCancellationRequested();

                processInstance(instance);
            }
        }
    }
}