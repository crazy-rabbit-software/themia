using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19600] [S-19601] [S-19620] [S-44] [S-1050] The file holds each view's widgets once (id, config, look) and each of its
/// layouts' grid (a screen's or a design's) and boxes (by widget id, whole cells of the grid, in drawing order). A read
/// binds the boxes to the widgets; what does not fit is mended loudly and the view always holds its invariants.
/// </summary>
public sealed class LayoutsFileTests
{
    private const string Clock = """{ "kind": "clock" }""";

    /// <summary>A state document of one view: <paramref name="widgets"/> and <paramref name="layouts"/> as written.</summary>
    private static string Document(string widgets, string? layouts) => $$"""
        { "schemaVersion": {{AppState.CurrentSchemaVersion}}, "views": [ { "id": "v1", "name": "Desk",
          "widgets": [ {{widgets}} ]{{(layouts is null ? string.Empty : $", \"layouts\": [ {layouts} ]")}} } ],
          "activeViewId": "v1", "monitorViews": {} }
        """;

    private static string Widget(string id) => $$"""{ "id": "{{id}}", "config": {{Clock}} }""";

    /// <summary>A box of whole cells; on <see cref="Layout"/>'s grid of 100 x 100 a cell is a hundredth of the screen.</summary>
    private static string Box(string id, int column, int row = 10, int columns = 10, int rows = 10)
        => $$"""{ "id": "{{id}}", "column": {{column}}, "row": {{row}}, "columns": {{columns}}, "rows": {{rows}} }""";

    private static string Layout(params string[] boxes) => On(100, 100, boxes);

    /// <summary>A layout bound to the grid of <paramref name="columns"/> x <paramref name="rows"/> cells.</summary>
    private static string On(int columns, int rows, params string[] boxes)
        => $$"""{ "grid": { "columns": {{columns}}, "rows": {{rows}} }, "boxes": [ {{string.Join(", ", boxes)}} ] }""";

    private static (ViewState View, IReadOnlyList<string> Repairs) Read(string json)
    {
        var result = StateDocument.Parse(json);
        Assert.Equal(ParseRefusal.None, result.Refusal);
        var view = Assert.Single(result.State!.Views);
        Assert.Empty(view.CheckInvariants());
        return (view, result.Repairs);
    }

    private static string Order(ViewLayout layout) => string.Join(",", layout.Widgets.Select(w => w.Id));

    [Fact]
    public void S19600_a_view_with_two_layouts_round_trips_its_widgets_once_and_each_layouts_boxes_and_order()
    {
        var view = ViewState.Create("Desk");
        foreach (var (id, x) in new[] { ("a", 0.1), ("b", 0.3) })
        {
            var widget = WidgetInstance.Create(new WidgetId("clock"), new FracRect(x, 0.1, 0.1, 0.1));
            widget.Id = id;
            view.Add(widget);
        }

        var second = new ViewLayout(view);
        second.Bind(new GridSpace(200, 100));
        second.Place(new WidgetInstance(view.Find("b")!) { Rect = new FracRect(0.5, 0.5, 0.2, 0.2) });
        second.Place(new WidgetInstance(view.Find("a")!) { Rect = new FracRect(0.6, 0.2, 0.2, 0.2) });
        view.AddLayout(second);
        view.Layouts[0].Bind(new GridSpace(100, 50));
        var state = new AppState { Views = [view], ActiveViewId = view.Id };

        var json = JsonSerializer.Serialize(state, StateJson.AppState);
        var stored = JsonNode.Parse(json)!["views"]![0]!;
        Assert.All(stored["widgets"]!.AsArray(), w => Assert.Null(w!["x"]));
        Assert.Equal(2, stored["layouts"]!.AsArray().Count);
        Assert.Equal("""{"id":"a","column":120,"row":20,"columns":40,"rows":20}""", stored["layouts"]![1]!["boxes"]![1]!.ToJsonString());
        Assert.Equal("""{"columns":100,"rows":50}""", stored["layouts"]![0]!["grid"]!.ToJsonString());

        var (back, repairs) = Read(json);
        Assert.Empty(repairs);
        Assert.Equal(json, JsonSerializer.Serialize(new AppState { Views = [back], ActiveViewId = back.Id }, StateJson.AppState));
        Assert.Equal(["a", "b"], back.Widgets.Select(w => w.Id));
        Assert.Equal(("a,b", "b,a"), (Order(back.Layouts[0]), Order(back.Layouts[1])));
        Assert.Equal((new GridSpace(100, 50), new GridSpace(200, 100)), (back.Layouts[0].Grid, back.Layouts[1].Grid));
        Assert.True(back.Layouts[0].Bound && back.Layouts[1].Bound);
        Assert.Equal(new FracRect(0.6, 0.2, 0.2, 0.2), back.Layouts[1].Find("a")!.Rect);
        Assert.Same(back.Find("a"), back.Layouts[1].Find("a")!.Widget);
        Assert.Same(back.Find("a"), back.Layouts[0].Find("a")!.Widget);
    }

    [Fact]
    public void S19600_a_box_naming_no_widget_of_the_view_is_dropped_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), Layout(Box("ghost", 50), Box("a", 10))));

        Assert.Equal("a", Order(view.OnlyLayout()));
        Assert.Contains(repairs, r => r.Contains("dropped the box of 'ghost'", StringComparison.Ordinal));
    }

    [Fact]
    public void S19600_a_widget_twice_in_one_layout_keeps_its_first_box_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), Layout(Box("a", 10), Box("a", 50))));

        Assert.Equal(0.1, view.OnlyLayout().Find("a")!.X, 6);
        Assert.Single(view.OnlyLayout().Widgets);
        Assert.Contains(repairs, r => r.Contains("had widget 'a' twice; the first box is kept", StringComparison.Ordinal));
    }

    [Fact]
    public void S19606_a_widget_a_layout_of_the_file_misses_is_placed_there_by_the_spread_from_another_loudly()
    {
        var (view, repairs) = Read(Document(
            $"{Widget("a")}, {Widget("b")}",
            $"{Layout(Box("a", 10))}, {On(200, 100, Box("b", 120), Box("a", 60))}"));

        Assert.Equal(("a,b", "b,a"), (Order(view.Layouts[0]), Order(view.Layouts[1])));
        // From column 120 of 200 and row 10 of 100: column 60 and row 10 of the first layout's 100 x 100, clear of a,
        // fitted to its sizing on that grid's screen, on its lines.
        var (box, whole) = LayoutGrids.Cells(view.Layouts[0].Find("b")!.Rect, view.Layouts[0].Grid);
        Assert.True(whole);
        Assert.Equal((60, 10), (box.X, box.Y));
        var limits = SizeFit.Limits(view.Layouts[0].Find("b")!, new ScreenMetrics(1000, 1000), 1)!;
        Assert.Equal(limits.Width.Range(0.1), view.Layouts[0].Find("b")!.W, 9);
        Assert.Contains(repairs, r => r.Contains("layout 0 had no box for widget 'b'; it is placed there from layout 1", StringComparison.Ordinal));
        Assert.DoesNotContain(repairs, r => r.Contains("'b' was off-screen", StringComparison.Ordinal));
    }

    [Fact]
    public void S19600_a_widget_no_layout_has_a_box_for_is_laid_at_its_natural_size_clear_of_the_others()
    {
        var (view, repairs) = Read(Document($"{Widget("a")}, {Widget("b")}", On(192, 108, Box("a", 0, 0, 96, 54))));

        var a = view.OnlyLayout().Find("a")!.Rect;
        var b = view.OnlyLayout().Find("b")!.Rect;
        Assert.Equal("a,b", Order(view.OnlyLayout()));
        Assert.True(b.IsFinite && b.W > 0 && b.H > 0);
        Assert.True(DesktopGridFree(b, a));
        var sizing = SizeFit.Of(view.OnlyLayout().Find("b")!);
        var limits = SizeFit.Limits(sizing, new ScreenMetrics(1920, 1080), 1)!;
        // [S-19620] On the layout's own grid's screen (1920 x 1080), on its lines.
        Assert.Equal(LayoutGrids.OnLines(new FracRect(b.X, b.Y, limits.Width.Range(sizing.Natural.Width / 1920), limits.Height.Range(sizing.Natural.Height / 1080)), new GridSpace(192, 108)), b);
        Assert.Contains(repairs, r => r.Contains("had no box for widget 'b'; it is laid at its natural size", StringComparison.Ordinal));
        Assert.DoesNotContain(repairs, r => r.Contains("'b' was off-screen", StringComparison.Ordinal));
    }

    private static bool DesktopGridFree(FracRect rect, FracRect other) => Themia.Core.Desktop.DesktopGrid.Free(rect, [other]);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void S19600_a_view_without_a_layout_gets_one_and_its_widgets_are_laid_loudly(string? layouts)
    {
        var (view, repairs) = Read(Document($"{Widget("a")}, {Widget("b")}", layouts));

        Assert.Equal("a,b", Order(view.OnlyLayout()));
        Assert.True(DesktopGridFree(view.OnlyLayout().Find("a")!.Rect, view.OnlyLayout().Find("b")!.Rect));
        Assert.Contains(repairs, r => r.Contains("view 'v1' had no layout", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, -2)]
    public void S19620_a_box_of_no_cell_is_laid_at_its_natural_size_loudly(int columns, int rows)
    {
        var (view, repairs) = Read(Document(Widget("a"), Layout(Box("a", 10, 10, columns, rows))));

        var box = view.OnlyLayout().Find("a")!.Rect;
        Assert.True(box.W > 0 && box.H > 0);
        Assert.True(LayoutGrids.Cells(box, new GridSpace(100, 100)).Whole);
        Assert.Contains(repairs, r => r.Contains("had a box of no cell for widget 'a'", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(150, 10)]
    [InlineData(-40, 10)]
    [InlineData(10, 500)]
    public void S19620_a_box_out_of_reach_is_brought_back_on_the_lines_loudly(int column, int row)
    {
        var (view, repairs) = Read(Document(Widget("a"), Layout(Box("a", column, row))));

        var box = view.OnlyLayout().Find("a")!.Rect;
        Assert.InRange(box.X, -box.W, 1);
        Assert.InRange(box.Y, -box.H, 1);
        Assert.True(LayoutGrids.Cells(box, new GridSpace(100, 100)).Whole);
        Assert.Contains(repairs, r => r.Contains("widget 'a' was off-screen or below the size floor", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 108)]
    [InlineData(192, -5)]
    [InlineData(100000, 108)]
    public void S19620_a_grid_of_no_or_of_an_absurd_size_is_a_design_loudly(int columns, int rows)
    {
        var (view, repairs) = Read(Document(Widget("a"), On(columns, rows, Box("a", 10))));

        Assert.False(view.OnlyLayout().Bound);
        Assert.Equal(ViewLayout.DesignGrid, view.OnlyLayout().Grid);
        Assert.True(LayoutGrids.Cells(view.OnlyLayout().Find("a")!.Rect, ViewLayout.DesignGrid).Whole);
        Assert.Contains(repairs, r => r.Contains($"had a grid of no or of an absurd size ({columns} x {rows})", StringComparison.Ordinal));
    }

    [Fact]
    public void S19620_a_design_keeps_its_mark_and_its_cells()
    {
        var (view, repairs) = Read(Document(Widget("a"), """{ "design": { "columns": 256, "rows": 144 }, "boxes": [ { "id": "a", "column": 2, "row": 3, "columns": 20, "rows": 8 } ] }"""));

        Assert.Empty(repairs);
        Assert.False(view.OnlyLayout().Bound);
        Assert.Null(view.OnlyLayout().Screen);
        Assert.Equal(new GridSpace(256, 144).Frac(new Themia.Core.Widgets.CellBox(2, 3, 20, 8)), view.OnlyLayout().Find("a")!.Rect);
    }

    [Fact]
    public void S19620_a_layout_naming_no_grid_is_a_design_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), """{ "boxes": [ { "id": "a", "column": 2, "row": 3, "columns": 20, "rows": 8 } ] }"""));

        Assert.False(view.OnlyLayout().Bound);
        Assert.Contains(repairs, r => r.Contains("layout 0 named no grid; it is a design of 256 x 144", StringComparison.Ordinal));
    }

    [Fact]
    public void S19620_a_layout_naming_a_grid_and_a_design_is_the_screens_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), """{ "grid": { "columns": 192, "rows": 108 }, "design": { "columns": 256, "rows": 144 }, "boxes": [ { "id": "a", "column": 2, "row": 3, "columns": 20, "rows": 8 } ] }"""));

        Assert.True(view.OnlyLayout().Bound);
        Assert.Equal(new GridSpace(192, 108), view.OnlyLayout().Grid);
        Assert.Contains(repairs, r => r.Contains("named both a screen's grid and a design", StringComparison.Ordinal));
    }

    [Fact]
    public void S19620_a_second_layout_of_one_grid_is_dropped_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), $"{On(192, 108, Box("a", 10))}, {On(192, 108, Box("a", 50))}"));

        var layout = Assert.Single(view.Layouts);
        Assert.Equal(10.0 / 192, layout.Find("a")!.X, 9);
        Assert.Contains(repairs, r => r.Contains("layout 1 was a second layout of the grid 192 x 108; dropped", StringComparison.Ordinal));
    }

    [Fact]
    public void S19620_a_design_beside_layouts_of_a_screen_is_dropped_loudly()
    {
        var (view, repairs) = Read(Document(
            Widget("a"),
            $$"""{ "design": { "columns": 256, "rows": 144 }, "boxes": [ {{Box("a", 10)}} ] }, {{On(192, 108, Box("a", 50))}}"""));

        var layout = Assert.Single(view.Layouts);
        Assert.True(layout.Bound);
        Assert.Equal(new GridSpace(192, 108), layout.Grid);
        Assert.Contains(repairs, r => r.Contains("a design layout (256 x 144) stood beside layouts of a screen's grid; dropped", StringComparison.Ordinal));
    }

    [Fact]
    public void S19620_an_empty_layout_list_is_one_design_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), string.Empty));

        Assert.False(view.OnlyLayout().Bound);
        Assert.True(LayoutGrids.Cells(view.OnlyLayout().Find("a")!.Rect, ViewLayout.DesignGrid).Whole);
        Assert.Contains(repairs, r => r.Contains("had no layout; its widgets are laid anew on a design", StringComparison.Ordinal));
    }

    [Fact]
    public void S19601_a_box_off_its_cells_is_written_on_its_nearest_lines()
    {
        var view = ViewState.Create("Desk", new GridSpace(100, 100));
        var widget = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.104, 0.1, 0.2, 0.196));
        widget.Id = "a";
        view.Add(widget);

        var json = JsonSerializer.Serialize(new AppState { Views = [view], ActiveViewId = view.Id }, StateJson.AppState);

        Assert.Equal("""{"id":"a","column":10,"row":10,"columns":20,"rows":20}""", JsonNode.Parse(json)!["views"]![0]!["layouts"]![0]!["boxes"]![0]!.ToJsonString());
    }

    [Fact]
    public void S19601_an_older_schema_is_refused()
    {
        var result = StateDocument.Parse(Document(Widget("a"), Layout(Box("a", 10))).Replace($"\"schemaVersion\": {AppState.CurrentSchemaVersion}", "\"schemaVersion\": 2", StringComparison.Ordinal));

        Assert.NotEqual(ParseRefusal.None, result.Refusal);
        Assert.Null(result.State);
    }

    [Fact]
    public void S19600_a_second_widget_of_one_id_gets_its_own_and_is_laid_loudly()
    {
        var (view, repairs) = Read(Document($"{Widget("a")}, {Widget("a")}", Layout(Box("a", 10))));

        Assert.Equal(2, view.Widgets.Count);
        Assert.Equal("a", view.Widgets[0].Id);
        Assert.NotEqual("a", view.Widgets[1].Id);
        Assert.Equal(0.1, view.OnlyLayout().Find("a")!.X, 6);
        Assert.Contains(repairs, r => r.Contains("widget 'a' had a missing or duplicate id", StringComparison.Ordinal));
    }

    [Fact]
    public void S1050_an_unknown_key_of_a_layout_or_a_box_is_dropped_loudly()
    {
        var (view, repairs) = Read(Document(
            Widget("a"),
            """{ "zoom": 2, "grid": { "columns": 100, "rows": 100 }, "boxes": [ { "id": "a", "column": 10, "row": 10, "columns": 10, "rows": 10, "z": 3 } ] }"""));

        Assert.Equal(0.1, view.OnlyLayout().Find("a")!.X, 6);
        Assert.Contains("layout 0 of view 'Desk': dropped the unknown key 'zoom'", repairs);
        Assert.Contains("the box of 'a' in layout 0 of view 'Desk': dropped the unknown key 'z'", repairs);
    }

    [Fact]
    public void S6908_a_widget_of_an_unknown_kind_takes_its_boxes_with_it()
    {
        var (view, repairs) = Read(Document(
            $$"""{{Widget("a")}}, { "id": "gone", "config": { "kind": "noSuchKind" } }""",
            $"{Layout(Box("gone", 50), Box("a", 10))}, {On(200, 100, Box("a", 40), Box("gone", 120))}"));

        Assert.Equal(("a", "a"), (Order(view.Layouts[0]), Order(view.Layouts[1])));
        Assert.Contains(repairs, r => r.Contains("unknown kind 'noSuchKind'", StringComparison.Ordinal));
        Assert.DoesNotContain(repairs, r => r.Contains("box of 'gone'", StringComparison.Ordinal));
    }
}
