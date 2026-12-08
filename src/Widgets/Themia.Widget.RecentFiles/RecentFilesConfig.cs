using System.Text.Json.Serialization;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-4840] Recent files: the list is Windows' own Recent Items. [S-11200] How many files it shows and
/// whether each has its folder under its name are the user's (the kit's rows, [S-2440]); its height follows.
/// </summary>
public sealed class RecentFilesConfig : WidgetConfig, IKitLocalConfig, IKitRows, IListDensity
{
    /// <summary>[S-11200] How many files the list shows; more scroll.</summary>
    public int Rows { get; set; } = KitSizing.DefaultRows;

    /// <summary>[S-11200] [S-17330] The files' density: Regular (the icon at 28, the name over its folder) or Compact (one line).</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Regular;

    /// <summary>[S-17330] The lines follow the density: no Lines line, none shared.</summary>
    int IKitRows.Lines
    {
        get => Density == ItemDensity.Regular ? 2 : 1;
        set => Density = value >= 2 ? ItemDensity.Regular : ItemDensity.Compact;
    }

    bool IKitRows.OffersLines => false;

    /// <summary>[S-11200] The rows as drawn, held to their ranges, in their density.</summary>
    [JsonIgnore]
    public KitRowsChoice RowsShown => KitRowsChoice.Of(Rows, Density);

    /// <summary>[S-11200] The icon, the folder and the time always: the folder under the name in Regular, after it in Compact.</summary>
    [JsonIgnore]
    public KitShow Shows => KitShow.Lead | KitShow.Subtitle | KitShow.When;

    /// <summary>[S-4843] Keeps "2h" honest; the list itself redraws from the folder watch.</summary>
    [JsonIgnore]
    public TimeSpan TickInterval => TimeSpan.FromMinutes(1);

    public override IReadOnlyList<string> Repair()
    {
        if (Rows == KitSizing.ClampRows(Rows) && Enum.IsDefined(Density))
        {
            return [];
        }

        (Rows, Density) = (KitSizing.ClampRows(Rows), Enum.IsDefined(Density) ? Density : ItemDensity.Regular);
        return ["a Recent files widget's rows or density were out of range"];
    }

    public override WidgetConfig Clone() => new RecentFilesConfig { Rows = Rows, Density = Density };
}
