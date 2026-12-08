using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Widget.ScreenTime;

namespace Themia.Core.Model;

/// <summary>
/// [S-17410] The screen-time widget's styles ([S-6000]): its faces, each what was a kind of its own (owner, 2026-12-08: "By
/// subject, shape as style"). The first is the default; an unknown stored name is repaired to it ([S-6004]). The chart's
/// two styles keep their stored names (<c>bars</c>, <c>calendar</c>), so a folded chart keeps its look.
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<ScreenTimeStyle>))]
public enum ScreenTimeStyle
{
    /// <summary>[S-11500] The period's total and the line under it.</summary>
    Reading = 0,

    /// <summary>[S-3350] The apps of the period, busiest first, with their time.</summary>
    Apps = 1,

    /// <summary>[S-3330] One bar per day, stacked by app.</summary>
    Bars = 2,

    /// <summary>[S-3330] [S-456] A calendar of the window's days, shaded by use.</summary>
    Calendar = 3,

    /// <summary>[S-3340] Each app's share of the period, as a ring with the total in its hole.</summary>
    Donut = 4,
}

/// <summary>
/// [S-11500] [S-3330] [S-3340] [S-3350] [S-17410] The screen-time widget: its face (<see cref="Style"/>), the period and what
/// the apps' list draws. Like every screen-time config it holds no usage, hidden apps or limits: the history and the
/// preferences every screen-time widget shares live in their own file on this machine ([S-459], [S-3322]), so copying a
/// widget or exporting a layout never carries what the user did with their day. Every property is stored; copy each in
/// <see cref="Clone"/>.
/// </summary>
public sealed class ScreenTimeConfig : WidgetConfig, IStyled, IShownSettings<ScreenTimeSetting>, IScreenTimePeriod, IKitLocalConfig, IKitRows, IOffersShared, IDrawsItems
{
    /// <summary>[S-11510] A new list's rows.</summary>
    public const int DefaultRows = 5;

    private static readonly StyleOption[] Faces =
    [
        StyleOption.Of(ScreenTimeStyle.Reading, ScreenTimeStr.Styles_ScreenTime_Reading.Local(), 0xE917),
        StyleOption.Of(ScreenTimeStyle.Apps, ScreenTimeStr.Styles_ScreenTime_Apps.Local(), 0xEC92),
        StyleOption.Of(ScreenTimeStyle.Bars, ScreenTimeStr.Styles_ScreenTimeChart_Bars.Local(), 0xE9D2),
        StyleOption.Of(ScreenTimeStyle.Calendar, ScreenTimeStr.Styles_ScreenTimeChart_Calendar.Local(), 0xE787),
        StyleOption.Of(ScreenTimeStyle.Donut, ScreenTimeStr.Styles_ScreenTime_Donut.Local(), 0xEB05),
    ];

    /// <summary>[S-17410] The face: the total, the apps, the chart's bars or calendar, the ring.</summary>
    public ScreenTimeStyle Style { get; set; } = ScreenTimeStyle.Reading;

    IReadOnlyList<StyleOption> IStyled.Styles => Faces;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ScreenTimeStyle)value;
    }

    /// <summary>[S-3321] Day, Week (a new one's) or Month; the chart's a week or a month ([S-3330]: a Day is drawn as a Week).</summary>
    public ScreenTimePeriod Period { get; set; } = ScreenTimePeriod.Week;

    /// <summary>[S-11510] The rows the apps' list shows (1..20): the busiest apps, the last one Other when apps are left over.</summary>
    public int Rows { get; set; } = DefaultRows;

    /// <summary>[S-11510] One line an app's row, or two: the second the share and a window's average, as far as they are on.</summary>
    public int Lines { get; set; } = 1;

    /// <summary>[S-453] In a window, each app's average per day on its second line (the apps' list).</summary>
    public bool ShowAverage { get; set; } = true;

    /// <summary>[S-453] Each app's share of the shown total on its second line (the apps' list).</summary>
    public bool ShowPercent { get; set; }

    /// <summary>[S-17410] The chart's look the style draws (Bars for any other style).</summary>
    [JsonIgnore]
    public ScreenTimeChartStyle Chart => Style == ScreenTimeStyle.Calendar ? ScreenTimeChartStyle.Calendar : ScreenTimeChartStyle.Bars;

    /// <summary>[S-17410] Whether the style draws the apps' list: its rows, lines and figures are only that face's.</summary>
    [JsonIgnore]
    public bool DrawsApps => Style == ScreenTimeStyle.Apps;

    /// <summary>
    /// [S-6074] [S-17410] What the face reads the shared preferences against: the list marks each app against its own limit,
    /// never the day's total against the daily one, and an average per day exists over a window (a week or a month), not
    /// over one day; every other face sums the period against the daily limit.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<ScreenTimeSetting> ShownSettings => !DrawsApps
        ? [ScreenTimeSetting.DailyLimit]
        : Period == ScreenTimePeriod.Day ? [ScreenTimeSetting.AppLimits] : [ScreenTimeSetting.AppLimits, ScreenTimeSetting.Average];

    /// <summary>[S-11510] A second line only where a row has figures to hold.</summary>
    bool IKitRows.OffersLines => DrawsApps && HasFigures;

    /// <summary>[S-11510] Whether a row has anything for a second line: the share when shown, the average over a window when shown.</summary>
    [JsonIgnore]
    public bool HasFigures => ShowPercent || (ScreenTimeRules.ClampPeriod(Period) != ScreenTimePeriod.Day && ShowAverage);

    /// <summary>[S-11510] The rows as drawn: a second line only where a row has figures for it.</summary>
    [JsonIgnore]
    public KitRowsChoice RowsShown => new(KitSizing.ClampRows(Rows), HasFigures ? KitSizing.ClampLines(Lines) : 1);

    /// <summary>[S-3350] The icon and the time always; the figures on the second line where a row has one.</summary>
    [JsonIgnore]
    public KitShow Shows => KitShow.Lead | KitShow.Subtitle | KitShow.When;

    /// <summary>[S-17691] [S-17410] The list's rows and lines are the apps' face's alone; the period is every face's.</summary>
    public bool Offers(string key) => key is not ("listRows" or "listLines") || DrawsApps;

    /// <summary>[S-6573] Only the apps' list paints items (its rows); the other faces draw none.</summary>
    bool IDrawsItems.DrawsItems => DrawsApps;

    public override WidgetConfig Clone() => new ScreenTimeConfig
    {
        Style = Style,
        Period = Period,
        Rows = Rows,
        Lines = Lines,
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

        if (Lines != KitSizing.ClampLines(Lines))
        {
            repairs.Add($"screen-time lines {Lines} are out of range; clamped to {KitSizing.ClampLines(Lines)}");
            Lines = KitSizing.ClampLines(Lines);
        }

        return repairs;
    }
}
