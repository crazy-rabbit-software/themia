using Themia.Core.Desktop;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-10900] [S-13000] What one fence remembers: its title, the desktop items it holds (by their keys, in its order:
/// <see cref="IHoldsDesktopItems"/>, which the host's desktop rules read and rewrite), whether it is rolled up (its box
/// stays the open one in every layout, [S-19610]), its standing sort, its rules for new items, how its title bar rolls it up, and its layout: the kind of list ([S-19957]), a List's density, its own item style and size
/// ([S-19950]). Every property is
/// stored; <see cref="Clone"/> copies each.
/// </summary>
public sealed class FenceConfig : WidgetConfig, IHoldsDesktopItems, IOnEveryView, IStyled, IListLayout, IListIcons, IListDensity
{
    /// <summary>[S-19957] The kinds of list a fence is set to, a new one's first: a Grid of icon cells, a List of rows, a Horizontal list.</summary>
    private static readonly IReadOnlyList<StyleOption> Kinds = ItemStyles.Of(ItemStyle.Grid, ItemStyle.List, ItemStyle.RowList);

    /// <summary>The longest title kept.</summary>
    public const int MaxName = Themia.Sdk.Bases.Head.HeadLayout.MaxTitle;

    /// <inheritdoc />
    public string Name { get; set; } = string.Empty;

    string IHoldsDesktopItems.Title => Themia.Sdk.Bases.Head.HeadLayout.Title(Name, FenceStr.Fence_Label.Text());

    string IHoldsDesktopItems.Takes => Source == FenceSource.Held ? string.Empty : FenceFilter.Brief(Rules, FenceFilter.MostHinted);

    /// <inheritdoc />
    public List<string> Items { get; set; } = [];

    /// <inheritdoc />
    public FenceRuleSet Rules { get; set; } = new();

    /// <summary>
    /// [S-20160] [S-20290] What its title bar remembers: where it stands, whether it is rolled up. [S-20161] A new
    /// fence does not roll up, as every widget (WR-190).
    /// </summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-24837] Its title is its own setting's.</summary>
    bool IHeaded.HasTitleLine => true;

    /// <inheritdoc />
    public int Scroll { get; set; }

    /// <inheritdoc />
    public DesktopSortBy? Sort { get; set; }

    /// <inheritdoc />
    public FenceSource Source { get; set; } = FenceSource.Held;

    /// <inheritdoc />
    public FenceQuery Query { get; set; } = new();

    /// <summary>[S-25075] Whether it stands on every view, its icons with it; a new one on the view it was made on.</summary>
    public bool EveryView { get; set; }

    /// <inheritdoc />
    public string? EveryViewId { get; set; }

    /// <inheritdoc />
    public string? TabId { get; set; }

    /// <inheritdoc />
    public string? TabColour { get; set; }

    /// <summary>[S-25050] The frame's other tabs (<see cref="IHoldsDesktopItems.Tabs"/>).</summary>
    public List<FenceConfig> Tabs { get; set; } = [];

    /// <inheritdoc />
    public int TabAt { get; set; }

    IReadOnlyList<IHoldsDesktopItems> IHoldsDesktopItems.Tabs => Tabs;

    void IHoldsDesktopItems.SetTabs(IReadOnlyList<IHoldsDesktopItems> others, int at) => (Tabs, TabAt) = ([.. others.Cast<FenceConfig>()], at);

    /// <summary>[S-20389] Whether the standing sort is offered: not for a search's files, which come newest first.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool OffersSort => Source != FenceSource.Search;

    /// <summary>[S-19957] The kind of list its items stand in (owner, 2026-12-22, WR-123: "fences should also get this structure."): the Grid on a new fence and one stored without it.</summary>
    public ItemStyle Style { get; set; } = ItemStyle.Grid;

    /// <summary>[S-19957] A List's density: Compact on a new one, as a folder's list.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Compact;

    IReadOnlyList<StyleOption> IStyled.Styles => Kinds;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ItemStyle)value;
    }

    ItemStyle? IListLayout.ListKind => Style;

    bool IListDensity.OffersDensity => Style == ItemStyle.List;

    /// <summary>[S-19950] How its items are drawn: the fence's own choice (owner, 2026-12-22, WR-123), never the desktop's; a new fence's the name under the icon.</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-19950] The size its items are drawn at: the fence's own choice, never the desktop's; a new fence's Medium.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    public override WidgetConfig Clone() => new FenceConfig
    {
        Name = Name,
        Items = [.. Items],
        Rules = Rules.Clone(),
        Head = Head.Clone(),
        Scroll = Scroll,
        Sort = Sort,
        Source = Source,
        Query = Query.Clone(),
        EveryView = EveryView,
        EveryViewId = EveryViewId,
        TabId = TabId,
        TabColour = TabColour,
        Tabs = [.. Tabs.Select(tab => (FenceConfig)tab.Clone())],
        TabAt = TabAt,
        Style = Style,
        Density = Density,
        IconLayout = IconLayout,
        IconSize = IconSize,
    };

    /// <summary>
    /// [S-13002] A hand-edited file made whole: a null list or rule set is empty, the title loses its control characters and
    /// is cut at <see cref="MaxName"/>. The items' keys and the rest are the host's load rules (<c>DesktopFences.Repair</c>).
    /// </summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        if (Items is null)
        {
            Items = [];
            repairs.Add("a fence's items were null; it holds none");
        }

        if (Rules is null)
        {
            Rules = new FenceRuleSet();
            repairs.Add("a fence's rules were null; it has none");
        }

        if (Query is null)
        {
            Query = new FenceQuery();
            repairs.Add("a fence's query was null; it has the default one");
        }

        if (Head is null)
        {
            Head = new HeadConfig();
            repairs.Add("a fence's title bar was null; it has a new one's");
        }

        if (Tabs is null || Tabs.Contains(null!))
        {
            Tabs = [.. (Tabs ?? []).OfType<FenceConfig>()];
            repairs.Add("a fence had null for tabs; dropped");
        }

        if (TabColour is not null && !HexColor.TryParse(TabColour, out _, out _, out _))
        {
            TabColour = null;
            repairs.Add("a fence's tab had a colour that is none; dropped");
        }

        repairs.AddRange(Tabs.SelectMany(tab => tab.Repair()));
        if (!Enum.IsDefined(Source))
        {
            Source = FenceSource.Held;
            repairs.Add("a fence had an unknown source; it holds what is put in");
        }

        // [S-19928] [S-19950] Its layout: a density, item style or size that is none is a new fence's.
        repairs.AddRange(ListLayouts.Repair(this, "fence", ItemDensity.Compact));

        repairs.AddRange(FenceSearch.Repair(Query));

        var name = CleanName(Name);
        if (!string.Equals(name, Name, StringComparison.Ordinal))
        {
            Name = name;
            repairs.Add("a fence's title was trimmed");
        }

        return repairs;
    }

    /// <summary>[S-10910] [S-18802] A title as it is kept: the head's rule (no control character, trimmed, at most <see cref="MaxName"/> characters).</summary>
    public static string CleanName(string? typed) => Themia.Sdk.Bases.Head.HeadLayout.CleanTitle(typed, string.Empty);
}
