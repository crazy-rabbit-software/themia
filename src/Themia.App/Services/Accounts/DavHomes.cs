using Themia.Core.Accounts;

namespace Themia.App.Services.Accounts;

/// <summary>
/// [S-567] Where a CalDAV account's collections are listed: Core's walk
/// (<see cref="DavDiscovery.ListHomeAsync"/>) over the account's requests. The calendars and the task
/// lists ([S-618]) read the same listing.
/// </summary>
internal static class DavHomes
{
    /// <summary>
    /// The Depth-1 listing of the account's calendar home set, or null when it has none to list (the
    /// caller then offers the one stored collection, as the original did).
    /// </summary>
    public static async Task<DavReply?> CalendarListingAsync(AccountService accounts, string accountId, Uri collection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        ArgumentNullException.ThrowIfNull(collection);

        return await DavDiscovery.ListHomeAsync(collection, DavKind.Calendar, Ask, Guess, ct).ConfigureAwait(false);

        async Task<DavReply> Ask(Uri url, string body, int depth, CancellationToken token)
        {
            var reply = await accounts.DavAsync(accountId, "PROPFIND", url, body, depth, token).ConfigureAwait(false);
            return new DavReply(reply.Status, reply.Body, reply.FinalUrl);
        }

        async Task<DavReply> Guess(Uri url, string body, int depth, CancellationToken token)
        {
            var reply = await accounts.DavGuessAsync(accountId, "PROPFIND", url, body, depth, token).ConfigureAwait(false);
            return new DavReply(reply.Status, reply.Body, reply.FinalUrl);
        }
    }
}
