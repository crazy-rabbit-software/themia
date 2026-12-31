using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Tests;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-2139] [S-20495] [S-20496] The design's row dividers: one rule, in every list of rows the registry has.</summary>
public sealed class RowDividersTests
{
    private static ItemLay Lay(ItemStyle style, WidgetGround ground = WidgetGround.Card, double width = 300, int first = 0, bool titles = false)
        => ItemLayout.Lay(style, 20, width, 240, ground, ItemShape.Device, new ItemCells(CellWidth: 110, CellHeight: 100), new ItemGrid(), first, titles);

    private static int[] Divided(ItemLay lay, WidgetGround ground = WidgetGround.Card)
        => [.. lay.Boxes.Where(b => RowDividers.Over(b, lay, ground)).Select(b => b.Index)];

    [Theory]
    [InlineData(ItemStyle.List)]
    [InlineData(ItemStyle.DenseList)]
    [InlineData(ItemStyle.ColumnList)]
    [InlineData(ItemStyle.Table)]
    public void S20495_every_shown_row_but_the_first_is_divided_wherever_the_list_is_scrolled(ItemStyle style)
    {
        foreach (var first in new[] { 0, 2 })
        {
            var lay = Lay(style, first: first, titles: style == ItemStyle.Table);
            Assert.Equal(first, lay.First);
            Assert.True(lay.Boxes.Count > 1);
            Assert.Equal(lay.Boxes.Skip(1).Select(b => b.Index), Divided(lay));
        }
    }

    [Fact]
    public void S20495_what_is_no_row_or_stands_apart_or_beside_another_has_none()
    {
        Assert.Empty(Divided(Lay(ItemStyle.Grid)));
        Assert.False(RowDividers.Between(ItemStyle.RowList, WidgetGround.Card));
        foreach (var style in new[] { ItemStyle.List, ItemStyle.DenseList, ItemStyle.ColumnList })
        {
            Assert.Empty(Divided(Lay(style, WidgetGround.Transparent), WidgetGround.Transparent));
        }

        // A table's rows touch on either ground.
        Assert.NotEmpty(Divided(Lay(ItemStyle.Table, WidgetGround.Transparent), WidgetGround.Transparent));

        // List items side by side in a wide, low card.
        var across = Lay(ItemStyle.List) with { Across = true };
        Assert.Empty(Divided(across));
    }

    [Fact]
    public void S20495_a_divider_runs_from_the_inset_or_the_text_to_the_inset()
    {
        Assert.Null(RowDividers.Ends(RowDivider.None, 40));
        Assert.Equal((FamilySpace.Inset, FamilySpace.Inset), RowDividers.Ends(RowDivider.Hairline, 40));
        Assert.Equal((40, FamilySpace.Inset), RowDividers.Ends(RowDivider.Inset, 40));
        Assert.Equal(FamilySpace.Inset, RowDividers.TextStart(0));
        Assert.Equal(FamilySpace.Inset + 36 + FamilySpace.GlyphGap, RowDividers.TextStart(36));
    }

    /// <summary>Every kind of the registry that lists rows, in each of its styles.</summary>
    private static IEnumerable<(WidgetDescriptor Kind, WidgetInstance Widget)> RowLists()
        => from kind in ModuleCatalog.Widgets
           from style in WidgetStyles.For(kind.Id).Select(s => (int?)s.Value).DefaultIfEmpty(null)
           let widget = Styled(kind, style)
           where RowDividers.Lists(widget.Config, apart: false)
           select (kind, widget);

    private static WidgetInstance Styled(WidgetDescriptor kind, int? style)
    {
        var widget = WidgetInstance.Create(kind.Id, new FracRect(0, 0, 0.1, 0.1));
        if (style is { } held)
        {
            WidgetStyles.Set(widget.Config, held);
        }

        return widget;
    }

    [Fact]
    public void S20495_every_list_kind_of_the_registry_draws_its_rows_with_what_draws_the_divider()
    {
        // The drawers of rows: each asks the one rule. An ItemView of a view's own has to say which row follows another.
        string[] drawers = ["new ItemList(", "new ItemKit(", "new KitBinding(", "new KitList(", "KitList New", "ItemList New", "new ScreenTimeItemRow(", ": RuledRow"];
        var lists = RowLists().ToList();
        Assert.True(lists.Select(l => l.Kind.Id).Distinct().Count() >= 15, string.Join(", ", lists.Select(l => l.Kind.Id).Distinct()));
        foreach (var (kind, widget) in lists)
        {
            if (widget.Config is IItemList items)
            {
                Assert.True(Divided(Lay(items.Arrangement)).Length > 0, $"{kind.Id} {items.Arrangement}: no divider");
            }

            var project = widget.Config.GetType().Assembly.GetName().Name!;
            var folder = Path.Combine(RepoFiles.Root, "src", "Widgets", project);
            var sources = Directory.EnumerateFiles(folder, "*.cs", SearchOption.TopDirectoryOnly).Select(File.ReadAllText).ToList();
            Assert.True(
                sources.Exists(s => drawers.Any(d => s.Contains(d, StringComparison.Ordinal)) || (s.Contains("new ItemView(", StringComparison.Ordinal) && s.Contains("Divided = ", StringComparison.Ordinal))),
                $"{kind.Id}: its rows are drawn by nothing that draws the design's divider");
        }
    }

    [Fact]
    public void S20495_a_divider_is_drawn_in_one_place()
    {
        var readers = Directory.EnumerateFiles(Path.Combine(RepoFiles.Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => File.ReadAllText(f).Contains("FamilyLook.Rows,", StringComparison.Ordinal))
            .Select(Path.GetFileName);
        Assert.Equal(["RowRule.cs"], readers);
        foreach (var drawer in new[] { "Items/ItemView.cs", "Kit/Family/RowBlock.cs" })
        {
            Assert.Contains("RowRule.Draw(this,", File.ReadAllText(Path.Combine(RepoFiles.Root, "src", "Themia.Sdk.WinUI", drawer)), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void S20496_under_a_transparent_look_row_dividers_is_offered_only_while_a_list_draws_rows_that_touch()
    {
        static bool Rows(FillChoice appWide, params WidgetInstance[] widgets)
        {
            var view = ViewState.Create("v");
            view.AddRange(widgets);
            var state = new AppState { Views = [view] };
            state.Design.Background = appWide;
            return new AppearanceReach(state, dark: true).Rows;
        }

        static WidgetInstance One(string kind, ItemStyle? style = null, FillChoice? own = null)
        {
            var widget = Styled(ModuleCatalog.Widgets.Single(k => k.Id.Value == kind), (int?)style);
            widget.Background = own ?? FillChoice.Default();
            return widget;
        }

        Assert.True(Rows(FillChoice.Default()));
        Assert.False(Rows(FillChoice.Transparent()));
        Assert.False(Rows(FillChoice.Transparent(), One("clock"), One("fence"), One("drives", ItemStyle.List), One("drives", ItemStyle.Grid)));
        Assert.True(Rows(FillChoice.Transparent(), One("drives", ItemStyle.Table)));
        Assert.True(Rows(FillChoice.Transparent(), One("drives", ItemStyle.List, FillChoice.Of("#204060", 1))));
        Assert.True(Rows(FillChoice.Transparent(), One("tasks")));
    }
}
