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
/// account lines, [S-580]); the gap between people, the list's rows and how many people ([S-583]); under the Style picker's
/// kinds of list what an item of the kind chosen looks like ([S-19914]); the Contact's person and its parts.
/// </summary>
internal static class ContactsMenu
{
    /// <summary>[S-583] The most the count line takes: no real bound, but a number box needs one.</summary>
    internal const int MaxCount = 1000;

    /// <param name="accounts">The signed-in accounts offering contacts (the host's office source).</param>
    public static void Lines(WidgetMenuLines menu, ContactsConfig config, IReadOnlyList<AccountInfo> accounts)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(accounts);

        AccountLine(menu, config, accounts);

        // [S-19914] Under the kind of list, what an item of that kind looks like (WR-117: "and then you should be able to
        // select the item style, like Icon only, etc... (or the columns that are shown for example)"; WR-114: the density
        // "its own menu under the style"): a List's density and parts, a Grid's item style and icon size, a Table's columns
        // and their titles. Nothing of another kind is offered.
        var locale = Strings.Current;
        string Name(ItemPart part) => ContactItems.PartName(part, locale);
        switch (config.Style)
        {
            case ItemStyle.Grid:
                menu.StyleLines.Add(ItemMenuLines.IconLayout(menu, config.IconLayout, value => config.IconLayout = value));
                menu.StyleLines.Add(ItemMenuLines.IconSize(menu, config.IconSize, value => config.IconSize = value));
                break;
            case ItemStyle.Table:
                menu.StyleLines.Add(ItemMenuLines.Columns(menu, config, ContactItems.Parts, Name));
                menu.StyleLines.Add(menu.Toggle(Glyphs.View, Str.Items_ColumnTitles.Text(), config.ColumnTitles, on => config.ColumnTitles = on));
                break;
            default:
                menu.StyleLines.Add(KitMenuLines.Density(menu, config));
                menu.StyleLines.Add(ItemMenuLines.Parts(menu, config, ContactItems.Parts, Name));
                break;
        }

        // [S-16972] How they are listed: the gap between people (a table has none), the rows a new card stands, then how
        // many (the search is the head's, [S-18830]).
        menu.Lines.Add(SettingsLine.Separator);
        if (ItemLayout.TakesGap(config.Style))
        {
            menu.Lines.Add(ItemMenuLines.Gap(menu, config.Gap, value => config.Gap = value));
        }

        menu.Lines.AddRange(KitMenuLines.Rows(menu, config, density: false));

        // [S-583] / [S-1276] At least five, in steps of five.
        menu.Lines.Add(KitMenuLines.Count(menu, Glyphs.Count, ContactsStr.WidgetsA_Contacts_Settings_Count_Label.Text(), config.EffectiveCount, 5, MaxCount, 5, value => config.Count = value));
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
