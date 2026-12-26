using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24350] [S-24352] [S-24354] [S-24361] The Appearance page's own rules: the style tiles, how solid the cards are, the outline's boxes.</summary>
public sealed class AppearanceStyleTests
{
    [Fact]
    public void S24352_every_style_has_one_tile_the_eight_first_and_the_one_that_holds_always_in_sight()
    {
        Assert.Equal(DesignPresets.All.Select(p => p.Id).Order(), StyleTiles.Order.Order());
        Assert.Equal(DesignPresetId.Default, StyleTiles.Order[0]);

        var count = StyleTiles.Order.Count;
        Assert.Equal(Enumerable.Range(0, count), StyleTiles.Shown(count, 0, all: true));
        Assert.Equal(Enumerable.Range(0, 8), StyleTiles.Shown(count, -1, all: false));
        Assert.Equal(Enumerable.Range(0, 8), StyleTiles.Shown(count, 7, all: false));
        Assert.Equal([0, 1, 2, 3, 4, 5, 6, 12], StyleTiles.Shown(count, 12, all: false));
        Assert.Equal(DesignPresetId.Paper, StyleTiles.IdOf("appearance/style/Paper"));
        Assert.Null(StyleTiles.IdOf("appearance/style/custom"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S24350_the_slider_reads_back_what_it_sets_and_keeps_the_colour(bool dark)
    {
        foreach (var preset in DesignPresets.All)
        {
            var design = new DesignState();
            DesignPresets.Apply(design, preset.Id);
            var colours = CardSolidity.Colours(design);
            foreach (var solid in new[] { 0.3, 1, 0, 0.6 })
            {
                CardSolidity.Set(design, solid, dark);
                Assert.Equal(solid, CardSolidity.Of(design, dark), 3);
                Assert.True(colours.SameAs(CardSolidity.Colours(design)), $"{preset.Id} at {solid}: its colour went");
            }
        }
    }

    [Fact]
    public void S24350_back_at_its_own_strength_the_theme_card_is_the_default_again()
    {
        var design = new DesignState();
        var own = CardSolidity.Of(design, dark: true);
        CardSolidity.Set(design, 1, dark: true);
        Assert.NotEqual(FillKind.Default, design.Background.Kind);
        CardSolidity.Set(design, own, dark: true);
        Assert.Equal(FillKind.Default, design.Background.Kind);
        Assert.Equal(DesignPresetId.Default, DesignPresets.Match(design));
    }

    [Fact]
    public void S24350_a_colour_given_to_cards_that_are_not_there_brings_them_back()
    {
        var design = new DesignState { Background = FillChoice.Transparent() };
        CardSolidity.SetColour(design, ColourPair.Of("#204060"), dark: true);
        Assert.Equal(1, CardSolidity.Of(design, dark: true));
        Assert.Equal("#204060", CardSolidity.Colour(design, dark: true));
    }

    [Fact]
    public void S24354_glass_is_its_own_in_the_middle_and_only_gets_more_clouded()
    {
        var tokens = new LookTokens();
        Assert.Equal(0.5, CardSolidity.OfGlass(tokens));
        CardSolidity.SetGlass(tokens, 0.5);
        Assert.All(LookTokens.Numbers, n => Assert.Equal(n.Default, n.Get(tokens), 6));

        (double, double, double, double) Tint() => (tokens.GlassTintLightMin, tokens.GlassTintLightMax, tokens.GlassTintDarkMin, tokens.GlassTintDarkMax);
        CardSolidity.SetGlass(tokens, 0);
        var before = Tint();
        for (var at = 0.05; at <= 1.001; at += 0.05)
        {
            CardSolidity.SetGlass(tokens, at);
            var now = Tint();
            Assert.True(now.Item1 > before.Item1 && now.Item2 > before.Item2 && now.Item3 > before.Item3 && now.Item4 > before.Item4, $"at {at:0.00}");
            Assert.True(now.Item1 <= now.Item2 && now.Item3 <= now.Item4, $"at {at:0.00}: the calm end is past the busy one");
            Assert.Equal(at, CardSolidity.OfGlass(tokens), 3);
            before = now;
        }
    }

    [Fact]
    public void S24361_parts_that_nearly_touch_share_one_box_and_empty_ones_have_none()
    {
        // Three in a row, the middle one last: it joins the other two.
        var boxes = OutlineBoxes.Merged([new(0, 0, 10, 10), new(28, 0, 10, 10), new(14, 0, 10, 10), new(0, 100, 10, 10), new(50, 50, 0, 10)], 4);
        Assert.Equal([new DipRect(0, 0, 38, 10), new DipRect(0, 100, 10, 10)], boxes);
        Assert.Equal(4, OutlineBoxes.Merged([new(0, 0, 10, 10), new(28, 0, 10, 10), new(14, 0, 10, 10), new(0, 100, 10, 10)], 3).Count);
    }

    [Fact]
    public void S24361_of_too_many_boxes_the_largest_are_kept_in_reading_order()
    {
        var boxes = OutlineBoxes.Merged(Enumerable.Range(1, 12).Select(i => new DipRect(0, i * 100, i, 10)), 0);
        Assert.Equal(Enumerable.Range(5, 8).Select(i => i * 100.0), boxes.Select(b => b.Y));
    }

    [Fact]
    public void S24361_the_label_stands_over_a_box_with_room_and_never_leaves_the_preview()
    {
        Assert.Equal(new DipPoint(30, 80), OutlineBoxes.Label([new(30, 100, 50, 20)], 60, 20, 200));
        Assert.Equal(new DipPoint(140, 80), OutlineBoxes.Label([new(180, 100, 20, 20)], 60, 20, 200));

        // No room over the first: the next with some, never over another box; else inside the first.
        Assert.Equal(new DipPoint(100, 80), OutlineBoxes.Label([new(0, 5, 50, 20), new(100, 100, 50, 20)], 60, 20, 200));
        Assert.Equal(new DipPoint(0, 5), OutlineBoxes.Label([new(0, 5, 50, 90), new(0, 100, 50, 20)], 60, 20, 200));
    }
}
