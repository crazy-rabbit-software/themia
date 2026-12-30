using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24800] [S-24803] [S-24804] The desktop's items on every view, and the displays that show none.</summary>
public sealed partial class DesktopLayerTests
{
    [Fact]
    public void S5591_a_drop_lands_where_it_was_let_go_and_on_the_other_view_at_its_first_free_spot()
    {
        var state = TwoViews(out var placing, out var leaving);
        var screen = new ScreenMetrics(1000, 1000) { Allowed = new FracRect(0, 0, 1, 1) };
        var plan = DesktopReconcile.Plan(state, [File("photo.jpg")], []);

        DesktopReconcile.Apply(state, plan, screen, _ => new SizeDip(100, 250), Create, [new DesktopLandingSpot(leaving.Id, 0.55, 0.3)], _ => screen);

        NearRect(new FracRect(0.5, 0.18, 0.1, 0.25), Assert.Single(leaving.Design.Widgets).Rect);
        var first = Assert.Single(placing.Design.Widgets);
        Assert.Equal([Desk + "photo.jpg"], Keys(placing));
        Assert.True(first.Rect.X < 0.2 && first.Rect.Y < 0.2, $"the other view's copy is at its first free spot, not at the drop: {first.Rect}");
    }

    [Fact]
    public void S24800_a_deleted_file_leaves_every_view_and_a_rename_keeps_every_place()
    {
        var state = TwoViews(out var all, out var chosen);
        var here = new FracRect(0.3, 0.4, 0.09, 0.125);
        var there = new FracRect(0.6, 0.1, 0.09, 0.125);
        all.AddRange([Widget(Desk + "old.txt", here), Widget(Desk + "gone.txt", there)]);
        chosen.AddRange([Widget(Desk + "old.txt", there), Widget(Desk + "gone.txt", here)]);
        state.Desktop.Known = [Desk + "old.txt", Desk + "gone.txt"];

        var plan = DesktopReconcile.Plan(state, [File("new.txt")], [(Desk + "old.txt", Desk + "new.txt")]);
        DesktopReconcile.Apply(state, plan, Screen, _ => new SizeDip(90, 100), Create);

        Assert.Equal([Desk + "new.txt"], Keys(all));
        Assert.Equal(here, all.Design.Widgets[0].Rect);
        Assert.Equal([Desk + "new.txt"], Keys(chosen));
        Assert.Equal(there, chosen.Design.Widgets[0].Rect);
    }

    [Fact]
    public void S24800_a_view_that_already_shows_an_arrival_gets_no_second()
    {
        // An undo brought a widget back before its item counted as known.
        var state = TwoViews(out var all, out _);
        all.Add(Widget(Desk + "a.txt", new FracRect(0.3, 0.4, 0.09, 0.125)));

        var plan = DesktopReconcile.Plan(state, [File("a.txt")], []);
        DesktopReconcile.Apply(state, plan, Screen, _ => new SizeDip(90, 100), Create);

        Assert.Single(all.Widgets);
    }

    [Fact]
    public void S24803_a_display_shows_the_desktops_icons_until_it_is_switched_off_and_the_places_are_kept()
    {
        var state = TwoViews(out var home, out _);
        home.Add(Widget(Desk + "a.txt", new FracRect(0.3, 0.4, 0.09, 0.125)));
        Assert.True(DesktopViews.IconsOn(state, "one"));

        DesktopViews.ShowIcons(state, "one", on: false);
        DesktopViews.ShowIcons(state, "one", on: false);
        Assert.Equal((false, true), (DesktopViews.IconsOn(state, "one"), DesktopViews.IconsOn(state, "two")));
        Assert.Equal(["one"], state.DisplaysWithoutIcons);
        Assert.Equal(new FracRect(0.3, 0.4, 0.09, 0.125), home.Design.Widgets[0].Rect);

        DesktopViews.ShowIcons(state, "one", on: true);
        Assert.Empty(state.DisplaysWithoutIcons);
    }

    [Fact]
    public void S24803_with_the_icons_go_own_icons_and_the_fences_that_hold_them_never_another_widget()
    {
        Assert.True(DesktopViews.IsOfIcons(new DeskIconFake { Item = Desk + "a.txt" }));
        Assert.True(DesktopViews.IsOfIcons(new DeskIconFake { Target = "app.exe" }));
        Assert.True(DesktopViews.IsOfIcons(new FenceFake { Source = FenceSource.Held }));
        Assert.True(DesktopViews.IsOfIcons(new FenceFake { Source = FenceSource.Desktop }));
        Assert.False(DesktopViews.IsOfIcons(new FenceFake { Source = FenceSource.Search }));
        Assert.False(DesktopViews.IsOfIcons(new OtherConfig()));
    }

    [Fact]
    public void S24804_an_icon_put_on_a_display_without_icons_turns_them_on_and_a_clock_does_not()
    {
        var state = TwoViews(out _, out _);
        DesktopViews.ShowIcons(state, "one", on: false);

        DesktopViews.ShowFor(state, "one", [new OtherConfig()]);
        Assert.False(DesktopViews.IconsOn(state, "one"));

        DesktopViews.ShowFor(state, "one", [new OtherConfig(), new DeskIconFake()]);
        Assert.True(DesktopViews.IconsOn(state, "one"));
    }

    [Fact]
    public void S24803_a_blank_or_repeated_display_is_repaired_at_load()
    {
        var parsed = StateDocument.Parse("""
            { "schemaVersion": 4, "views": [ { "id": "v1", "name": "Desktop", "widgets": [], "arrangement": { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ ] } } ],
              "activeViewId": "v1", "monitorViews": {}, "displaysWithoutIcons": ["one", " ", "one"] }
            """);

        Assert.Equal(["one"], parsed.State!.DisplaysWithoutIcons);
        Assert.Contains(parsed.Repairs, r => r.Contains("without desktop icons", StringComparison.Ordinal));
    }
}
