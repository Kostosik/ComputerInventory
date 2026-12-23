using Microsoft.Management.Infrastructure;
using Microsoft.Management.Infrastructure.Options;

namespace Inventory.Infrastructure.Windows;

public sealed class WindowsConnection
{
    public CimSession Connect(
        string computerName,
        TimeSpan timeout)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(computerName);

        using var options = new WSManSessionOptions
        {
            Timeout = timeout,
            DestinationPort = 5985,
            UseSsl = false,
            NoEncryption = false
        };

        options.AddDestinationCredentials(
            new CimCredential(
                ImpersonatedAuthenticationMechanism.Kerberos));

        return CimSession.Create(computerName, options);
    }
}