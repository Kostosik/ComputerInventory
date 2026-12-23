using System.DirectoryServices.Protocols;

namespace Inventory.Infrastructure.ActiveDirectory;

public sealed class ActiveDirectoryDiscovery
{
    private const int AccountDisabled = 0x0002;
    private const int PageSize = 500;

    public IReadOnlyList<DiscoveredComputer> Discover(
        string domainController,
        string? searchBase = null)
    {
        using var connection = new LdapConnection(
            new LdapDirectoryIdentifier(domainController, 389))
        {
            AuthType = AuthType.Negotiate,
            Timeout = TimeSpan.FromSeconds(30)
        };

        connection.SessionOptions.ProtocolVersion = 3;
        connection.SessionOptions.Signing = true;
        connection.SessionOptions.Sealing = true;
        connection.SessionOptions.ReferralChasing =
            ReferralChasingOptions.None;

        connection.Bind();

        searchBase ??= GetDefaultNamingContext(connection);

        return SearchComputers(connection, searchBase);
    }

    private static string GetDefaultNamingContext(
        LdapConnection connection)
    {
        var request = new SearchRequest(
            string.Empty,
            "(objectClass=*)",
            SearchScope.Base,
            "defaultNamingContext");

        var response =
            (SearchResponse)connection.SendRequest(request);

        if (response.Entries.Count != 1)
        {
            throw new InvalidOperationException(
                "Unable to read Active Directory RootDSE.");
        }

        return ReadString(
            response.Entries[0],
            "defaultNamingContext")
            ?? throw new InvalidOperationException(
                "Default naming context is missing.");
    }

    private static IReadOnlyList<DiscoveredComputer>
        SearchComputers(
            LdapConnection connection,
            string searchBase)
    {
        var computers = new List<DiscoveredComputer>();

        var request = new SearchRequest(
            searchBase,
            "(&(objectCategory=computer)(objectClass=computer))",
            SearchScope.Subtree,
            "objectGUID",
            "name",
            "dNSHostName",
            "userAccountControl");

        var pageControl =
            new PageResultRequestControl(PageSize)
            {
                IsCritical = true
            };

        request.Controls.Add(pageControl);

        do
        {
            var response =
                (SearchResponse)connection.SendRequest(request);

            foreach (SearchResultEntry entry in response.Entries)
            {
                computers.Add(MapComputer(entry));
            }

            var pageResponse = response.Controls
                .OfType<PageResultResponseControl>()
                .SingleOrDefault()
                ?? throw new InvalidOperationException(
                    "LDAP paging response is missing.");

            pageControl.Cookie = pageResponse.Cookie;
        }
        while (pageControl.Cookie.Length > 0);

        return computers;
    }

    private static DiscoveredComputer MapComputer(
        SearchResultEntry entry)
    {
        var guidAttribute = entry.Attributes["objectGUID"];

        if (guidAttribute is null ||
            guidAttribute.Count != 1 ||
            guidAttribute[0] is not byte[] bytes ||
            bytes.Length != 16)
        {
            throw new InvalidOperationException(
                $"Invalid objectGUID: {entry.DistinguishedName}");
        }

        var name = ReadString(entry, "name")
            ?? throw new InvalidOperationException(
                $"Missing name: {entry.DistinguishedName}");

        if (!int.TryParse(
                ReadString(entry, "userAccountControl"),
                out var accountControl))
        {
            throw new InvalidOperationException(
                $"Invalid userAccountControl: {entry.DistinguishedName}");
        }

        return new DiscoveredComputer(
            new Guid(bytes),
            name,
            ReadString(entry, "dNSHostName"),
            entry.DistinguishedName,
            (accountControl & AccountDisabled) == 0);
    }

    private static string? ReadString(
        SearchResultEntry entry,
        string attributeName)
    {
        var attribute = entry.Attributes[attributeName];

        return attribute is { Count: > 0 }
            ? attribute.GetValues(typeof(string))[0] as string
            : null;
    }
}