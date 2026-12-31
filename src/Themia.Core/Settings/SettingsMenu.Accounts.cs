using Themia.App.Services.Accounts;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Services;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3550]..[S-3555] [S-2312] The Accounts page: who Themia is signed in to, what each account holds on this PC,
/// and the ways to add, rename and sign out of one, after Karpo's Accounts page (karpo-app,
/// Karpo.Core/OptionAccountRows.cs <c>Page</c>, docs/widgets.md §535, §638, §685): under "Your accounts" every account
/// a card that opens (its provider's icon, its name, its address and provider under it,
/// Remove at its end); under "Add an account" every provider a row with Add at its end, every password server a card that opens
/// on its form's fields ([S-20337]). What a line starts says how it goes under
/// it. Nothing is a page of its own.
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-2312] The Accounts lines: under "Your accounts" every account, then under "Add an account" its ways.</summary>
    public static SettingsSubmenu Accounts(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        var lines = new List<SettingsLine>();
        if (host.Accounts is not { } accounts)
        {
            lines.Add(new SettingsNote(Keys.Accounts + "/unavailable", Str.Shell_Accounts_Unavailable.Text()));
            return new SettingsSubmenu(Keys.Accounts, Str.Shell_Settings_Nav_Accounts.Text(), Glyphs.Contact, lines);
        }

        if (accounts.LoadProblem is { } problem)
        {
            lines.Add(new SettingsNote(Keys.Accounts + "/file", problem) { Critical = true });
        }

        lines.Add(new SettingsHeading(Keys.YourAccounts, Str.SettingsPages_Accounts_Yours.Text()));
        var listed = accounts.Accounts;
        if (listed.Count == 0)
        {
            lines.Add(new SettingsNote(Keys.Accounts + "/none", Str.Shell_Accounts_None.Text()));
        }

        foreach (var account in listed)
        {
            lines.Add(Account(host, accounts, account));
        }

        lines.Add(new SettingsHeading(Keys.AddAccount, Str.SettingsPages_Accounts_Add.Text()));
        lines.AddRange(AddAccount(accounts));

        // [S-3552] An account that needs signing in again shows on the line that leads to it.
        var needing = listed.Count(a => a.NeedsSignIn);
        return new SettingsSubmenu(Keys.Accounts, Str.Shell_Settings_Nav_Accounts.Text(), Glyphs.Contact, lines)
        {
            Value = needing > 0 ? Str.Shell_Accounts_Reconnect.Text() : null,
        };
    }

    /// <summary>The key of an account's card: its id, which no rename or language changes.</summary>
    public static string AccountKey(string accountId) => Keys.Accounts + "/account:" + accountId;

    /// <summary>
    /// [S-3551] [S-2312] One account's card, Karpo's thing: its provider's icon (a warning while it needs signing in
    /// again), its name, its address and provider under it (its provider alone where it is named by its address), at
    /// its head's end Sign in again where it needs that, and Remove, asked first. Opened: what holds against it and the way back in ([S-3552]); its Nickname; a
    /// switch per kind its provider feeds, with what is stored and when it last synced ([S-3821]); how a sign-out went.
    /// </summary>
    private static SettingsSubmenu Account(ISettingsMenuHost settings, IAccountsMenuHost host, AccountInfo account)
    {
        var key = AccountKey(account.Id);
        var provider = account.Provider.Label();
        var id = account.Id;
        var lines = new List<SettingsLine>();

        if (account.Problem is { } problem)
        {
            lines.Add(new SettingsNote(key + "/problem", problem) { Critical = true });
            lines.AddRange(SignInAgain(host, account, key + "/again"));
            lines.Add(new SettingsSeparator(key + "/-kinds"));
        }

        // Its own name first (owner, 2026-12-31); only what is wrong with it stands over that.
        lines.Add(new SettingsAsk(
            key + "/nickname",
            Str.Connect_Field_Nickname.Text(),
            Glyphs.Rename,
            account.DisplayName.Length > 0 ? account.DisplayName : account.Address,
            account.Nickname ?? string.Empty,
            _ => null,
            typed => host.Rename(id, typed, key + "/nickname"))
        {
            AllowEmpty = true,
            Value = account.Nickname,
        });
        lines.Add(StatusNote(host, key + "/nickname"));
        lines.Add(new SettingsSeparator(key + "/-own"));

        // [S-3563] A switch per category its provider offers (WR-106), what is stored of it and how it synced under it.
        var kinds = SyncStats.Summarize(account.Offered, host.Stats(account.Id));
        lines.AddRange(SyncLines(host, account, kinds, key + "/sync"));
        foreach (var kind in kinds)
        {
            var category = SyncStats.Feature(kind.Kind);
            var on = account.Features.Has(category);
            var row = key + "/kind/" + kind.Kind;
            lines.Add(new SettingsToggle(row, SyncStats.Label(kind.Kind), KindGlyph(kind.Kind), on, now => host.SetCategory(id, category, now, row))
            {
                Value = on ? Synced(kind, host.Now) : Str.Shell_Accounts_Stats_Off.Text(),
            });
            lines.Add(StatusNote(host, row));
        }

        lines.Add(StatusNote(host, key + "/signout"));

        return new SettingsSubmenu(key, account.Label, account.NeedsSignIn ? Glyphs.Warning : ProviderGlyph(account.Provider), lines)
        {
            Card = true,

            // [S-20650] The service's own logo; a warning stands in its place while the account needs signing in again.
            Picture = account.NeedsSignIn ? null : ProviderCatalog.Of(account.Provider).Logo,
            Caption = string.Equals(account.Label, account.Address, StringComparison.Ordinal)
                ? provider
                : Str.Shell_Accounts_Detail.Format(("address", account.Address), ("provider", provider)),
            Value = account.NeedsSignIn ? Str.Shell_Accounts_Reconnect.Text() : null,
            Tools =
            [
                // [S-2351] Asked first, in place in its card.
                new SettingsTool(key + "/signout", Glyphs.Delete, Str.Common_Remove.Text(), SettingsToolKey.Delete)
                {
                    Confirm = new SettingsConfirm(
                        Str.Shell_Accounts_RemoveConfirm.Format(("name", account.Label)),
                        Str.Common_Remove.Text(),
                        () => host.SignOut(id, key + "/signout"),
                        Str.Shell_Accounts_SignOutBody.Format(("provider", provider)),
                        Danger: true),
                },
            ],
        };
    }

    /// <summary>
    /// [S-24880] When the account last synced and how often it does ("5 min. ago · Every 5 minutes"), Sync now at the row's end; what is wrong
    /// with it under the row. Only what a widget shows is synced: with none, the row says that and there is nothing to press.
    /// </summary>
    private static IEnumerable<SettingsLine> SyncLines(IAccountsMenuHost host, AccountInfo account, IReadOnlyList<KindSummary> kinds, string row)
    {
        var (id, sync) = (account.Id, host.SyncOf(account.Id));
        var last = kinds.Where(k => account.Features.Has(SyncStats.Feature(k.Kind))).Max(k => k.Stats?.LastSync);
        var when = last is { } at ? FetchState.Freshness(at, host.Now) : Str.Shell_Accounts_NotYet.Text();
        yield return new SettingsReading(row, Str.Shell_Accounts_LastSynced.Text(), Glyphs.Refresh, null)
        {
            Caption = sync.Busy ? Str.Shell_Accounts_Syncing.Text()
                : sync.Every is { } every ? when + " · " + UpdateCadence.Every(Math.Max(1, (int)every.TotalMinutes))
                : Str.Shell_Accounts_NoWidget.Text(),
            Beside =
            [
                new SettingsCommand(row + "/run", Str.Shell_Accounts_SyncNow.Text(), null, () => host.SyncNow(id))
                {
                    Disabled = sync.Every is null || sync.Busy || account.NeedsSignIn,
                },
            ],
        };
        yield return new SettingsNote(row + "/trouble", account.NeedsSignIn || sync.Busy ? string.Empty : FetchState.Message(sync.Trouble)) { Critical = true };
    }

    /// <summary>
    /// [S-3552] The way back in for an account that needs it, in its card: the browser sign-in,
    /// which replaces its sign-in in place; for a password server, its form's lines.
    /// </summary>
    private static IEnumerable<SettingsLine> SignInAgain(IAccountsMenuHost host, AccountInfo account, string row)
    {
        if (host.Menu.FormFor(account.Provider) is { } form)
        {
            return FormLines(host, form, row);
        }

        return ProviderCatalog.Of(account.Provider).SignIn is null ? [] : SignInLines(host, account.Provider, row, Str.Shell_Accounts_Reconnect.Text());
    }

    /// <summary>
    /// [S-3553] [S-2312] "Add an account": every offered provider ([S-3562]) with a sign-in of its own, in its place
    /// ([S-9910]), then the host's password servers, each a card of its form ([S-3554]); each under its name says
    /// what it brings (its provider's kinds: "Mail, Calendar, Contacts, Tasks").
    /// </summary>
    private static List<SettingsLine> AddAccount(IAccountsMenuHost host)
    {
        var lines = new List<SettingsLine>();
        foreach (var provider in ProviderCatalog.Offered.Where(p => p.SignIn is not null))
        {
            if (lines.Count > 0)
            {
                lines.Add(new SettingsSeparator(Keys.AddAccount + "/-" + provider.Id.Value));
            }

            lines.AddRange(Provider(host, provider));
        }

        foreach (var (form, text, glyph, services) in new[]
        {
            (host.Menu.Imap, Str.Shell_Accounts_MenuImap, Glyphs.Mail, ServiceMarks.Mail),
            (host.Menu.CalDav, Str.Shell_Accounts_MenuCalDav, Glyphs.Calendar, ServiceMarks.Dav),
            (host.Menu.CardDav, Str.Shell_Accounts_MenuCardDav, Glyphs.Contact, ServiceMarks.Dav),
        })
        {
            if (!ProviderCatalog.Of(form.Provider).Offered)
            {
                continue;
            }

            var row = Keys.AddAccount + "/" + form.Provider.Value;
            lines.Add(new SettingsSubmenu(row, text.Text(), glyph, FormLines(host, form, row))
            {
                Card = true,
                Caption = Brings(form.Provider),
                Services = services,
            });
        }

        return lines;
    }

    /// <summary>[S-2312] What a way to add an account brings, under its name: its provider's kinds in the pages' order.</summary>
    public static string Brings(ProviderId provider)
        => string.Join(", ", SyncStats.Summarize(ProviderCatalog.FeaturesOf(provider), []).Select(k => SyncStats.Label(k.Kind)));

    /// <summary>
    /// [S-3553] [S-20337] A provider in "Add an account": a row named for it, what it brings (or why this build cannot sign in to it)
    /// under its name, and Add at its end, which starts its sign-in in the browser; Cancel in its place while that waits. How it goes
    /// stands under the row.
    /// </summary>
    private static IEnumerable<SettingsLine> Provider(IAccountsMenuHost host, IProviderModule provider)
    {
        var row = Keys.AddAccount + "/" + provider.Id.Value;
        var browser = row + "/browser";
        var unavailable = host.Unavailable(provider.Id);
        yield return new SettingsReading(row, provider.Label.Text(), ProviderGlyph(provider.Id), null)
        {
            Picture = provider.Logo,
            Caption = unavailable ?? Brings(provider.Id),
            Beside =
            [
                host.Menu.Status(browser) is { Busy: true }
                    ? new SettingsCommand(browser + "/cancel", Str.Common_Cancel.Text(), null, () => host.Cancel(browser))
                    : new SettingsCommand(browser, Str.Common_Add.Text(), null, () => host.SignIn(provider.Id, browser)) { Disabled = unavailable is not null },
            ],
        };
        yield return StatusNote(host, browser);
    }

    /// <summary>
    /// [S-1783] A sign-in's line and what stands under it: greyed, with why, where this build
    /// cannot start it ([S-536]); while it waits, how far it is (a ring) and Cancel; once back, who it signed in or
    /// why it did not.
    /// </summary>
    private static IEnumerable<SettingsLine> SignInLines(IAccountsMenuHost host, ProviderId provider, string row, string text)
    {
        var status = host.Menu.Status(row);
        var unavailable = host.Unavailable(provider);
        var lines = new List<SettingsLine>
        {
            new SettingsCommand(row, text, Glyphs.OpenExternal, () => host.SignIn(provider, row))
            {
                Disabled = unavailable is not null || status is { Busy: true },

                // [S-2375] Greyed for good in this build, it says why; while it waits, its status under it does.
                Why = unavailable,
            },
            StatusNote(host, row),
        };

        if (status is { Busy: true })
        {
            lines.Add(new SettingsCommand(row + "/cancel", Str.Common_Cancel.Text(), null, () => host.Cancel(row)));
        }

        return lines;
    }

    /// <summary>
    /// [S-3554] [S-3555] A form's lines: its fields (typed in the menu; the password masked, [S-3556]),
    /// "Set the server myself" and the fields it brings, then Test connection and Add, greyed with what
    /// the form lacks under them, every line greyed while a try is out, and how the last try went under
    /// the line it was tried from. The lines keep their place while the form is typed in: the words
    /// under a line change in place, so the box being typed in keeps the keyboard.
    /// </summary>
    internal static List<SettingsLine> FormLines(IAccountsMenuHost host, AccountForm form, string prefix)
    {
        var busy = form.Busy is not null;
        var lines = new List<SettingsLine>();

        Action<string> Writes(Func<string, bool> set) => typed =>
        {
            if (set(typed))
            {
                host.Menu.Touch();
            }
        };

        // [S-20338] What "Set the server myself" brings stands a step in under it.
        SettingsField Field(string key, Str text, string value, string placeholder, Func<string, bool> set, bool under = false)
            => new(prefix + "/" + key, text.Text(), value, placeholder, Writes(set)) { Disabled = busy, Inset = under };

        // [S-20338] The port is a number, the usual one until another is given ([S-20123]).
        SettingsSlider Port()
        {
            var port = AccountForm.Number(form.Port);
            return new SettingsSlider(prefix + "/port", Str.Connect_Field_Port.Text(), null, form.Port.Length > 0 && port > 0 ? port : AccountForm.UsualImapPort, 1, 65535, 1,
                value => ((int)value).ToString(System.Globalization.CultureInfo.InvariantCulture),
                value => Writes(form.SetPort)(((int)value).ToString(System.Globalization.CultureInfo.InvariantCulture)))
            {
                Free = true,
                Disabled = busy,
                Inset = true,
            };
        }

        var password = new SettingsField(
            prefix + "/password",
            Str.Connect_Field_Password.Text(),
            null,
            string.Empty,
            Writes(form.SetPassword))
        {
            Masked = true,
            HasValue = form.HasPassword,
            Fill = form.Password,
            Wipe = form.WipePassword,
            Disabled = busy,
        };

        SettingsToggle Own() => new(prefix + "/own", Str.SettingsAccounts_OwnServer.Text(), null, form.OwnServer, on =>
        {
            if (form.SetOwnServer(on))
            {
                host.Menu.Touch();
            }
        })
        {
            Disabled = busy,
        };

        switch (form.Kind)
        {
            case AccountFormKind.Imap:
                // [S-522] The provider Themia found for the address, and its advice, over the fields.
                var preset = form.OwnServer ? null : form.ImapPreset;
                lines.Add(new SettingsNote(prefix + "/hint", preset is null
                    ? string.Empty
                    : Str.Shell_Accounts_PresetHint.Format(("provider", preset.Name), ("note", preset.Note ?? Str.Shell_Accounts_PresetFilled.Text()))));
                lines.Add(Field("address", Str.Shell_Accounts_EmailAddress, form.Address, "you@example.com", form.SetAddress));
                lines.Add(password);

                // Where Themia knows the provider its own advice stands over the fields instead.
                lines.Add(new SettingsNote(prefix + "/passwordNote", preset is null ? Str.Shell_Accounts_PasswordDesc.Text() : string.Empty));
                lines.Add(Own());
                if (form.OwnServer)
                {
                    lines.Add(Field("server", Str.Shell_Accounts_Server, form.Server, "imap.example.com", form.SetServer, under: true));
                    lines.Add(Port());
                    lines.Add(Field("user", Str.Shell_Accounts_UserName, form.UserName, Str.Shell_Accounts_UsuallyAddress.Text(), form.SetUserName, under: true));
                    lines.Add(new SettingsNote(prefix + "/tls", Str.Shell_Accounts_ImapDesc.Text()) { Inset = true });
                }

                lines.Add(Field("nickname", Str.Connect_Field_Nickname, form.Nickname, Str.Shell_Accounts_Optional.Text(), form.SetNickname));
                break;

            case AccountFormKind.CalDav or AccountFormKind.CardDav:
                lines.Add(Field("address", Str.Shell_Accounts_UserName, form.Address, Str.Shell_Accounts_OftenAddress.Text(), form.SetAddress));
                lines.Add(password);
                lines.Add(new SettingsNote(prefix + "/passwordNote", Str.Shell_Accounts_PasswordDesc.Text()));
                lines.Add(Own());
                if (form.OwnServer)
                {
                    lines.Add(Field("server", Str.Shell_Accounts_Server, form.Server, "https://cloud.example.com", form.SetServer, under: true));
                    lines.Add(new SettingsNote(prefix + "/serverNote", (form.Kind == AccountFormKind.CalDav ? Str.Shell_Accounts_CalDavServerDesc : Str.Shell_Accounts_CardDavServerDesc).Text()) { Inset = true });
                }

                lines.Add(Field("nickname", Str.Connect_Field_Nickname, form.Nickname, Str.Shell_Accounts_Optional.Text(), form.SetNickname));
                break;
        }

        var problem = form.Problem;
        lines.Add(new SettingsSeparator(prefix + "/-try"));
        lines.Add(new SettingsNote(prefix + "/missing", busy || form.Outcome is not null ? string.Empty : problem ?? string.Empty));
        lines.Add(new SettingsCommand(prefix + "/test", Str.SettingsAccounts_Test.Text(), Glyphs.Network, () => host.Try(form, AccountTry.Test))
        {
            Disabled = busy || problem is not null,
        });
        lines.Add(TryNote(form, AccountTry.Test, prefix + "/test/status"));

        lines.Add(new SettingsCommand(prefix + "/add", Str.Common_Add.Text(), Glyphs.Add, () => host.Try(form, AccountTry.Add))
        {
            Disabled = busy || problem is not null,
        });
        lines.Add(TryNote(form, AccountTry.Add, prefix + "/add/status"));
        return lines;
    }

    /// <summary>[S-3555] Under Test or Add: "Checking…" while that try is out, how it went once it is back, nothing otherwise.</summary>
    private static SettingsNote TryNote(AccountForm form, AccountTry what, string key)
        => form.Busy == what
            ? new SettingsNote(key, Str.Shell_Accounts_Checking.Text()) { Busy = true }
            : form.Outcome is { } outcome && outcome.Tried == what
                ? new SettingsNote(key, outcome.Text) { Critical = outcome.Failed }
                : new SettingsNote(key, string.Empty);

    /// <summary>What stands under a line (its status, or nothing): always there, so its words change in place.</summary>
    private static SettingsNote StatusNote(IAccountsMenuHost host, string row)
        => host.Menu.Status(row) is { } status
            ? new SettingsNote(row + "/status", status.Text) { Busy = status.Busy, Critical = status.Failed }
            : new SettingsNote(row + "/status", string.Empty);

    /// <summary>[S-3563] Under a category switched on: what is stored ("1,240 messages") and how it synced ([S-3822]).</summary>
    private static string Synced(KindSummary kind, DateTimeOffset now)
    {
        var count = SyncStats.Count(kind);
        var detail = SyncStats.Detail(kind, now);
        return count.Length > 0 ? count + " · " + detail : detail;
    }

    /// <summary>A kind's glyph on an account's switch.</summary>
    private static string KindGlyph(SyncKind kind) => kind switch
    {
        SyncKind.Mail => Glyphs.Mail,
        SyncKind.Calendar => Glyphs.Calendar,
        SyncKind.Contacts => Glyphs.Contact,
        _ => Glyphs.Task,
    };

    /// <summary>A provider's glyph where it shows no logo ([S-20650]): a server's kind; the cloud and the globe for a service.</summary>
    public static string ProviderGlyph(ProviderId provider) => provider switch
    {
        var pid when pid == HostProviders.Microsoft => Glyphs.Cloud,
        var pid when pid == HostProviders.Google => Glyphs.Globe,
        var pid when pid == HostProviders.Imap => Glyphs.Mail,
        var pid when pid == HostProviders.CalDav => Glyphs.Calendar,
        var pid when pid == HostProviders.CardDav => Glyphs.Contact,
        _ => Glyphs.Info,
    };
}
