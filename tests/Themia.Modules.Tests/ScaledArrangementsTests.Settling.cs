using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-20904] What a gesture shows before it lands is where its landing stands: one search for both, held between the two.</summary>
public sealed partial class ScaledArrangementsTests
{
    /// <summary>The boxes a gesture has some widgets of <paramref name="on"/> at: a card or a few moved as a block, or one sized.</summary>
    private static Dictionary<string, FracRect> Gesture(Random random, Arrangement on, ScreenMetrics screen)
    {
        var area = ScaleScreen.Of(screen).Area;
        var free = on.Widgets.Where(w => !Held(on.View, w)).OrderBy(_ => random.Next()).Take(1 + random.Next(3)).ToList();
        var boxes = free.ConvertAll(w => GridBoxes.Cells(FenceCells.Standing(w, on.Grid), on.Grid).Box);
        if (random.Next(3) == 0 && free[0].Config is not IDesktopItemConfig && !Themia.Sdk.Bases.Head.RollUps.IsUp(free[0].Config))
        {
            var box = boxes[0];
            return new(StringComparer.Ordinal) { [free[0].Id] = on.Grid.Frac(box with { W = Math.Max(8, Math.Min(box.W + random.Next(-3, 9), area.Cols - box.X)), H = Math.Max(6, Math.Min(box.H + random.Next(-3, 9), area.Rows - box.Y)) }) };
        }

        var dx = random.Next(-boxes.Min(b => b.X), Math.Max(1, area.Cols - boxes.Max(b => b.Right)));
        var dy = random.Next(-boxes.Min(b => b.Y), Math.Max(1, area.Rows - boxes.Max(b => b.Bottom)));
        return free.Select((w, i) => (w.Id, Rect: on.Grid.Frac(boxes[i] with { X = boxes[i].X + dx, Y = boxes[i].Y + dy }))).ToDictionary(p => p.Id, p => p.Rect, StringComparer.Ordinal);
    }

    /// <summary>The gesture let go, as the host lands one (<c>AppHost.Land</c>).</summary>
    private static void Drop(Arrangement on, ScreenMetrics screen, IReadOnlyDictionary<string, FracRect> places, string? held)
    {
        foreach (var (id, rect) in places)
        {
            on.Find(id)!.Rect = FenceCells.Landed(on.Find(id)!, rect);
        }

        if (on.Widgets.Any(w => w.Config is IHoldsDesktopItems))
        {
            DesktopFences.Land(on, [.. places.Keys], held, screen, DesktopGrid.IconSize(IconCell, screen));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    public void S20904_what_a_gesture_shows_is_where_its_drop_stands(int more)
    {
        var random = new Random(20904 + more);
        var (asked, moved) = (0, 0);
        for (var run = 0; run < 150; run++)
        {
            var (made, there) = (Screen(Sizes[random.Next(Sizes.Length)]), Screen(Sizes[random.Next(Sizes.Length)]));
            var world = new World(Random(random, made, more: more), there);
            var shown = world.On(0);
            if (!shown.Widgets.Any(w => !Held(world.View, w)))
            {
                continue;
            }

            var stored = JsonSerializer.Serialize(world.State, StateJson.AppState);
            var stood = Boxes(shown);
            var places = Gesture(random, shown, there);
            var held = places.Keys.First();
            var fences = DesktopFences.Preview(FenceIndex.Of(shown), places, held, there, DesktopGrid.IconSize(IconCell, there));
            var settled = world.Scaled.Settle(world.View, world.Surfaces[0], places, fences);
            if (settled is null)
            {
                Check.False(Coarser(world), $"run {run}: a coarser display settles a gesture");
                continue;
            }

            // Asked again it is the same search, and a gesture that only shows writes nothing.
            asked++;
            Assert.Same(settled.Search, world.Scaled.Settle(world.View, world.Surfaces[0], places, fences)!.Search);
            settled.Search.Finish();
            var tries = settled.Search.Tries;
            Assert.Equal(stored, JsonSerializer.Serialize(world.State, StateJson.AppState));
            Assert.Equal(stood, Boxes(world.On(0)));

            var shownAt = places.Keys.ToDictionary(id => id, settled.Place, StringComparer.Ordinal);
            world.Change(on => Drop(on, there, places, held));
            Assert.Equal(tries, settled.Search.Tries);
            foreach (var (id, at) in shownAt.Where(p => p.Value is not null))
            {
                moved++;
                var stands = FenceCells.Standing(world.On(0).Find(id)!, world.On(0).Grid);
                Check.True(Lattice.Same(at!.Value, stands), $"run {run}: {id} shown at {at}, stands at {stands}");
            }
        }

        Check.True(asked > 40 && moved > 40, $"{asked} asked, {moved} moved");
    }

    [Fact]
    public void S20904_a_drop_takes_the_very_search_the_gesture_held_and_finishes_it()
    {
        var random = new Random(4);
        var world = new World(Random(random, Qhd, fences: false), Full);
        var places = Gesture(random, world.On(0), Full);
        var settled = world.Scaled.Settle(world.View, world.Surfaces[0], places)!;
        Assert.False(settled.Search.Done);
        Assert.Null(settled.Place(places.Keys.First()));

        world.Change(on => Drop(on, Full, places, null));
        Assert.True(settled.Search.Done);
        Assert.All(places.Keys, id => Assert.True(Lattice.Same(settled.Place(id)!.Value, FenceCells.Standing(world.On(0).Find(id)!, world.On(0).Grid))));
    }

    [Fact]
    public void S20904_a_search_stopped_on_the_way_goes_on_to_the_same_places()
    {
        var random = new Random(5);
        for (var run = 0; run < 20; run++)
        {
            var world = new World(Random(random, Qhd, more: 6), Full);
            var places = Gesture(random, world.On(0), Full);
            var whole = new World(world.View, Full).Scaled.Settle(world.View, world.Surfaces[0], places)!;
            whole.Search.Finish();

            var broken = world.Scaled.Settle(world.View, world.Surfaces[0], places)!;
            broken.Search.Stop();
            broken.Search.Run();
            Assert.False(broken.Search.Done);
            broken.Search.Finish();
            Assert.All(places.Keys, id => Assert.Equal(whole.Place(id), broken.Place(id)));

            // Another place asked stops the one before.
            var first = places.Keys.First();
            var other = world.Scaled.Settle(world.View, world.Surfaces[0], new Dictionary<string, FracRect>(StringComparer.Ordinal) { [first] = world.On(0).Grid.Frac(new CellBox(1, 1, 12, 9)) })!;
            Assert.NotSame(broken.Search, other.Search);
        }
    }

    [Fact]
    public void S20904_a_display_of_the_designs_grid_or_a_finer_one_works_nothing_out()
    {
        var view = Random(new Random(6), Full, fences: false);
        foreach (var screen in new[] { Full, Qhd })
        {
            var world = new World(view, screen);
            Assert.Null(world.Scaled.Settle(view, world.Surfaces[0], Gesture(new Random(1), world.On(0), screen)));
        }

        // Nor one whose metrics have not settled.
        var early = new World(view, Screen(1366, 768));
        early.Surfaces = [early.Surfaces[0] with { Settled = false }];
        Assert.Null(early.Scaled.Settle(view, early.Surfaces[0], Gesture(new Random(1), early.On(0), Full)));
    }

    [Fact]
    public void S20904_a_placements_ghost_stands_where_the_widgets_land()
    {
        var random = new Random(7);
        var landed = 0;
        for (var run = 0; run < 60; run++)
        {
            var world = new World(Random(random, Qhd), Full);
            var shown = world.On(0);
            var card = shown.Widgets.FirstOrDefault(w => w.Config is not IDesktopItemConfig and not IHoldsDesktopItems);
            var payload = run % 2 == 0 || card is null
                ? PlacementPayload.ForNew(new WidgetPick(Clock), 300, 160)
                : PlacementPayload.FromView(shown, [card.Id], run % 4 == 1 ? PlacementMode.Move : PlacementMode.Copy, card.Id)!;
            var (x, y) = (0.1 + (0.8 * random.NextDouble()), 0.1 + (0.8 * random.NextDouble()));
            var sizes = new PlacementSizes(1);
            var ghost = payload.Plan(x, y, Full, sizes);
            var settled = world.Scaled.Settle(world.View, world.Surfaces[0], ghost)!;

            // A copy and a new widget have other ids at the press: it is the same search all the same.
            var plan = payload.Plan(x, y, Full, sizes);
            world.Scaled.Open(world.State, world.Surfaces);
            world.State.ApplyPlacement(plan, world.View.Id, v => world.Scaled.Edit(world.State, v, world.Surfaces[0]));
            world.Settle();
            world.Scaled.Close(world.State, world.Surfaces, edits: true);
            world.Refresh();

            Check.True(settled.Search.Done, $"run {run}: the landing asked another");
            for (var i = 0; i < plan.Added.Count; i++)
            {
                landed++;
                var stands = FenceCells.Standing(world.On(0).Find(plan.Added[i].Id)!, world.On(0).Grid);
                Check.True(Lattice.Same(settled.Place(ghost.Added[i].Id)!.Value, stands), $"run {run}: {plan.Added[i].Id}");
            }
        }

        Assert.True(landed >= 60);
    }
}
