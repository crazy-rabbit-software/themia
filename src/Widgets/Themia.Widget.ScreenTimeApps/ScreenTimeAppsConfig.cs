using System.Text.Json.Serialization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-7400] [S-3350] The screen-time apps widget: its period, how dense its items are and its title bar; its card decides how many are
/// seen and what each says ([S-21162]). Like every screen-time config it holds no usage and no hidden apps: the history and the preferences every
/// screen-time widget shares live in their own file on this machine ([S-459], [S-3322]). Every property is stored; copy each
/// in <see cref="Clone"/>.
/// </summary>
public sealed class ScreenTimeAppsConfig : WidgetConfig, IScreenTimePeriod, IKitRows, IListLayout, IHeaded
{
    /// <summary>[S-21162] The Compact items a new card stands; its size alone decides how many are seen (root [S-19929]).</summary>
    public const int NaturalItems = 10;

    /// <summary>[S-20414] The apps whose icons the rolled-up title bar shows.</summary>
    public const int OverviewItems = 5;

    int IKitRows.Rows => NaturalItems;

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-3321] Day, Week (a new one's) or Month.</summary>
    public ScreenTimePeriod Period { get; set; } = ScreenTimePeriod.Week;

    /// <summary>[S-21163] Compact (a new one's) or Regular; the list has no Dense, a stored one is drawn Compact.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Compact;

    /// <summary>[S-3350] What an item says follows the card's width: no lines to choose.</summary>
    [JsonIgnore]
    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public int Lines
    {
        get => 1;
        set
        {
            // ignore: an item's height is its density's; the page offers no lines.
        }
    }

    public override WidgetConfig Clone() => new ScreenTimeAppsConfig
    {
        Head = Head.Clone(),
        Period = Period,
        Density = Density,
    };

    public override IReadOnlyList<string> Repair()
    {
        var known = Enum.IsDefined(Density);
        Density = known ? Density : ItemDensity.Compact;
        return [.. known ? (string[])[] : ["screen-time apps: unknown density, drawn Compact"], .. RollUps.Repair(this, "screen-time apps")];
    }
}
