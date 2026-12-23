using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20700]..[S-20702] The forms of a single item's tile, from the least size to the largest and at every shape.</summary>
public sealed class TileFormsTests
{
    /// <summary>A short value with its name: a temperature, a load.</summary>
    private static readonly TileParts Short = new()
    {
        Lead = 20, TileLead = true, Value = 56, Text = 29, Figure = 17, Unit = 13, Title = 80, TileText = 14,
    };

    /// <summary>A value the tile's own band cuts: a public address.</summary>
    private static readonly TileParts Long = Short with { Value = 190, Text = 96, Figure = 96, Unit = 0, Title = 90, Subtitle = 80, Cut = true };

    /// <summary>A meter: a bar and a second line.</summary>
    private static readonly TileParts Meter = Short with { Subtitle = 82, Bar = true };

    /// <summary>A timer: its value and three buttons.</summary>
    private static readonly TileParts Timer = Short with { Value = 78, Text = 40, Figure = 40, Unit = 0, Title = 52, Control = 74, ControlHeight = 22, ControlGlyph = 16 };

    /// <summary>A switch and no value: an alarm's.</summary>
    private static readonly TileParts Switch = Short with { Value = 0, Text = 0, Figure = 0, Unit = 0, TileText = 0, Control = 40, ControlHeight = 20, ControlGlyph = 20 };

    /// <summary>A name with no lead and nothing else.</summary>
    private static readonly TileParts Name = new() { Title = 120 };

    public static TheoryData<string> Kinds => ["short", "long", "meter", "timer", "switch", "name"];

    private static TileParts Of(string kind) => kind switch { "short" => Short, "long" => Long, "meter" => Meter, "timer" => Timer, "switch" => Switch, _ => Name };

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20700_at_its_natural_size_it_is_the_tile_a_grid_draws(string kind)
        => Assert.Equal(new TileFit(new TileForm(TileShows.Whole, TileShape.Tile), 1), TileForms.Fit(Of(kind), TileLayout.Width, TileLayout.Natural));

    [Theory]
    [InlineData(20, 20, TileShows.Figure, TileShape.Line)]
    [InlineData(80, 20, TileShows.Brief, TileShape.Line)]
    [InlineData(600, 20, TileShows.Whole, TileShape.Line)]
    [InlineData(30, 400, TileShows.Brief, TileShape.Column)]
    [InlineData(60, 160, TileShows.Brief, TileShape.Column)]
    [InlineData(120, 240, TileShows.Whole, TileShape.Stack)]
    [InlineData(300, 100, TileShows.Whole, TileShape.Side)]
    [InlineData(120, 100, TileShows.Whole, TileShape.Tile)]
    [InlineData(400, 400, TileShows.Whole, TileShape.Stack)]
    public void S20700_a_card_far_from_its_shape_stands_its_parts_another_way(double width, double height, TileShows shows, TileShape shape)
        => Assert.Equal(new TileForm(shows, shape), TileForms.Fit(Short, width, height).Form);

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20700_every_box_shows_something_legible_inside_it(string kind)
    {
        var parts = Of(kind);
        foreach (var width in new[] { 20.0, 30, 40, 60, 80, 110, 160, 240, 300, 600, 800, 3840 })
        {
            foreach (var height in new[] { 20.0, 30, 40, 60, 80, 100, 160, 240, 400, 800, 2160 })
            {
                var fit = TileForms.Fit(parts, width, height);
                var need = TileForms.Need(parts, fit.Form)!.Value;
                var least = need.Cut > 0 ? Math.Min(need.Cut, need.Width) : need.Width;
                Assert.True(least * fit.Scale <= width - (2 * need.InsetAt(width)) + 0.001, $"{width}x{height} {fit}");
                Assert.True(need.Height * fit.Scale <= height - (2 * need.InsetAt(height)) + 0.001, $"{width}x{height} {fit}");
                if (width >= 80 && height >= 30)
                {
                    Assert.True(FormFit.Legible(need, fit.Scale), $"{width}x{height} {fit}");
                    Assert.NotEqual(TileShows.Mark, fit.Form.Shows);
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20700_a_wider_and_taller_card_never_says_less(string kind)
    {
        var parts = Of(kind);
        for (var side = 20.0; side < 800; side += 10)
        {
            foreach (var shape in new[] { 0.25, 1.0, 4.0 })
            {
                var small = TileForms.Fit(parts, side, Math.Max(20, side * shape)).Form.Shows;
                var large = TileForms.Fit(parts, side + 10, Math.Max(20, (side + 10) * shape)).Form.Shows;
                Assert.True(large <= small, $"{side} {shape}: {small} to {large}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20700_a_forms_parts_stand_inside_its_block_and_on_none_other(string kind)
    {
        var parts = Of(kind);
        foreach (var shows in Enum.GetValues<TileShows>())
        {
            foreach (var shape in new[] { TileShape.Stack, TileShape.Narrow, TileShape.Side, TileShape.Line, TileShape.Column })
            {
                var form = new TileForm(shows, shape);
                if (TileForms.Need(parts, form) is null || (shape == TileShape.Column && shows != TileShows.Brief))
                {
                    continue;
                }

                var plan = TileForms.Lay(parts, form);
                var boxes = new[] { plan.Lead, plan.Value, plan.Title, plan.Subtitle, plan.Bar, plan.Control }.Where(b => b.Width > 0).ToList();
                Assert.NotEmpty(boxes);
                Assert.All(boxes, b => Assert.True(b.X >= -0.001 && b.Y >= -0.001 && b.X + b.Width <= plan.Width + 0.001 && b.Y + b.Height <= plan.Height + 0.001, $"{form} {b}"));
                for (var i = 0; i < boxes.Count; i++)
                {
                    for (var j = i + 1; j < boxes.Count; j++)
                    {
                        var (a, b) = (boxes[i], boxes[j]);
                        Assert.True(a.X + a.Width <= b.X + 0.001 || b.X + b.Width <= a.X + 0.001 || a.Y + a.Height <= b.Y + 0.001 || b.Y + b.Height <= a.Y + 0.001, $"{form} {a} {b}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S20700_a_control_outlasts_the_lead_and_the_value_outlasts_the_control()
    {
        var plan = TileForms.Lay(Timer, new TileForm(TileShows.Brief, TileShape.Line));
        Assert.True(plan.Control.Width > 0 && plan.Value.Width > 0);
        Assert.Equal(0, plan.Lead.Width);
        Assert.Equal(TileShows.Value, TileForms.Fit(Timer, 60, 20).Form.Shows);
    }

    [Fact]
    public void S20701_a_text_the_tile_cuts_is_whole_where_another_shape_holds_it()
    {
        // Cut in its own shape at the natural size, as in a grid; whole once a card has the room for it.
        Assert.Equal(TileShape.Tile, TileForms.Fit(Long, 110, 100).Form.Shape);
        foreach (var (width, height) in new[] { (120.0, 240.0), (240, 120), (300, 100), (400, 400), (800, 200), (800, 800) })
        {
            var fit = TileForms.Fit(Long, width, height);
            Assert.NotEqual(TileShape.Tile, fit.Form.Shape);
            Assert.Equal(TileShows.Whole, fit.Form.Shows);
            Assert.True(fit.Scale >= 0.8, $"{width}x{height} {fit}");
        }
    }

    [Fact]
    public void S20703_a_short_value_is_said_where_its_kinds_widest_has_no_room()
    {
        var countdown = Short with { Value = 150, Text = 76, Figure = 76, Unit = 0, NowText = 38, NowFigure = 38 };
        Assert.Equal(TileShows.Mark, TileForms.Fit(countdown with { NowText = 0, NowFigure = 0 }, 40, 40).Form.Shows);
        foreach (var (width, height) in new[] { (40.0, 40.0), (40, 20) })
        {
            var fit = TileForms.Fit(countdown, width, height);
            Assert.True(fit is { Now: true, Form.Shows: TileShows.Value, Scale: <= 1 } && 38 * fit.Scale <= width, $"{fit}");
        }

        // Where the widest fits, it is what is measured.
        Assert.False(TileForms.Fit(countdown, 110, 100).Now);
        Assert.False(TileForms.Fit(countdown, 20, 20).Now);
    }

    [Fact]
    public void S20702_the_status_mark_keeps_the_corner_where_it_is_clear_and_else_stands_before_the_block()
    {
        const double mark = 24;

        // The tile's own head band places it.
        Assert.Equal(TileForms.Fit(Short, 110, 100), TileForms.Fit(Short, 110, 100, mark));

        // A tall card: the corner is clear of the block.
        Assert.False(TileForms.Fit(Short, 120, 400, mark).Marked);

        // A strip: the block starts after it, and still says its value.
        var strip = TileForms.Fit(Short, 100, 30, mark);
        Assert.True(strip.Marked && strip.Shift == mark && strip.Form.Shows <= TileShows.Value, $"{strip}");

        // A column narrower than the corner's glyph and its inset: it would be drawn cut, so it goes.
        Assert.True(TileForms.Fit(Short, 20, 80, mark) is { Marked: true, Shift: 0 });

        // The least card: the value stays, the mark gives way.
        var least = TileForms.Fit(Short, 20, 20, mark);
        Assert.Equal((0.0, TileShows.Figure), (least.Shift, least.Form.Shows));
    }
}
