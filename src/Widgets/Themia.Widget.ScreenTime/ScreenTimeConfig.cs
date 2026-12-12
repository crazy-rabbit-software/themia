using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.ScreenTime;

namespace Themia.Core.Model;

/// <summary>
/// [S-17410] How the screen-time reading is shown ([S-6000]; owner, 2026-12-12, WR-85: "the style right now gives what it shows,
/// but it should say how it shows it"): the looks of a one-reading system widget, as CPU's. The first is the default; an
/// unknown stored name (the retired <c>reading</c>, <c>apps</c> and <c>bars</c>) is repaired to it, loudly ([S-6004]). No
//// gauge: the total has no goal to stand against. No graph behind: a day is a column, and the item graph's slots put the first
/// and last half past the card's edges; the one chart under the item keeps every day whole.
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<ScreenTimeStyle>))]
public enum ScreenTimeStyle
{
    /// <summary>[S-11500] The period's total as one row item.</summary>
    Number = 0,

    /// <summary>[S-17410] The item with the window's days under it on the one chart, to the card's foot.</summary>
    GraphBelow = 1,
}

/// <summary>
/// [S-11500] [S-17410] The screen-time reading: how it is shown (<see cref="Style"/>) and the period. Like every screen-time
/// config it holds no usage and no hidden apps: the history and the preferences every screen-time widget shares live in their
/// own file on this machine ([S-459], [S-3322]), so copying a widget or exporting a layout never carries what the user did
/// with their day. Its apps are a widget of their own (<c>screenTimeApps</c>, WR-85). Every property is stored; copy each in
/// <see cref="Clone"/>.
/// </summary>
public sealed class ScreenTimeConfig : WidgetConfig, IStyled, IScreenTimePeriod
{
    /// <summary>[S-17410] CPU's looks and their words (<c>styles</c> area), so the forty languages read them already.</summary>
    private static readonly StyleOption[] Looks =
    [
        StyleOption.Of(ScreenTimeStyle.Number, Str.Styles_Reading_Value.Local(), 0xE8EF),
        StyleOption.Of(ScreenTimeStyle.GraphBelow, Str.Styles_Reading_GraphBelow.Local(), 0xE9D9),
    ];

    /// <summary>[S-17410] How the total is shown: the number alone, or with the window's days under it.</summary>
    public ScreenTimeStyle Style { get; set; } = ScreenTimeStyle.Number;

    IReadOnlyList<StyleOption> IStyled.Styles => Looks;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ScreenTimeStyle)value;
    }

    /// <summary>[S-3321] Day, Week (a new one's) or Month; the graph's days a week or a month ([S-3330]: a Day's are the week's).</summary>
    public ScreenTimePeriod Period { get; set; } = ScreenTimePeriod.Week;

    public override WidgetConfig Clone() => new ScreenTimeConfig
    {
        Style = Style,
        Period = Period,
    };
}
