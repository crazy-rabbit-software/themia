using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Widget.ScreenTime;

namespace Themia.Core.Model;

/// <summary>
/// [S-17410] The screen-time widget's styles ([S-6000]): its faces, each one item base or the one chart (WR-25, WR-30, owner
/// 2026-12-11: "the whole screentime related widgets should be cleaned up with the rules i already gave you for earlier widgets
/// as well"). The first is the default; an unknown stored name (the retired <c>calendar</c> and <c>donut</c>) is repaired to
/// it ([S-6004]).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<ScreenTimeStyle>))]
public enum ScreenTimeStyle
{
    /// <summary>[S-11500] The period's total as one row item.</summary>
    Reading = 0,

    /// <summary>[S-3350] The apps of the period, busiest first, as row items.</summary>
    Apps = 1,

    /// <summary>[S-3330] One column per day of the window, on the one chart.</summary>
    Bars = 2,
}

/// <summary>
/// [S-11500] [S-3330] [S-3350] [S-17410] The screen-time widget: its face (<see cref="Style"/>), the period and what the
/// apps' items say. Like every screen-time config it holds no usage and no hidden apps: the history and the preferences every
/// screen-time widget shares live in their own file on this machine ([S-459], [S-3322]), so copying a widget or exporting a
/// layout never carries what the user did with their day. Every property is stored; copy each in <see cref="Clone"/>.
/// </summary>
public sealed class ScreenTimeConfig : WidgetConfig, IStyled, IScreenTimePeriod, IKitRows, IOffersShared, IDrawsItems
{
    /// <summary>[S-11510] A new list's rows.</summary>
    public const int DefaultRows = 5;

    private static readonly StyleOption[] Faces =
    [
        StyleOption.Of(ScreenTimeStyle.Reading, ScreenTimeStr.Styles_ScreenTime_Reading.Local(), 0xE917),
        StyleOption.Of(ScreenTimeStyle.Apps, ScreenTimeStr.Styles_ScreenTime_Apps.Local(), 0xEC92),
        StyleOption.Of(ScreenTimeStyle.Bars, ScreenTimeStr.Styles_ScreenTimeChart_Bars.Local(), 0xE9D2),
    ];

    /// <summary>[S-17410] The face: the total, the apps, the days' bars.</summary>
    public ScreenTimeStyle Style { get; set; } = ScreenTimeStyle.Reading;

    IReadOnlyList<StyleOption> IStyled.Styles => Faces;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ScreenTimeStyle)value;
    }

    /// <summary>[S-3321] Day, Week (a new one's) or Month; the bars' a week or a month ([S-3330]: a Day is drawn as a Week).</summary>
    public ScreenTimePeriod Period { get; set; } = ScreenTimePeriod.Week;

    /// <summary>[S-11510] The items a new apps' card stands (1..20, its natural height): the busiest apps, the last one Other when apps are left over.</summary>
    public int Rows { get; set; } = DefaultRows;

    /// <summary>[S-453] In a window, each app's average per day under its name (the apps' items).</summary>
    public bool ShowAverage { get; set; } = true;

    /// <summary>[S-453] Each app's share of the shown total under its name (the apps' items).</summary>
    public bool ShowPercent { get; set; }

    /// <summary>[S-17410] Whether the style draws the apps' items: their rows and figures are only that face's.</summary>
    [JsonIgnore]
    public bool DrawsApps => Style == ScreenTimeStyle.Apps;

    /// <summary>[S-3350] An app's item has one face on the row base: no lines to choose.</summary>
    [JsonIgnore]
    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public int Lines
    {
        get => 1;
        set
        {
            // ignore: an app's item is the row item; the page offers no lines.
        }
    }

    /// <summary>
    /// [S-17691] [S-17410] [S-3356] What the face draws: the list's rows and its two figures are the apps' face's alone, the
    /// daily average only over a window (a day's average is its time); the period is every face's.
    /// </summary>
    public bool Offers(string key) => key switch
    {
        "listRows" or ScreenTimeKeys.Percent => DrawsApps,
        ScreenTimeKeys.Average => DrawsApps && ScreenTimeRules.ClampPeriod(Period) != ScreenTimePeriod.Day,
        "listLines" => false,
        _ => true,
    };

    /// <summary>[S-6573] Only the apps' list paints items (its rows); the total is one item of its own face, the bars a chart.</summary>
    bool IDrawsItems.DrawsItems => DrawsApps;

    public override WidgetConfig Clone() => new ScreenTimeConfig
    {
        Style = Style,
        Period = Period,
        Rows = Rows,
        ShowAverage = ShowAverage,
        ShowPercent = ShowPercent,
    };

    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        if (Rows != KitSizing.ClampRows(Rows))
        {
            repairs.Add($"screen-time rows {Rows} are out of range; clamped to {KitSizing.ClampRows(Rows)}");
            Rows = KitSizing.ClampRows(Rows);
        }

        return repairs;
    }
}

/// <summary>[S-3356] The keys the apps' figures are offered by (<see cref="ScreenTimeConfig.Offers"/>).</summary>
public static class ScreenTimeKeys
{
    /// <summary>Each app's average per day.</summary>
    public const string Average = "showAverage";

    /// <summary>Each app's share of the shown total.</summary>
    public const string Percent = "showPercent";
}
