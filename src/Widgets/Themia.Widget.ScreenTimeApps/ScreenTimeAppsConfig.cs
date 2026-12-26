using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>[S-22660] How the apps are drawn. Stored by name.</summary>
[JsonConverter(typeof(StyleJsonConverter<ScreenTimeAppsStyle>))]
public enum ScreenTimeAppsStyle
{
    /// <summary>An app a row: its icon, its bar and its time.</summary>
    Bars = 0,

    /// <summary>The apps' bars upright over their icons.</summary>
    Columns = 1,

    /// <summary>The list: icon, name and time.</summary>
    List = 2,

    /// <summary>One thick bar split by app, the icons under it.</summary>
    Split = 3,

    /// <summary>The gauge split by app.</summary>
    Gauge = 4,

    /// <summary>An area an app.</summary>
    Areas = 5,
}

/// <summary>
/// [S-7400] [S-3350] The screen-time apps widget: its period, its style and its title bar.
/// Like every screen-time config it holds no usage and no hidden apps: the history and the preferences every
/// screen-time widget shares live in their own file on this machine ([S-459], [S-3322]). Every property is stored; copy each
/// in <see cref="Clone"/>.
/// </summary>
public sealed class ScreenTimeAppsConfig : WidgetConfig, IScreenTimePeriod, IStyled, IHeaded, IDrawsItems
{
    /// <summary>[S-24287] The list's rows alone are items at rest; the graphs' apps only light.</summary>
    bool IDrawsItems.DrawsItems => Style == ScreenTimeAppsStyle.List;

    private static readonly IReadOnlyList<StyleOption> AppStyles =
    [
        StyleOption.Of(ScreenTimeAppsStyle.Bars, ScreenTimeAppsStr.ScreenTimeApps_StyleBars.Local(), 0xE8FD),
        StyleOption.Of(ScreenTimeAppsStyle.Columns, ScreenTimeAppsStr.ScreenTimeApps_StyleColumns.Local(), 0xE9D2),
        StyleOption.Of(ScreenTimeAppsStyle.List, Str.Items_Style_List.Local(), 0xEA37),
        StyleOption.Of(ScreenTimeAppsStyle.Split, ScreenTimeAppsStr.ScreenTimeApps_StyleSplit.Local(), 0xE9D9),
        StyleOption.Of(ScreenTimeAppsStyle.Gauge, ScreenTimeAppsStr.ScreenTimeApps_StyleGauge.Local(), 0xEC4A),
        StyleOption.Of(ScreenTimeAppsStyle.Areas, ScreenTimeAppsStr.ScreenTimeApps_StyleAreas.Local(), 0xF0E2),
    ];

    /// <summary>[S-20414] The apps whose icons the list's rolled-up title bar shows.</summary>
    public const int OverviewItems = 5;

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-3321] Day, Week (a new one's) or Month.</summary>
    public ScreenTimePeriod Period { get; set; } = ScreenTimePeriod.Week;

    /// <summary>[S-22660] How it is drawn.</summary>
    public ScreenTimeAppsStyle Style { get; set; }

    IReadOnlyList<StyleOption> IStyled.Styles => AppStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ScreenTimeAppsStyle)value;
    }

    public override WidgetConfig Clone() => new ScreenTimeAppsConfig
    {
        Head = Head.Clone(),
        Period = Period,
        Style = Style,
    };

    public override IReadOnlyList<string> Repair() => [.. RollUps.Repair(this, "screen-time apps")];
}
