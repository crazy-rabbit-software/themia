using Themia.App.Services.Accounts;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Services;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-3550]..[S-3557] [S-3561] settings › Accounts as data: the accounts and what each holds, Add account's
/// kinds and forms, what a line starts and what stands under it, and that no line ever carries a
/// password. The accounts are made up and nothing is signed in to.
/// </summary>
public sealed partial class SettingsMenuTests
{
    /// <summary>A stand-in for the accounts: a list of its own, every request it gets counted.</summary>
    private sealed class FakeAccounts : IAccountsMenuHost
    {
        public List<AccountInfo> List { get; } = [];

        public IReadOnlyList<AccountInfo> Accounts => List;

        public string? LoadProblem { get; set; }

        public Dictionary<string, List<ShelfStats>> Shelves { get; } = [];

        public IReadOnlyList<ShelfStats> Stats(string accountId) => Shelves.TryGetValue(accountId, out var stats) ? stats : [];

        public DateTimeOffset Now { get; } = new(2026, 10, 25, 10, 42, 0, TimeSpan.Zero);

        public Dictionary<ProviderId, string> Refusing { get; } = [];

        public string? Unavailable(ProviderId provider) => Refusing.GetValueOrDefault(provider);

        public AccountsMenuState Menu { get; } = new();

        public List<(ProviderId Provider, string Row)> SignIns { get; } = [];

        public List<(AccountForm Form, AccountTry What)> Tries { get; } = [];

        public List<string> Cancelled { get; } = [];

        public List<(string Id, string Nickname, string Row)> Renamed { get; } = [];

        public List<string> SignedOut { get; } = [];

        public List<(string Id, FeatureId Category, bool On, string Row)> Switched { get; } = [];

        public void SignIn(ProviderId provider, string row) => SignIns.Add((provider, row));

        public void Try(AccountForm form, AccountTry what) => Tries.Add((form, what));

        public void Cancel(string row) => Cancelled.Add(row);

        public void Rename(string accountId, string nickname, string row) => Renamed.Add((accountId, nickname, row));

        public AccountSync Sync { get; set; } = new(TimeSpan.FromMinutes(5), false, FetchStatus.Ok);

        public List<string> Synced { get; } = [];

        public AccountSync SyncOf(string accountId) => Sync;

        public void SyncNow(string accountId) => Synced.Add(accountId);

        public void SignOut(string accountId, string row) => SignedOut.Add(accountId);

        public void SetCategory(string accountId, FeatureId category, bool on, string row) => Switched.Add((accountId, category, on, row));
    }

    private static readonly AccountInfo Microsoft = new("ms-1", HostProviders.Microsoft, "alex@contoso.com", "Alex Wilber", null, null, null);

    private static readonly AccountInfo MailServer = new("imap:alex@imap.fabrikam.example", HostProviders.Imap, "alex@fabrikam.example", "alex@fabrikam.example", "Fabrikam", null, "The mail server refused the user name or password. Sign in again.");

    private static (FakeHost Host, FakeAccounts Accounts) WithAccounts(params AccountInfo[] accounts)
    {
        var fake = new FakeAccounts();
        fake.List.AddRange(accounts);
        return (new FakeHost { Accounts = fake }, fake);
    }

    /// <summary>Every line below <paramref name="lines"/>, depth first.</summary>
    private static IEnumerable<SettingsLine> Flat(IEnumerable<SettingsLine> lines) => lines.SelectMany(l => l switch
    {
        SettingsSubmenu s => (IEnumerable<SettingsLine>)[s, .. Flat(s.Lines)],
        SettingsChoice c => [c, .. c.Options],
        _ => [l],
    });

    /// <summary>Every word a line shows or says (its text, value, hint, note), as a screen reader or a log could meet them.</summary>
    private static IEnumerable<string> Words(SettingsLine line) => (line switch
    {
        SettingsField f => [f.Text, f.Value, f.Placeholder],
        SettingsNote n => [n.Text],
        SettingsReading r => [r.Text, r.Value],
        SettingsSubmenu s => [s.Text, s.Value],
        SettingsCommand c => [c.Text],
        SettingsToggle t => [t.Text, t.Value],
        SettingsAsk a => [a.Text, a.Value, a.Initial, a.Placeholder],
        _ => Array.Empty<string?>(),
    }).OfType<string>().Append(line.Key).Append(line.ToString());

    // ---- [S-3550] the Accounts line ---------------------------------------------------------------

    [Fact]
    public void S3550_accounts_lists_every_account_then_add_account()
    {
        var (host, _) = WithAccounts(Microsoft, MailServer);
        var accounts = At<SettingsSubmenu>(host, SettingsMenu.Keys.Accounts);
        var keys = accounts.Lines.Select(l => l is SettingsSeparator ? "-" : l.Key).ToArray();

        Assert.Equal([SettingsMenu.Keys.YourAccounts, SettingsMenu.AccountKey("ms-1"), SettingsMenu.AccountKey(MailServer.Id), SettingsMenu.Keys.AddAccount], keys.Take(4));
        Assert.All(accounts.Lines.OfType<SettingsSubmenu>(), s => Assert.True(s.Card));
        Assert.Equal("Accounts", accounts.Text);

        // [S-3552] One of them needs signing in again: the line that leads to it says so.
        Assert.Equal(Str.Shell_Accounts_Reconnect.Text(), accounts.Value);
    }

    [Fact]
    public void S3550_with_no_account_it_says_so_over_add_account_and_a_file_that_could_not_be_read_is_said_first()
    {
        var (host, fake) = WithAccounts();
        fake.LoadProblem = "The accounts file could not be read (broken).";
        var lines = At<SettingsSubmenu>(host, SettingsMenu.Keys.Accounts).Lines;

        Assert.Equal(fake.LoadProblem, Assert.IsType<SettingsNote>(lines[0]).Text);
        Assert.True(((SettingsNote)lines[0]).Critical);
        Assert.Equal(SettingsMenu.Keys.YourAccounts, lines[1].Key);
        Assert.Equal(Str.Shell_Accounts_None.Text(), Assert.IsType<SettingsNote>(lines[2]).Text);
        Assert.Equal(SettingsMenu.Keys.AddAccount, lines[3].Key);
    }

    [Fact]
    public void S3550_without_an_account_service_it_says_accounts_are_not_available()
    {
        var host = new FakeHost { Accounts = null };
        var line = Assert.Single(At<SettingsSubmenu>(host, SettingsMenu.Keys.Accounts).Lines);

        Assert.Equal(Str.Shell_Accounts_Unavailable.Text(), Assert.IsType<SettingsNote>(line).Text);
    }

    // ---- [S-3551] an account ----------------------------------------------------------------------

    [Fact]
    public void S3551_an_account_holds_its_address_what_is_stored_its_nickname_and_remove()
    {
        var (host, fake) = WithAccounts(Microsoft);
        fake.Shelves["ms-1"] = [new ShelfStats(SyncKind.Mail, 1240, 3, fake.Now.AddMinutes(-4), 2)];
        var key = SettingsMenu.AccountKey("ms-1");
        var account = At<SettingsSubmenu>(host, "accounts", key);

        Assert.Equal("Alex Wilber", account.Text);

        // [S-2312] Its address and provider under its name; its counts are its opened card's alone (owner, 2026-12-31).
        Assert.Equal("alex@contoso.com  ·  Microsoft", account.Caption);
        Assert.Null(account.Value);

        // [S-3563] Each kind a switch, on, what is stored of it and how it synced under its name.
        var mail = Assert.IsType<SettingsToggle>(account.Lines.Single(l => l.Key == key + "/kind/Mail"));
        Assert.Equal("Mail", mail.Text);
        Assert.True(mail.On);
        Assert.StartsWith("1,240 messages · in 3 folders", mail.Value, StringComparison.Ordinal);

        // [S-3821] Every kind its provider feeds, in the page's order, stored or not.
        Assert.Equal(
            [key + "/kind/Mail", key + "/kind/Calendar", key + "/kind/Contacts", key + "/kind/Tasks"],
            account.Lines.OfType<SettingsToggle>().Select(r => r.Key));

        // Its nickname first (owner, 2026-12-31).
        Assert.Equal(key + "/nickname", account.Lines[0].Key);
        Assert.Equal([(key + "/signout", Themia.App.Shell.Glyphs.Delete, "Remove")], account.Tools.Select(t => (t.Key, t.Glyph, t.Name)));
    }

    [Fact]
    public void S3551_remove_asks_first_as_a_dangerous_question_and_only_the_answer_signs_out()
    {
        var (host, fake) = WithAccounts(Microsoft);
        var key = SettingsMenu.AccountKey("ms-1");
        // [S-2351] Asked in place in the account's card: the tool carries its question and runs nothing of its own.
        var signOut = At<SettingsSubmenu>(host, "accounts", key).Tools.Single(t => t.Key == key + "/signout");
        Assert.Null(signOut.Run);

        Assert.Empty(fake.SignedOut);
        var asked = Assert.IsType<SettingsConfirm>(signOut.Confirm);
        Assert.True(asked.Danger);
        Assert.Equal("Remove Alex Wilber?", asked.Question);
        Assert.Equal("Remove", asked.Accept);
        Assert.Contains("Microsoft", asked.Detail, StringComparison.Ordinal);

        asked.Done();
        Assert.Equal(["ms-1"], fake.SignedOut);
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3551_the_nickname_is_asked_for_with_the_one_there_and_may_be_emptied()
    {
        var (host, fake) = WithAccounts(MailServer);
        var key = SettingsMenu.AccountKey(MailServer.Id);
        var nickname = At<SettingsAsk>(host, "accounts", key, key + "/nickname");

        Assert.Equal("Fabrikam", nickname.Initial);
        Assert.Equal("Fabrikam", nickname.Value);
        Assert.True(nickname.AllowEmpty);

        nickname.Done(string.Empty);
        Assert.Equal([(MailServer.Id, string.Empty, key + "/nickname")], fake.Renamed);
    }

    [Fact]
    public void S3551_what_went_wrong_stands_under_the_line_it_was_done_from()
    {
        var (host, fake) = WithAccounts(Microsoft);
        var key = SettingsMenu.AccountKey("ms-1");
        fake.Menu.Say(key + "/signout", new AccountStatus("Could not save the accounts file: disk full", Failed: true));

        var note = Assert.IsType<SettingsNote>(Flat(Root(host)).Single(l => l.Key == key + "/signout/status"));
        Assert.Equal("Could not save the accounts file: disk full", note.Text);
        Assert.True(note.Critical);

        // Nothing to say: the note is there without words, so the lines keep their place.
        Assert.Equal(string.Empty, Assert.IsType<SettingsNote>(Flat(Root(host)).Single(l => l.Key == key + "/nickname/status")).Text);
    }

    // ---- [S-24880] when it synced ---------------------------------------------------------------------

    [Fact]
    public void S24880_an_account_says_when_it_last_synced_and_how_often_with_sync_now()
    {
        var (host, fake) = WithAccounts(Microsoft with { Off = HostFeatures.Mail });
        fake.Shelves["ms-1"] =
        [
            new ShelfStats(SyncKind.Mail, 1240, 3, fake.Now.AddMinutes(-1), 0),
            new ShelfStats(SyncKind.Calendar, 386, 2, fake.Now.AddMinutes(-12), 0),
            new ShelfStats(SyncKind.Contacts, 9, 0, fake.Now.AddHours(-3), 0),
        ];
        var key = SettingsMenu.AccountKey("ms-1");
        SettingsReading Row() => At<SettingsReading>(host, "accounts", key, key + "/sync");

        // The latest of what is switched on, then the cadence.
        Assert.Equal(("Last synced", FetchState.Freshness(fake.Now.AddMinutes(-12), fake.Now) + " · Every 5 minutes"), (Row().Text, Row().Caption));
        var now = Assert.Single(Row().Beside);
        Assert.Equal(("Sync now", false), (now.Text, now.Disabled));
        now.Run();
        Assert.Equal(["ms-1"], fake.Synced);

        fake.Sync = fake.Sync with { Busy = true };
        Assert.Equal(("Syncing…", true), (Row().Caption, Row().Beside[0].Disabled));

        fake.Sync = AccountSync.None;
        Assert.Equal(("Not synced: no widget shows it", true), (Row().Caption, Row().Beside[0].Disabled));

        fake.Sync = new(TimeSpan.FromMinutes(15), false, FetchStatus.Offline);
        fake.Shelves.Clear();
        Assert.Equal("Not yet · Every 15 minutes", Row().Caption);
        Assert.Equal(FetchState.Message(FetchStatus.Offline), At<SettingsNote>(host, "accounts", key, key + "/sync/trouble").Text);
    }

    // ---- [S-3563] an account's categories ------------------------------------------------------------

    [Fact]
    public void S3563_an_account_has_a_switch_per_category_its_provider_offers_all_on_for_a_new_account()
    {
        var dav = new AccountInfo("caldav:alex@dav.example/home", HostProviders.CalDav, "alex@dav.example", "alex@dav.example", null, "https://dav.example/home/", null);
        var (host, _) = WithAccounts(Microsoft, dav);

        var ms = SettingsMenu.AccountKey("ms-1");
        var msSwitches = At<SettingsSubmenu>(host, "accounts", ms).Lines.OfType<SettingsToggle>().ToList();
        Assert.Equal(["Mail", "Calendar", "Contacts", "Tasks"], msSwitches.Select(t => t.Text));
        Assert.All(msSwitches, t => Assert.True(t.On));

        var davSwitches = At<SettingsSubmenu>(host, "accounts", SettingsMenu.AccountKey(dav.Id)).Lines.OfType<SettingsToggle>();
        Assert.Equal(["Calendar", "Tasks"], davSwitches.Select(t => t.Text));
    }

    [Fact]
    public void S3563_a_category_switched_off_shows_off_and_says_it_is_not_synced()
    {
        var (host, fake) = WithAccounts(Microsoft with { Off = HostFeatures.Mail });
        fake.Shelves["ms-1"] =
        [
            new ShelfStats(SyncKind.Mail, 1240, 3, fake.Now.AddMinutes(-4), 0),
            new ShelfStats(SyncKind.Calendar, 386, 2, fake.Now.AddMinutes(-12), 0),
        ];
        var key = SettingsMenu.AccountKey("ms-1");
        var account = At<SettingsSubmenu>(host, "accounts", key);

        var mail = Assert.IsType<SettingsToggle>(account.Lines.Single(l => l.Key == key + "/kind/Mail"));
        Assert.False(mail.On);
        Assert.Equal(Str.Shell_Accounts_Stats_Off.Text(), mail.Value);
        Assert.True(Assert.IsType<SettingsToggle>(account.Lines.Single(l => l.Key == key + "/kind/Calendar")).On);
    }

    [Fact]
    public void S3563_a_switch_asks_the_host_to_switch_that_category_of_that_account_saying_how_under_it()
    {
        var (host, fake) = WithAccounts(Microsoft);
        var key = SettingsMenu.AccountKey("ms-1");

        At<SettingsToggle>(host, "accounts", key, key + "/kind/Tasks").Set(false);
        Assert.Equal([("ms-1", HostFeatures.Tasks, false, key + "/kind/Tasks")], fake.Switched);
        Assert.Equal(0, host.Mutations);

        fake.Menu.Say(key + "/kind/Tasks", new AccountStatus("Could not save the accounts file: disk full", Failed: true));
        var said = Assert.IsType<SettingsNote>(At<SettingsSubmenu>(host, "accounts", key).Lines.Single(l => l.Key == key + "/kind/Tasks/status"));
        Assert.True(said.Critical);
    }

    // ---- [S-3552] sign in again --------------------------------------------------------------------

    [Fact]
    public void S3552_an_account_needing_a_sign_in_says_why_and_offers_the_way_back_in()
    {
        var problem = Microsoft with { Problem = "Microsoft wants you to sign in again." };
        var (host, fake) = WithAccounts(problem, MailServer);

        var ms = SettingsMenu.AccountKey("ms-1");
        var account = At<SettingsSubmenu>(host, "accounts", ms);
        Assert.Equal(Str.Shell_Accounts_Reconnect.Text(), account.Value);
        Assert.True(Assert.IsType<SettingsNote>(account.Lines.Single(l => l.Key == ms + "/problem")).Critical);

        // The browser's, for Microsoft: a click signs in again, what it reaches said under it.
        At<SettingsCommand>(host, "accounts", ms, ms + "/again").Run();
        Assert.Equal((HostProviders.Microsoft, ms + "/again"), Assert.Single(fake.SignIns));

        // A mail server's: its form.
        var mail = SettingsMenu.AccountKey(MailServer.Id);
        var again = At<SettingsSubmenu>(host, "accounts", mail);
        Assert.Contains(again.Lines, l => l is SettingsField { Masked: true } && l.Key.StartsWith(mail + "/again/", StringComparison.Ordinal));
        Assert.DoesNotContain(again.Lines, l => l is SettingsSubmenu);
    }

    // ---- [S-3553] Add account ----------------------------------------------------------------------

    [Fact]
    public void S3553_add_account_has_the_providers_in_their_place_then_the_password_servers()
    {
        var (host, _) = WithAccounts();
        var add = AddAnAccount(host);
        var kinds = add.Lines.Where(l => l is SettingsReading or SettingsSubmenu).Select(l => l.Key).ToArray();

        // [S-3562] Google is held back: no line of its own.
        Assert.Equal(["accounts/add/microsoft", "accounts/add/imap", "accounts/add/caldav", "accounts/add/carddav"], kinds);

        // [S-20337] A provider has its button in its row, nothing opens; a server opens on its form. What each brings is under its name.
        Assert.Equal((true, "Add"), (At<SettingsReading>(host, "accounts", "accounts/add/microsoft") is { Caption.Length: > 0 }, AddMicrosoft(host).Text));
        Assert.All(add.Lines.OfType<SettingsSubmenu>(), s => Assert.True(s is { Card: true, Caption.Length: > 0 } && s.Lines.Any(l => l is SettingsField { Masked: true }), s.Key));
    }

    private static SettingsCommand AddMicrosoft(FakeHost host) => Assert.Single(At<SettingsReading>(host, "accounts", "accounts/add/microsoft").Beside);

    [Fact]
    public void S3553_a_sign_in_starts_from_its_row_and_while_it_waits_says_so_with_cancel()
    {
        var (host, fake) = WithAccounts();
        AddMicrosoft(host).Run();
        Assert.Equal("accounts/add/microsoft/browser", Assert.Single(fake.SignIns).Row);

        fake.Menu.Say("accounts/add/microsoft/browser", new AccountStatus("Waiting for the browser.", Busy: true));
        var status = At<SettingsNote>(host, "accounts", "accounts/add/microsoft/browser/status");
        Assert.True(status.Busy);
        Assert.Equal("Waiting for the browser.", status.Text);

        // Cancel stands in Add's place.
        Assert.Equal("Cancel", AddMicrosoft(host).Text);
        AddMicrosoft(host).Run();
        Assert.Equal(["accounts/add/microsoft/browser"], fake.Cancelled);
        Assert.Single(fake.SignIns);
    }

    [Fact]
    public void S3553_a_sign_in_this_build_cannot_start_is_greyed_with_why()
    {
        var (host, fake) = WithAccounts();
        fake.Refusing[HostProviders.Microsoft] = "Microsoft sign-in is not set up in this build of Themia.";

        Assert.Equal((true, fake.Refusing[HostProviders.Microsoft]), (AddMicrosoft(host).Disabled, At<SettingsReading>(host, "accounts", "accounts/add/microsoft").Caption));
        Assert.Empty(fake.SignIns);
    }

    // ---- [S-3562] a provider held back ---------------------------------------------------------------

    private static readonly AccountInfo Google = new("google:1234", HostProviders.Google, "sam@gmail.com", "Sam Lee", null, null, null);

    [Fact]
    public void S3562_google_is_held_back_and_every_other_provider_is_offered_in_its_place()
    {
        Assert.False(ProviderCatalog.Of(HostProviders.Google).Offered);
        Assert.Equal(["microsoft", "imap", "caldav", "carddav"], ProviderCatalog.Offered.Select(p => p.Id.Value));

        // Held back, not gone: an account file naming it is still read against it.
        Assert.Contains(ProviderCatalog.All, p => p.Id == HostProviders.Google);
        Assert.True(ProviderCatalog.TryParse("google", out var id));
        Assert.Equal(HostProviders.Google, id);
    }

    [Fact]
    public void S3562_add_account_offers_no_google_line_anywhere_below_it()
    {
        var (host, _) = WithAccounts();
        var add = AddAnAccount(host);

        Assert.DoesNotContain(Flat(add.Lines), l => l.Key.StartsWith("accounts/add/google", StringComparison.Ordinal));
        Assert.DoesNotContain(Flat(add.Lines), l => Words(l).Any(w => w.Contains("Google", StringComparison.Ordinal)));
    }

    [Fact]
    public void S3562_a_google_account_already_signed_in_stays_with_its_kinds_sign_in_again_and_remove()
    {
        var (host, fake) = WithAccounts(Google with { Problem = "Google wants you to sign in again." });
        var key = SettingsMenu.AccountKey(Google.Id);

        var accounts = At<SettingsSubmenu>(host, SettingsMenu.Keys.Accounts);
        Assert.Contains(accounts.Lines, l => l.Key == key);

        var account = At<SettingsSubmenu>(host, "accounts", key);
        Assert.Equal(
            [key + "/kind/Mail", key + "/kind/Calendar", key + "/kind/Contacts", key + "/kind/Tasks"],
            account.Lines.OfType<SettingsToggle>().Select(r => r.Key));
        Assert.Contains(account.Tools, t => t.Key == key + "/signout");

        // Its way back in is the browser's sign-in that added it, replacing it in place.
        At<SettingsCommand>(host, "accounts", key, key + "/again").Run();
        Assert.Equal((HostProviders.Google, key + "/again"), Assert.Single(fake.SignIns));
    }

    // ---- [S-3554] [S-3555] the forms ---------------------------------------------------------------

    private static SettingsSubmenu ImapForm(FakeHost host) => At<SettingsSubmenu>(host, "accounts", "accounts/add/imap");

    /// <summary>[S-2312] "Add an account": the Accounts lines under its heading, as one level.</summary>
    private static SettingsSubmenu AddAnAccount(FakeHost host)
        => new(SettingsMenu.Keys.AddAccount, string.Empty, null, [.. At<SettingsSubmenu>(host, SettingsMenu.Keys.Accounts).Lines.SkipWhile(l => l.Key != SettingsMenu.Keys.AddAccount).Skip(1)]);

    [Fact]
    public void S3554_the_mail_form_has_its_fields_and_set_the_server_myself_brings_the_servers()
    {
        var (host, fake) = WithAccounts();
        string[] Fields() => [.. ImapForm(host).Lines.Where(l => l is SettingsField or SettingsSlider).Select(l => l.Key["accounts/add/imap/".Length..])];

        Assert.Equal(["address", "password", "nickname"], Fields());
        Assert.True(ImapForm(host).Lines.OfType<SettingsField>().Single(f => f.Key.EndsWith("/password", StringComparison.Ordinal)).Masked);

        At<SettingsToggle>(host, "accounts", "accounts/add/imap", "accounts/add/imap/own").Set(true);
        Assert.True(fake.Menu.Imap.OwnServer);
        Assert.Equal(["address", "password", "server", "port", "user", "nickname"], Fields());

        // [S-20338] What the switch brings stands a step in under it; the port is a number.
        string[] under = [.. ImapForm(host).Lines.Where(l => l.Inset).Select(l => l.Key["accounts/add/imap/".Length..])];
        Assert.Equal(["server", "port", "user", "tls"], under);
    }

    [Fact]
    public void S20338_the_port_is_a_number_the_usual_one_until_another_is_given()
    {
        var (host, fake) = WithAccounts();
        fake.Menu.Imap.SetOwnServer(true);
        SettingsSlider Port() => ImapForm(host).Lines.OfType<SettingsSlider>().Single();

        Assert.Equal((993d, 1d, 65535d, true), (Port().Value, Port().Min, Port().Max, Port().Free));
        Assert.Equal("1143", Port().Format(1143));

        Port().Set(1143);
        Assert.Equal((1143, 1143d), (fake.Menu.Imap.PortTried, Port().Value));
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3554_a_field_writes_the_form_and_never_the_state()
    {
        var (host, fake) = WithAccounts();
        var changes = 0;
        fake.Menu.Changed += () => changes++;

        ImapForm(host).Lines.OfType<SettingsField>().Single(f => f.Key == "accounts/add/imap/address").Set("anna@gmail.com");

        Assert.Equal("anna@gmail.com", fake.Menu.Imap.Address);
        Assert.Equal(1, changes);
        Assert.Equal(0, host.Mutations);

        // [S-522] The provider Themia found, and its advice, over the fields.
        Assert.StartsWith("Gmail: ", Assert.IsType<SettingsNote>(ImapForm(host).Lines.Single(l => l.Key == "accounts/add/imap/hint")).Text, StringComparison.Ordinal);
    }

    [Fact]
    public void S3555_test_and_add_stand_greyed_with_what_is_missing_until_the_form_can_be_tried()
    {
        var (host, fake) = WithAccounts();
        var form = ImapForm(host);

        Assert.True(Assert.IsType<SettingsCommand>(form.Lines.Single(l => l.Key == "accounts/add/imap/test")).Disabled);
        Assert.True(Assert.IsType<SettingsCommand>(form.Lines.Single(l => l.Key == "accounts/add/imap/add")).Disabled);
        Assert.Equal(Str.SettingsAccounts_EnterAddress.Text(), Assert.IsType<SettingsNote>(form.Lines.Single(l => l.Key == "accounts/add/imap/missing")).Text);

        fake.Menu.Imap.SetAddress("anna@gmail.com");
        fake.Menu.Imap.SetPassword(Guid.NewGuid().ToString("N"));
        form = ImapForm(host);

        Assert.Equal(string.Empty, Assert.IsType<SettingsNote>(form.Lines.Single(l => l.Key == "accounts/add/imap/missing")).Text);
        Assert.IsType<SettingsCommand>(form.Lines.Single(l => l.Key == "accounts/add/imap/test")).Run();
        Assert.IsType<SettingsCommand>(form.Lines.Single(l => l.Key == "accounts/add/imap/add")).Run();

        Assert.Equal([(fake.Menu.Imap, AccountTry.Test), (fake.Menu.Imap, AccountTry.Add)], fake.Tries);
    }

    [Fact]
    public void S3555_while_a_try_is_out_every_line_is_greyed_and_how_it_went_stands_under_the_line_tried()
    {
        var (host, fake) = WithAccounts();
        var imap = fake.Menu.Imap;
        imap.SetAddress("anna@gmail.com");
        imap.SetPassword(Guid.NewGuid().ToString("N"));
        imap.Begin(AccountTry.Test);

        var form = ImapForm(host);
        Assert.All(form.Lines.Where(l => l is SettingsField or SettingsToggle or SettingsCommand), l => Assert.True(l.Disabled, l.Key));
        var testing = Assert.IsType<SettingsNote>(form.Lines.Single(l => l.Key == "accounts/add/imap/test/status"));
        Assert.True(testing.Busy);
        Assert.Equal(Str.Shell_Accounts_Checking.Text(), testing.Text);

        imap.End("The server refused the user name or password.", failed: true);
        form = ImapForm(host);
        var refused = Assert.IsType<SettingsNote>(form.Lines.Single(l => l.Key == "accounts/add/imap/test/status"));
        Assert.True(refused.Critical);
        Assert.Equal("The server refused the user name or password.", refused.Text);
        Assert.Equal(string.Empty, Assert.IsType<SettingsNote>(form.Lines.Single(l => l.Key == "accounts/add/imap/add/status")).Text);
        Assert.False(Assert.IsType<SettingsCommand>(form.Lines.Single(l => l.Key == "accounts/add/imap/add")).Disabled);
    }

    [Fact]
    public void S3561_a_forms_lines_keep_their_place_while_it_is_typed_in_and_tried()
    {
        var (host, fake) = WithAccounts();
        string[] Keys() => [.. ImapForm(host).Lines.Select(l => l.Key)];
        var before = Keys();

        fake.Menu.Imap.SetAddress("anna@gmail.com");
        Assert.Equal(before, Keys());
        fake.Menu.Imap.SetPassword(Guid.NewGuid().ToString("N"));
        Assert.Equal(before, Keys());
        fake.Menu.Imap.Begin(AccountTry.Add);
        Assert.Equal(before, Keys());
        fake.Menu.Imap.End("Connected anna@gmail.com.", failed: false);
        Assert.Equal(before, Keys());
    }

    // ---- [S-3556] the password ---------------------------------------------------------------------

    [Fact]
    public void S3556_no_line_anywhere_carries_a_password_or_a_token_typed_into_a_form()
    {
        var (host, fake) = WithAccounts(Microsoft, MailServer);
        var secret = Guid.NewGuid().ToString("N");
        foreach (var form in fake.Menu.Forms)
        {
            form.SetAddress("anna@gmail.com");
            form.SetPassword(secret);
            form.SetOwnServer(true);
        }

        var lines = Flat(Root(host)).ToList();
        Assert.All(lines.SelectMany(Words), words => Assert.DoesNotContain(secret, words, StringComparison.Ordinal));

        // The masked fields say only that they hold one, and give it back to a box drawn again.
        var masked = lines.OfType<SettingsField>().Where(f => f.Masked).ToList();
        Assert.NotEmpty(masked);
        Assert.All(masked, f =>
        {
            Assert.Null(f.Value);
            Assert.True(f.HasValue);
            Assert.Equal(secret, f.Fill!());
        });

        // Its submenu closed: wiped.
        masked[0].Wipe!();
        Assert.False(fake.Menu.Imap.HasPassword);
    }

    /// <summary>[S-20650] A service of a brand states its logo, a protocol none; every logo key is drawn from shapes on its square.</summary>
    [Fact]
    public void S20650_every_provider_of_a_brand_has_a_logo_that_is_drawn()
    {
        // A provider that signs in at a service of its own is a brand's; one with a password form is a protocol's.
        foreach (var provider in ProviderCatalog.All)
        {
            Assert.True((provider.SignIn is not null) == (provider.Logo is not null), provider.Id.Value);
            Assert.True(provider.Logo is not { } logo || BrandLogos.Of(logo)?.Name == provider.Label.Text(), provider.Id.Value);
        }

        foreach (var picture in Enum.GetValues<MenuPicture>().Where(p => p is not (MenuPicture.ThemiaLogo or MenuPicture.Lometics) && ServiceMarks.Of(p) is null))
        {
            var logo = BrandLogos.Of(picture);
            Assert.True(logo is { Box: > 0, Shapes.Count: > 0 }, picture.ToString());
            Assert.All(logo!.Shapes, s => Assert.Matches("^#[0-9A-F]{6}$", s.Fill));
            Assert.All(logo.Shapes, s => Assert.Matches("^M[0-9.]+ [0-9.]+.*z$", s.Path));
        }
    }

    /// <summary>[S-22968] A server's card shows the services it is for, only ones that offer that server; a brand's own card has its logo already.</summary>
    [Fact]
    public void S22968_a_servers_card_shows_the_services_it_is_for()
    {
        var lines = SettingsMenu.Accounts(new FakeHost { Accounts = new FakeAccounts() }).Lines.OfType<SettingsSubmenu>().ToDictionary(l => l.Key);
        string[] Names(ProviderId provider) => [.. lines[SettingsMenu.Keys.AddAccount + "/" + provider.Value].Services.Select(s => ServiceMarks.Of(s)!.Value.Name)];

        Assert.Equal(["Gmail", "iCloud", "Yahoo Mail", "GMX", "Fastmail"], Names(HostProviders.Imap));
        Assert.Equal(["iCloud", "Nextcloud", "Fastmail", "Synology"], Names(HostProviders.CalDav));
        Assert.Equal(Names(HostProviders.CalDav), Names(HostProviders.CardDav));
    }

    /// <summary>[S-20650] The logo stands on the account's card and on the card that adds one; a warning in its place while it needs signing in.</summary>
    [Fact]
    public void S20650_an_account_wears_its_services_logo_unless_it_needs_signing_in()
    {
        var accounts = new FakeAccounts();
        accounts.List.Add(new AccountInfo("ms", HostProviders.Microsoft, "alex@contoso.example", "Alex", null, null, null));
        accounts.List.Add(new AccountInfo("out", HostProviders.Microsoft, "sam@contoso.example", "Sam", null, null, "Signed out"));
        accounts.List.Add(new AccountInfo("imap", HostProviders.Imap, "alex@fabrikam.example", "Alex", null, null, null));
        var lines = SettingsMenu.Accounts(new FakeHost { Accounts = accounts }).Lines.ToDictionary(l => l.Key);

        Assert.Equal(MenuPicture.MicrosoftLogo, lines[SettingsMenu.AccountKey("ms")].Picture);
        Assert.Equal((null, Themia.App.Shell.Glyphs.Warning), (lines[SettingsMenu.AccountKey("out")].Picture, ((SettingsSubmenu)lines[SettingsMenu.AccountKey("out")]).Glyph));
        Assert.Equal((null, Themia.App.Shell.Glyphs.Mail), (lines[SettingsMenu.AccountKey("imap")].Picture, ((SettingsSubmenu)lines[SettingsMenu.AccountKey("imap")]).Glyph));
        Assert.Equal(MenuPicture.MicrosoftLogo, lines[SettingsMenu.Keys.AddAccount + "/microsoft"].Picture);
    }
}
