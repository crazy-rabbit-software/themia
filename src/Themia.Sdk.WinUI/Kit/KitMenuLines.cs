using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-7063] The standard lines of a kit widget on its page ([S-3719]), built only from
/// the menu's vocabulary (<see cref="WidgetMenuLines"/>): how many items; the accounts it reads are <see cref="AccountMenuLines"/>'; its
/// optional fields are its parts' cards ([S-19003], <c>PartLines</c>). No refresh line ([S-3780]: the cadence is the app's). A free input is the
/// menu's own ask ([S-3721]) or list ([S-3729]), checked by the widget's validator as it is typed.
/// </summary>
public static class KitMenuLines
{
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
    /// [S-2440] How many lines each row of a list has, where they are the user's (<see cref="IKitRows.OffersLines"/>): one or two.
    /// There is no line for how many rows it shows (WR-124, [S-20070]): its card's size is that.
    /// </summary>
    public static SettingsLine Lines(WidgetMenuLines menu, IKitRows config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        return WidgetMenuLines.Shared(SharedSettings.ListLines, menu.Choice(
            Glyphs.ListLayout,
            Str.Kit_Lines.Text(),
            [(1, Str.Kit_LinesOne.Text()), (2, Str.Kit_LinesTwo.Text())],
            KitSizing.ClampLines(config.Lines),
            v => config.Lines = v));
    }

    /// <summary>
    /// [S-17330] [S-17470] A list's Density, the one shared setting (owner, 2026-12-08: "One row component with two densities: Regular
    /// ... and Compact ... Each list picks a sensible default; user can switch."; and "create a dense version"): Compact, Dense or
    /// Regular, tightest first, the ones the kind offers ([S-21607]).
    /// </summary>
    public static SettingsLine Density(WidgetMenuLines menu, IListDensity config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        return WidgetMenuLines.Shared(SharedSettings.ListDensity, menu.Choice(
            Glyphs.Density,
            Str.Kit_Density.Text(),
            [.. ItemDensities.All.Where(config.Densities.Contains).Select(d => ((int)d, Word(d)))],
            (int)config.Drawn(),
            v => config.Density = Enum.IsDefined((ItemDensity)v) ? (ItemDensity)v : ItemDensity.Dense));
    }

    private static string Word(ItemDensity density) => (density switch
    {
        ItemDensity.Compact => Str.Kit_DensityCompact,
        ItemDensity.Dense => Str.Kit_DensityDense,
        _ => Str.Kit_DensityRegular,
    }).Text();
}
