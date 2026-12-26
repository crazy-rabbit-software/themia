using System.Globalization;
using Themia.App.Services.Accounts;
using Themia.App.Services.Web;
using Themia.Core.Accounts;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Services.Office;

/// <summary>[S-24164] The photo of one person, asked for only where it is drawn: one request a person a day, held in memory and never on the shelf.</summary>
internal sealed partial class AccountOfficeSource
{
    private const string PersonUrl = "https://people.googleapis.com/v1/";

    /// <summary>How often a photo is asked for again: people change it rarely.</summary>
    private static readonly TimeSpan PhotoInterval = TimeSpan.FromDays(1);

    /// <summary>The largest photo taken: a provider's own are a few hundred KB at the most.</summary>
    private const int MaxPhotoBytes = 4 * 1024 * 1024;

    private readonly SyncCache<byte[]> _photos = new(Scope);

    public async Task<Synced<byte[]>> PhotoAsync(Contact person, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(person);
        if (_accounts.Find(person.AccountId) is not { } account || Contacts(person.AccountId) is not { } book)
        {
            return new Synced<byte[]>(null, FetchStatus.NotConfigured, null, null);
        }

        // Which card a CardDAV person is on is the book's, which only this thread reads.
        await book.Loaded.WaitAsync(cancellation).ConfigureAwait(true);
        var card = book.Cursor?.Resources?.FirstOrDefault(r => r.Ids.Contains(person.Id, StringComparer.Ordinal))?.Href;
        return await _photos.GetAsync($"{account.Id}|{person.Id}", PhotoInterval, force: false, ct => LoadPhotoAsync(account, person.Id, card, ct), cancellation).ConfigureAwait(true);
    }

    private async Task<byte[]> LoadPhotoAsync(AccountInfo account, string id, string? card, CancellationToken ct)
    {
        var bytes = account.Provider switch
        {
            var pid when pid == HostProviders.Microsoft => await GraphPhotoAsync(account, id, ct).ConfigureAwait(false),
            var pid when pid == HostProviders.Google => await GooglePhotoAsync(account, id, ct).ConfigureAwait(false),
            _ => card is null ? [] : await DavPhotoAsync(account, id, card, ct).ConfigureAwait(false),
        };
        return bytes.Length <= MaxPhotoBytes ? bytes : [];
    }

    private async Task<byte[]> GraphPhotoAsync(AccountInfo account, string id, CancellationToken ct)
    {
        try
        {
            var request = new RequestTemplate(HttpMethod.Get, new Uri($"{Graph}me/contacts/{Uri.EscapeDataString(id)}/photo/$value"));
            request.Headers.Add(("Accept", "image/*"));
            return (await _accounts.SendAsync(account.Id, request, ct).ConfigureAwait(false)).Raw;
        }
        catch (AccountException ex) when (ex.Error == AccountError.NotFound)
        {
            // Graph's answer for a person without a photo.
            return [];
        }
    }

    private async Task<byte[]> GooglePhotoAsync(AccountInfo account, string id, CancellationToken ct)
    {
        // The id is a resource's name, "people/c12"; the slash is part of the address.
        var url = new Uri($"{PersonUrl}{string.Join('/', id.Split('/').Select(Uri.EscapeDataString))}?personFields=photos");
        var person = await _accounts.GetJsonAsync(account.Id, url, OfficeJsonContext.Default.GooglePersonRecord, ct).ConfigureAwait(false);
        if (OfficeWire.PhotoFromGoogle(person) is not { } photo)
        {
            return [];
        }

        var (status, body, detail) = await WebFetch.GetBytesAsync(photo, "image/*", MaxPhotoBytes, ct).ConfigureAwait(false);
        return status == FetchStatus.Ok && body is not null ? body
            : throw new AccountException(status == FetchStatus.Offline ? AccountError.Offline : AccountError.Unreachable, $"the photo did not come ({status}, {detail})");
    }

    /// <summary>The person's card read again: the listing of the book reads their words alone and keeps no photo.</summary>
    private async Task<byte[]> DavPhotoAsync(AccountInfo account, string id, string card, CancellationToken ct)
    {
        var reply = await _accounts.DavAsync(account.Id, "REPORT", null, DavDelta.AddressMultiget([card]), 1, ct).ConfigureAwait(false);
        var data = DavDelta.Items(reply.Body, DavKind.Contacts).FirstOrDefault(i => i.Data is not null)?.Data;

        // A card without a UID is known by where it lives and its place there (ReadCards).
        var place = $"carddav:{card}#";
        return id.StartsWith(place, StringComparison.Ordinal) && int.TryParse(id.AsSpan(place.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var at)
            ? VCards.Photo(data, uid: null, at) : VCards.Photo(data, id);
    }
}
