using Themia.App.Services.Accounts;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>[S-20030] A signed-in account as the Accounts block shows it.</summary>
public sealed record AccountPick(string Id, string Label, ProviderId Provider, string? Problem)
{
    public static AccountPick Of(AccountInfo account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return new(account.Id, account.Label, account.Provider, account.Problem);
    }
}

/// <summary>[S-20034] What a widget shows beside its accounts, as the block's last source (the tasks' lists on this PC).</summary>
/// <param name="Text">Its name: "This PC".</param>
/// <param name="Under">What is chosen of it, under it while it is on.</param>
public sealed record AccountOwnSource(string Text, IReadOnlyList<SettingsLine> Under);

/// <summary>[S-20030] What a widget tells the Accounts block.</summary>
/// <param name="Feature">The category it reads (mail, calendar, contacts, tasks).</param>
/// <param name="Accounts">The signed-in accounts that feed it that category.</param>
/// <param name="Choice">What it holds.</param>
/// <param name="Set">Keeps a new choice in the config; the block saves.</param>
public sealed record AccountBlock(FeatureId Feature, IReadOnlyList<AccountPick> Accounts, AccountChoice Choice, Action<AccountChoice> Set)
{
    /// <summary>The accounts that could feed it and have the category switched off.</summary>
    public IReadOnlyList<AccountPick> SwitchedOff { get; init; } = [.. SettingsHost.AccountsSwitchedOff(Feature).Select(AccountPick.Of)];

    /// <summary>An account's own sources (its calendars, its task lists), under it while it is chosen; null for none.</summary>
    public Func<AccountPick, IReadOnlyList<SettingsLine>>? Under { get; init; }

    public AccountOwnSource? Own { get; init; }
}

/// <summary>
/// [S-20030] The one way a widget lets the user choose from which accounts it shows (WR-125; owner, 2026-12-22: "to select
/// from which accounts to show what you should do that similarly everywhere"): the Accounts block, first on the widget's
/// first tab, the same words and switches whatever the category. Accounts are signed in on settings › Accounts alone, which
/// its last line opens.
/// </summary>
public static class AccountMenuLines
{
    /// <summary>[S-20030] The block of a widget that chooses accounts and nothing under them (mail, contacts).</summary>
    public static SettingsLine Of(WidgetMenuLines menu, IChoosesAccounts config, IReadOnlyList<AccountInfo> accounts)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(accounts);
        var line = Block(menu, new AccountBlock(config.AccountFeature, [.. accounts.Select(AccountPick.Of)], AccountChoice.Of(config.ChosenAccounts), choice => config.ChosenAccounts = [.. choice.Ids]));
        return SharedSettings.All.OfType<SharedSetting<IChoosesAccounts>>().FirstOrDefault(s => s.Holds((WidgetConfig)config)) is { } shared
            ? WidgetMenuLines.Shared(shared, line)
            : line;
    }

    /// <summary>
    /// [S-20373] Whether a signed-in account that offers the category is chosen (<paramref name="chosen"/>, the config's; empty is
    /// every account). While none is, the lines that pick among what the accounts bring (a folder, a person, which
    /// meetings) would do nothing and are not there; how the widget looks stays.
    /// </summary>
    public static bool Feeds(IReadOnlyList<string> chosen, IReadOnlyList<AccountInfo>? accounts)
    {
        var choice = AccountChoice.Of(chosen);
        return accounts is not null && accounts.Any(a => choice.Shows(a.Id));
    }

    /// <summary>
    /// [S-20030] The Accounts block: All accounts, a switch per account with its own sources under it, the widget's own source,
    /// Manage accounts. [S-20032] With no account at all it is one row that says so and opens settings › Accounts.
    /// </summary>
    public static SettingsLine Block(WidgetMenuLines menu, AccountBlock block)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(block);

        var label = Str.WidgetUi_AccountsLabel.Text();
        var category = Category(block.Feature);
        var none = menu.AccountsLine(Glyphs.Contact, label) with { Caption = Str.AccountsBlock_NoneFor.Format(("category", category)) };
        if (block.Accounts.Count == 0 && block.SwitchedOff.Count == 0 && block.Own is null)
        {
            return none;
        }

        var choice = block.Choice;
        List<string> present = [.. block.Accounts.Select(a => a.Id)];
        List<string> off = [.. block.SwitchedOff.Select(a => a.Id)];
        var lines = new List<SettingsLine>();

        // A switch whose flip changes nothing (the only account there is) is greyed, never one that jumps back.
        SettingsToggle Switch(string key, string text, bool on, AccountChoice next)
            => menu.Toggle(null, text, on, _ => block.Set(next)) with { Key = key, Disabled = next.Same(choice) };

        if (block.Accounts.Count > 0)
        {
            lines.Add(Switch("all", Str.AccountsBlock_All.Text(), choice.Every, choice.FlipEvery(present)) with { Value = Str.AccountsBlock_AllCaption.Text() });
            lines.Add(SettingsLine.Separator);
        }

        foreach (var account in block.Accounts)
        {
            var on = choice.Shows(account.Id);
            lines.Add(Switch(account.Id, account.Label, on, choice.Flip(account.Id, present, off)) with
            {
                Value = account.Problem ?? ProviderCatalog.Of(account.Provider).Label.Text(),
            });

            // An account to sign in again has nothing to list until it is.
            if (on && account.Problem is null && block.Under is { } under)
            {
                lines.AddRange(Inset(under(account)));
            }
        }

        // [S-20033] Named or not, an account with the category off feeds nothing: greyed, saying why.
        lines.AddRange(block.SwitchedOff.Select(account => menu.Toggle(null, account.Label, false, _ => { }) with
        {
            Key = account.Id,
            Disabled = true,
            Why = Str.AccountsBlock_OffFor.Format(("category", category)),
        }));

        if (choice.Ids.Any(id => !present.Contains(id) && !off.Contains(id)))
        {
            lines.Add(WidgetMenuLines.Note(Str.AccountsBlock_SignedOutNote.Text()));
        }

        if (block.Own is { } own)
        {
            lines.Add(SettingsLine.Separator);
            lines.Add(Switch("own", own.Text, choice.Own, choice.FlipOwn()));
            if (choice.Own)
            {
                lines.AddRange(Inset(own.Under));
            }
        }

        lines.Add(SettingsLine.Separator);
        lines.Add(block.Accounts.Count == 0 && block.SwitchedOff.Count == 0
            ? none with { Text = Str.WidgetsA_Office_AddAccount.Text() }
            : menu.AccountsLine(Glyphs.Contact, Str.WidgetsA_Office_ManageAccounts.Text()));
        return WidgetMenuLines.Submenu(Glyphs.Contact, label, lines, value: Summary(block));
    }

    /// <summary>
    /// [S-20035] What the shut block says: All accounts, the one account's name, "2 of 3 accounts"; the widget's own source
    /// after them, or alone; why nothing is shown where what was named is signed out or off.
    /// </summary>
    public static string Summary(AccountBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);
        var choice = block.Choice;
        var shown = block.Accounts.Where(a => choice.Shows(a.Id)).ToList();
        var own = choice.Own ? block.Own?.Text : null;
        var accounts = choice.Every && shown.Count > 0 ? Str.AccountsBlock_All.Text()
            : shown.Count == 1 ? shown[0].Label
            : shown.Count > 1 ? Str.AccountsBlock_Some.Format(("count", LocaleFormat.Integer(shown.Count)), ("total", LocaleFormat.Integer(block.Accounts.Count)))
            : null;
        var category = Category(block.Feature);
        return (accounts, own) switch
        {
            ({ } a, { } o) => Str.AccountsBlock_With.Format(("accounts", a), ("own", o)),
            ({ } a, null) => a,
            (null, { } o) => o,
            _ when block.SwitchedOff.Any(a => choice.Shows(a.Id)) => Str.AccountsBlock_Off.Text(),
            _ when choice.Every => Str.AccountsBlock_NoneFor.Format(("category", category)),
            _ => Str.AccountsBlock_SignedOut.Text(),
        };
    }

    /// <summary>
    /// [S-20036] Where a widget that reads several places writes to: one line under the block, a choice among
    /// <paramref name="targets"/>. Null while there are not two to choose between.
    /// </summary>
    public static SettingsLine? WriteTarget(WidgetMenuLines menu, string text, IReadOnlyList<(string Value, string Text)> targets, string current, Action<string> set)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(targets);
        return targets.Count < 2 ? null : menu.Choice(Glyphs.Add, text, targets, current, set, found: true);
    }

    /// <summary>[S-20037] How much of an account's own sources is shown, at their line's end: the one's name, or "2 of 5".</summary>
    public static string Part(IReadOnlyList<string> shown, int total)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return shown.Count == 1 ? shown[0] : Str.AccountsBlock_PartOf.Format(("count", LocaleFormat.Integer(shown.Count)), ("total", LocaleFormat.Integer(total)));
    }

    private static IEnumerable<SettingsLine> Inset(IReadOnlyList<SettingsLine> lines) => lines.Select(l => l with { Inset = true });

    private static string Category(FeatureId feature)
        => (feature == HostFeatures.Mail ? Str.Shell_Accounts_Stats_Mail
            : feature == HostFeatures.Calendar ? Str.Shell_Accounts_Stats_Calendar
            : feature == HostFeatures.Contacts ? Str.Shell_Accounts_Stats_Contacts
            : feature == HostFeatures.Tasks ? Str.Shell_Accounts_Stats_Tasks
            : throw new ArgumentOutOfRangeException(nameof(feature), feature, "no category of an account")).Text();
}
