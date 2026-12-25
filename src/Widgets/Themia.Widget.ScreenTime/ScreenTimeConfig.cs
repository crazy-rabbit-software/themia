using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Widget.ScreenTime;

namespace Themia.Core.Model;

/// <summary>[S-22650] How the screen time is drawn. Stored by name.</summary>
[JsonConverter(typeof(StyleJsonConverter<ScreenTimeStyle>))]
public enum ScreenTimeStyle
{
    /// <summary>The last seven days as bars.</summary>
    Days = 0,

    /// <summary>The day on a thick bar, coloured from what is usual on.</summary>
    Bar = 1,

    /// <summary>The same as a gauge.</summary>
    Gauge = 2,

    /// <summary>The seven days with a line at what is usual.</summary>
    Usual = 3,

    /// <summary>The last thirty days as bars.</summary>
    Month = 4,

    /// <summary>The seven days, each split by app.</summary>
    Apps = 5,
}

/// <summary>
/// [S-11500] [S-22650] The screen-time widget: its style and its title bar.
/// Like every screen-time config it holds no usage and no hidden apps: the history and the preferences every screen-time widget
/// shares live in their own file on this machine ([S-459], [S-3322]), so copying a widget or exporting a layout never carries what
/// the user did with their day. Every property is stored; copy each in <see cref="Clone"/>.
/// </summary>
public sealed class ScreenTimeConfig : WidgetConfig, IStyled, IHeaded
{
    private static readonly IReadOnlyList<StyleOption> TimeStyles =
    [
        StyleOption.Of(ScreenTimeStyle.Days, ScreenTimeStr.ScreenTime_StyleDays.Local(), 0xE9D2),
        StyleOption.Of(ScreenTimeStyle.Bar, ScreenTimeStr.ScreenTime_StyleBar.Local(), 0xE9D9),
        BaseStyles.Gauge(ScreenTimeStyle.Gauge),
        StyleOption.Of(ScreenTimeStyle.Usual, ScreenTimeStr.ScreenTime_StyleUsual.Local(), 0xE9D2),
        StyleOption.Of(ScreenTimeStyle.Month, ScreenTimeStr.ScreenTime_StyleMonth.Local(), 0xE787),
        StyleOption.Of(ScreenTimeStyle.Apps, ScreenTimeStr.ScreenTime_StyleApps.Local(), 0xE71D),
    ];

    /// <summary>[S-22651] What its title bar remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-22650] How it is drawn; what it says is the same in all of them.</summary>
    public ScreenTimeStyle Style { get; set; }

    IReadOnlyList<StyleOption> IStyled.Styles => TimeStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ScreenTimeStyle)value;
    }

    public override WidgetConfig Clone() => new ScreenTimeConfig
    {
        Head = Head.Clone(),
        Style = Style,
    };

    public override IReadOnlyList<string> Repair() => [.. RollUps.Repair(this, "screen time")];
}
