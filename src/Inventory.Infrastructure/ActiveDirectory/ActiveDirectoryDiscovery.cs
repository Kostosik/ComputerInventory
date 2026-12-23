using System.DirectoryServices.Protocols;
using System.Globalization;
using Inventory.Core.Models;

namespace Inventory.Infrastructure.ActiveDirectory;

public sealed class ActiveDirectoryDiscovery
{
    private const int PageSize = 500;

    private static readonly TimeSpan RequestTimeout =
        TimeSpan.FromSeconds(30);

    public DirectoryDiscoveryResult Discover(
        string domainController,
        string? searchBase = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            domainController);

        cancellationToken.ThrowIfCancellationRequested();

        using var connection = new LdapConnection(
            new LdapDirectoryIdentifier(domainController, 389))
        {
            AuthType = AuthType.Negotiate,
            Timeout = RequestTimeout
        };

        connection.SessionOptions.ProtocolVersion = 3;

        connection.SessionOptions.Signing = true;

        connection.SessionOptions.Sealing = true;

        connection.SessionOptions.ReferralChasing =
            ReferralChasingOptions.None;

        connection.Bind();

        cancellationToken.ThrowIfCancellationRequested();

        var effectiveSearchBase =
            string.IsNullOrWhiteSpace(searchBase)
                ? GetDefaultNamingContext(connection)
                : searchBase.Trim();

        var computers = SearchComputers(
            connection,
            effectiveSearchBase,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        return new DirectoryDiscoveryResult
        {
            SearchBaseDn = effectiveSearchBase,
            ObservedAt = DateTimeOffset.UtcNow,
            Computers = computers
        };
    }

    private static string GetDefaultNamingContext(
        LdapConnection connection)
    {
        var request = new SearchRequest(
            string.Empty,
            "(objectClass=*)",
            SearchScope.Base,
            "defaultNamingContext");

        var response = ExecuteSearch(connection, request);

        if (response.Entries.Count != 1)
        {
            throw new InvalidOperationException(
                "Unable to read Active Directory RootDSE.");
        }

        return ReadRequiredString(
            response.Entries[0],
            "defaultNamingContext");
    }

    private static IReadOnlyList<DiscoveredComputer>
        SearchComputers(
            LdapConnection connection,
            string searchBase,
            CancellationToken cancellationToken)
    {
        var computers = new List<DiscoveredComputer>();

        var objectGuids = new HashSet<Guid>();

        var request = new SearchRequest(
            searchBase,
            "(&(objectCategory=computer)(objectClass=computer))",
            SearchScope.Subtree,
            "objectGUID",
            "name",
            "dNSHostName",
            "sAMAccountName",
            "description",
            "userAccountControl",
            "operatingSystem",
            "operatingSystemVersion",
            "whenCreated",
            "whenChanged",
            "lastLogonTimestamp");

        var pageControl =
            new PageResultRequestControl(PageSize)
            {
                IsCritical = true
            };

        request.Controls.Add(pageControl);

        do
        {
            cancellationToken.ThrowIfCancellationRequested();

            var response = ExecuteSearch(
                connection,
                request);

            foreach (SearchResultEntry entry in response.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var computer = MapComputer(entry);

                if (!objectGuids.Add(computer.ObjectGuid))
                {
                    throw new InvalidOperationException(
                        $"Duplicate objectGUID: " +
                        $"{computer.ObjectGuid}");
                }

                computers.Add(computer);
            }

            var pageResponse = response.Controls
                .OfType<PageResultResponseControl>()
                .SingleOrDefault()
                ?? throw new InvalidOperationException(
                    "LDAP paging response is missing.");

            pageControl.Cookie = pageResponse.Cookie;
        }
        while (pageControl.Cookie.Length > 0);

        return computers.AsReadOnly();
    }

    private static SearchResponse ExecuteSearch(
        LdapConnection connection,
        SearchRequest request)
    {
        var response = (SearchResponse)connection.SendRequest(
            request,
            RequestTimeout);

        if (response.ResultCode != ResultCode.Success)
        {
            throw new InvalidOperationException(
                $"LDAP search failed: {response.ResultCode}");
        }

        if (response.References.Count > 0)
        {
            throw new InvalidOperationException(
                "LDAP search returned unresolved referrals.");
        }

        return response;
    }

    private static DiscoveredComputer MapComputer(
        SearchResultEntry entry)
    {
        var distinguishedName = entry.DistinguishedName;

        if (string.IsNullOrWhiteSpace(distinguishedName))
        {
            throw new InvalidOperationException(
                "Computer distinguished name is missing.");
        }

        var accountControl = ReadRequiredString(
            entry,
            "userAccountControl");

        if (!int.TryParse(
                accountControl,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var userAccountControl))
        {
            throw new InvalidOperationException(
                $"Invalid userAccountControl: " +
                $"{distinguishedName}");
        }

        return new DiscoveredComputer
        {
            ObjectGuid = ReadObjectGuid(entry),

            Name = ReadRequiredString(entry, "name"),

            DnsHostName = ReadString(entry, "dNSHostName"),

            DistinguishedName = distinguishedName,

            SamAccountName = ReadString(
                entry, "sAMAccountName"),

            Description = ReadString(
                entry, "description"),

            UserAccountControl = userAccountControl,

            OperatingSystem = ReadString(
                entry, "operatingSystem"),

            OperatingSystemVersion = ReadString(
                entry, "operatingSystemVersion"),

            CreatedAt = ReadGeneralizedTime(
                entry, "whenCreated"),

            ChangedAt = ReadGeneralizedTime(
                entry, "whenChanged"),

            LastLogonTimestamp = ReadFileTime(
                entry, "lastLogonTimestamp")
        };
    }

    private static Guid ReadObjectGuid(
        SearchResultEntry entry)
    {
        var attribute = entry.Attributes["objectGUID"];

        if (attribute is null ||
            attribute.Count != 1 ||
            attribute[0] is not byte[] bytes ||
            bytes.Length != 16)
        {
            throw new InvalidOperationException(
                $"Invalid objectGUID: " +
                $"{entry.DistinguishedName}");
        }

        var guid = new Guid(bytes);

        if (guid == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"Empty objectGUID: " +
                $"{entry.DistinguishedName}");
        }

        return guid;
    }

    private static string ReadRequiredString(
        SearchResultEntry entry,
        string attributeName)
    {
        return ReadString(entry, attributeName)
            ?? throw new InvalidOperationException(
                $"Missing {attributeName}: " +
                $"{entry.DistinguishedName}");
    }

    private static string? ReadString(
        SearchResultEntry entry,
        string attributeName)
    {
        var attribute = entry.Attributes[attributeName];

        if (attribute is null || attribute.Count == 0)
        {
            return null;
        }

        if (attribute.Count != 1)
        {
            throw new InvalidOperationException(
                $"Unexpected multiple values for " +
                $"{attributeName}: {entry.DistinguishedName}");
        }

        var value =
            attribute.GetValues(typeof(string))[0] as string;

        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static DateTimeOffset? ReadGeneralizedTime(
        SearchResultEntry entry,
        string attributeName)
    {
        var value = ReadString(entry, attributeName);

        if (value is null)
        {
            return null;
        }

        string[] formats =
        [
            "yyyyMMddHHmmss'Z'",
            "yyyyMMddHHmmss.FFFFFFF'Z'"
        ];

        if (!DateTimeOffset.TryParseExact(
                value,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal,
                out var result))
        {
            throw new InvalidOperationException(
                $"Invalid {attributeName}: " +
                $"{entry.DistinguishedName}");
        }

        return result;
    }

    private static DateTimeOffset? ReadFileTime(
        SearchResultEntry entry,
        string attributeName)
    {
        var value = ReadString(entry, attributeName);

        if (value is null)
        {
            return null;
        }

        if (!long.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var fileTime))
        {
            throw new InvalidOperationException(
                $"Invalid {attributeName}: " +
                $"{entry.DistinguishedName}");
        }

        if (fileTime == 0)
        {
            return null;
        }

        return DateTimeOffset.FromFileTime(fileTime)
            .ToUniversalTime();
    }
}