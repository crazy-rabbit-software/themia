using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.WeatherNow.Tests;

/// <summary>[S-11100] [S-11101] The weather's reading: one thing in three looks, Standard an item, the others one height, 140..320 wide.</summary>
public sealed class WeatherNowTests
{
    private static readonly WidgetDescriptor Kind = new WeatherNowModule().Descriptor;

    private static WidgetSizing Of(WeatherNowStyle style) => Kind.Sizing(new WeatherNowConfig { Style = style });

    [Fact]
    public void S13904_it_is_called_weather_summary_in_every_language()
    {
        Assert.Equal(("Weather summary", "Wetterübersicht"), (Kind.Label.Text(Locale.En), Kind.Label.Text(Locale.De)));
        Assert.All(Enum.GetValues<Locale>(), locale => Assert.False(string.IsNullOrWhiteSpace(Kind.Label.Text(locale))));
    }

    [Fact]
    public void S11101_standard_is_one_item_tall_from_its_least_width_to_a_relaxed_most()
    {
        var sizing = Of(WeatherNowStyle.Standard);
        Assert.Equal(Themia.Sdk.Items.ItemLayout.Face(WeatherNowStyles.Shape, 0, 0).Natural.Height, sizing.Natural.Height);
        Assert.True(sizing.FixedHeight);
        Assert.True(sizing.Min.Width >= Themia.Sdk.Items.ItemLayout.LeastWidth && sizing.Max.Width > sizing.Natural.Width);
        Assert.Empty(sizing.Problems());
        Assert.Null(WeatherNowStyles.Face(new WeatherNowConfig()));
    }

    [Fact]
    public void S723_standard_is_an_item_the_kinds_name_over_the_condition_how_it_feels_and_today_and_the_temperature_at_its_end()
    {
        var reading = new CurrentWeather(7.4, 4.6, 80, 10, 3) { Days = [new ForecastDay(new DateOnly(2026, 12, 8), 3, 2.2, 9.6, 0)] };
        var item = WeatherNowItems.Item(Locale.En, reading, TemperatureUnit.Celsius);

        // The kind's own name is the title (the owner's single readings), the condition leads the line.
        Assert.Equal(Kind.Label.Text(Locale.En), item.Title);
        Assert.Equal($"{WeatherReport.Describe(3)} · Feels 5° · 10° / 2°", item.Subtitle);
        Assert.Equal(("7", "°C"), (item.End!.Value, item.End.Unit));
        Assert.Equal(WeatherGlyph.Of(WeatherReport.Look(3)), item.Lead!.Glyph);
        Assert.Null(item.Bar);

        // A part the reply has none of takes no room: no feels-like, no day.
        Assert.Equal(WeatherReport.Describe(3), WeatherNowItems.Line(Locale.En, new CurrentWeather(7, null, null, null, 3)));
    }

    [Fact]
    public void S723_with_no_reading_the_item_keeps_its_title_over_why_and_the_readings_unit()
    {
        // WR-10, WR-11: the same two-line item as a reading's, never a status line alone; the unit stays the reading's.
        var nothing = WeatherNowItems.Nothing(Locale.En, "No network", TemperatureUnit.Celsius);
        Assert.Equal(Kind.Label.Text(Locale.En), nothing.Title);
        Assert.Equal("No network", nothing.Subtitle);
        Assert.Equal(("--", "°C"), (nothing.End!.Value, nothing.End.Unit));
        Assert.Equal("°F", WeatherNowItems.Nothing(Locale.En, "No network", TemperatureUnit.Fahrenheit).End!.Unit);
    }

    [Fact]
    public void S11101_the_scaled_styles_are_one_height_their_content_in_the_inset_and_140_to_320_wide()
    {
        // [S-17840] Whole cells (WR-6): the inset, the content, the inset, up to the next cell.
        Assert.Equal(80, Of(WeatherNowStyle.LargeIcon).Natural.Height);
        Assert.Equal(60, Of(WeatherNowStyle.Minimal).Natural.Height);
        var grid = Themia.Core.Widgets.ItemGrid.Default();
        foreach (var style in WeatherNowStyles.Scaling)
        {
            var sizing = Of(style);
            // [S-12833] One height at its natural size; it scales down as one, [S-17842] every part kept.
            Assert.True(sizing.Min.Height < sizing.Natural.Height && !sizing.FixedWidth, $"{style}");

            // Relaxed, [S-12411]: twice its natural on each axis, never under the content's 320; its least its whole face's
            // least box in the inset ([S-16456]: the mark's room beside it), in whole cells.
            var least = WeatherNowStyles.Least(new WeatherNowConfig { Style = style });
            Assert.Equal((grid.Whole(Math.Max(WidgetSizing.LeastScaled, least.Width + 24)), Math.Max(320.0, SizeStretch.Ceiling)), (sizing.Min.Width, sizing.Max.Width));
            Assert.Equal(grid.Whole(Math.Max(WidgetSizing.LeastScaled, least.Height + 24)), sizing.Min.Height);
            Assert.Equal(SizeStretch.Ceiling, sizing.Max.Height);
            Assert.Empty(sizing.Problems());
        }
    }

    [Fact]
    public void S16447_with_no_reading_each_style_keeps_its_face()
    {
        Assert.Equal(new UnreadFace(true), WeatherNowStyles.Unread(WeatherNowStyle.LargeIcon));
        Assert.Equal(new UnreadFace(false), WeatherNowStyles.Unread(WeatherNowStyle.Minimal));
    }

    [Fact]
    public void S16455_no_reading_says_why_under_the_face_where_the_face_keeps_its_own_size()
    {
        // "--" held to two figures: a reading's height, about the dashes' width (so a centred face stays centred).
        Assert.Equal(2, WeatherNowStyles.UnreadHold.Length);
        Assert.All(WeatherNowStyles.UnreadHold, c => Assert.True(char.IsDigit(c)));

        foreach (var style in WeatherNowStyles.Scaling)
        {
            var config = new WeatherNowConfig { Style = style };
            var natural = Of(style).Natural;

            // The line stands under the face only where the face keeps its own size over it: never made small by its why.
            var under = WeatherNowStyles.WhyUnder(config, natural.Width - 24, natural.Height - 24);
            Assert.Equal(natural.Height - 24 >= WeatherNowStyles.UnreadInk(style) + WhyLine.Band, under);
            Assert.True(WeatherNowStyles.WhyUnder(config, 876, 276), $"{style}");
            Assert.False(WeatherNowStyles.WhyUnder(config, double.NaN, 276), $"{style}");
        }

        // Minimal's and Large icon's natural cards say it by the mark.
        Assert.False(WeatherNowStyles.WhyUnder(new WeatherNowConfig { Style = WeatherNowStyle.Minimal }, 116, 36));
        Assert.False(WeatherNowStyles.WhyUnder(new WeatherNowConfig { Style = WeatherNowStyle.LargeIcon }, 176, 52));
    }

    [Fact]
    public void S16455_the_face_and_its_why_stand_together_centred_in_the_card()
    {
        // A face the width stops leaves height: shared alike over the face and under the why's line (WhyLine.Spare), never
        // between them (900 x 300 stood the why 139 under the face, at the foot).
        var spare = WhyLine.Spare(876, 276 - WhyLine.Band, 100, 30, most: 5);
        Assert.Equal((276 - WhyLine.Band - 150) / 2, spare, 6);

        // A face the height stops leaves none: it stands on the line, the line on the inset.
        Assert.Equal(0, WhyLine.Spare(876, 40, 100, 30), 6);
    }

    [Fact]
    public void S16456_the_least_card_keeps_the_mark_beside_the_face()
    {
        foreach (var style in WeatherNowStyles.Scaling)
        {
            var config = new WeatherNowConfig { Style = style };
            var sizing = Of(style);
            var face = WeatherNowStyles.Face(config)!;

            // [S-17842] The least card holds the whole face, its smallest text at the floor (WR-18: no part gives way), and the
            // mark's room beside it, at its start too, in whole cells (WR-6).
            Assert.True(sizing.Min.Width - 24 >= face.WholeLeastBox().Width + (2 * WeatherNowStyles.MarkRoom) - 0.01, $"{style}");
            Assert.Equal(Themia.Core.Widgets.ItemGrid.Default().Whole(Math.Max(WidgetSizing.LeastScaled, face.WholeLeastBox().Height + 24)), sizing.Min.Height);

            // There the mark never gives way: a stale reading or no reading says so beside the face (it was dropped at 39 x 32).
            var block = new SizeDip(sizing.Natural.Width - 24, sizing.Natural.Height - 24);
            var place = WeatherNowStyles.Mark(sizing.Min.Width - 24, sizing.Min.Height - 24, block, face.LeastBox(), WeatherNowStyles.MarkRoom, 4 + 16);
            Assert.NotEqual(MarkPlace.Yields, place);

            // And the why is that mark there, not a line: the least card cannot hold the line under the face.
            Assert.False(WeatherNowStyles.WhyUnder(config, sizing.Min.Width - 24, sizing.Min.Height - 24), $"{style}");
        }
    }

    [Fact]
    public void S16454_the_summary_centres_until_an_alignment_is_chosen()
    {
        foreach (var style in Enum.GetValues<WeatherNowStyle>())
        {
            Assert.Equal(ContentAlign.Center, ((IContentAligned)new WeatherNowConfig { Style = style }).DefaultAlign);
        }
    }

    [Fact]
    public void S16433_the_status_mark_stands_clear_beside_or_gives_way_but_never_over_the_reading()
    {
        var block = new SizeDip(110, 52);
        var least = new SizeDip(20, 14);
        const double mark = 4 + 16;

        // Nothing shown, or a block the width stops standing under the mark's band: the mark has the corner to itself.
        Assert.Equal(MarkPlace.Clear, WeatherNowStyles.Mark(156, 52, block, least, 0, mark));
        Assert.Equal(MarkPlace.Clear, WeatherNowStyles.Mark(156, 200, block, least, 24, mark));

        // A block that fills the height reaches into the band: it ends the mark's room sooner.
        Assert.Equal(MarkPlace.Beside, WeatherNowStyles.Mark(156, 52, block, least, 24, mark));

        // A room under the least card's (15 × 8): what is left beside the mark cannot hold the reading at its floor, so the
        // mark gives way (the kind's least keeps it, [S-16456]).
        Assert.Equal(MarkPlace.Yields, WeatherNowStyles.Mark(15, 8, block, least, 24, mark));
    }

    [Fact]
    public void S11101_the_widest_reading_fits_its_narrowest_card_in_the_large_icon_style()
    {
        var room = WeatherNowStyles.Narrowest - (2 * FamilySpace.Inset);
        Assert.True(WeatherNowStyles.LargeGlyph + FamilySpace.GlyphGap + ReadoutRules.Width(FamilyType.Big28, WeatherNowStyles.Beside) <= room + 0.01);
    }
}
