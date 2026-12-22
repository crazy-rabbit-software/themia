using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Tests;

/// <summary>[S-20160]..[S-20169] [S-20290]..[S-20295] Rolling up, the overview and where a head stands: the pure rules.</summary>
public sealed class RollUpsTests
{
    private static readonly ScreenMetrics Screen = new(1920, 1080);

    private static GridSpace Grid => GridGeometry.GridDims(Screen);

    /// <summary>A headed widget that is no fence.</summary>
    private sealed class Listed : WidgetConfig, IHeaded
    {
        public HeadConfig Head { get; set; } = new();

        public override WidgetConfig Clone() => new Listed { Head = Head.Clone() };
    }

    private static HeadConfig Up(HeadPlace place = HeadPlace.Top) => new() { RollUp = true, RolledUp = true, Place = place };

    // ---- the state ---------------------------------------------------------------------------------

    [Fact]
    public void S20161_switched_off_nothing_rolls_it_up_and_a_rolled_up_one_stands_open()
    {
        // Failed first: the option only took the click away; the card's menu still rolled it and a rolled-up fence stayed so.
        var head = Up();
        RollUps.Allow(head, on: false);
        Assert.False(head.RolledUp);
        Assert.False(RollUps.Roll(head, up: true));
        Assert.False(RollUps.IsUp(head));
        Assert.False(RollUps.Peek(head, open: true));
    }

    [Fact]
    public void S20163_open_for_now_is_never_the_stored_state()
    {
        // Failed first: the pointer opening a fence wrote it open; an app closed then opened it for good.
        var head = Up();
        Assert.True(RollUps.Peek(head, open: true));
        Assert.False(RollUps.IsUp(head));
        Assert.True(head.RolledUp);
        Assert.False(head.Clone().Peeking);
        Assert.True(RollUps.IsUp(head.Clone()));
        Assert.True(RollUps.Peek(head, open: false));
        Assert.True(RollUps.IsUp(head));

        // A click while it stands open for now keeps it open.
        RollUps.Peek(head, open: true);
        Assert.True(RollUps.Roll(head, up: false));
        Assert.Equal((false, false), (head.RolledUp, head.Peeking));
    }

    [Fact]
    public void S20293_a_hidden_head_rolls_nothing_up()
    {
        var head = Up();
        RollUps.Stand(head, HeadPlace.Hidden);
        Assert.False(head.RolledUp);
        Assert.False(RollUps.Rolls(head));
        Assert.False(RollUps.Roll(head, up: true));

        // The option is kept for when the head comes back.
        RollUps.Stand(head, HeadPlace.Bottom);
        Assert.True(RollUps.Roll(head, up: true));
    }

    [Fact]
    public void S20160_a_hand_edited_head_is_made_whole()
    {
        var config = new Listed { Head = null! };
        Assert.Single(RollUps.Repair(config, "x"));
        Assert.False(config.Head.RollUp);

        config.Head = new HeadConfig { Place = (HeadPlace)9, RolledUp = true, Title = "  a\nb " };
        Assert.Equal(3, RollUps.Repair(config, "x").Count());
        Assert.Equal((HeadPlace.Top, false, "ab"), (config.Head.Place, config.Head.RolledUp, config.Head.Title));
        Assert.Empty(RollUps.Repair(config, "x"));
    }

    // ---- open for now ([S-20163]) ------------------------------------------------------------------

    [Fact]
    public void S10913_the_pointer_opens_it_and_leaving_ends_it()
    {
        var peek = new HeadPeek { Inside = true };
        Assert.True(peek.Step(rolledUp: true, hoverPeek: true, searching: false, held: false));
        Assert.Null(peek.Step(true, true, false, false));
        peek.Inside = false;
        Assert.False(peek.Step(true, true, false, false));

        peek.Inside = true;
        Assert.Null(peek.Step(true, hoverPeek: false, false, false));
        Assert.Null(peek.Step(rolledUp: false, true, false, false));
    }

    [Fact]
    public void S20163_what_held_it_open_letting_go_rolls_it_up_again()
    {
        // Failed first: a fence left while its rename box was open stopped listening and stayed open.
        var peek = new HeadPeek { Inside = true };
        peek.Step(true, true, false, false);
        peek.Inside = false;
        Assert.Null(peek.Step(true, true, false, held: true));
        Assert.False(peek.Step(true, true, false, held: false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S20454_what_opened_under_a_held_icon_rolls_up_when_it_is_carried_off(bool pointerTold)
    {
        // Failed first: the drag that carries the icon counted as one begun in the fence, and held it open wherever it went.
        var peek = new HeadPeek();
        peek.CarriedOver();
        Assert.True(peek.Step(true, hoverPeek: true, false, held: false, dragging: true));
        Assert.Null(peek.Step(true, true, false, false, dragging: true));

        // Off it by the pointer's own place or by the word of what carries it, whichever comes first; the other then asks nothing.
        peek.Inside = false;
        Assert.False(peek.Step(true, true, false, false, dragging: true));
        if (pointerTold)
        {
            Assert.Null(peek.Step(true, true, false, false, dragging: true));
        }

        peek.CarriedOff();
        Assert.False(peek.Carried);
    }

    [Fact]
    public void S20454_a_drag_begun_in_it_still_holds_it_open_and_a_new_card_starts_clean()
    {
        var peek = new HeadPeek { Inside = true };
        peek.Step(true, true, false, false);
        peek.CarriedOver();
        peek.Inside = false;
        Assert.Null(peek.Step(true, true, false, false, dragging: true));
        Assert.False(peek.Step(true, true, false, false, dragging: false));

        // Its card taken away under a held icon: the next step opens nothing.
        peek.CarriedOver();
        peek.Step(true, true, false, false, dragging: true);
        peek.Left();
        Assert.Null(peek.Step(true, true, false, false, dragging: true));
    }

    [Fact]
    public void S20164_a_search_opens_a_rolled_up_widget_until_it_closes()
    {
        // Failed first: with the pointer's opening off, the search of a rolled-up fence found into a body nobody saw.
        var peek = new HeadPeek();
        Assert.True(peek.Step(true, hoverPeek: false, searching: true, held: false));
        Assert.False(peek.Step(true, false, searching: false, held: false));
    }

    // ---- the overview ([S-20165]) ------------------------------------------------------------------

    [Fact]
    public void S20453_the_title_stands_whole_and_the_icons_go_one_by_one()
    {
        // A wide head: beside the whole title.
        Assert.Equal(5, HeadOverview.Icons(400, 60, 5));
        var many = HeadOverview.Icons(400, 60, 100);
        Assert.InRange(HeadOverview.Width(many), 0, 400 - 60 - HeadLayout.PartGap);
        Assert.True(HeadOverview.Width(many + 1) > 400 - 60 - HeadLayout.PartGap || many == HeadOverview.Most);

        // Failed first: Screen time apps at its least width was cut to "Screen time ap…" for three icons.
        var title = 100 + HeadLayout.PartGap;
        Assert.Equal(3, HeadOverview.Icons(title + HeadOverview.Width(3), 100, 5));
        Assert.Equal(2, HeadOverview.Icons(title + HeadOverview.Width(3) - 1, 100, 5));
        Assert.Equal(1, HeadOverview.Icons(title + HeadOverview.Icon, 100, 5));
        Assert.Equal(0, HeadOverview.Icons(title + HeadOverview.Icon - 1, 100, 5));

        // A title that is cut anyway leaves none.
        Assert.Equal(0, HeadOverview.Icons(200, 500, 10));
        Assert.Equal(0, HeadOverview.Icons(400, 60, 0));
    }

    [Fact]
    public void S20453_a_number_stands_beside_the_whole_title_or_not_at_all()
    {
        var room = 100 + HeadLayout.PartGap + 30;
        Assert.True(HeadOverview.Fits(room, 100, 30));
        Assert.False(HeadOverview.Fits(room - 1, 100, 30));
        Assert.False(HeadOverview.Fits(200, 500, 30));
    }

    [Fact]
    public void S20167_the_hairline_stands_on_an_open_card_alone()
    {
        Assert.True(HeadLayout.Divided(WidgetGround.Card, rolledUp: false));
        Assert.False(HeadLayout.Divided(WidgetGround.Transparent, rolledUp: false));
        Assert.False(HeadLayout.Divided(WidgetGround.Card, rolledUp: true));
    }

    // ---- where it stands ([S-20290]) ---------------------------------------------------------------

    [Fact]
    public void S20290_a_hidden_head_takes_no_band_and_one_at_the_foot_the_same()
    {
        var body = WidgetSizing.Range(new(220, 60), new(300, 200), new(800, 640));
        Assert.Equal(HeadLayout.Over(body, new HeadConfig()), HeadLayout.Over(body, new HeadConfig { Place = HeadPlace.Bottom }));
        Assert.Equal(body, HeadLayout.Over(body, new HeadConfig { Place = HeadPlace.Hidden }));

        var card = new WidgetArea(300, 200);
        Assert.Equal(card, HeadLayout.Body(card, 1, HeadPlace.Hidden));
        Assert.Equal(HeadLayout.Body(card, 1), HeadLayout.Body(card, 1, HeadPlace.Bottom));
        Assert.True(HeadLayout.Body(card, 1).Height < card.Height);
    }

    // ---- where a rolled-up widget stands ([S-20162], [S-20292]) ------------------------------------

    [Theory]
    [InlineData(HeadPlace.Top)]
    [InlineData(HeadPlace.Bottom)]
    public void S20292_rolled_up_it_keeps_the_edge_its_head_is_on_and_a_move_keeps_its_open_height(HeadPlace place)
    {
        var open = Grid.Frac(new CellBox(10, 10, 30, 20));
        var widget = new WidgetInstance { Id = "w", Config = new Listed { Head = Up(place) }, Rect = open };
        var up = FenceCells.Standing(widget, Grid);
        Assert.True(up.H < open.H);
        Assert.Equal(place == HeadPlace.Top ? open.Y : open.Bottom, place == HeadPlace.Top ? up.Y : up.Bottom, 9);

        // Landing where it stands changes nothing; moved, the open box moves with it.
        var landed = FenceCells.Landed(widget, up);
        Assert.Equal((open.X, open.W, open.H), (landed.X, landed.W, landed.H));
        Assert.Equal(open.Y, landed.Y, 9);
        widget.Rect = FenceCells.Landed(widget, up with { Y = up.Y + (2.0 / Grid.Rows) });
        Assert.Equal(open.Y + (2.0 / Grid.Rows), widget.Rect.Y, 9);
        Assert.Equal(open.H, widget.Rect.H, 9);
    }

    [Theory]
    [InlineData(HeadPlace.Top)]
    [InlineData(HeadPlace.Bottom)]
    public void S20510_rolled_up_a_card_is_painted_where_it_is_hit(HeadPlace place)
    {
        // As the desktop asks: the stored box, and the limits its card takes (its head's rows tall while rolled up).
        var open = Grid.Frac(new CellBox(10, 10, 30, 20));
        var config = new Listed { Head = Up(place) };
        var own = new SizeLimits(new AxisLimits(5.0 / Grid.Cols, 40.0 / Grid.Cols, Grid.Cols), new AxisLimits(5.0 / Grid.Rows, 40.0 / Grid.Rows, Grid.Rows));
        var limits = FenceCells.Standing(own, config, Screen);
        var stands = FenceCells.Standing(open, config, Grid);
        Assert.True(Lattice.Same(stands, FenceCells.Painted(open, limits, config, Screen)));

        // Moved, it is asked for in the box it stands in already.
        Assert.True(Lattice.Same(stands, FenceCells.Painted(stands, limits, config, Screen)));

        // Its width is fitted still, and an open one's whole box is.
        Assert.Equal(40.0 / Grid.Cols, FenceCells.Painted(open with { W = 60.0 / Grid.Cols }, limits, config, Screen).W, 9);
        config.Head.RolledUp = false;
        Assert.Equal(40.0 / Grid.Rows, FenceCells.Painted(open with { H = 60.0 / Grid.Rows }, own, config, Screen).H, 9);
    }

    [Fact]
    public void S20291_a_fences_icons_stand_over_a_title_bar_at_the_foot_and_from_the_top_without_one()
    {
        var fence = new FracRect(0.2, 0.2, 0.3, 0.4);
        FenceGrid.Layout Body(HeadPlace place) => FenceCells.Of(fence, new FenceFake { Head = new() { Place = place } }, Screen);
        var title = FenceCells.TitleHeight(Screen);
        Assert.Equal(fence.Y + title, FenceCells.Cell(Body(HeadPlace.Top), 0).Y, 9);
        Assert.Equal(fence.Y, FenceCells.Cell(Body(HeadPlace.Bottom), 0).Y, 9);
        Assert.Equal(fence.Y, FenceCells.Cell(Body(HeadPlace.Hidden), 0).Y, 9);
        Assert.Equal(Body(HeadPlace.Top).Height, Body(HeadPlace.Bottom).Height, 9);
        Assert.Equal(Body(HeadPlace.Top).Height + title, Body(HeadPlace.Hidden).Height, 9);
    }
}
