using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-14104] A refit keeps joined cards joined (owner, 2026-11-19: "the items have no spacing between them"; [S-2240]): when
/// a card's axis shrinks or grows on a config's refit ([S-2447]; a person's card on the thin row item is 30 tall, on the row item 60), the cards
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
        // A person (60) over a metric over a clock; put on the thin row item (30): both move up 30 and still touch.
        var person = Card("contact", 400, 300, 300, 60);
        var metric = Card("cpuSpeed", 400, 360, 300, 30);
        var clock = Card("clock", 400, 390, 300, 130);
        var state = State(person, metric, clock);

        Based(state, person, ItemBase.Thin);

        Dip(30, person.Rect.H, H);
        Dip(330, metric.Rect.Y, H);
        Dip(30, metric.Rect.H, H);
        Dip(360, clock.Rect.Y, H);
        Assert.Equal(person.Rect.Bottom, metric.Rect.Y, 9);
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
        var shrinks = Card("contact", 400, 300, 300, 60);
        var under = Card("clock", 400, 360, 600, 130);
        var right = Card("clock", 700, 150, 300, 200);
        var blocked = State(shrinks, under, right);
        Based(blocked, shrinks, ItemBase.Thin);
        Dip(30, shrinks.Rect.H, H);
        Dip(360, under.Rect.Y, H);
    }
}
