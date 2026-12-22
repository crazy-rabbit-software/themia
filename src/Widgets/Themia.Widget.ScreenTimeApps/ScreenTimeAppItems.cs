using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Parts;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-3350] [S-11510] The app list's items on the row base (WR-25, WR-30): an app's icon leading it, its name, under it its
/// figures (its share of the total, Share of total; over a window its average per day, Daily average; as far as they are on),
/// its time over the period as its value; Other the same with the apps left over. Pure.
/// </summary>
public static class ScreenTimeAppItems
{
    /// <summary>[S-3350] Whether an app's item has its figures line: either figure on and offered.</summary>
    public static bool HasFigures(ScreenTimeAppsConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return PartRules.Shows(config, ScreenTimeAppsPart.Percent) || PartRules.Shows(config, ScreenTimeAppsPart.Average);
    }

    /// <summary>[S-20414] The apps the rolled-up head shows the icons of: as many as a new card lists, busiest first, none without time.</summary>
    public static IReadOnlyList<ScreenTimeApp> Overview(IReadOnlyList<ScreenTimeApp> apps)
    {
        ArgumentNullException.ThrowIfNull(apps);
        return [.. apps.Where(a => a.Seconds > 0).Take(ScreenTimeAppsConfig.NaturalItems)];
    }

    /// <summary>[S-3350] The item's parts: the lead, the name over its figures where it has them, the time.</summary>
    public static ItemShape Shape(ScreenTimeAppsConfig config)
        => new(Lead: true, Subtitle: HasFigures(config), End: true, Bar: false, Note: false, Reading: true);

    /// <summary>
    /// [S-11510] [S-14810] The list's card: <see cref="ScreenTimeAppsConfig.NaturalItems"/> row items at its natural, one at its least,
    /// twenty at its most (<see cref="ItemLayout.Sizing(ItemStyle, int, ItemShape, ItemCells?, bool, WidgetGround)"/>), the day's line
    /// over them on a day period (<paramref name="over"/>).
    /// </summary>
    public static WidgetSizing Sizing(ScreenTimeAppsConfig config, double over)
    {
        ArgumentNullException.ThrowIfNull(config);
        var list = ItemLayout.Sizing(ItemStyle.List, ScreenTimeAppsConfig.NaturalItems, Shape(config));
        SizeDip Taller(SizeDip size) => new(size.Width, size.Height + over);
        return list with { Min = Taller(list.Min), Natural = Taller(list.Natural), Max = Taller(list.Max) };
    }

    /// <summary>
    /// [S-11510] [S-14810] How many items a card <paramref name="height"/> tall holds whole on <paramref name="grid"/> (each one
    /// fixed size; at least one, [S-20013] and no most: the card's height alone says); before it is measured (NaN) a new card's.
    /// </summary>
    public static int Held(double height, ScreenTimeAppsConfig config, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (!double.IsFinite(height))
        {
            return ScreenTimeAppsConfig.NaturalItems;
        }

        var each = ItemBases.Size(ItemBase.Row, Shape(config), grid).Height;
        return Math.Max(1, (int)Math.Floor((height + 0.5) / each));
    }

    /// <summary>
    /// [S-3350] [S-453] An app's item: its key the id, its icon its lead (Other: the apps' glyph), its name, its figures under it
    /// as far as they are on (the share; a window's average per day), its time as its value; the tooltip says it all.
    /// </summary>
    public static Item Item(ScreenTimeSegment segment, ScreenTimeData data, ScreenTimeAppsConfig config)
    {
        ArgumentNullException.ThrowIfNull(segment);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(config);
        List<string> figures = [];
        if (PartRules.Shows(config, ScreenTimeAppsPart.Percent))
        {
            figures.Add(ScreenTimeLook.Percent(segment.Seconds, data.Total));
        }

        if (data.Window && PartRules.Shows(config, ScreenTimeAppsPart.Average))
        {
            figures.Add(Str.Screentime_PerDay.Format(("value", ScreenTimeRules.FormatDuration(ScreenTimeRules.DailyAverage(segment.Seconds, data.Days)))));
        }

        var line = string.Join(" · ", figures);
        var time = ScreenTimeRules.FormatDuration(segment.Seconds);
        return new Item(
            segment.Key,
            segment.Name,
            new ItemLead(segment.IsOther ? Glyphs.Apps : Glyphs.Program, Key: segment.IsOther ? null : segment.Path),
            line,
            ItemEnd.Reading(time, string.Empty),
            Tooltip: line.Length == 0 ? $"{segment.Name} — {time}" : $"{segment.Name} — {time} · {line}");
    }

    /// <summary>[S-3350] An app's menu: Hide it (never Other: hiding has no undo); a render (<paramref name="preview"/>) hides nothing.</summary>
    public static IReadOnlyList<ItemMenuEntry> Menu(Item item, bool preview, Func<IScreenTimeSource?> source)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(source);
        return item.Id == ScreenTimeRules.OtherKey || preview
            ? []
            : [new ItemMenuEntry(Glyphs.Hidden, Str.Screentime_HideApp.Text(), () => ScreenTimeLook.Hide(source(), item.Id))];
    }
}
