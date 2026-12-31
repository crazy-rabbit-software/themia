using System.Runtime.CompilerServices;
using Themia.App.Services.Accounts;
using Themia.App.Services.Office;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-561] The properties-menu lines ([S-3719]) every calendar widget shares (the calendar, the meetings, the week
/// planner), in the SDK so each widget's menu in its own project builds from them: the Accounts block
/// (<see cref="AccountMenuLines"/>) with each chosen account's calendars and their colours, and the birthdays switch.
/// <para>
/// Accounts are signed in from settings › Accounts, not here ([S-537] of the classic widgets): this lists
/// the accounts already signed in that can feed the widget, and opens that page, so there is one place
/// an account comes into being.
/// </para>
/// </summary>
public static class OfficeMenuLines
{
    /// <summary>[S-3746] Each office source's calendar lists as the menus last read them, by account.</summary>
    private static readonly ConditionalWeakTable<IOfficeSource, MenuLoads<CalendarListing>> Listings = new();

    /// <summary>[S-567] What an account's calendars are, as last read: the list, or why there is none.</summary>
    private sealed record CalendarListing(IReadOnlyList<CalendarInfo>? Calendars, string? Problem)
    {
        public static bool Same(CalendarListing a, CalendarListing b)
            => a.Problem == b.Problem
                && (a.Calendars ?? []).SequenceEqual(b.Calendars ?? []);
    }

    /// <summary>
    /// [S-561] A calendar widget's Accounts block ([S-20030]), read through <paramref name="source"/> (the host's office
    /// source, <see cref="SettingsHost.Office"/>): under each chosen account its calendars ([S-567]) and, [S-566], their
    /// colours. One setting every calendar widget holds ([S-11753]): a group sets it once.
    /// </summary>
    /// <param name="colours">
    /// [S-566] Whether the widget draws its events in their calendar's colour. Without (the meetings) there are no colour
    /// lines, and an account with one calendar has nothing under it ([S-6070]).
    /// </param>
    public static SettingsLine CalendarAccounts(WidgetMenuLines menu, CalendarConfig config, IOfficeSource? source, bool colours = true)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        var accounts = source?.Accounts(HostFeatures.Calendar) ?? [];
        var targets = CalendarRules.Targets(CalendarRules.SelectAccounts(config.AccountIds, [.. accounts.Select(a => a.Id)]), config.Calendars);
        return WidgetMenuLines.Shared(SharedSettings.CalendarAccounts, AccountMenuLines.Block(menu,
            new AccountBlock(HostFeatures.Calendar, [.. accounts.Select(AccountPick.Of)], AccountChoice.Of(config.AccountIds), choice => config.AccountIds = [.. choice.Ids])
            {
                Under = source is null ? null : account => Calendars(menu, config, source, account.Id, targets, colours),
            }));
    }

    /// <summary>[S-20373] Whether a signed-in calendar account is chosen: while none is, what picks among its events does nothing.</summary>
    public static bool Feeds(CalendarConfig config, IOfficeSource? source)
    {
        ArgumentNullException.ThrowIfNull(config);
        return AccountMenuLines.Feeds(config.AccountIds, source?.Accounts(HostFeatures.Calendar));
    }

    /// <summary>
    /// [S-575] Whether the calendar shows the accounts' contacts' birthdays: offered only while a
    /// chosen calendar account has an address book (<see cref="OffersBirthdays"/>), null otherwise.
    /// </summary>
    public static SettingsLine? Birthdays(WidgetMenuLines menu, CalendarConfig config, IOfficeSource? source)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        return OffersBirthdays(config.AccountIds, source?.Accounts(HostFeatures.Calendar) ?? [])
            ? menu.Toggle(Glyphs.Gift, Str.Calendar_ShowBirthdays_Label.Text(), config.ShowBirthdays, on => config.ShowBirthdays = on)
            : null;
    }

    /// <summary>
    /// [S-575] [S-6070] Whether the birthdays switch changes anything: the birthdays are read from
    /// the chosen calendar accounts' contacts, so only while one of them has contacts (a CalDAV
    /// calendar has no address book behind it, and with no account there is nothing to read).
    /// </summary>
    public static bool OffersBirthdays(IReadOnlyList<string> chosenIds, IReadOnlyList<AccountInfo> accounts)
    {
        ArgumentNullException.ThrowIfNull(chosenIds);
        ArgumentNullException.ThrowIfNull(accounts);

        var selected = CalendarRules.SelectAccounts(chosenIds, [.. accounts.Select(a => a.Id)]);
        return accounts.Any(a => selected.Contains(a.Id) && a.Features.Has(HostFeatures.Contacts));
    }

    /// <summary>
    /// [S-567] What stands under an account: its calendars, read through the source's cache ([S-3746]). Until they have come
    /// it says it is looking, and a list that could not be read says why (the default calendar is shown meanwhile).
    /// </summary>
    private static IReadOnlyList<SettingsLine> Calendars(WidgetMenuLines menu, CalendarConfig config, IOfficeSource source, string accountId, IReadOnlyList<CalendarTarget> targets, bool colours)
    {
        var loads = Listings.GetValue(source, _ => new MenuLoads<CalendarListing>(CalendarListing.Same));
        var listing = loads.Read(accountId, menu, () => ListAsync(source, accountId));
        if (listing.Value is { Calendars: { } calendars })
        {
            return CalendarLines(menu, config, accountId, calendars, targets, colours);
        }

        return [WidgetMenuLines.Note(listing.Value?.Problem ?? (listing.Failed ? Str.WidgetsA_Calendar_Settings_ListFailed : Str.WidgetsA_Calendar_Settings_Listing).Text()) with { Busy = listing.Value is null && !listing.Failed }];
    }

    /// <summary>
    /// [S-567] One account's calendars: where there are several, a Calendars line with a switch each and the shown ones'
    /// colours where the widget draws them (<paramref name="withColours"/>); the only one's colour alone; nothing where there
    /// is nothing to choose.
    /// </summary>
    private static List<SettingsLine> CalendarLines(WidgetMenuLines menu, CalendarConfig config, string accountId, IReadOnlyList<CalendarInfo> calendars, IReadOnlyList<CalendarTarget> targets, bool withColours)
    {
        var colours = new List<SettingsLine>();
        IReadOnlyList<CalendarInfo> coloured = withColours ? calendars : [];
        foreach (var calendar in coloured)
        {
            // The palette index is the calendar's place among everything the widget fetches,
            // exactly as the widget resolves it, so the swatch here is the chip there.
            var index = -1;
            for (var i = 0; i < targets.Count; i++)
            {
                if (targets[i].AccountId == accountId
                    && (targets[i].CalendarId == calendar.Id || (targets[i].CalendarId is null && calendar.IsDefault)))
                {
                    index = i;
                    break;
                }
            }

            if (index >= 0)
            {
                var text = calendars.Count > 1 ? calendar.Name : Str.WidgetsA_Calendar_Settings_ColorOf.Format(("name", calendar.Name));
                colours.Add(Colour(menu, config, text, CalendarRules.ColorKey(accountId, targets[index].CalendarId), index));
            }
        }

        if (calendars.Count < 2)
        {
            return colours;
        }

        var lines = new List<SettingsLine>(calendars.Count + 2);
        foreach (var calendar in calendars)
        {
            var calendarId = calendar.Id;
            lines.Add(menu.Toggle(null, calendar.Name, CalendarRules.IsCalendarShown(config.Calendars, accountId, calendar),
                _ => config.Calendars = CalendarRules.ToggleCalendar(config.Calendars, accountId, calendarId, calendars))
                with { Key = calendarId, Value = calendar.IsDefault ? Str.WidgetsA_Calendar_Settings_DefaultCalendar.Text() : null });
        }

        if (colours.Count > 0)
        {
            var heading = Str.WidgetsA_Calendar_Settings_Colors.Text();
            lines.Add(SettingsLine.Separator);
            lines.Add(new SettingsHeading(heading, heading));

            lines.AddRange(colours);
        }

        List<string> shown = [.. calendars.Where(c => CalendarRules.IsCalendarShown(config.Calendars, accountId, c)).Select(c => c.Name)];
        return [WidgetMenuLines.Submenu(null, Str.WidgetsA_Calendar_Settings_Calendars.Text(), lines, value: AccountMenuLines.Part(shown, calendars.Count))];
    }

    /// <summary>
    /// [S-566] A calendar's colour: Automatic (the palette colour at its index), one of the six, or any
    /// colour from the shared picker ([S-1549]), never typed. Stored lower-case; Automatic removes it.
    /// </summary>
    private static SettingsLine Colour(WidgetMenuLines menu, CalendarConfig config, string text, string key, int index)
    {
        var automatic = CalendarRules.PaletteColor(index);
        var presets = new List<ColorPreset>();
        for (var i = 0; i < CalendarRules.Palette.Count; i++)
        {
            presets.Add(new ColorPreset(CalendarRules.Palette[i], CalendarRules.PaletteNames[i].Local()));
        }

        var chosen = config.CalendarColors.TryGetValue(key, out var hex) && CalendarRules.IsHexColor(hex) ? hex : string.Empty;
        return menu.Colour(ColourUse.Calendar, text, chosen, value => config.CalendarColors = SetColour(config.CalendarColors, key, value), presets,
            Str.WidgetsA_Calendar_Settings_ColorAuto.Text(), HexColor.TryParse(automatic, out _, out _, out _) ? automatic : null) with { Key = "colour/" + key };
    }

    /// <summary>[S-566] The colours after one is picked: a colour stored lower-case, Automatic (empty) taken out.</summary>
    public static Dictionary<string, string> SetColour(IReadOnlyDictionary<string, string> colours, string key, string value)
    {
        var next = new Dictionary<string, string>(colours, StringComparer.Ordinal);
        if (value.Length == 0)
        {
            next.Remove(key);
        }
        else
        {
            next[key] = value.ToLowerInvariant();
        }

        return next;
    }

    /// <summary>[S-567] An account's calendars through the source's own cache, or why they could not be listed.</summary>
    private static async Task<CalendarListing> ListAsync(IOfficeSource source, string accountId)
    {
        var result = await source.CalendarsAsync(accountId, force: false, CancellationToken.None).ConfigureAwait(true);
        return result.Value is { } calendars
            ? new CalendarListing(calendars, null)
            : new CalendarListing(null, Str.WidgetsA_Calendar_Settings_ListFailedWhy.Format(("problem", OfficeProblems.Message(result.Status, SyncSubject.Calendar, Strings.Current))));
    }
}
