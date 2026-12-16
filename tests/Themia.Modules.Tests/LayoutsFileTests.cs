using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19600] [S-44] [S-1050] The file holds each view's widgets once (id, config, look) and each of its layouts' made-on
/// screen and boxes (by widget id, in drawing order). A read binds the boxes to the widgets; what does not fit is mended
/// loudly and the view always holds its invariants.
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

    private static string Box(string id, double x, double y = 0.1, double w = 0.1, double h = 0.1)
        => FormattableString.Invariant($$"""{ "id": "{{id}}", "x": {{x}}, "y": {{y}}, "w": {{w}}, "h": {{h}} }""");

    private static string Layout(params string[] boxes) => $$"""{ "boxes": [ {{string.Join(", ", boxes)}} ] }""";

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

        var second = new ViewLayout(view) { MadeOn = new SizeDip(1280, 720) };
        second.Place(new WidgetInstance(view.Find("b")!) { Rect = new FracRect(0.5, 0.5, 0.2, 0.2) });
        second.Place(new WidgetInstance(view.Find("a")!) { Rect = new FracRect(0.6, 0.2, 0.2, 0.2) });
        view.AddLayout(second);
        view.Layouts[0].MadeOn = new SizeDip(1920, 1080);
        var state = new AppState { Views = [view], ActiveViewId = view.Id };

        var json = JsonSerializer.Serialize(state, StateJson.AppState);
        var stored = JsonNode.Parse(json)!["views"]![0]!;
        Assert.All(stored["widgets"]!.AsArray(), w => Assert.Null(w!["x"]));
        Assert.Equal(2, stored["layouts"]!.AsArray().Count);

        var (back, repairs) = Read(json);
        Assert.Empty(repairs);
        Assert.Equal(json, JsonSerializer.Serialize(new AppState { Views = [back], ActiveViewId = back.Id }, StateJson.AppState));
        Assert.Equal(["a", "b"], back.Widgets.Select(w => w.Id));
        Assert.Equal(("a,b", "b,a"), (Order(back.Layouts[0]), Order(back.Layouts[1])));
        Assert.Equal((new SizeDip(1920, 1080), new SizeDip(1280, 720)), (back.Layouts[0].MadeOn, back.Layouts[1].MadeOn));
        Assert.Equal(new FracRect(0.6, 0.2, 0.2, 0.2), back.Layouts[1].Find("a")!.Rect);
        Assert.Same(back.Find("a"), back.Layouts[1].Find("a")!.Widget);
        Assert.Same(back.Find("a"), back.Layouts[0].Find("a")!.Widget);
    }

    [Fact]
    public void S19600_a_box_naming_no_widget_of_the_view_is_dropped_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), Layout(Box("ghost", 0.5), Box("a", 0.1))));

        Assert.Equal("a", Order(view.OnlyLayout()));
        Assert.Contains(repairs, r => r.Contains("dropped the box of 'ghost'", StringComparison.Ordinal));
    }

    [Fact]
    public void S19600_a_widget_twice_in_one_layout_keeps_its_first_box_loudly()
    {
        var (view, repairs) = Read(Document(Widget("a"), Layout(Box("a", 0.1), Box("a", 0.5))));

        Assert.Equal(0.1, view.OnlyLayout().Find("a")!.X, 6);
        Assert.Single(view.OnlyLayout().Widgets);
        Assert.Contains(repairs, r => r.Contains("had widget 'a' twice; the first box is kept", StringComparison.Ordinal));
    }

    [Fact]
    public void S19600_a_widget_a_layout_misses_takes_its_box_in_another_layout_loudly()
    {
        var (view, repairs) = Read(Document(
            $"{Widget("a")}, {Widget("b")}",
            $"{Layout(Box("a", 0.1))}, {Layout(Box("b", 0.6), Box("a", 0.3))}"));

        Assert.Equal(("a,b", "b,a"), (Order(view.Layouts[0]), Order(view.Layouts[1])));
        Assert.Equal(view.Layouts[1].Find("b")!.Rect, view.Layouts[0].Find("b")!.Rect);
        Assert.Contains(repairs, r => r.Contains("layout 0 had no box for widget 'b'; it takes its box in layout 1", StringComparison.Ordinal));
    }

    [Fact]
    public void S19600_a_widget_no_layout_has_a_box_for_is_laid_at_its_natural_size_clear_of_the_others()
    {
        var (view, repairs) = Read(Document($"{Widget("a")}, {Widget("b")}", Layout(Box("a", 0, 0, 0.5, 0.5))));

        var a = view.OnlyLayout().Find("a")!.Rect;
        var b = view.OnlyLayout().Find("b")!.Rect;
        Assert.Equal("a,b", Order(view.OnlyLayout()));
        Assert.True(b.IsFinite && b.W > 0 && b.H > 0);
        Assert.True(DesktopGridFree(b, a));
        var sizing = SizeFit.Of(view.OnlyLayout().Find("b")!);
        var limits = SizeFit.Limits(sizing, new ScreenMetrics(1920, 1080), 1)!;
        Assert.Equal(limits.Width.Range(sizing.Natural.Width / 1920), b.W, 6);
        Assert.Equal(limits.Height.Range(sizing.Natural.Height / 1080), b.H, 6);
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
    [InlineData(0, 0.1)]
    [InlineData(0.1, -0.2)]
    public void S19600_a_box_of_no_size_is_put_over_the_floor_loudly(double w, double h)
    {
        var (view, repairs) = Read(Document(Widget("a"), Layout(Box("a", 0.1, 0.1, w, h))));

        var box = view.OnlyLayout().Find("a")!.Rect;
        Assert.True(box.W > 0 && box.H > 0);
        Assert.Contains(repairs, r => r.Contains("widget 'a' was off-screen or below the size floor", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("""{ "width": 0, "height": 1080 }""")]
    [InlineData("""{ "width": 1920, "height": -5 }""")]
    public void S19600_a_second_layouts_made_on_screen_that_is_no_size_is_dropped_loudly(string madeOn)
    {
        var (view, repairs) = Read(Document(
            Widget("a"),
            $$"""{{Layout(Box("a", 0.1))}}, { "madeOn": {{madeOn}}, "boxes": [ {{Box("a", 0.2)}} ] }"""));

        Assert.Null(view.Layouts[1].MadeOn);
        Assert.Contains(repairs, r => r.Contains("made-on screen that is no size", StringComparison.Ordinal));
    }

    [Fact]
    public void S19600_a_second_widget_of_one_id_gets_its_own_and_is_laid_loudly()
    {
        var (view, repairs) = Read(Document($"{Widget("a")}, {Widget("a")}", Layout(Box("a", 0.1))));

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
            """{ "zoom": 2, "boxes": [ { "id": "a", "x": 0.1, "y": 0.1, "w": 0.1, "h": 0.1, "z": 3 } ] }"""));

        Assert.Equal(0.1, view.OnlyLayout().Find("a")!.X, 6);
        Assert.Contains("layout 0 of view 'Desk': dropped the unknown key 'zoom'", repairs);
        Assert.Contains("the box of 'a' in layout 0 of view 'Desk': dropped the unknown key 'z'", repairs);
    }

    [Fact]
    public void S6908_a_widget_of_an_unknown_kind_takes_its_boxes_with_it()
    {
        var (view, repairs) = Read(Document(
            $$"""{{Widget("a")}}, { "id": "gone", "config": { "kind": "noSuchKind" } }""",
            $"{Layout(Box("gone", 0.5), Box("a", 0.1))}, {Layout(Box("a", 0.2), Box("gone", 0.6))}"));

        Assert.Equal(("a", "a"), (Order(view.Layouts[0]), Order(view.Layouts[1])));
        Assert.Contains(repairs, r => r.Contains("unknown kind 'noSuchKind'", StringComparison.Ordinal));
        Assert.DoesNotContain(repairs, r => r.Contains("box of 'gone'", StringComparison.Ordinal));
    }
}
