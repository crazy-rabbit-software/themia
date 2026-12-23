using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-19925]..[S-19929] Every list widget's layout (WR-119..WR-124): the contract, its page's lines, its repair.</summary>
public sealed class ListLayoutTests
{
    private static readonly ItemPart[] Offered = [ItemPart.Lead, ItemPart.Title];

    private int _saves;

    /// <summary>A list on the item base.</summary>
    private sealed class OnTheBase : IItemListLayout
    {
        public ItemStyle Style { get; set; }

        public ItemDensity Density { get; set; } = ItemDensity.Dense;

        public DesktopIconLayout IconLayout { get; set; }

        public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

        public int Gap { get; set; }

        public bool ColumnTitles { get; set; }

        public List<ItemPart> HiddenParts { get; set; } = [];

        public List<ItemPart> PartOrder { get; set; } = [];

        public ReadoutText? TileWidest(Locale locale) => null;
    }

    /// <summary>A widget whose items carry a value.</summary>
    private sealed class OfValues : IListLayout, IListIcons
    {
        public ItemStyle? ListKind { get; set; }

        public DesktopIconLayout IconLayout { get; set; }

        public DesktopIconSize IconSize { get; set; }

        public bool ShowsValue => true;

        public IReadOnlyList<DesktopIconLayout> IconLayouts { get; init; } = [DesktopIconLayout.Below, DesktopIconLayout.Beside];
    }

    /// <summary>A list of the kit's rows: the one kind, a density, its card's rows.</summary>
    private sealed class OfRows : IListLayout, IListDensity, IKitRows
    {
        public ItemDensity Density { get; set; } = ItemDensity.Compact;

        public int Rows => 7;

        int IKitRows.Lines { get; set; }

        bool IKitRows.OffersLines => false;
    }

    /// <summary>A widget with a style enum of its own, one of them no list, its grid's cells its own.</summary>
    private sealed class OfItsOwn : IListLayout, IListIcons
    {
        public ItemStyle? ListKind { get; set; }

        public DesktopIconLayout IconLayout { get; set; }

        public DesktopIconSize IconSize { get; set; }

        public ItemCells BaseCells { get; } = new(AcrossWidth: 60, CellWidth: 80, CellHeight: 100);

        public bool OffersIcons { get; set; }
    }

    private string[] Lines(IListLayout config, IReadOnlyList<ItemPart>? parts = null)
    {
        var menu = new WidgetMenuLines(() => _saves++);
        ListLayoutLines.Add(menu, config, parts);
        Assert.Empty(menu.Lines);
        return [.. menu.StyleLines.Select(l => l.Text)];
    }

    [Fact]
    public void S19927_each_kind_of_list_has_its_own_lines()
    {
        var (density, parts, style, size) = (Str.Kit_Density.Text(), Str.Items_Parts.Text(), Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text());
        var config = new OnTheBase();

        Assert.Equal([density, parts], Lines(config, Offered));
        config.Style = ItemStyle.RowList;
        Assert.Equal([style, size], Lines(config, Offered));
        config.Style = ItemStyle.Grid;
        Assert.Equal([style, size], Lines(config, Offered));
        config.Style = ItemStyle.Table;
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text()], Lines(config, Offered));

        // WR-119: the line's words.
        Assert.Equal("Item size", size);
    }

    [Fact]
    public void S19927_a_line_stands_only_where_the_widget_holds_its_contract()
    {
        // Kit rows: a density, and nothing it cannot be set to.
        Assert.Equal([Str.Kit_Density.Text()], Lines(new OfRows()));

        // Its own cells: no item style or size; its icon cells: both. The kind that is no list: neither.
        var own = new OfItsOwn { ListKind = ItemStyle.Grid };
        Assert.Empty(Lines(own));
        own.OffersIcons = true;
        Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text()], Lines(own));
        own.ListKind = null;
        Assert.Empty(Lines(own));
    }

    [Fact]
    public void S20370_S20371_the_bar_is_offered_where_it_is_drawn_and_only_a_tables_columns_have_an_order()
    {
        ItemPart[] offered = [ItemPart.Lead, ItemPart.Title, ItemPart.Bar];
        SettingsItem[] Rows(OnTheBase config)
        {
            var menu = new WidgetMenuLines(() => _saves++);
            ListLayoutLines.Add(menu, config, offered);
            return [.. menu.StyleLines.SelectMany(l => l.Children ?? []).OfType<SettingsItem>()];
        }

        string[] Names(OnTheBase config) => [.. Rows(config).Select(r => r.Text)];
        var bar = ItemParts.Name(ItemPart.Bar);

        // The order is a table's: a List keeps the kind's own, with nothing to drag.
        var config = new OnTheBase { PartOrder = [ItemPart.Bar] };
        Assert.Equal([.. offered.Select(ItemParts.Name)], Names(config));
        Assert.All(Rows(config), r => Assert.Null(r.Order));

        // The one-line row draws no bar.
        config.Density = ItemDensity.Compact;
        Assert.DoesNotContain(bar, Names(config));

        config.Style = ItemStyle.Table;
        Assert.Equal(bar, Names(config)[0]);
        Assert.All(Rows(config), r => Assert.NotNull(r.Order));
    }

    [Fact]
    public void S20370_a_single_items_thin_row_offers_no_bar()
    {
        Assert.DoesNotContain(ItemPart.Bar, ItemParts.Drawn([ItemPart.Title, ItemPart.Bar], new OneItem { Base = Themia.Sdk.Bases.ItemBase.Thin }));
        Assert.Contains(ItemPart.Bar, ItemParts.Drawn([ItemPart.Title, ItemPart.Bar], new OneItem()));
    }

    /// <summary>A single item on a base.</summary>
    private sealed class OneItem : IItemParts, Themia.Sdk.Bases.IItemBase
    {
        public Themia.Sdk.Bases.ItemBase Base { get; set; }

        public List<ItemPart> HiddenParts { get; set; } = [];

        public List<ItemPart> PartOrder { get; set; } = [];

        public ReadoutText? TileWidest(Locale locale) => null;
    }

    [Fact]
    public void S19925_the_arrangement_and_the_cells_follow_the_kind()
    {
        var config = new OnTheBase { IconSize = DesktopIconSize.Large, IconLayout = DesktopIconLayout.Beside };
        IItemList list = config;
        Assert.Equal((ItemStyle.DenseList, ItemCells.Base), (list.Arrangement, config.Cells()));
        Assert.True(((IListDensity)config).OffersDensity);

        foreach (var kind in new[] { ItemStyle.RowList, ItemStyle.Grid })
        {
            config.Style = kind;
            Assert.Equal((kind, ItemCells.Icons(DesktopIconSize.Large, DesktopIconLayout.Beside)), (list.Arrangement, config.Cells()));
            Assert.False(((IListDensity)config).OffersDensity);
        }

        config.Style = ItemStyle.Table;
        Assert.Equal((ItemStyle.Table, ItemCells.Base), (list.Arrangement, config.Cells()));

        // A kind's own cells stand where it offers no icons.
        var own = new OfItsOwn { ListKind = ItemStyle.Grid };
        Assert.Same(own.BaseCells, own.Cells());
        own.OffersIcons = true;
        Assert.NotNull(own.Cells().Icon);
    }

    [Fact]
    public void S19941_the_icon_cells_show_the_value_of_a_kind_whose_items_carry_one()
    {
        foreach (var kind in new[] { ItemStyle.RowList, ItemStyle.Grid })
        {
            Assert.Equal(ItemCells.Icons(DesktopIconSize.Small, DesktopIconLayout.Beside, value: true), new OfValues { ListKind = kind, IconSize = DesktopIconSize.Small, IconLayout = DesktopIconLayout.Beside }.Cells());
            Assert.False(new OnTheBase { Style = kind }.Cells().Icon!.Value);
        }

        // A kind that draws no icon cells has none.
        Assert.Same(ItemCells.Base, new OfValues { ListKind = ItemStyle.List }.Cells());
    }

    [Fact]
    public void S19928_a_stored_layout_this_build_does_not_know_is_a_new_widgets()
    {
        Assert.Empty(ListLayouts.Repair(new OnTheBase(), "x"));

        var broken = new OnTheBase { Density = (ItemDensity)9, IconLayout = (DesktopIconLayout)9, IconSize = (DesktopIconSize)9, PartOrder = [ItemPart.Title, ItemPart.Title] };
        Assert.Equal(4, ListLayouts.Repair(broken, "x", ItemDensity.Compact).Count);
        Assert.Equal((ItemDensity.Compact, DesktopIconLayout.Below, DesktopIconSize.Medium, 1), (broken.Density, broken.IconLayout, broken.IconSize, broken.PartOrder.Count));
    }

    [Fact]
    public void S22482_a_kind_offers_the_item_styles_that_say_something_and_a_stored_one_it_does_not_is_repaired()
    {
        string[] Options(IListLayout config)
        {
            var menu = new WidgetMenuLines(() => _saves++);
            ListLayoutLines.Add(menu, config);
            return [.. menu.StyleLines.OfType<SettingsChoice>().First(l => l.Text == Str.Items_ItemStyle.Text()).Options.Select(o => o.Text)];
        }

        // All three unless the kind says fewer.
        var (below, beside, alone) = (Str.Items_ItemStyle_Below.Text(), Str.Items_ItemStyle_Beside.Text(), Str.Items_ItemStyle_IconOnly.Text());
        Assert.Equal([below, beside, alone], Options(new OnTheBase { Style = ItemStyle.Grid }));
        Assert.Equal([below, beside], Options(new OfValues { ListKind = ItemStyle.Grid }));

        // One style is no choice: its size alone.
        Assert.Equal([Str.Items_ItemSize.Text()], Lines(new OfValues { ListKind = ItemStyle.Grid, IconLayouts = [DesktopIconLayout.Beside] }));

        // On load: the name below, said once; what is offered stays, and so does the icon alone of a kind that offers it.
        var stored = new OfValues { ListKind = ItemStyle.Grid, IconLayout = DesktopIconLayout.IconOnly };
        Assert.Contains("retired", Assert.Single(ListLayouts.Repair(stored, "drives")), StringComparison.Ordinal);
        Assert.Equal(DesktopIconLayout.Below, stored.IconLayout);
        Assert.Empty(ListLayouts.Repair(stored, "drives"));
        Assert.Empty(ListLayouts.Repair(new OfValues { IconLayout = DesktopIconLayout.Beside }, "drives"));
        Assert.Empty(ListLayouts.Repair(new OnTheBase { IconLayout = DesktopIconLayout.IconOnly }, "contacts"));

        // A kind without the name below: its first, one note for an unknown value too.
        foreach (var gone in new[] { DesktopIconLayout.IconOnly, (DesktopIconLayout)9 })
        {
            var one = new OfValues { IconLayout = gone, IconLayouts = [DesktopIconLayout.Beside] };
            Assert.Single(ListLayouts.Repair(one, "x"));
            Assert.Equal(DesktopIconLayout.Beside, one.IconLayout);
        }
    }

    [Fact]
    public void S20071_every_line_of_a_lists_layout_has_an_icon()
    {
        foreach (var kind in ItemStyles.Kinds)
        {
            var menu = new WidgetMenuLines(() => { });
            ListLayoutLines.Add(menu, new OnTheBase { Style = (ItemStyle)kind.Value }, Offered);
            Assert.NotEmpty(menu.StyleLines);
            Assert.All(menu.StyleLines, l => Assert.False(string.IsNullOrEmpty(l.Glyph), $"{kind.Name}: {l.Text} has no icon"));
        }
    }

    [Fact]
    public void S19929_a_list_whose_card_decides_its_rows_has_no_rows_setting()
    {
        // The rows are the kind's own number, set by nothing: five on the item base unless the kind says otherwise.
        Assert.False(typeof(IKitRows).GetProperty(nameof(IKitRows.Rows))!.CanWrite);
        Assert.Equal((7, 5), (((IKitRows)new OfRows()).Rows, ((IKitRows)new OnTheBase()).Rows));
        Assert.DoesNotContain(SharedSettings.All, s => s.Key == "listRows");
    }

    [Fact]
    public void S19926_a_lists_kinds_are_a_dropdown_picked_as_a_look_is()
    {
        var kind = new WidgetId("contacts");
        var view = ViewState.Create("v");
        view.AddRange([Widget(kind, "a"), Widget(kind, "b"), Widget(new WidgetId("clock"), "c")]);
        var state = new AppState { Views = [view] };
        QuickSetOffer Offer(params string[] ids)
        {
            var selection = new WidgetSelection();
            selection.Replace(view.Id, ids);
            return QuickSet.For(state, selection, view.Id);
        }

        var picks = new List<int>();

        var line = SelectionPage.ListType(Offer("a"), picks.Add)!;
        Assert.Equal("List type", line.Text);
        Assert.Equal(["List", "Horizontal list", "Grid", "Table"], line.Options.Select(o => o.Text));
        Assert.Equal("List", line.Value);
        line.Options[0].Pick();
        Assert.Empty(picks);
        line.Options[2].Pick();
        Assert.Equal([(int)ItemStyle.Grid], picks);

        // Several that differ read Mixed, none held; a pick reaches each.
        Assert.Equal(1, QuickSet.SetStyle(view, ["a"], (int)ItemStyle.Grid));
        var mixed = SelectionPage.ListType(Offer("a", "b"), picks.Add)!;
        Assert.Equal(Str.Groups_Page_Mixed.Text(), mixed.Value);
        Assert.DoesNotContain(mixed.Options, o => o.Holds);

        // A widget that is no list keeps its pictures.
        Assert.False(Offer("c").IsList);
        Assert.Null(SelectionPage.ListType(Offer("c"), picks.Add));
    }

    [Fact]
    public void S19926_a_list_of_one_kind_has_the_layout_tab_and_no_list_type()
    {
        var one = new QuickSetOffer(1, null, "w", new WidgetId("tasks")) { IsList = true };
        Assert.Null(SelectionPage.ListType(one, _ => { }));
        var model = new SelectionModel(SelectionKind.One, one, []);
        Assert.Equal([SelectionSection.Shows, SelectionSection.Style, SelectionSection.Appearance], SelectionPage.Sections(model, ownLines: true));
        Assert.Equal([SelectionSection.Style, SelectionSection.Appearance], SelectionPage.Sections(model, ownLines: false));
    }

    private static WidgetInstance Widget(WidgetId kind, string id)
    {
        var widget = WidgetInstance.Create(kind, new FracRect(0.1, 0.1, 0.2, 0.2));
        widget.Id = id;
        return widget;
    }
}
