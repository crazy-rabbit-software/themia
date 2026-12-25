using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-5525]..[S-5527] What each view does with new desktop icons, and which it shows.</summary>
public sealed partial class DesktopLayerTests
{
    private static AppState PlacingAndLeaving(out ViewState placing, out ViewState leaving)
    {
        placing = ViewState.Create("Placing");
        leaving = ViewState.Create("Leaving");
        leaving.NewIcons = NewDesktopIcons.Unplaced;
        return new AppState { Views = [placing, leaving], ActiveViewId = placing.Id };
    }

    private static string StateWith(string viewFields) => $$"""
        { "schemaVersion": 4, "views": [ { "id": "v1", "name": "Desktop", {{viewFields}} "widgets": [], "arrangement": { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ ] } } ], "activeViewId": "v1", "monitorViews": {} }
        """;

    [Fact]
    public void S5525_every_view_places_new_desktop_icons_until_it_is_set_otherwise()
    {
        Assert.Equal(NewDesktopIcons.Placed, ViewState.Create("New").NewIcons);

        var plain = StateDocument.Parse(StateWith(string.Empty));
        Assert.Equal(NewDesktopIcons.Placed, plain.State!.Views[0].NewIcons);
        Assert.Empty(plain.Repairs);

        var off = StateDocument.Parse(StateWith("\"newIcons\": \"Unplaced\","));
        Assert.Equal(NewDesktopIcons.Unplaced, off.State!.Views[0].NewIcons);
        Assert.Empty(off.Repairs);
    }

    [Fact]
    public void S5525_load_repairs_an_unknown_value_to_placed_loudly()
    {
        var unknown = StateDocument.Parse(StateWith("\"newIcons\": 7,"));
        Assert.Equal(NewDesktopIcons.Placed, unknown.State!.Views[0].NewIcons);
        Assert.Contains(unknown.Repairs, r => r.Contains("new desktop icons", StringComparison.Ordinal));
    }

    [Fact]
    public void S5526_a_new_item_arrives_on_every_view_that_places_them_and_on_no_other()
    {
        var state = PlacingAndLeaving(out var placing, out var leaving);
        var second = ViewState.Create("Placing too");
        state.Views.Add(second);

        var plan = DesktopReconcile.Plan(state, [File("a.txt")], []);
        DesktopReconcile.Apply(state, plan, Screen, (90, 100), Create);

        Assert.Equal([Desk + "a.txt"], Keys(placing));
        Assert.Equal([Desk + "a.txt"], Keys(second));
        Assert.Empty(leaving.Widgets);
        Assert.Equal([Desk + "a.txt"], state.Desktop.Known);

        // It waits among what is not on the view; new icons placed again bring in the next one, never the one that waits.
        Assert.Equal([Desk + "a.txt"], DesktopReconcile.Unplaced(leaving, [File("a.txt")]).Select(i => i.Key));
        leaving.NewIcons = NewDesktopIcons.Placed;
        DesktopReconcile.Apply(state, DesktopReconcile.Plan(state, [File("a.txt"), File("b.txt")], []), Screen, (90, 100), Create);
        Assert.Equal([Desk + "b.txt"], Keys(leaving));
    }

    [Fact]
    public void S5526_a_drop_on_a_view_that_leaves_new_icons_off_still_lands_there()
    {
        var state = PlacingAndLeaving(out var placing, out var leaving);
        var screen = new ScreenMetrics(1000, 1000) { Allowed = new FracRect(0, 0, 1, 1) };
        var plan = DesktopReconcile.Plan(state, [File("photo.jpg")], []);

        DesktopReconcile.Apply(state, plan, screen, (100, 250), Create, [new DesktopLandingSpot(leaving.Id, 0.55, 0.3)], _ => screen);

        NearRect(new FracRect(0.5, 0.18, 0.1, 0.25), Assert.Single(leaving.Design.Widgets).Rect);
        var first = Assert.Single(placing.Design.Widgets);
        Assert.Equal([Desk + "photo.jpg"], Keys(placing));
        Assert.True(first.Rect.X < 0.2 && first.Rect.Y < 0.2, $"the other view's copy is at its first free spot, not at the drop: {first.Rect}");
    }

    [Fact]
    public void S5526_a_deleted_file_leaves_every_view_and_a_rename_keeps_every_place()
    {
        var state = PlacingAndLeaving(out var all, out var chosen);
        var here = new FracRect(0.3, 0.4, 0.09, 0.125);
        var there = new FracRect(0.6, 0.1, 0.09, 0.125);
        all.AddRange([Widget(Desk + "old.txt", here), Widget(Desk + "gone.txt", there)]);
        chosen.AddRange([Widget(Desk + "old.txt", there), Widget(Desk + "gone.txt", here)]);
        state.Desktop.Known = [Desk + "old.txt", Desk + "gone.txt"];

        var plan = DesktopReconcile.Plan(state, [File("new.txt")], [(Desk + "old.txt", Desk + "new.txt")]);
        DesktopReconcile.Apply(state, plan, Screen, (90, 100), Create);

        Assert.Equal([Desk + "new.txt"], Keys(all));
        Assert.Equal(here, all.Design.Widgets[0].Rect);
        Assert.Equal([Desk + "new.txt"], Keys(chosen));
        Assert.Equal(there, chosen.Design.Widgets[0].Rect);
    }

    [Fact]
    public void S5526_a_view_that_already_shows_an_arrival_gets_no_second()
    {
        // An undo brought a widget back before its item counted as known.
        var state = PlacingAndLeaving(out var all, out _);
        all.Add(Widget(Desk + "a.txt", new FracRect(0.3, 0.4, 0.09, 0.125)));

        var plan = DesktopReconcile.Plan(state, [File("a.txt")], []);
        DesktopReconcile.Apply(state, plan, Screen, (90, 100), Create);

        Assert.Single(all.Widgets);
    }

    [Fact]
    public void S5527_hiding_takes_only_that_items_icon_off_that_view()
    {
        var state = PlacingAndLeaving(out var all, out var chosen);
        var own = OwnIcon(Desk + "a.txt", new FracRect(0.5, 0.5, 0.1, 0.1));
        all.AddRange([Widget(Desk + "a.txt", new FracRect(0, 0, 0.1, 0.1)), Widget(Desk + "b.txt", new FracRect(0.2, 0, 0.1, 0.1)), own]);
        chosen.Add(Widget(Desk + "A.TXT", new FracRect(0, 0, 0.1, 0.1)));

        Assert.Equal(1, DesktopViews.Hide(all, [Desk + "a.txt"]));

        Assert.Equal([Desk + "b.txt", string.Empty], Keys(all));
        Assert.Contains(own, all.Design.Widgets);
        Assert.Single(chosen.Widgets);

        // [S-5523] Off the view it is offered again.
        Assert.Equal([Desk + "a.txt"], DesktopReconcile.Unplaced(all, [File("a.txt"), File("b.txt")]).Select(i => i.Key));
    }

    [Fact]
    public void S5527_placing_an_item_takes_the_first_free_spot_and_never_twice()
    {
        PlacingAndLeaving(out _, out var view);
        view.Add(Widget(Desk + "a.txt", new FracRect(0.01, 0.0125, 0.09, 0.125)));

        var unplaced = DesktopViews.Fill(view.Design, [File("a.txt"), File("b.txt")], Screen, (90, 100), Create);

        Assert.Empty(unplaced);
        Assert.Equal([Desk + "a.txt", Desk + "b.txt"], Keys(view));
        Assert.Equal(DesktopViews.Shown(view), new HashSet<string>([Desk + "a.txt", Desk + "b.txt"], DesktopItemKeys.Comparer));
        Assert.Equal(0.0125, view.Design.Widgets[1].Rect.Y, 6);
        Assert.Equal(0.10, view.Design.Widgets[1].Rect.X, 6);
    }

    [Fact]
    public void S5525_the_value_is_part_of_the_undo_snapshot_and_of_a_duplicate()
    {
        var state = PlacingAndLeaving(out var placing, out var leaving);
        var before = LayoutShape.Capture(state);

        placing.NewIcons = NewDesktopIcons.Unplaced;
        Assert.False(before.SameLayout(LayoutShape.Capture(state)));

        before.RestoreInto(state);

        Assert.Equal(NewDesktopIcons.Placed, state.Views[0].NewIcons);
        Assert.True(before.SameLayout(LayoutShape.Capture(state)));
        Assert.Equal(NewDesktopIcons.Unplaced, ViewOps.Duplicate(state, leaving.Id)!.NewIcons);
    }
}
