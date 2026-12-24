using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>[S-21162] How the shared list stands in the card: its box in the body, its arrangement, and how wide the bar on an item's one line is (0: none).</summary>
/// <param name="Led">Whether an item keeps its picture in a narrow card: only where its longest time stands beside it.</param>
/// <param name="Shares">Whether the time stands at the item's end, the share before it; false in the narrowest card of a long language, whose time is the second line whole.</param>
/// <param name="Whole">Whether that line has the longest time whole; else its hours stand there.</param>
public sealed record ScreenTimeAppsList(DipRect Box, ItemStyle Style, double LineBar, bool Led, bool Shares = true, bool Whole = true);

/// <summary>[S-3350] The apps as items of the shared list, busiest first ([S-21591]..[S-21606]): the kind says what an item says, the list where it stands. Pure.</summary>
public static class ScreenTimeAppsItems
{
    /// <summary>What an item is made of: its icon, its name, its time and its bar.</summary>
    private static readonly ItemShape Rows = new(Lead: true, Subtitle: true, End: true, Bar: true, Note: false, Reading: true) { Flow = ItemFlow.One };

    /// <summary>
    /// [S-21165] What a list of <paramref name="style"/> holds and where it may stand in columns: Regular where each still says the week before
    /// (<see cref="RegularColumn"/>); Compact never, whose wide form says today and the share, which no column of names and times does.
    /// </summary>
    public static ItemShape Shape(ItemStyle style) => style == ItemStyle.List ? Rows with { Flow = ItemFlow.Across, ColumnLeast = RegularColumn } : Rows;

    /// <summary>The least a Regular item is wide with every fact it has.</summary>
    public const double RegularColumn = 500;

    /// <summary>The parts, in the order the wide form's columns stand in.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End];

    /// <summary>[S-21165] The wide form's columns, the one that matters most first.</summary>
    public static IReadOnlyList<ItemField> Fields(ScreenTimeAppsShown shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var most = shown.Longest;

        // A column nobody fills is not there, so it holds no room either.
        string Hold(Func<ScreenTimeAppShown, string?> says, string? widest) => shown.Apps.Any(a => says(a) is not null) ? widest ?? string.Empty : string.Empty;
        return
        [
            new(ItemPart.Title, Title: Str.WidgetsC_ScreenTime_AppWord.Text()),
            new(ItemPart.End, Title: shown.Period, Right: true) { Hold = Hold(a => a.Times[0], most?.Whole) },
            new(ItemPart.Subtitle, 0, shown.BesideTitle, Right: true) { Hold = Hold(a => a.Beside, most?.Beside) },
            new(ItemPart.Subtitle, 1, Str.WidgetsC_ScreenTime_ShareWord.Text(), Right: true) { Hold = Hold(a => a.Share, most?.Share) },
            new(ItemPart.Subtitle, 2, Str.WidgetsC_ScreenTime_WeekBeforeWord.Text(), Right: true) { Hold = Hold(a => a.Before, most?.Whole) },
        ];
    }

    public static IReadOnlyList<Item> Of(ScreenTimeAppsShown shown, ScreenTimeAppsList list)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(list);
        return [.. shown.Apps.Select(app => Of(app, shown.Longest, list))];
    }

    private static Item Of(ScreenTimeAppShown app, ScreenTimeAppsLongest? most, ScreenTimeAppsList list)
    {
        var end = ItemEnd.Length(Strings.Current, TimeSpan.FromSeconds(app.Seconds)) with { Hold = most?.Whole ?? string.Empty };
        var share = new ItemFact(app.Share) { Uncut = true, Hold = most?.Share ?? string.Empty };
        var earlier = app.Before is { } before ? new ItemFact(Before(app.Share, before)) { Uncut = true, Hold = most is null ? string.Empty : Before(most.Share, most.Whole) } : null;
        return new Item(
            app.Key,
            app.Name,
            new ItemLead(Glyphs.Program, Key: app.Path),
            End: list.Shares ? end : null,
            Bar: new ItemBar(app.Part),
            Tooltip: $"{app.Name}\n{app.Times[0]}")
        {
            Lines = new ItemLines
            {
                Lead = ItemLeadKind.Picture,
                KeepsLead = list.Led,
                LineBar = list.LineBar,
                Second = new ItemLine(list.Shares ? share : new ItemFact(list.Whole ? app.Times[0] : app.Times[^1], ColourRole.TextPrimary) with { Uncut = true }),
                Third = new ItemLine(
                    earlier is null ? [share] : [earlier, share],
                    app.BesideWords is { } words ? new ItemFact(words) { Uncut = true, Hold = most?.BesideWords ?? string.Empty } : null),
            },
            Cells = [Cell(app.Beside), Cell(app.Share), Cell(app.Before)],
        };
    }

    private static string Before(string share, string time) => Str.WidgetsC_ScreenTime_ShareWeekBefore.Format(("share", share), ("value", time));

    private static ItemCell Cell(string? words) => new(words ?? string.Empty, End: true);
}
