using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-11500] [S-11501] The Total face's item on the row base (WR-25, WR-30): the kind's glyph leading it, the day it reads (a
/// day period) or the average per day (a window) as its title, the period's total as its value, a day's two steps as its
/// controls in the row's slot ([S-454], WR-64..71: icon buttons at the right edge). A focused app ([S-11503]) stands in its
/// place: its name, its share under it, its time over the period. Pure.
/// </summary>
public static class ScreenTimeReading
{
    /// <summary>The widest total the value block holds: "888h 59m".</summary>
    public const long WorstSeconds = (888 * 3600) + (59 * 60);

    /// <summary>[S-454] The day's two steps (back, forward) on a day period; a window has none.</summary>
    public static int Steps(ScreenTimePeriod period) => ScreenTimeRules.ClampPeriod(period) == ScreenTimePeriod.Day ? 2 : 0;

    /// <summary>[S-11500] The item's parts: the lead, the title over its subtitle, the value, the day's steps.</summary>
    public static ItemShape Shape(ScreenTimePeriod period)
        => new(Lead: true, Subtitle: true, End: true, Bar: false, Note: false, Reading: true, Controls: Steps(period));

    /// <summary>
    /// [S-11500] Its card: one row item (<see cref="ItemBases.Face"/>), never narrower than its lead, the start of its words,
    /// the widest total and the steps beside it.
    /// </summary>
    public static WidgetSizing Sizing(ScreenTimePeriod period)
    {
        var shape = Shape(period);
        var lines = ItemLayout.WidestLine([Str.Screentime_PerDay.Format(("value", ScreenTimeRules.FormatDuration(WorstSeconds / 7))), "Visual Studio Code"]);
        var end = ItemLayout.ValueWidth(new ReadoutText(ScreenTimeRules.FormatDuration(WorstSeconds)));
        return ItemBases.Face(ItemBase.Row, shape, lines, end + BaseStyles.Beside(ItemControls.Place(ItemBase.Row, shape.Controls), shape.Controls));
    }

    /// <summary>
    /// [S-11501] The total's item: a day's label (<paramref name="dayLabel"/>) or a window's average per day as its title, the
    /// total as its value; nothing recorded (<paramref name="total"/> null) keeps the face (WR-48), "--" disabled, why under it.
    /// </summary>
    public static Item Total(bool window, long? total, int days, string dayLabel, IReadOnlyList<ItemControl> controls)
    {
        ArgumentNullException.ThrowIfNull(controls);
        var lead = new ItemLead(Glyphs.Hours);
        if (total is not { } seconds)
        {
            return new Item("total", window ? Str.Screentime_PerDay.Format(("value", "--")) : dayLabel, lead, Str.WidgetsC_ScreenTime_NotRecording.Text(),
                new ItemEnd(ItemEndKind.Reading, "--", Role: ColourRole.TextDisabled)) { Controls = controls };
        }

        var title = window ? Str.Screentime_PerDay.Format(("value", ScreenTimeRules.FormatDuration(ScreenTimeRules.DailyAverage(seconds, days)))) : dayLabel;
        var subtitle = seconds > 0 ? string.Empty : (window ? Str.WidgetsC_ScreenTime_NoActivityPeriod : Str.Screentime_NoActivity).Text();
        return new Item("total", title, lead, subtitle, ItemEnd.Reading(ScreenTimeRules.FormatDuration(seconds), string.Empty)) { Controls = controls };
    }

    /// <summary>[S-11503] A focused app's item: its name, its share of the total under it, its time over the period.</summary>
    public static Item Focused(ScreenTimeSegment app, long total, IReadOnlyList<ItemControl> controls)
    {
        ArgumentNullException.ThrowIfNull(app);
        return new Item(app.Key, app.Name, new ItemLead(Glyphs.Hours, Key: app.Path), ScreenTimeLook.Percent(app.Seconds, total),
            ItemEnd.Reading(ScreenTimeRules.FormatDuration(app.Seconds), string.Empty)) { Controls = controls };
    }
}
