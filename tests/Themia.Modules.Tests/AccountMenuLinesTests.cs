using Themia.App.Services.Accounts;
using Themia.App.Services.Office;
using Themia.App.Shell.Config;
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
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-20030]..[S-20037] [S-561]..[S-567] The account widgets' shared lines on the selection's page: the Accounts block and
/// the calendars under each account.
/// </summary>
public sealed class AccountMenuLinesTests
{
    private int _saves;
    private int _shown;

    private WidgetMenuLines Lines(bool host = true)
        => new(() => _saves++) { OpenSetting = host ? _ => _shown++ : null };

    private static SettingsLine Line(IEnumerable<SettingsLine> lines, string text) => Assert.Single(lines, l => l.Text == text);

    // ---- the Accounts block ------------------------------------------------------------------

    private static readonly IReadOnlyList<AccountPick> Three =
        [new("a", "Work", HostProviders.Microsoft, null), new("b", "Home", HostProviders.Google, null), new("c", "Server", HostProviders.Imap, "Sign in again.")];

    private AccountChoice _choice = AccountChoice.Of([]);

    private AccountBlock Given(IReadOnlyList<AccountPick>? accounts = null)
        => new(HostFeatures.Mail, accounts ?? Three, _choice, next => _choice = next) { SwitchedOff = [] };

    private SettingsLine Block(AccountBlock? block = null) => AccountMenuLines.Block(Lines(), block ?? Given());

    private static List<SettingsLine> Rows(SettingsLine block) => [.. block.Children!.Where(l => !l.IsSeparator)];

    [Fact]
    public void S20030_all_accounts_is_on_by_default_then_each_account_then_manage_accounts()
    {
        var block = Block();
        var lines = Rows(block);

        Assert.Equal([Str.AccountsBlock_All.Text(), "Work", "Home", "Server", Str.WidgetsA_Office_ManageAccounts.Text()], lines.Select(l => l.Text));
        Assert.All(lines.Take(4), l => Assert.True(l.Checked));
        Assert.Equal(["Microsoft", "Google", "Sign in again."], lines.Skip(1).Take(3).Select(l => l.Value));
        Assert.Equal(Str.AccountsBlock_All.Text(), block.Value);
        lines[^1].Action!();
        Assert.Equal(1, _shown);
    }

    [Fact]
    public void S20031_flipping_accounts_names_them_in_their_order_and_the_last_one_off_is_every_account_again()
    {
        Line(Block().Children!, "Work").Action!();
        Assert.Equal(["b", "c"], _choice.Ids);
        Assert.Equal("2 of 3 accounts", Block().Value);

        Line(Block().Children!, "Work").Action!();
        Assert.Equal(["a", "b", "c"], _choice.Ids);
        Assert.False(_choice.Every);

        Line(Block().Children!, "Work").Action!();
        Line(Block().Children!, "Server").Action!();
        Assert.Equal("Home", Block().Value);
        Line(Block().Children!, "Home").Action!();
        Assert.True(_choice.Every);
        Assert.Empty(_choice.Ids);
        Assert.Equal(5, _saves);
    }

    [Fact]
    public void S20031_all_accounts_off_starts_from_the_accounts_there_are_and_on_again_names_none()
    {
        Line(Block().Children!, Str.AccountsBlock_All.Text()).Action!();
        Assert.Equal(["a", "b", "c"], _choice.Ids);

        Line(Block().Children!, Str.AccountsBlock_All.Text()).Action!();
        Assert.True(_choice.Every);
    }

    [Fact]
    public void S20031_the_only_account_there_is_cannot_be_flipped_off_every_account()
        => Assert.True(Line(Block(Given([Three[0]])).Children!, "Work").Disabled);

    [Fact]
    public void S20032_with_no_account_it_is_one_row_that_says_so_and_opens_the_accounts()
    {
        var row = Assert.IsType<SettingsLink>(Block(Given([])));

        Assert.Equal(Str.WidgetUi_AccountsLabel.Text(), row.Text);
        Assert.Equal("No account signed in for Mail", row.Caption);
        row.Run();
        Assert.Equal(1, _shown);
    }

    [Fact]
    public void S20033_an_account_with_the_category_off_is_greyed_and_says_why_and_stays_named()
    {
        _choice = AccountChoice.Of(["x"]);
        var given = Given() with { SwitchedOff = [new("x", "Club", HostProviders.Google, null)] };
        var club = Line(Block(given).Children!, "Club");

        Assert.True(club.Disabled);
        Assert.False(club.Checked);
        Assert.Equal("Switched off for Mail", club.Why);
        Assert.Equal("Switched off", Block(given).Value);

        Line(Block(given).Children!, "Home").Action!();
        Assert.Equal(["b", "x"], _choice.Ids);
    }

    [Fact]
    public void S20035_a_named_account_that_is_signed_out_is_said_and_goes_with_the_next_change()
    {
        _choice = AccountChoice.Of(["gone"]);

        Assert.Equal(Str.AccountsBlock_SignedOut.Text(), Block().Value);
        Assert.True(Line(Block().Children!, Str.AccountsBlock_SignedOutNote.Text()).Note);
        Line(Block().Children!, "Home").Action!();
        Assert.Equal(["b"], _choice.Ids);
        Assert.DoesNotContain(Block().Children!, l => l.Note);
    }

    [Fact]
    public void S20034_a_source_of_its_own_stands_last_and_alone_where_all_accounts_goes_off()
    {
        AccountBlock Own(IReadOnlyList<AccountPick>? accounts = null) => Given(accounts) with { Own = new("This PC", [WidgetMenuLines.Note("its lists")]) };
        Assert.DoesNotContain(Block(Own()).Children!, l => l.Note);

        Line(Block(Own()).Children!, "This PC").Action!();
        Assert.Equal("All accounts and This PC", Block(Own()).Value);
        Assert.True(Line(Block(Own()).Children!, "its lists").Inset);

        Line(Block(Own()).Children!, Str.AccountsBlock_All.Text()).Action!();
        Assert.True(_choice.Same(new AccountChoice(false, [], true)));
        Assert.Equal("This PC", Block(Own()).Value);

        // Nothing at all is every account again.
        Line(Block(Own()).Children!, "This PC").Action!();
        Assert.True(_choice.Same(AccountChoice.Of([])));

        // With nobody signed in it is still there, over the row that says so.
        var alone = Rows(Block(Own([])));
        Assert.Equal(["This PC", Str.WidgetsA_Office_AddAccount.Text()], alone.Select(l => l.Text));
        Assert.Equal("No account signed in for Mail", Assert.IsType<SettingsLink>(alone[1]).Caption);
    }

    [Fact]
    public void S20037_an_accounts_own_sources_stand_under_it_while_it_is_chosen_and_works()
    {
        _choice = AccountChoice.Of(["a", "c"]);
        var lines = Rows(Block(Given() with { Under = a => [WidgetMenuLines.Note("of " + a.Label)] }));

        Assert.Equal([Str.AccountsBlock_All.Text(), "Work", "of Work", "Home", "Server", Str.WidgetsA_Office_ManageAccounts.Text()], lines.Select(l => l.Text));
        Assert.True(lines[2].Inset);
        Assert.False(lines[1].Inset);
    }

    [Fact]
    public void S20036_where_it_writes_is_a_line_only_while_two_can_take_it()
    {
        var to = "a";
        Assert.Null(AccountMenuLines.WriteTarget(Lines(), "Add to", [("a", "Work")], to, id => to = id));

        var line = AccountMenuLines.WriteTarget(Lines(), "Add to", [("a", "Work"), ("b", "Home")], to, id => to = id)!;
        Assert.Equal("Work", line.Value);
        Line(line.Children!, "Home").Action!();
        Assert.Equal("b", to);
    }

    // ---- the calendars' lines ----------------------------------------------------------------

    private sealed class Office(IReadOnlyList<AccountInfo> accounts, Func<string, IReadOnlyList<CalendarInfo>?> calendars) : IOfficeSource
    {
        public event Action? Changed;

        public IReadOnlyList<AccountInfo> Accounts(FeatureId feature) => accounts;

        public Task<Synced<IReadOnlyList<CalendarEvent>>> EventsAsync(CalendarTarget target, DateTimeOffset from, DateTimeOffset to, bool force, CancellationToken cancellation)
            => throw new NotSupportedException();

        public Task<Synced<IReadOnlyList<CalendarInfo>>> CalendarsAsync(string accountId, bool force, CancellationToken cancellation)
            => Task.FromResult(new Synced<IReadOnlyList<CalendarInfo>>(calendars(accountId), calendars(accountId) is null ? FetchStatus.Offline : FetchStatus.Ok, null, null));

        public Task<Synced<IReadOnlyList<Birthday>>> BirthdaysAsync(string accountId, bool force, CancellationToken cancellation)
            => throw new NotSupportedException();

        public Task<Synced<IReadOnlyList<Contact>>> ContactsAsync(string accountId, int max, bool force, CancellationToken cancellation)
            => throw new NotSupportedException();

        public Task<Synced<byte[]>> PhotoAsync(Contact person, CancellationToken cancellation) => throw new NotSupportedException();

        public void Raise() => Changed?.Invoke();
    }

    private static AccountInfo Account(string id, string name) => new(id, HostProviders.Microsoft, $"{id}@example.com", name, null, null, null);

    private static readonly IReadOnlyList<CalendarInfo> WorkCalendars = [new("cal-1", "Calendar", true, null), new("cal-2", "Team", false, null)];

    private static string Calendars => Str.WidgetsA_Calendar_Settings_Calendars.Text();

    /// <summary>The Accounts block's lines but for All accounts and Manage accounts.</summary>
    private List<SettingsLine> CalendarLines(CalendarConfig config, IOfficeSource? office, bool colours = true)
        => Rows(OfficeMenuLines.CalendarAccounts(Lines(), config, office, colours))[1..^1];

    [Fact]
    public void S567_an_accounts_calendars_stand_under_it_a_switch_each_then_the_shown_ones_colours()
    {
        var office = new Office([Account("a", "Work")], _ => WorkCalendars);
        var lines = CalendarLines(new NextMeetingConfigProbe(), office);

        Assert.Equal(["Work", Calendars], lines.Select(l => l.Text));
        Assert.True(lines[1].Inset);
        Assert.Equal("Calendar", lines[1].Value);

        var calendars = lines[1].Children!.Where(l => !l.IsSeparator).ToList();
        Assert.Equal(["Calendar", "Team", Str.WidgetsA_Calendar_Settings_Colors.Text(), "Calendar"], calendars.Select(l => l.Text));
        Assert.True(calendars[0].Checked);
        Assert.False(calendars[1].Checked);
        Assert.Equal(Str.WidgetsA_Calendar_Settings_DefaultCalendar.Text(), calendars[0].Value);
        Assert.NotNull(calendars[3].Colour);
        Assert.Equal(calendars.Count, calendars.Select(l => l.Key).Distinct().Count());
    }

    [Fact]
    public void S567_turning_a_second_calendar_on_keeps_the_default_and_saves()
    {
        var config = new NextMeetingConfigProbe();
        var office = new Office([Account("a", "Work")], _ => WorkCalendars);

        Line(CalendarLines(config, office)[1].Children!, "Team").Action!();

        Assert.Equal(["cal-1", "cal-2"], config.Calendars["a"]);
        Assert.Equal(1, _saves);
        Assert.Equal("2 of 2", CalendarLines(config, office)[1].Value);
    }

    [Fact]
    public void S567_a_list_that_failed_says_why_under_its_account_and_an_account_not_chosen_shows_none()
    {
        var office = new Office([Account("a", "Work"), Account("b", "Home")], id => id == "a" ? WorkCalendars : null);
        var lines = CalendarLines(new NextMeetingConfigProbe(), office);

        Assert.Equal(["Work", Calendars, "Home"], lines.Take(3).Select(l => l.Text));
        Assert.True(lines[3].Note);
        Assert.Contains(OfficeProblems.Message(FetchStatus.Offline, SyncSubject.Calendar, Strings.Current), lines[3].Text, StringComparison.Ordinal);
        Assert.Equal(["Work", Calendars, "Home"], CalendarLines(new NextMeetingConfigProbe { AccountIds = ["a"] }, office).Select(l => l.Text));
    }

    [Fact]
    public void S20032_without_an_office_source_or_an_account_the_block_is_the_row_that_says_so()
    {
        Assert.IsType<SettingsLink>(OfficeMenuLines.CalendarAccounts(Lines(), new NextMeetingConfigProbe(), null));
        Assert.IsType<SettingsLink>(OfficeMenuLines.CalendarAccounts(Lines(), new NextMeetingConfigProbe(), new Office([], _ => WorkCalendars)));
    }

    [Fact]
    public void S566_without_colours_one_calendar_has_nothing_to_choose_and_several_are_switches_only()
    {
        IReadOnlyList<CalendarInfo> single = [new("cal-9", "Calendar", true, null)];
        var office = new Office([Account("a", "Work"), Account("b", "Home")], id => id == "a" ? WorkCalendars : single);
        var lines = CalendarLines(new NextMeetingConfigProbe(), office, colours: false);

        Assert.Equal(["Work", Calendars, "Home"], lines.Select(l => l.Text));
        Assert.Equal(["Calendar", "Team"], lines[1].Children!.Select(c => c.Text));

        // With colours the one calendar's colour stands under its account by itself.
        var coloured = CalendarLines(new NextMeetingConfigProbe(), office);
        Assert.Equal(4, coloured.Count);
        Assert.NotNull(coloured[3].Colour);
    }

    [Fact]
    public void S575_birthdays_are_offered_while_a_chosen_calendar_account_has_contacts()
    {
        IReadOnlyList<AccountInfo> accounts = [Account("a", "Work"), new("d", HostProviders.CalDav, "d@example.com", "Dav", null, "https://dav.example.com/", null)];

        Assert.True(OfficeMenuLines.OffersBirthdays([], accounts));
        Assert.True(OfficeMenuLines.OffersBirthdays(["a"], accounts));
        Assert.False(OfficeMenuLines.OffersBirthdays(["d"], accounts));
        Assert.False(OfficeMenuLines.OffersBirthdays([], []));
        Assert.Null(OfficeMenuLines.Birthdays(Lines(), new NextMeetingConfigProbe(), null));
    }

    [Fact]
    public void S566_a_colour_is_stored_lower_case_and_automatic_takes_it_out()
    {
        var colours = OfficeMenuLines.SetColour(new Dictionary<string, string>(), "a", "#AABBCC");
        Assert.Equal("#aabbcc", colours["a"]);
        Assert.Empty(OfficeMenuLines.SetColour(colours, "a", string.Empty));
    }

    /// <summary>A calendar config of no widget's own: the lines are every calendar widget's.</summary>
    private sealed class NextMeetingConfigProbe : CalendarConfig
    {
        public override CalendarStyle Layout => CalendarStyle.Agenda;

        public override WidgetConfig Clone() => CopySharedTo(new NextMeetingConfigProbe());
    }
}
