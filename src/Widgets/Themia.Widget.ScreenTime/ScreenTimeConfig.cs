using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Model;

/// <summary>
/// [S-11500] [S-21150] The screen-time widget: its period and its title bar. It has one design, so it stores no style ([S-21151]).
/// Like every screen-time config it holds no usage and no hidden apps: the history and the preferences every screen-time widget
/// shares live in their own file on this machine ([S-459], [S-3322]), so copying a widget or exporting a layout never carries what
/// the user did with their day. Every property is stored; copy each in <see cref="Clone"/>.
/// </summary>
public sealed class ScreenTimeConfig : WidgetConfig, IScreenTimePeriod, IHeaded
{
    /// <summary>[S-21145] What its title bar remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-3321] Day (a new one's), Week or Month; a day's bars are its week's.</summary>
    public ScreenTimePeriod Period { get; set; } = ScreenTimePeriod.Day;

    public override WidgetConfig Clone() => new ScreenTimeConfig
    {
        Head = Head.Clone(),
        Period = Period,
    };

    public override IReadOnlyList<string> Repair() => [.. RollUps.Repair(this, "screen time")];
}
