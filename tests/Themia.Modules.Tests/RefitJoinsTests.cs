using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-14104] A refit keeps joined cards joined (owner, 2026-11-19: "the items have no spacing between them"; [S-2240]): when
/// a card's axis shrinks or grows on a config's refit ([S-2447]; a person's card grows from the thin row item's 30 to the row item's 60; a reading
/// over its graph 270 tall comes down to the 240 its gauge takes at 300 wide, [S-17100]), the cards
/// that touched its moved edge, and the cards touching those along the same axis, move with it by the same amount.
/// Nothing else moves; a move past the work area or into a card is kept back.
/// </summary>
public sealed class RefitJoinsTests
{
    private const double W = 2560, H = 1440;

    private static readonly SurfaceMetrics Real = new("home", new ScreenMetrics(W, H) { Allowed = new FracRect(0, 0, 1, 1392 / H) }, 1, Settled: true);

    private static WidgetInstance Card(string kind, double x, double y, double w, double h)
        => WidgetInstance.Create(new WidgetId(kind), new FracRect(x / W, y / H, w / W, h / H));

    private static AppState State(params WidgetInstance[] widgets)
    {
        var state = AppState.CreateDefault();
        state.Views.Clear();
        state.Views.Add(new ViewState { Id = "home", Name = "Home" }.Holding(widgets));
        return state;
    }

    /// <summary>Note the state, set a person's item base, refit: what the line on its page does.</summary>
    private static int Based(AppState state, WidgetInstance person, ItemBase item)
    {
        var notes = new SizingNotes();
        notes.NoteAll(state);
        ((IItemBase)person.Config).Base = item;
        return notes.Refit(state, [Real]);
    }

    /// <summary>Note the state, put a reading over its graph on the gauge, refit: a card whose height its shape holds comes down to it.</summary>
    private static int Gauged(AppState state, WidgetInstance reading)
    {
        var notes = new SizingNotes();
        notes.NoteAll(state);
        ((CpuConfig)reading.Config).Style = CpuStyle.Gauge;
        return notes.Refit(state, [Real]);
    }

    /// <summary>A reading over its graph, 300 x 270.</summary>
    private static WidgetInstance Graphed(double x, double y)
    {
        var reading = Card("cpu", x, y, 300, 270);
        ((CpuConfig)reading.Config).Style = CpuStyle.GraphBelow;
        return reading;
    }

    private static void Dip(double expected, double frac, double screen) => Assert.Equal(expected, frac * screen, 6);

    [Fact]
    public void S14104_a_card_under_one_that_grows_moves_down_with_its_foot_and_still_touches()
    {
        // A person on the thin row item (30) over a clock, a clock beside; put on the row item it is 60 tall.
        var person = Card("contact", 400, 300, 300, 30);
        ((IItemBase)person.Config).Base = ItemBase.Thin;
        var clock = Card("clock", 400, 330, 300, 130);
        var beside = Card("clock", 700, 300, 300, 130);
        var state = State(person, clock, beside);

        Assert.Equal(2, Based(state, person, ItemBase.Row));

        Dip(60, person.Rect.H, H);
        Dip(360, clock.Rect.Y, H);
        Dip(130, clock.Rect.H, H);
        Assert.Equal(person.Rect.Bottom, clock.Rect.Y, 9);

        // Nothing else moves: the card beside the person keeps its place.
        Dip(700, beside.Rect.X, W);
        Dip(300, beside.Rect.Y, H);
    }

    [Fact]
    public void S14104_a_chain_of_three_stays_joined_when_the_first_shrinks()
    {
        // A reading (270) over a metric over a clock; put on the gauge (240): both move up 30 and still touch.
        var reading = Graphed(400, 300);
        var metric = Card("cpuSpeed", 400, 570, 300, 30);
        var clock = Card("clock", 400, 600, 300, 130);
        var state = State(reading, metric, clock);

        Gauged(state, reading);

        Dip(240, reading.Rect.H, H);
        Dip(540, metric.Rect.Y, H);
        Dip(30, metric.Rect.H, H);
        Dip(570, clock.Rect.Y, H);
        Assert.Equal(reading.Rect.Bottom, metric.Rect.Y, 9);
        Assert.Equal(metric.Rect.Bottom, clock.Rect.Y, 9);
    }

    [Fact]
    public void S14104_a_move_past_the_work_area_or_into_a_card_is_kept_back()
    {
        // A person growing (30 to 60) whose card under it already stands on the layout's foot (shown nowhere, no taskbar).
        var person = Card("contact", 400, 1280, 300, 30);
        ((IItemBase)person.Config).Base = ItemBase.Thin;
        var clock = Card("clock", 400, 1310, 300, 130);
        Based(State(person, clock), person, ItemBase.Row);
        Dip(1310, clock.Rect.Y, H);

        // Shrinking a card whose follower would land on a card beside it: the follower stays.
        var shrinks = Graphed(400, 300);
        var under = Card("clock", 400, 570, 600, 130);
        var right = Card("clock", 700, 360, 300, 200);
        var blocked = State(shrinks, under, right);
        Gauged(blocked, shrinks);
        Dip(240, shrinks.Rect.H, H);
        Dip(570, under.Rect.Y, H);
    }
}
