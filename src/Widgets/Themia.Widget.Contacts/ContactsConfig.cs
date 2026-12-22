using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Contacts;

namespace Themia.Core.Model;

/// <summary>
/// [S-580] [S-16972] What both contacts widgets share: which accounts they read (empty: every contacts account), their setup
/// rule and the item base's parts ([S-16950]). Data comes from Themia's own accounts.
/// </summary>
public abstract class ContactsBaseConfig : WidgetConfig, ISetupRule, IInterests, IChoosesAccounts, IItemParts
{
    /// <summary>[S-1862] What its Set up row says it waits for.</summary>
    string? ISetupRule.SetupSentence => ContactsStr.Contacts_Setup_Sentence.Text();

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests) => interests.Of<ContactsInterest>().Add(new ContactsInterest([.. AccountIds]));

    /// <summary>[S-6906] It waits for setup while this holds.</summary>
    public bool NeedsSetup(FeatureSet signedIn) => !signedIn.Has(HostFeatures.Contacts);

    /// <summary>[S-15785] It says so in its own state's line over its items kept empty, as the calendar does: no card line over it.</summary>
    bool ISetupRule.SetsUpInPlace => true;

    /// <summary>The accounts to show; empty means every contacts account.</summary>
    [JsonConverter(typeof(LenientIdListConverter))]
    public List<string> AccountIds { get; set; } = [];

    /// <summary>[S-11752] The contacts accounts it reads, under the shape every account widget shares.</summary>
    FeatureId IChoosesAccounts.AccountFeature => HostFeatures.Contacts;

    IReadOnlyList<string> IChoosesAccounts.ChosenAccounts
    {
        get => AccountIds;
        set => AccountIds = [.. value];
    }

    /// <summary>[S-16946] The parts left out: the number (it is on the menu) by default.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [ItemPart.End];

    /// <summary>[S-16950] The parts' order: a table's columns.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-563] The shared keys brought back inside their range; a note each.</summary>
    protected List<string> RepairShared(string kind)
    {
        var repairs = new List<string>();
        var ids = (AccountIds ?? []).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToList();
        if (AccountIds is null || ids.Count != AccountIds.Count)
        {
            repairs.Add($"{kind} widget had blank or repeated account ids");
        }

        AccountIds = ids;
        repairs.AddRange(Themia.Sdk.Parts.PartRules.Repair<ItemPart, ItemParts>(this, kind));
        PartOrder = ItemOrder.Repaired(PartOrder, kind, repairs);
        return repairs;
    }

    /// <summary>The shared keys copied onto <paramref name="copy"/>.</summary>
    protected T CopySharedTo<T>(T copy)
        where T : ContactsBaseConfig
    {
        copy.AccountIds = [.. AccountIds];
        copy.HiddenParts = [.. HiddenParts];
        copy.PartOrder = [.. PartOrder];
        return copy;
    }
}

/// <summary>
/// [S-580] [S-16972] The Contacts list on the item base: which accounts, how many people, the head's title ([S-18830]), the
/// kind of list ([S-19910]: List, Grid, Table) and what an item of that kind looks like (a list's density, a grid's item style
/// and icon size, a table's columns), the gap, rows and parts.
/// </summary>
public sealed class ContactsConfig : ContactsBaseConfig, IItemList, IStyled, IListDensity
{
    /// <summary>[S-18649] Its tiles carry no reading (WR-51): a phone number is a text at the end.</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => null;

    /// <summary>[S-11406] A new contacts list's rows.</summary>
    public const int DefaultRows = 5;

    /// <summary>[S-11406] How many people a new card stands; more scroll inside them.</summary>
    public int Rows { get; set; } = DefaultRows;

    /// <summary>[S-18830] The head's title as the user renamed it; empty: the kind's own word (root [S-18802]).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>[S-583] How many people to list: at least five, in steps of five, no upper bound.</summary>
    public int Count { get; set; } = 20;

    /// <summary>
    /// [S-19910] The kind of list (owner, 2026-12-22, WR-117: "first you should select what kind of list: e.g. List, Grid,
    /// Table"): the Style picker's three, List first. How compact a List is is <see cref="Density"/>, never a style of its own.
    /// </summary>
    public ItemStyle Style { get; set; } = ItemStyle.List;

    /// <summary>
    /// [S-19911] A List's density, its own line under the style (WR-114: "how compact a style is should be its own menu under
    /// the style if applicable"): Dense on a new list, as the Dense list was its first style.
    /// </summary>
    public ItemDensity Density { get; set; } = ItemDensity.Dense;

    /// <summary>[S-19912] A Grid's item style, the desktop's icon layouts (WR-117: "the item style, like Icon only"): the name below the icon on a new one.</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-19913] A Grid's icon size, the desktop's choice (WR-116: "including the size selector"): Medium on a new one.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    /// <summary>[S-16673] The grid blocks between two people.</summary>
    public int Gap { get; set; }

    /// <summary>[S-16952] A table's column titles.</summary>
    public bool ColumnTitles { get; set; } = true;

    [JsonIgnore]
    public int EffectiveCount => Math.Max(5, Count);

    /// <summary>[S-19910] The kinds of list the Style picker offers, the default first.</summary>
    internal static IReadOnlyList<StyleOption> Kinds { get; } = ItemStyles.Of(ItemStyle.List, ItemStyle.Grid, ItemStyle.Table);

    /// <summary>[S-19911] The item base's arrangement drawn: a List's is its density's (Regular the List, Dense, Compact), a Grid and a Table their own.</summary>
    [JsonIgnore]
    ItemStyle IItemList.Arrangement => Style == ItemStyle.List ? ItemDensities.Style(Density) : Style;

    /// <summary>[S-19911] The density is a List's alone: a Grid has its icon size, a Table its one row.</summary>
    bool IListDensity.OffersDensity => Style == ItemStyle.List;

    /// <summary>[S-19912] [S-19913] The cells its items stand in: a Grid's the desktop's icon cell at its size and item style, else the base's own.</summary>
    [JsonIgnore]
    internal ItemCells Cells => Style == ItemStyle.Grid ? ItemCells.Icons(IconSize, IconLayout) : ItemCells.Base;

    /// <summary>
    /// [S-19915] Whether the people stand apart as cards of their own (the gap on, in a kind that takes it): the head over
    /// them then runs edge to edge (WR-118, root [S-19904]).
    /// </summary>
    [JsonIgnore]
    internal bool HeadApart => Gap > 0 && ItemLayout.TakesGap(Style);

    IReadOnlyList<StyleOption> IStyled.Styles => Kinds;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ItemStyle)value;
    }

    /// <summary>[S-16972] One face a person: no lines to choose.</summary>
    [JsonIgnore]
    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public int Lines
    {
        get => 1;
        set
        {
            // ignore: an item has its one face; the menu offers no lines.
        }
    }

    /// <summary>[S-563] Bring every value back inside its range.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = RepairShared("contacts");
        if (Count != EffectiveCount)
        {
            repairs.Add($"contacts widget count {Count} was below five");
            Count = EffectiveCount;
        }

        // [S-19911]..[S-19913] A density, item style or icon size this build does not know is the new list's.
        if (!Enum.IsDefined(Density))
        {
            repairs.Add($"contacts widget density {(int)Density} is not a density");
            Density = ItemDensity.Dense;
        }

        if (!Enum.IsDefined(IconLayout))
        {
            repairs.Add($"contacts widget item style {(int)IconLayout} is not an item style");
            IconLayout = DesktopIconLayout.Below;
        }

        if (!Enum.IsDefined(IconSize))
        {
            repairs.Add($"contacts widget icon size {(int)IconSize} is not an icon size");
            IconSize = DesktopIconSize.Medium;
        }

        repairs.AddRange(ItemOrder.Repair(this, "contacts"));
        var title = Themia.Sdk.Bases.Head.HeadLayout.CleanTitle(Title, string.Empty);
        if (title != Title)
        {
            repairs.Add("contacts widget title was not a kept title");
            Title = title;
        }
        return repairs;
    }

    public override WidgetConfig Clone()
    {
        var copy = CopySharedTo(new ContactsConfig());
        copy.Rows = Rows;
        copy.Title = Title;
        copy.Count = Count;
        copy.Style = Style;
        copy.Density = Density;
        copy.IconLayout = IconLayout;
        copy.IconSize = IconSize;
        copy.Gap = Gap;
        copy.ColumnTitles = ColumnTitles;
        return copy;
    }
}

/// <summary>
/// [S-16973] The Contact widget: one person the user picked (owner, 2026-11-23: "contact should get a single too"), on the item
/// base's face. Empty: none picked yet (the face says so).
/// </summary>
public sealed class ContactConfig : ContactsBaseConfig, Themia.Sdk.Bases.IItemBase
{
    /// <summary>[S-18649] Its tiles carry no reading (WR-51): a phone number is a text at the end.</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => null;

    /// <summary>[S-18645] The item base its item is drawn in.</summary>
    public Themia.Sdk.Bases.ItemBase Base { get; set; }

    /// <summary>[S-16973] The person's id in their address book; empty for none.</summary>
    public string Person { get; set; } = string.Empty;

    public override IReadOnlyList<string> Repair() => RepairShared("contact");

    public override WidgetConfig Clone()
    {
        var copy = CopySharedTo(new ContactConfig());
        copy.Person = Person;
        copy.Base = Base;
        return copy;
    }
}
