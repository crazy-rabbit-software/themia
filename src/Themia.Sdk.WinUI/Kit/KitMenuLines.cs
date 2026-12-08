using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>[S-7063] One signed-in account offering what a widget needs, as its menu line shows it.</summary>
/// <param name="Detail">Its provider, or the problem it has: the words at the end of its line.</param>
public sealed record KitAccountLine(string Id, string Label, string? Detail);

/// <summary>[S-7063] The sentences that name the account kind: whole sentences per widget, never a noun glued in.</summary>
/// <param name="None">What the accounts submenu says while no signed-in account offers it ("No calendar account yet").</param>
/// <param name="Every">"Every calendar account".</param>
public sealed record KitAccountWords(string None, string Every);

/// <summary>[S-7063] One optional field's switch: its words and the setting it writes.</summary>
public sealed record KitShowLine(string Label, Func<bool> Get, Action<bool> Set);

/// <summary>
/// [S-7063] The standard lines of a kit widget on its page ([S-3719]), built only from
/// the menu's vocabulary (<see cref="WidgetMenuLines"/>): the accounts it reads, how many items, and
/// its optional fields. No refresh line ([S-3780]: the cadence is the app's). A free input is the
/// menu's own ask ([S-3721]) or list ([S-3729]), checked by the widget's validator as it is typed.
/// </summary>
public static class KitMenuLines
{
    /// <summary>
    /// [S-7063] The Accounts submenu: "Every account" (on by default: accounts added later join too),
    /// then a switch per signed-in account; turning Every off starts from the accounts there are now,
    /// so nothing disappears, and the last chosen account cannot be turned off (it is greyed), because
    /// an empty list means "every". Then Manage accounts, which opens settings › Accounts. With no
    /// account at all: the widget's sentence and Add an account.
    /// </summary>
    public static SettingsLine Accounts(
        WidgetMenuLines menu,
        string? glyph,
        IReadOnlyList<KitAccountLine> accounts,
        KitAccountWords words,
        IReadOnlyList<string> chosenIds,
        Action<List<string>> setIds)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(accounts);
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(chosenIds);
        ArgumentNullException.ThrowIfNull(setIds);

        var label = Str.WidgetUi_AccountsLabel.Text();
        if (accounts.Count == 0)
        {
            return WidgetMenuLines.Submenu(glyph, label,
            [
                WidgetMenuLines.Note(words.None),
                SettingsLine.Separator,
                menu.AccountsLine(Glyphs.Add, Str.WidgetsA_Office_AddAccount.Text()),
            ]);
        }

        var every = chosenIds.Count == 0;
        var all = accounts.Select(a => a.Id).ToList();
        var chosen = every ? all : all.Where(chosenIds.Contains).ToList();

        var lines = new List<SettingsLine>(accounts.Count + 4)
        {
            menu.Toggle(null, words.Every, every, on => setIds(on ? [] : [.. all])),
            SettingsLine.Separator,
        };

        foreach (var account in accounts)
        {
            var on = chosen.Contains(account.Id);
            lines.Add(menu.Toggle(null, account.Label, on, _ => setIds(Toggled(all, chosen, account.Id))) with
            {
                Value = account.Detail,

                // The last one stays: an empty choice would mean every account.
                Disabled = on && chosen.Count == 1,
            });
        }

        lines.Add(SettingsLine.Separator);
        lines.Add(menu.AccountsLine(Glyphs.Contact, Str.WidgetsA_Office_ManageAccounts.Text()));

        // The line says what holds: every account, or the one chosen, or how many.
        var value = every ? null : chosen.Count == 1 ? accounts.First(a => a.Id == chosen[0]).Label : LocaleFormat.Integer(chosen.Count);
        return WidgetMenuLines.Submenu(glyph, label, lines, value: value);
    }

    /// <summary>
    /// [S-7063] The choice after one account's switch is clicked: <paramref name="chosen"/> without it,
    /// or with it, in the accounts' order. Never empty: the last one is never taken away.
    /// </summary>
    public static List<string> Toggled(IReadOnlyList<string> all, IReadOnlyList<string> chosen, string id)
    {
        ArgumentNullException.ThrowIfNull(all);
        ArgumentNullException.ThrowIfNull(chosen);

        var next = chosen.Contains(id) ? chosen.Where(c => c != id).ToList() : [.. chosen, id];
        return next.Count == 0 ? [.. chosen] : [.. all.Where(next.Contains)];
    }

    /// <summary>
    /// [S-7063] How many items: a number within the widget's bounds ([S-3726]), [S-2371] saying its unit as Karpo's counts do
    /// ("12 rows", its §302): <paramref name="say"/>'s words, else the kit's own for its Rows, Columns and Lines, else items.
    /// </summary>
    public static SettingsLine Count(WidgetMenuLines menu, string? glyph, string label, int value, int min, int max, int step, Action<int> set, Func<int, string>? say = null)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(label);
        say ??= label == Str.Kit_Rows.Text() ? Rows
            : label == Str.Kit_Columns.Text() ? n => Str.Kit_UnitColumns.Plural(n)
            : label == Str.Kit_Lines.Text() ? n => Str.Kit_UnitLines.Plural(n)
            : n => Str.Kit_UnitItems.Plural(n);
        return menu.Number(glyph, label, value, min, max, step, say, set);
    }

    /// <summary>[S-2371] A count of rows in its unit ("5 rows").</summary>
    public static string Rows(int count) => Str.Kit_UnitRows.Plural(count);

    /// <summary>[S-2371] A count of days in its unit ("3 days").</summary>
    public static string Days(int count) => Str.Kit_UnitDays.Plural(count);

    /// <summary>[S-2371] A count of hours in its unit ("8 hours").</summary>
    public static string Hours(int count) => Str.Kit_UnitHours.Plural(count);

    /// <summary>[S-2371] A count of items in its unit ("20 items").</summary>
    public static string Items(int count) => Str.Kit_UnitItems.Plural(count);

    /// <summary>
    /// [S-2440] A list that states its rows ([S-2440]): how many rows it shows (1 to 20; dragging its
    /// bottom edge sets the same) and, where its rows can have a second line (<see cref="IKitRows.OffersLines"/>),
    /// how many lines each has.
    /// </summary>
    /// <param name="mostLines">[S-11400] The most lines its rows have (3 where a row has a preview).</param>
    public static IEnumerable<SettingsLine> Rows(WidgetMenuLines menu, IKitRows config, int mostLines = 2)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        yield return WidgetMenuLines.Shared(SharedSettings.ListRows, Count(menu, null, Str.Kit_Rows.Text(), KitSizing.ClampRows(config.Rows), KitSizing.MinRows, KitSizing.MaxRows, 1, v => config.Rows = v));
        if (config.OffersLines)
        {
            (int, string)[] words = [(1, Str.Kit_LinesOne.Text()), (2, Str.Kit_LinesTwo.Text()), (3, Str.Kit_LinesThree.Text())];
            var most = Math.Clamp(mostLines, 2, KitSizing.MaxLines);
            yield return WidgetMenuLines.Shared(SharedSettings.ListLines, menu.Choice(
                null,
                Str.Kit_Lines.Text(),
                [.. words.Take(most)],
                KitSizing.ClampLines(config.Lines, most),
                v => config.Lines = v));
        }

        // [S-3590] A list whose style picker holds the density (List, Compact list) has no second line for it.
        if (config is IListDensity { OffersDensity: true, HeldByStyle: false } dense)
        {
            yield return Density(menu, dense);
        }
    }

    /// <summary>
    /// [S-17330] [S-17470] A list's Density, the one shared setting (owner, 2026-12-08: "One row component with two densities: Regular
    /// ... and Compact ... Each list picks a sensible default; user can switch."; and "create a dense version"): Compact, Dense or
    /// Regular, tightest first.
    /// </summary>
    public static SettingsLine Density(WidgetMenuLines menu, IListDensity config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        return WidgetMenuLines.Shared(SharedSettings.ListDensity, menu.Choice(
            null,
            Str.Kit_Density.Text(),
            [((int)ItemDensity.Compact, Str.Kit_DensityCompact.Text()), ((int)ItemDensity.Dense, Str.Kit_DensityDense.Text()), ((int)ItemDensity.Regular, Str.Kit_DensityRegular.Text())],
            (int)config.Density,
            v => config.Density = Enum.IsDefined((ItemDensity)v) ? (ItemDensity)v : ItemDensity.Dense));
    }

    /// <summary>[S-7063] One switch per optional field the widget offers ([S-6070]: only fields the current style draws).</summary>
    public static IEnumerable<SettingsLine> Shows(WidgetMenuLines menu, IReadOnlyList<KitShowLine> fields)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(fields);
        return fields.Select(field => menu.Toggle(null, field.Label, field.Get(), field.Set));
    }
}
