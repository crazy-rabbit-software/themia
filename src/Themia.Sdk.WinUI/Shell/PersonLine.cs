using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Settings;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Config;

/// <summary>[S-20385] [S-24161] The one search for a person: the Contact widget's page and the page of a person's desktop icon.</summary>
public static class PersonLine
{
    /// <summary>How many people the search answers at once: a list longer than the screen is a wall.</summary>
    private const int MostFound = 40;

    /// <summary>The line: who it is now, and the people whose name holds what is typed; with nothing typed the first of them.</summary>
    /// <param name="value">What the line says now: the person's name, or that no one is picked.</param>
    /// <param name="people">Where the people come from, asked when the search is.</param>
    /// <param name="held">Whether a person is the one picked.</param>
    /// <param name="pick">Pick a person. The page is saved by it.</param>
    /// <param name="first">What stands before the people (no one).</param>
    public static SettingsLine Of(string? value, Func<CancellationToken, Task<IReadOnlyList<Contact>>> people, Func<Contact, bool> held, Action<Contact> pick, params IReadOnlyList<SettingsLine> first)
    {
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(pick);
        return WidgetMenuLines.Search(Glyphs.Emoji, Str.Contacts_Person.Text(), value, Str.Kit_HeadSearch.Text(), async (query, cancel) =>
        {
            var typed = query.Trim();
            var all = await people(cancel).ConfigureAwait(true);
            return new SettingsSearchAnswer(
            [
                .. first,
                .. all.Where(c => c.Name.Contains(typed, StringComparison.CurrentCultureIgnoreCase)).Take(MostFound).Select(c => WidgetMenuLines.Found(c.Name, held(c), () => pick(c))),
            ]);
        }, []);
    }

    /// <summary>[S-24161] The people of every account that brings contacts, by name, as the widgets read them: off the shelf, a book never read asked for.</summary>
    public static async Task<IReadOnlyList<Contact>> EveryoneAsync(CancellationToken cancellation)
    {
        if (SettingsHost.Office is not { } office)
        {
            return [];
        }

        var books = await Task.WhenAll(office.Accounts(HostFeatures.Contacts).Select(a => office.ContactsAsync(a.Id, ContactRules.MostAsked, force: false, cancellation))).ConfigureAwait(true);
        return ContactRules.Merge(books.Select(b => b.Value ?? []));
    }
}
