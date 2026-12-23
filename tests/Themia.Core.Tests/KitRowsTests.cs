using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-2440] A kit list that states its rows: its size from them, and the same plan at every size in its range.</summary>
public sealed class KitRowsTests
{
    private static readonly KitSpec Checks = new(KitRowLook.Check, KitShow.Subtitle | KitShow.When, () => "Untitled", () => "Empty");

    private static readonly KitSpec Rich = new(KitRowLook.Rich, KitShow.All, () => "Untitled", () => "Empty") { Flow = ItemFlow.Across };

    /// <summary>[S-2440] [S-14500] The rows and the add footer at their optimal (30 and 40 on the default grid): no inset over or under them; every cell from one row up.</summary>
    [Theory]
    [InlineData(6, 1, true, (6 * 30) + 30)]
    [InlineData(6, 2, true, (6 * 40) + 30)]
    [InlineData(1, 1, false, 30)]
    [InlineData(20, 2, false, 20 * 40)]
    public void S2440_the_height_is_the_rows_and_the_add_footer_in_whole_cells(int rows, int lines, bool footer, double height)
    {
        var sizing = KitSizing.Sizing(new KitRowsChoice(rows, lines), footer);

        Assert.Equal(height, sizing.Natural.Height);
        Assert.Empty(sizing.Problems());
    }

    [Fact]
    public void S14500_a_check_list_that_cannot_add_has_its_rows_take_the_add_rows_room()
    {
        // A CalDAV list 200 tall left its add row's place blank at the foot (33.3 under rows stretched to 41.3); its rows
        // take that room too and end on the card's foot. One that can add keeps the add row under its rows.
        var area = new WidgetArea(300, 200 - FamilySpace.Inset);
        var readOnly = KitPlanner.Plan(area, Checks, new KitChoices(KitShow.None) { CanAdd = false, Rows = new KitRowsChoice(6, 1) });
        var adds = KitPlanner.Plan(area, Checks, new KitChoices(KitShow.None) { CanAdd = true, Rows = new KitRowsChoice(6, 1) });

        Assert.Equal((0d, 200d), (readOnly.FootHeight, readOnly.Reach.Room));
        Assert.Equal(200, adds.Reach.Room + adds.FootHeight, 6);
        Assert.True(adds.FootHeight > 0);
    }

    [Fact]
    public void S2440_a_check_list_shows_the_same_at_its_min_and_its_max()
    {
        var choices = new KitChoices(KitShow.Subtitle | KitShow.When) { Count = 30, CanAdd = true, Rows = new KitRowsChoice(6, 2) };
        var sizing = KitSizing.Sizing(choices.Rows, addFooter: true);

        KitPlan At(double w, double h) => KitPlanner.Plan(new WidgetArea(w, h - 36), Checks, choices);
        // [S-20794] Where the add row has room for its words.
        var small = At(Math.Max(sizing.Min.Width, 90), sizing.Natural.Height);
        var large = At(sizing.Max.Width, sizing.Natural.Height);

        Assert.Equal(small with { ColumnWidth = 0 }, large with { ColumnWidth = 0 });
        Assert.Equal(1, large.Columns);
        Assert.Equal(2, large.Lines);
        Assert.True(large.AddRow && large.Subtitle && large.When && large.Headings);
        Assert.False(large.UrgentOnly || large.LongWhen);
    }

    [Fact]
    public void S2440_a_rich_list_with_rows_keeps_one_column_and_every_field_it_has_on_at_any_width()
    {
        var choices = new KitChoices(KitShow.All) { Rows = new KitRowsChoice(4, 2) };
        var narrow = KitPlanner.Plan(new WidgetArea(220, 300), Rich, choices);
        var wide = KitPlanner.Plan(new WidgetArea(800, 300), Rich, choices);

        Assert.Equal(narrow with { ColumnWidth = 0 }, wide with { ColumnWidth = 0 });
        Assert.Equal(1, wide.Columns);
        Assert.True(wide.Lead && wide.When && wide.Subtitle);
        Assert.False(wide.Preview);
    }

    [Fact]
    public void S2440_rows_and_lines_are_held_to_their_ranges()
    {
        Assert.Equal(1, KitSizing.ClampRows(0));
        Assert.Equal(20, KitSizing.ClampRows(99));
        Assert.Equal(2, KitSizing.ClampLines(3));
        Assert.Equal(1, KitSizing.ClampLines(-1));
    }

    [Theory]
    [InlineData(300, 1)]
    [InlineData(599, 1)]
    [InlineData(600, 2)]
    [InlineData(899, 2)]
    [InlineData(900, 3)]
    public void S21600_short_items_stand_in_columns_from_600_sentences_never(double width, int columns)
    {
        var area = new WidgetArea(width, 300);
        var choices = new KitChoices(KitShow.All) { Rows = KitRowsChoice.Of(5, ItemDensity.Compact) };
        Assert.Equal(columns, KitPlanner.Plan(area, Rich, choices).Columns);
        Assert.Equal(1, KitPlanner.Plan(area, Rich with { Flow = ItemFlow.One }, choices).Columns);

        // A list of the family's own rows (no item size) keeps one.
        Assert.Equal(1, KitPlanner.Plan(area, Rich, new KitChoices(KitShow.All) { Rows = new KitRowsChoice(5, 2) }).Columns);
    }

    [Fact]
    public void S11400_a_row_may_have_three_lines_the_preview_its_third()
    {
        var plan = KitPlanner.Plan(new WidgetArea(300, 300), Rich, new KitChoices(KitShow.All) { Rows = new KitRowsChoice(4, 3) });
        Assert.Equal(3, plan.Lines);
        Assert.True(plan.Subtitle && plan.Preview);
        Assert.Equal(4 * 60, KitSizing.Sizing(new KitRowsChoice(4, 3), false).Natural.Height);
        Assert.Equal(3, KitSizing.ClampLines(9, KitSizing.MaxLines));
    }

    [Fact]
    public void S11401_a_table_with_rows_has_its_titles_by_choice_and_its_own_widths()
    {
        var table = new KitSpec(KitRowLook.Table, KitShow.All, () => "Untitled", () => "Empty");
        var choices = new KitChoices(KitShow.All, [KitColumn.Title, KitColumn.When]) { Rows = new KitRowsChoice(5, 1, ColumnTitles: true) };
        Assert.True(KitPlanner.Plan(new WidgetArea(400, 40), table, choices).ColumnHeader);
        Assert.False(KitPlanner.Plan(new WidgetArea(400, 900), table, choices with { Rows = new KitRowsChoice(5, 1) }).ColumnHeader);

        Assert.Equal(new Themia.Sdk.SizeDip(420, 30 + (5 * 30)), KitSizing.Sizing(choices.Rows, false, 420).Natural);
    }

    [Fact]
    public void S11541_a_schedule_with_rows_is_one_column_of_its_lines_at_every_size()
    {
        var schedule = new KitSpec(KitRowLook.Schedule, KitShow.None, () => "Untitled", () => "Empty");
        foreach (var lines in new[] { 1, 2 })
        {
            var choices = new KitChoices(KitShow.None) { Rows = new KitRowsChoice(6, lines) };
            foreach (var area in new[] { new WidgetArea(260, 100), new WidgetArea(900, 700) })
            {
                var plan = KitPlanner.Plan(area, schedule, choices);
                Assert.Equal((1, lines, lines >= 2), (plan.Columns, plan.Lines, plan.Subtitle));

                // [S-12807] [S-14500] Its rows stand as many as the box holds at their optimal and share it to its foot, a
                // heading with them.
                var reach = ItemSize.Rows(area.Height, lines, area.Grid());
                Assert.Equal(reach.Pitch, plan.RowHeight, 6);
                Assert.True(plan.RowHeight >= area.Grid().Whole(FamilyShape.RowHeight(lines)) - 1e-6);
                // [S-21609] A heading is 30 whatever its rows are.
                Assert.Equal(30, plan.HeadingHeight, 6);
            }
        }

        // A schedule that names no rows of its own is the kit's default rows: one column too ([S-11580]).
        Assert.Equal(1, KitPlanner.Plan(new WidgetArea(900, 700), schedule, KitShow.None).Columns);
    }

    [Theory]
    [InlineData(ItemDensity.Compact, 30)]
    [InlineData(ItemDensity.Dense, 40)]
    [InlineData(ItemDensity.Regular, 60)]
    public void S21609_a_heading_is_30_in_every_item_size_and_the_rows_after_it_touch_it(ItemDensity density, double row)
    {
        var spec = new KitSpec(KitRowLook.Check, KitShow.None, () => "Untitled", () => "Empty");
        var plan = KitPlanner.Plan(new WidgetArea(300, 400), spec, new KitChoices(KitShow.None) { Rows = KitRowsChoice.Of(5, density) });
        var heights = new KitHeights(plan, [true, false, false, true, false]);
        Assert.Equal([30, row, row, 30, row], Enumerable.Range(0, 5).Select(heights.Height));
        Assert.Equal(60 + (2 * row), heights.Start(4), 6);
        Assert.Equal(60 + (3 * row), heights.Total, 6);

        // On a display whose pixels do not fall on them, every edge is on a whole one all the same.
        var raster = plan.With(plan.Reach with { Scale = 1.25 });
        var fine = new KitHeights(raster with { RowHeight = row + 0.3 }, [true, false, false]);
        Assert.All(Enumerable.Range(0, 4), line => Assert.Equal(Math.Round(fine.Start(line) * 1.25), fine.Start(line) * 1.25, 6));
    }

    /// <summary>[S-17332] A list in a density: its rows the item base's row (Regular 60, Compact 30), their lines following it.</summary>
    [Theory]
    [InlineData(ItemDensity.Regular, 60, 2)]
    [InlineData(ItemDensity.Compact, 30, 1)]
    public void S17332_a_density_lays_the_item_rows_at_their_one_height(ItemDensity density, double pitch, int lines)
    {
        var rows = KitRowsChoice.Of(5, density);
        Assert.Equal((5, lines, (ItemDensity?)density), (rows.Rows, rows.Lines, rows.Density));
        Assert.Equal(5 * pitch, KitSizing.Sizing(rows, addFooter: false).Natural.Height);
        Assert.Equal((5 * pitch) + 30, KitSizing.Sizing(rows, addFooter: true).Natural.Height);

        var area = new WidgetArea(300, 400);
        var rich = KitPlanner.Plan(area, Rich, new KitChoices(KitShow.All) { Rows = rows });
        Assert.Equal((pitch, lines, (ItemDensity?)density), (rich.RowHeight, rich.Lines, rich.Density));

        // The subtitle in both: under the title in Regular, on its line in Compact; the preview in Regular alone, on the same
        // second line (after the subtitle, or alone): never a third line, never a third height.
        Assert.True(rich.Subtitle);
        Assert.Equal(density == ItemDensity.Regular, rich.Preview);
        var noSource = KitPlanner.Plan(area, Rich, new KitChoices(KitShow.Preview | KitShow.When) { Rows = rows });
        Assert.Equal(density == ItemDensity.Regular, noSource.Preview);

        var checks = KitPlanner.Plan(area, Checks, new KitChoices(KitShow.Subtitle | KitShow.When) { CanAdd = true, Rows = rows });
        Assert.Equal((pitch, lines, (ItemDensity?)density, 30d), (checks.RowHeight, checks.Lines, checks.Density, checks.FootHeight));
        Assert.True(checks.Subtitle);
    }
}
