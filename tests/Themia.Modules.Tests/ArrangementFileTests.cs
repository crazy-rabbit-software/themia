using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19600] [S-20890] [S-44] [S-1050] The file holds each view's widgets once (id, config, look) and its one arrangement: the
/// grid it was made on, the part of it that was visible and a box for every widget (by id, whole cells, in drawing order). A
/// read binds the boxes to the widgets; what does not fit is mended loudly and the view always holds its invariants.
/// </summary>
public sealed class ArrangementFileTests
{
    private const string Clock = """{ "kind": "clock" }""";

    /// <summary>A state document of one view: <paramref name="widgets"/> and <paramref name="arrangement"/> as written.</summary>
    private static string Document(string widgets, string? arrangement) => $$"""
        { "schemaVersion": {{AppState.CurrentSchemaVersion}}, "views": [ { "id": "v1", "name": "Desk",
          "widgets": [ {{widgets}} ]{{(arrangement is null ? string.Empty : $", \"arrangement\": {arrangement}")}} } ],
          "activeViewId": "v1", "monitorViews": {} }
        """;

    private static string Widget(string id) => $$"""{ "id": "{{id}}", "config": {{Clock}} }""";

    /// <summary>A box of whole cells; on <see cref="Made"/>'s grid of 100 x 100 a cell is a hundredth of the screen.</summary>
    private static string Box(string id, int column, int row = 10, int columns = 10, int rows = 10)
        => $$"""{ "id": "{{id}}", "column": {{column}}, "row": {{row}}, "columns": {{columns}}, "rows": {{rows}} }""";

    private static string Made(params string[] boxes) => On(100, 100, boxes);

    /// <summary>An arrangement made on the grid of <paramref name="columns"/> x <paramref name="rows"/> cells.</summary>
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

    private static string Order(Arrangement layout) => string.Join(",", layout.Widgets.Select(w => w.Id));

    [Fact]
    public void S20890_a_view_round_trips_its_widgets_once_and_its_grid_visible_area_boxes_and_order()
    {
        var view = ViewState.Create("Desk", new GridSpace(200, 100), new GridSpace(200, 95));
        foreach (var (id, x) in new[] { ("a", 20), ("b", 60) })
        {
            var widget = WidgetInstance.Create(new WidgetId("clock"), view.Design.Grid.Frac(new CellBox(x, 10, 20, 10)));
            widget.Id = id;
            view.Add(widget);
        }

        Assert.True(view.Design.SendToBack("b"));
        var json = JsonSerializer.Serialize(new AppState { Views = [view], ActiveViewId = view.Id }, StateJson.AppState);
        var stored = JsonNode.Parse(json)!["views"]![0]!;
        Assert.All(stored["widgets"]!.AsArray(), w => Assert.Null(w!["x"]));
        Assert.Equal(
            """{"grid":{"columns":200,"rows":100},"area":{"columns":200,"rows":95},"boxes":[{"id":"b","column":60,"row":10,"columns":20,"rows":10},{"id":"a","column":20,"row":10,"columns":20,"rows":10}]}""",
            stored["arrangement"]!.ToJsonString());

        var (back, repairs) = Read(json);
        Assert.Empty(repairs);
        Assert.Equal(json, JsonSerializer.Serialize(new AppState { Views = [back], ActiveViewId = back.Id }, StateJson.AppState));
        Assert.Equal(["a", "b"], back.Widgets.Select(w => w.Id));
        Assert.Equal("b,a", Order(back.Design));
        Assert.Equal((new GridSpace(200, 100), new GridSpace(200, 95)), (back.Design.Grid, back.Design.Area));
        Assert.Same(back.Find("a"), back.Design.Find("a")!.Widget);
    }

    [Fact]
    public void S20890_S20901_a_visible_area_not_known_is_left_out_and_one_that_is_none_of_the_grid_is_the_whole_grid_loudly()
    {
        var json = JsonSerializer.Serialize(new AppState { Views = [ViewState.Create("Desk", new GridSpace(100, 100))] }, StateJson.AppState);
        Assert.Null(JsonNode.Parse(json)!["views"]![0]!["arrangement"]!["area"]);

        var (view, repairs) = Read(Document(Widget("a"), Made(Box("a", 10)).Replace("\"boxes\"", "\"area\": { \"columns\": 100, \"rows\": 101 }, \"boxes\"", StringComparison.Ordinal)));
        Assert.Equal(new GridSpace(100, 100), view.Design.Area);
        Assert.Contains(repairs, r => r.Contains("visible area (100 x 101) is none of its grid", StringComparison.Ordinal));
    }

    [Fact]
    public void S20890_a_first_runs_views_are_made_on_256_by_144_whole_cells()
    {
        var state = AppState.CreateDefault();

        Assert.NotEmpty(state.Views[0].Widgets);
        Assert.All(state.Views, v =>
        {
            Assert.Equal((new GridSpace(256, 144), new GridSpace(256, 139)), (v.Design.Grid, v.Design.Area));
            Assert.All(v.Design.Widgets, w => Assert.True(GridBoxes.Cells(w.Rect, v.Design.Grid).Whole));
        });
    }

    [Fact]
    public void S20890_a_duplicate_copies_the_arrangement_with_its_grid_boxes_and_order_under_new_ids()
    {
        var view = ViewState.Create("Desk", new GridSpace(200, 100), new GridSpace(200, 95));
        view.Add(WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.1, 0.1, 0.1, 0.1)));
        view.Add(WidgetInstance.Create(new WidgetId("notes"), new FracRect(0.5, 0.1, 0.1, 0.1)));
        Assert.True(view.Design.SendToBack(view.Widgets[1].Id));
        var state = new AppState { Views = [view], ActiveViewId = view.Id };

        var copy = ViewOps.Duplicate(state, view.Id)!;

        Assert.Empty(copy.CheckInvariants());
        Assert.Equal((view.Design.Grid, view.Design.Area), (copy.Design.Grid, copy.Design.Area));
        Assert.Equal(view.Design.Widgets.Select(w => (w.Kind, w.Rect)), copy.Design.Widgets.Select(w => (w.Kind, w.Rect)));
        Assert.DoesNotContain(copy.Widgets, w => view.Find(w.Id) is not null);
        Assert.NotSame(view.Widgets[0].Config, copy.Widgets[0].Config);
    }

    [Fact]
    public void S20890_a_grid_past_any_screen_is_no_grid()
    {
        Assert.True(GridBoxes.IsSane(new GridSpace(1, 1)));
        Assert.True(GridBoxes.IsSane(new GridSpace(2048, 2048)));
        Assert.False(GridBoxes.IsSane(new GridSpace(0, 108)));
        Assert.False(GridBoxes.IsSane(new GridSpace(2049, 108)));
        Assert.Throws<ArgumentOutOfRangeException>(() => ViewState.Create("v", new GridSpace(-1, 5)));
    }

    [Fact]
    public void S19600_a_box_naming_no_widget_of_the_view_is_dropped_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), Made(Box("ghost", 50), Box("a", 10))));

        Assert.Equal("a", Order(view.Design));
        Assert.Contains(repairs, r => r.Contains("dropped the box of 'ghost'", StringComparison.Ordinal));
    }

    [Fact]
    public void S19600_a_widget_boxed_twice_keeps_its_first_box_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), Made(Box("a", 10), Box("a", 50))));

        Assert.Equal(0.1, view.Design.Find("a")!.X, 6);
        Assert.Single(view.Design.Widgets);
        Assert.Contains(repairs, r => r.Contains("widget 'a' had two boxes; the first is kept", StringComparison.Ordinal));
    }

    [Fact]
    public void S19600_a_widget_with_no_box_is_laid_at_its_natural_size_clear_of_the_others()
    {
        var (view, repairs) = Read(Document($"{Widget("a")}, {Widget("b")}", On(192, 108, Box("a", 0, 0, 96, 54))));

        var a = view.Design.Find("a")!.Rect;
        var b = view.Design.Find("b")!.Rect;
        Assert.Equal("a,b", Order(view.Design));
        Assert.True(b.IsFinite && b.W > 0 && b.H > 0);
        Assert.True(DesktopGridFree(b, a));
        var sizing = SizeFit.Of(view.Design.Find("b")!);
        var limits = SizeFit.Limits(sizing, new ScreenMetrics(1920, 1080), 1)!;
        // [S-19620] On the arrangement's own grid's screen (1920 x 1080), on its lines.
        Assert.Equal(GridBoxes.OnLines(new FracRect(b.X, b.Y, limits.Width.Range(sizing.Natural.Width / 1920), limits.Height.Range(sizing.Natural.Height / 1080)), new GridSpace(192, 108)), b);
        Assert.Contains(repairs, r => r.Contains("widget 'b' had no box; it is laid at its natural size", StringComparison.Ordinal));
        Assert.DoesNotContain(repairs, r => r.Contains("'b' was off-screen", StringComparison.Ordinal));
    }

    private static bool DesktopGridFree(FracRect rect, FracRect other) => Themia.Core.Desktop.DesktopGrid.Free(rect, [other]);

    [Fact]
    public void S20890_a_view_without_an_arrangement_gets_one_and_its_widgets_are_laid_loudly()
    {
        var (view, repairs) = Read(Document($"{Widget("a")}, {Widget("b")}", null));

        Assert.Equal("a,b", Order(view.Design));
        Assert.Equal(Arrangement.DesignGrid, view.Design.Grid);
        Assert.True(DesktopGridFree(view.Design.Find("a")!.Rect, view.Design.Find("b")!.Rect));
        Assert.Contains(repairs, r => r.Contains("view 'v1' had no arrangement", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, -2)]
    public void S19620_a_box_of_no_cell_is_laid_at_its_natural_size_loudly(int columns, int rows)
    {
        var (view, repairs) = Read(Document(Widget("a"), Made(Box("a", 10, 10, columns, rows))));

        var box = view.Design.Find("a")!.Rect;
        Assert.True(box.W > 0 && box.H > 0);
        Assert.True(GridBoxes.Cells(box, new GridSpace(100, 100)).Whole);
        Assert.Contains(repairs, r => r.Contains("widget 'a' had a box of no cell", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(150, 10)]
    [InlineData(-40, 10)]
    [InlineData(10, 500)]
    public void S19620_a_box_out_of_reach_is_brought_back_on_the_lines_loudly(int column, int row)
    {
        var (view, repairs) = Read(Document(Widget("a"), Made(Box("a", column, row))));

        var box = view.Design.Find("a")!.Rect;
        Assert.InRange(box.X, -box.W, 1);
        Assert.InRange(box.Y, -box.H, 1);
        Assert.True(GridBoxes.Cells(box, new GridSpace(100, 100)).Whole);
        Assert.Contains(repairs, r => r.Contains("widget 'a' was off-screen or below the size floor", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 108)]
    [InlineData(192, -5)]
    [InlineData(100000, 108)]
    public void S20890_a_grid_of_no_or_of_an_absurd_size_is_read_on_the_design_grid_loudly(int columns, int rows)
    {
        var (view, repairs) = Read(Document(Widget("a"), On(columns, rows, Box("a", 10))));

        Assert.Equal(Arrangement.DesignGrid, view.Design.Grid);
        Assert.True(GridBoxes.Cells(view.Design.Find("a")!.Rect, Arrangement.DesignGrid).Whole);
        Assert.Contains(repairs, r => r.Contains($"had a grid of no or of an absurd size ({columns} x {rows})", StringComparison.Ordinal));
    }

    [Fact]
    public void S20890_an_arrangement_naming_no_grid_is_read_on_the_design_grid_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), """{ "boxes": [ { "id": "a", "column": 2, "row": 3, "columns": 20, "rows": 8 } ] }"""));

        Assert.Equal(Arrangement.DesignGrid.Frac(new CellBox(2, 3, 20, 8)), view.Design.Find("a")!.Rect);
        Assert.Contains(repairs, r => r.Contains("its arrangement named no grid; it is read on 256 x 144", StringComparison.Ordinal));
    }

    [Fact]
    public void S19620_a_box_off_its_cells_is_written_on_its_nearest_lines()
    {
        var view = ViewState.Create("Desk", new GridSpace(100, 100));
        var widget = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.104, 0.1, 0.2, 0.196));
        widget.Id = "a";
        view.Add(widget);

        var json = JsonSerializer.Serialize(new AppState { Views = [view], ActiveViewId = view.Id }, StateJson.AppState);

        Assert.Equal("""{"id":"a","column":10,"row":10,"columns":20,"rows":20}""", JsonNode.Parse(json)!["views"]![0]!["arrangement"]!["boxes"]![0]!.ToJsonString());
    }

    [Fact]
    public void S20890_an_older_schema_is_refused()
    {
        var result = StateDocument.Parse(Document(Widget("a"), Made(Box("a", 10))).Replace($"\"schemaVersion\": {AppState.CurrentSchemaVersion}", "\"schemaVersion\": 3", StringComparison.Ordinal));

        Assert.NotEqual(ParseRefusal.None, result.Refusal);
        Assert.Null(result.State);
    }

    [Fact]
    public void S19600_a_second_widget_of_one_id_gets_its_own_and_is_laid_loudly()
    {
        var (view, repairs) = Read(Document($"{Widget("a")}, {Widget("a")}", Made(Box("a", 10))));

        Assert.Equal(2, view.Widgets.Count);
        Assert.Equal("a", view.Widgets[0].Id);
        Assert.NotEqual("a", view.Widgets[1].Id);
        Assert.Equal(0.1, view.Design.Find("a")!.X, 6);
        Assert.Contains(repairs, r => r.Contains("widget 'a' had a missing or duplicate id", StringComparison.Ordinal));
    }

    [Fact]
    public void S1050_an_unknown_key_of_an_arrangement_or_a_box_is_dropped_loudly()
    {
        var (view, repairs) = Read(Document(
            Widget("a"),
            """{ "zoom": 2, "grid": { "columns": 100, "rows": 100 }, "boxes": [ { "id": "a", "column": 10, "row": 10, "columns": 10, "rows": 10, "z": 3 } ] }"""));

        Assert.Equal(0.1, view.Design.Find("a")!.X, 6);
        Assert.Contains("the arrangement of view 'Desk': dropped the unknown key 'zoom'", repairs);
        Assert.Contains("the box of 'a' in view 'Desk': dropped the unknown key 'z'", repairs);
    }

    [Fact]
    public void S6908_a_widget_of_an_unknown_kind_takes_its_boxes_with_it()
    {
        var (view, repairs) = Read(Document(
            $$"""{{Widget("a")}}, { "id": "gone", "config": { "kind": "noSuchKind" } }""",
            Made(Box("gone", 50), Box("a", 10))));

        Assert.Equal("a", Order(view.Design));
        Assert.Contains(repairs, r => r.Contains("unknown kind 'noSuchKind'", StringComparison.Ordinal));
        Assert.DoesNotContain(repairs, r => r.Contains("box of 'gone'", StringComparison.Ordinal));
    }
}
