using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.ScreenTime;

namespace Themia.Core.Model;

/// <summary>
/// [S-17410] The screen-time widget's styles ([S-6000]): its faces, the item base or the one chart (WR-25, WR-30). The first
/// is the default; an unknown stored name is repaired to it ([S-6004]). The app list is a widget of its own
/// (<c>screenTimeApps</c>, WR-85).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<ScreenTimeStyle>))]
public enum ScreenTimeStyle
{
    /// <summary>[S-11500] The period's total as one row item.</summary>
    Reading = 0,

    /// <summary>[S-3330] One column per day of the window, on the one chart.</summary>
    Bars = 1,
}

/// <summary>
/// [S-11500] [S-3330] [S-17410] The screen-time widget: its face (<see cref="Style"/>) and the period. Like every screen-time
/// config it holds no usage and no hidden apps: the history and the preferences every screen-time widget shares live in their
/// own file on this machine ([S-459], [S-3322]), so copying a widget or exporting a layout never carries what the user did
/// with their day. Every property is stored; copy each in <see cref="Clone"/>.
/// </summary>
public sealed class ScreenTimeConfig : WidgetConfig, IStyled, IScreenTimePeriod, IDrawsItems
{
    private static readonly StyleOption[] Faces =
    [
        StyleOption.Of(ScreenTimeStyle.Reading, ScreenTimeStr.Styles_ScreenTime_Reading.Local(), 0xE917),
        StyleOption.Of(ScreenTimeStyle.Bars, ScreenTimeStr.Styles_ScreenTimeChart_Bars.Local(), 0xE9D2),
    ];

    /// <summary>[S-17410] The face: the total, the days' bars.</summary>
    public ScreenTimeStyle Style { get; set; } = ScreenTimeStyle.Reading;

    IReadOnlyList<StyleOption> IStyled.Styles => Faces;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ScreenTimeStyle)value;
    }

    /// <summary>[S-3321] Day, Week (a new one's) or Month; the bars' a week or a month ([S-3330]: a Day is drawn as a Week).</summary>
    public ScreenTimePeriod Period { get; set; } = ScreenTimePeriod.Week;

    /// <summary>[S-6573] The total is one item of its own face, the bars a chart: no list of items.</summary>
    bool IDrawsItems.DrawsItems => false;

    public override WidgetConfig Clone() => new ScreenTimeConfig
    {
        Style = Style,
        Period = Period,
    };
}
