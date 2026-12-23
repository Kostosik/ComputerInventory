using Microsoft.Management.Infrastructure;
using Microsoft.Management.Infrastructure.Options;

namespace Inventory.Infrastructure.Windows;

public sealed class WindowsRegistryReader
{
    private const uint HKeyLocalMachine = 0x80000002;

    private const uint Success = 0;
    private const uint FileNotFound = 2;
    private const uint PathNotFound = 3;

    private const string RegistryNamespace = @"root\default";
    private const string RegistryClass = "StdRegProv";

    public IReadOnlyList<string> EnumerateSubKeys(
        CimSession session,
        string keyPath,
        CancellationToken cancellationToken = default,
        TimeSpan? timeout = null)
    {
        using var result = Invoke(
            session,
            "EnumKey",
            keyPath,
            null,
            cancellationToken,timeout);

        if (!HasResult(result, keyPath))
        {
            return Array.Empty<string>();
        }

        var parameter = result.OutParameters["sNames"];

        if (parameter is null)
        {
            throw new InvalidOperationException(
                "Registry enumeration returned no sNames parameter.");
        }

        return parameter.Value switch
        {
            null => Array.Empty<string>(),

            string[] names => names,

            _ => throw new InvalidOperationException(
                "Registry enumeration returned invalid subkeys.")
        };
    }

    public string? ReadString(
        CimSession session,
        string keyPath,
        string valueName,
        CancellationToken cancellationToken = default,
        TimeSpan? timeout = null)
    {
        using var result = Invoke(
            session,
            "GetStringValue",
            keyPath,
            valueName,
            cancellationToken,
            timeout);

        if (!HasResult(result, keyPath))
        {
            return null;
        }

        var parameter = result.OutParameters["sValue"];

        if (parameter?.Value is not string value)
        {
            throw new InvalidOperationException(
                $"Invalid registry string value: " +
                $"{keyPath}\\{valueName}.");
        }

        return value;
    }

    public uint? ReadDword(
        CimSession session,
        string keyPath,
        string valueName,
        CancellationToken cancellationToken = default,
        TimeSpan? timeout = null)
    {
        using var result = Invoke(
            session,
            "GetDWORDValue",
            keyPath,
            valueName,
            cancellationToken,timeout);

        if (!HasResult(result, keyPath))
        {
            return null;
        }

        var parameter = result.OutParameters["uValue"];

        if (parameter?.Value is not uint value)
        {
            throw new InvalidOperationException(
                $"Invalid registry DWORD value: " +
                $"{keyPath}\\{valueName}.");
        }

        return value;
    }

    private static CimMethodResult Invoke(
        CimSession session,
        string methodName,
        string keyPath,
        string? valueName,
        CancellationToken cancellationToken,
        TimeSpan? timeout)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var parameters =
            new CimMethodParametersCollection();

        parameters.Add(
            CimMethodParameter.Create(
                "hDefKey",
                HKeyLocalMachine,
                CimType.UInt32,
                CimFlags.In));

        parameters.Add(
            CimMethodParameter.Create(
                "sSubKeyName",
                keyPath,
                CimType.String,
                CimFlags.In));

        if (valueName is not null)
        {
            parameters.Add(
                CimMethodParameter.Create(
                    "sValueName",
                    valueName,
                    CimType.String,
                    CimFlags.In));
        }

        using var options = new CimOperationOptions
        {
            Timeout = timeout ?? TimeSpan.FromSeconds(30),

            CancellationToken = cancellationToken
        };

        return session.InvokeMethod(
            RegistryNamespace,
            RegistryClass,
            methodName,
            parameters,
            options);
    }

    private static bool HasResult(
        CimMethodResult result,
        string keyPath)
    {
        if (result.ReturnValue?.Value is not uint code)
        {
            throw new InvalidOperationException(
                "Registry operation returned no status code.");
        }

        return code switch
        {
            Success => true,

            FileNotFound or PathNotFound => false,

            _ => throw new InvalidOperationException(
                $"Registry operation failed. " +
                $"Code: {code}. Key: {keyPath}")
        };
    }
}