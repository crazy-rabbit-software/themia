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
/// [S-7511] [S-16972] [S-16973] The contacts widgets' options, all on their page ([S-3719]): the accounts they read (the SDK's
/// account lines, [S-580]), the gap between people and, on the Layout tab, the kind of list and what every list sets under it ([S-19914]); the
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

        AccountLine(menu, config, accounts);

        // [S-19914] The Layout tab: every list's (root [S-19927]).
        var locale = Strings.Current;
        ListLayoutLines.Add(menu, config, ContactItems.Parts, part => ContactItems.PartName(part, locale));

        // [S-16673] The gap between people; a table has none.
        if (ItemLayout.TakesGap(config.Style))
        {
            menu.Lines.Add(SettingsLine.Separator);
            menu.Lines.Add(ItemMenuLines.Gap(menu, config.Gap, value => config.Gap = value));
        }
    }

    /// <summary>[S-16973] The Contact's: the person (one of the people the contacts widgets read last), the parts, the accounts.</summary>
    public static void Lines(WidgetMenuLines menu, ContactConfig config, IReadOnlyList<AccountInfo> accounts)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(accounts);

        var locale = Strings.Current;
        var options = new List<(string Value, string Text)> { (string.Empty, ContactsStr.Contacts_Pick.Text()) };
        options.AddRange(ContactsSeen.Last.Take(200).Select(c => (c.Id, c.Name)));
        if (!options.Any(o => o.Value == config.Person))
        {
            options.Add((config.Person, ContactsStr.WidgetsA_Contacts_None.Text()));
        }

        menu.Lines.Add(menu.Choice(Glyphs.Emoji, ContactsStr.Contacts_Person.Text(), options, config.Person, value => config.Person = value));
        menu.Lines.Add(ItemMenuLines.Parts(menu, config, ContactItems.Parts, name: part => ContactItems.PartName(part, locale)));
        menu.Lines.Add(ItemMenuLines.Base(menu, config));
        menu.Lines.Add(SettingsLine.Separator);
        AccountLine(menu, config, accounts);
    }

    private static void AccountLine(WidgetMenuLines menu, ContactsBaseConfig config, IReadOnlyList<AccountInfo> accounts)
        => menu.Lines.Add(WidgetMenuLines.Shared(SharedSettings.ContactAccounts, OfficeMenuLines.Accounts(menu, accounts, Glyphs.Contact,
            new KitAccountWords(ContactsStr.WidgetsA_Contacts_NoAccount.Text(), ContactsStr.WidgetsA_Contacts_Settings_Every.Text()),
            config.AccountIds, ids => config.AccountIds = ids)));
}
