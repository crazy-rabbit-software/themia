using Themia.App.Services.Accounts;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.Contacts;

/// <summary>
/// [S-7511] [S-16972] [S-16973] The contacts widgets' options, all on their page ([S-3719]): the accounts they read first (the
/// Accounts block, [S-20030]) and, on the Layout tab, the kind of list and what every list sets under it ([S-19914]); the
/// Contact's person and its parts. How many people are seen is the card's ([S-19929]).
/// </summary>
internal static class ContactsMenu
{
    /// <param name="accounts">The signed-in accounts offering contacts (the host's office source).</param>
    public static void Lines(WidgetMenuLines menu, ContactsConfig config, IReadOnlyList<AccountInfo> accounts)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(accounts);

        menu.Lines.Add(AccountMenuLines.Of(menu, config, accounts));

        // [S-19914] The Layout tab: every list's (root [S-19927]).
        var locale = Strings.Current;
        ListLayoutLines.Add(menu, config, ContactItems.Parts, part => ContactItems.PartName(part, locale));
    }

    /// <summary>[S-16973] The Contact's: the accounts ([S-20030]), the person ([S-20385]), the parts.</summary>
    public static void Lines(WidgetMenuLines menu, ContactConfig config, IReadOnlyList<AccountInfo> accounts)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(accounts);

        // [S-20521] Set up opens the person; while no account brings people, the accounts.
        var feeds = AccountMenuLines.Feeds(config.AccountIds, accounts);
        var from = AccountMenuLines.Of(menu, config, accounts);
        menu.Lines.Add(feeds ? from : WidgetMenuLines.SetsUp(from));
        menu.Lines.Add(SettingsLine.Separator);

        var locale = Strings.Current;
        if (feeds)
        {
            menu.Lines.Add(WidgetMenuLines.SetsUp(Person(menu, config)));
        }

        menu.Lines.Add(ItemMenuLines.Parts(menu, config, ContactItems.Parts, name: part => ContactItems.PartName(part, locale)));
        menu.Lines.Add(ItemMenuLines.Base(menu, config));
    }

    /// <summary>
    /// [S-20385] The person, looked up by name among the people the contacts widgets read last: with nothing typed the
    /// first of them, "Pick a person" (none) always first. Someone no longer there is said so.
    /// </summary>
    private static SettingsLine Person(WidgetMenuLines menu, ContactConfig config)
    {
        SettingsRadio Pick(string id, string name) => WidgetMenuLines.Found(name, config.Person == id, () =>
        {
            if (config.Person != id)
            {
                config.Person = id;
                menu.Save();
            }
        });

        var held = config.Person.Length == 0 ? null : ContactsSeen.Last.FirstOrDefault(c => c.Id == config.Person)?.Name ?? ContactsStr.WidgetsA_Contacts_None.Text();
        return WidgetMenuLines.Search(Glyphs.Emoji, ContactsStr.Contacts_Person.Text(), held ?? ContactsStr.Contacts_Pick.Text(), Str.Kit_HeadSearch.Text(),
            (query, _) => Task.FromResult(new SettingsSearchAnswer(
            [
                Pick(string.Empty, ContactsStr.Contacts_Pick.Text()),
                .. ContactsSeen.Last.Where(c => c.Name.Contains(query.Trim(), StringComparison.CurrentCultureIgnoreCase)).Take(PeopleFound).Select(c => Pick(c.Id, c.Name)),
            ])), []);
    }

    /// <summary>How many people the lookup answers at once: a list longer than the screen is a wall.</summary>
    private const int PeopleFound = 40;
}
