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
        CancellationToken cancellationToken = default)
    {
        using var result = Invoke(
            session,
            "EnumKey",
            keyPath,
            null,
            cancellationToken);

        if (!HasResult(result, keyPath))
        {
            return Array.Empty<string>();
        }

        return result.OutParameters["sNames"]?.Value
            as string[] ?? Array.Empty<string>();
    }

    public string? ReadString(
        CimSession session,
        string keyPath,
        string valueName,
        CancellationToken cancellationToken = default)
    {
        using var result = Invoke(
            session,
            "GetStringValue",
            keyPath,
            valueName,
            cancellationToken);

        if (!HasResult(result, keyPath))
        {
            return null;
        }

        return result.OutParameters["sValue"]?.Value
            as string;
    }

    public uint? ReadDword(
        CimSession session,
        string keyPath,
        string valueName,
        CancellationToken cancellationToken = default)
    {
        using var result = Invoke(
            session,
            "GetDWORDValue",
            keyPath,
            valueName,
            cancellationToken);

        if (!HasResult(result, keyPath))
        {
            return null;
        }

        return result.OutParameters["uValue"]?.Value
            is uint value ? value : null;
    }

    private static CimMethodResult Invoke(
        CimSession session,
        string methodName,
        string keyPath,
        string? valueName,
        CancellationToken cancellationToken)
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
            Timeout = TimeSpan.FromSeconds(30),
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