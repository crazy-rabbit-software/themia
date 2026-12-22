using System.Text.Json.Serialization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-4400] [S-16970] Windows' notification list on the item base: how they are drawn (every item list's layout,
/// <see cref="IItemListLayout"/>) and whether they stand together by app. It lists every one; its card decides how many are seen ([S-19929]).
/// </summary>
public sealed class NotificationsConfig : WidgetConfig, IKitLocalConfig, IItemListLayout, IHeaded
{
    /// <summary>[S-18649] Its tiles carry no reading (WR-51): a notification's time is a text at the end.</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => null;

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-16970] The notifications together by app, the app with the newest first (off: newest first).</summary>
    public bool ByApp { get; set; }

    /// <summary>[S-19995] The kind of list (WR-117): List on a new one. How compact a List is is <see cref="Density"/>, never a style of its own.</summary>
    public ItemStyle Style { get; set; } = ItemStyle.List;

    /// <summary>[S-19996] A List's density, its own line under the kind (WR-114): Dense on a new list.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Dense;

    /// <summary>[S-19925] Every item list's item style; no kind here stands icon cells, so nothing offers or draws it.</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-19925] Every item list's item size, as <see cref="IconLayout"/>.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    /// <summary>[S-19995] List, Grid and Table: a notification is text, and a Horizontal list stands icons with a name.</summary>
    IReadOnlyList<StyleOption> IItemListLayout.Kinds => KindsOffered;

    private static readonly IReadOnlyList<StyleOption> KindsOffered = ItemStyles.Of(ItemStyle.List, ItemStyle.Grid, ItemStyle.Table);

    /// <summary>[S-19995] Its Grid keeps the item base's tile: its words, no icon cell.</summary>
    bool IListIcons.OffersIcons => false;

    /// <summary>[S-16952] A table's column titles.</summary>
    public bool ColumnTitles { get; set; } = true;

    /// <summary>[S-16946] The parts left out: the app's name (its icon says it) by default.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [ItemPart.Note];

    /// <summary>[S-16950] The parts' order: a table's columns.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-11404] The icon, the body and when it came are the item's.</summary>
    [JsonIgnore]
    public KitShow Shows => KitShow.Lead | KitShow.Subtitle | KitShow.When;

    public override IReadOnlyList<string> Repair() => ListLayouts.Repair(this, "notifications");

    public override WidgetConfig Clone() => new NotificationsConfig
    {
        ByApp = ByApp,
        Style = Style,
        Density = Density,
        IconLayout = IconLayout,
        IconSize = IconSize,
        ColumnTitles = ColumnTitles,
        HiddenParts = [.. HiddenParts],
        PartOrder = [.. PartOrder],
        Head = Head.Clone(),
    };
}
