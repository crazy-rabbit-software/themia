using System.Text.Json.Serialization;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-4840] Recent files: the list is Windows' own Recent Items. [S-20011] It lists them all and its card decides how many
/// are seen; [S-11200] whether each has its folder under its name is the user's (its density).
/// </summary>
public sealed class RecentFilesConfig : WidgetConfig, IKitLocalConfig, ICardRows, IListLayout, IListDensity
{
    /// <summary>[S-20011] The files a new card stands, the dense lists' five (WR-19); its size alone decides how many are seen (root [S-19929]).</summary>
    public const int NaturalItems = 5;

    int ICardRows.NaturalItems => NaturalItems;

    /// <summary>[S-11200] [S-17330] The files' density: Regular (the icon at 28, the name over its folder) or Compact (one line).</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Dense;

    /// <summary>[S-17330] The lines follow the density: no Lines line, none shared.</summary>
    int IKitRows.Lines
    {
        get => ItemDensities.Lines(Density);
        set => Density = ItemDensities.WithLines(Density, value);
    }

    bool IKitRows.OffersLines => false;

    /// <summary>[S-11200] The rows as drawn, in their density.</summary>
    [JsonIgnore]
    public KitRowsChoice RowsShown => KitRowsChoice.Of(NaturalItems, Density);

    /// <summary>[S-11200] The icon, the folder and the time always: the folder under the name in Regular, after it in Compact.</summary>
    [JsonIgnore]
    public KitShow Shows => KitShow.Lead | KitShow.Subtitle | KitShow.When;

    /// <summary>[S-4843] Keeps "2h" honest; the list itself redraws from the folder watch.</summary>
    [JsonIgnore]
    public TimeSpan TickInterval => TimeSpan.FromMinutes(1);

    public override IReadOnlyList<string> Repair() => ListLayouts.Repair(this, "recent files");

    public override WidgetConfig Clone() => new RecentFilesConfig { Density = Density };
}
