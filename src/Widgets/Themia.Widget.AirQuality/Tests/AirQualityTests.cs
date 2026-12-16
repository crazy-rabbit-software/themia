using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Items;
using Xunit;
using static Themia.Core.Tests.OnlineReplies;

namespace Themia.Widget.AirQuality.Tests;

/// <summary>
/// [S-5103]..[S-5107] [S-6170] The air quality widget: the index rules and their roles, both styles'
/// sizes and the scale's repair.
/// </summary>
public sealed class AirQualityTests
{
    [Theory]
    [InlineData(47.37, 8.54, AirQualityScale.European)]   // Zürich
    [InlineData(64.15, -21.94, AirQualityScale.European)] // Reykjavík
    [InlineData(40.71, -74.0, AirQualityScale.Us)]        // New York
    [InlineData(35.68, 139.69, AirQualityScale.Us)]       // Tokyo
    [InlineData(-33.87, 151.21, AirQualityScale.Us)]      // Sydney
    public void S5103_auto_picks_the_european_index_in_europe(double lat, double lon, AirQualityScale expected)
        => Assert.Equal(expected, AirQualityRules.Resolve(AirQualityScale.Auto, lat, lon));

    [Fact]
    public void S5103_a_chosen_scale_wins_and_auto_without_a_place_is_us()
    {
        Assert.Equal(AirQualityScale.Us, AirQualityRules.Resolve(AirQualityScale.Us, 47.37, 8.54));
        Assert.Equal(AirQualityScale.European, AirQualityRules.Resolve(AirQualityScale.European, 40.7, -74));
        Assert.Equal(AirQualityScale.Us, AirQualityRules.Resolve(AirQualityScale.Auto, null, null));
    }

    [Theory]
    [InlineData(AirQualityScale.European, 0, AirBand.Best)]
    [InlineData(AirQualityScale.European, 20, AirBand.Best)]
    [InlineData(AirQualityScale.European, 20.5, AirBand.Second)]
    [InlineData(AirQualityScale.European, 55, AirBand.Third)]
    [InlineData(AirQualityScale.European, 100, AirBand.Fifth)]
    [InlineData(AirQualityScale.European, 140, AirBand.Worst)]
    [InlineData(AirQualityScale.Us, 50, AirBand.Best)]
    [InlineData(AirQualityScale.Us, 51, AirBand.Second)]
    [InlineData(AirQualityScale.Us, 120, AirBand.Third)]
    [InlineData(AirQualityScale.Us, 300, AirBand.Fifth)]
    [InlineData(AirQualityScale.Us, 420, AirBand.Worst)]
    public void S5104_bands_follow_each_agencys_breakpoints(AirQualityScale scale, double value, AirBand expected)
        => Assert.Equal(expected, AirQualityRules.Band(scale, value));

    [Fact]
    public void S5104_tones_are_two_good_two_caution_two_critical()
    {
        Assert.Equal(AirTone.Good, AirQualityRules.Tone(AirBand.Second));
        Assert.Equal(AirTone.Caution, AirQualityRules.Tone(AirBand.Third));
        Assert.Equal(AirTone.Caution, AirQualityRules.Tone(AirBand.Fourth));
        Assert.Equal(AirTone.Critical, AirQualityRules.Tone(AirBand.Fifth));
    }

    [Theory]
    [InlineData(0, UvLevel.Low)]
    [InlineData(2.9, UvLevel.Low)]
    [InlineData(3, UvLevel.Moderate)]
    [InlineData(6, UvLevel.High)]
    [InlineData(8, UvLevel.VeryHigh)]
    [InlineData(11, UvLevel.Extreme)]
    public void S5105_uv_follows_the_who_categories(double index, UvLevel expected)
        => Assert.Equal(expected, AirQualityRules.Uv(index));

    [Theory]
    [InlineData(PollenType.Birch, 0.5, PollenLevel.None)]
    [InlineData(PollenType.Birch, 50, PollenLevel.Moderate)]
    [InlineData(PollenType.Birch, 100, PollenLevel.High)]
    [InlineData(PollenType.Grass, 50, PollenLevel.High)]
    [InlineData(PollenType.Ragweed, 6, PollenLevel.Moderate)]
    [InlineData(PollenType.Ragweed, 20, PollenLevel.High)]
    public void S5106_pollen_levels_per_type(PollenType type, double grains, PollenLevel expected)
        => Assert.Equal(expected, AirQualityRules.Level(type, grains));

    [Fact]
    public void S5106_the_worst_pollen_comes_first()
    {
        var air = AirQualityWire.Parse(AirJson(GoodAir)).Value!;
        var pollen = AirQualityRules.Pollen(air);

        // Grass 12 and ragweed 6 are both Moderate; the larger count breaks the tie. Mugwort 0.2 is none.
        Assert.Equal([(PollenType.Grass, PollenLevel.Moderate), (PollenType.Ragweed, PollenLevel.Moderate)], pollen);
    }

    [Fact]
    public void S5103_repair_puts_an_unknown_scale_back_on_auto()
    {
        var config = new AirQualityConfig { Scale = (AirQualityScale)9 };

        Assert.Single(config.Repair());
        Assert.Equal(AirQualityScale.Auto, config.Scale);
    }

    [Fact]
    public void S5104_the_index_is_primary_while_good_then_caution_then_critical_and_never_green()
    {
        // [S-19681] The index's text is the gauge's rule over its bands: primary on a good band, else the band's colour.
        var bands = AirLayout.Bands(AirQualityScale.European);
        Assert.Equal(ColourRole.TextPrimary, Themia.Sdk.Bases.Gauge.GaugeSegments.TextRole(bands, 0.1, null));
        Assert.Equal(ColourRole.Caution, Themia.Sdk.Bases.Gauge.GaugeSegments.TextRole(bands, 0.5, null));
        Assert.Equal(ColourRole.Critical, Themia.Sdk.Bases.Gauge.GaugeSegments.TextRole(bands, 0.9, null));
        Assert.Equal(ColourRole.Accent, AirQualityRules.ArcRole(AirTone.Good));
        Assert.Equal(ColourRole.Caution, AirQualityRules.ArcRole(AirTone.Caution));
        Assert.Equal(ColourRole.Critical, AirQualityRules.ArcRole(AirTone.Critical));
    }

    [Fact]
    public void S11131_the_number_is_one_item_tall_with_its_bar_from_its_least_width_to_a_relaxed_most()
    {
        var sizing = AirLayout.Sizing(new AirQualityConfig());

        Assert.Equal(ItemLayout.Face(AirLayout.Shape, 0, 0).Natural.Height, sizing.Natural.Height);
        Assert.True(AirLayout.Shape.AtValue, "the bar at its side");
        Assert.True(sizing.FixedHeight);
        Assert.True(sizing.Min.Width >= ItemLayout.LeastWidth && sizing.Max.Width > sizing.Natural.Width);
        Assert.Empty(sizing.Problems());
        Assert.Null(AirLayout.Face(new AirQualityConfig()));
    }

    [Fact]
    public void S11130_the_number_is_an_item_its_band_its_index_with_its_scale_and_its_share_as_the_bar_in_the_bands_role()
    {
        var fair = AirLayout.Item(AirQualityScale.European, 25);
        Assert.Equal("Air quality", fair.Title);
        Assert.Equal("Fair", fair.Subtitle);
        Assert.Equal(("25", " EAQI"), (fair.End!.Value, fair.End.Unit));
        Assert.Equal(AirQualityRules.ScalePosition(AirQualityScale.European, 25), fair.Bar!.To, 6);
        Assert.Equal(ColourRole.Accent, fair.Bar.Role);
        Assert.Equal(ColourRole.Critical, AirLayout.Item(AirQualityScale.Us, 250).Bar!.Role);

        // [S-12813] No index: "--", the empty track and why.
        var nothing = AirLayout.Nothing("No network");
        Assert.Equal(("--", 0.0, "No network"), (nothing.End!.Value, nothing.Bar!.To, nothing.Subtitle));
    }

    [Theory]
    [InlineData(AirQualityScale.European, 0, 0.0)]
    [InlineData(AirQualityScale.European, 20, 1 / 6.0)]
    [InlineData(AirQualityScale.European, 50, 2.5 / 6)]
    [InlineData(AirQualityScale.Us, 100, 2 / 6.0)]
    [InlineData(AirQualityScale.Us, 300, 5 / 6.0)]
    [InlineData(AirQualityScale.Us, 500, 1.0)]
    public void S6170_the_gauge_fills_to_the_index_s_place_on_six_equal_bands(AirQualityScale scale, double index, double fraction)
        => Assert.Equal(fraction, AirQualityRules.ScalePosition(scale, index), 6);

    [Theory]
    [InlineData(AirQualityScale.European)]
    [InlineData(AirQualityScale.Us)]
    public void S6170_the_gauges_segments_are_the_six_bands_in_their_colours_where_the_arc_puts_their_indexes(AirQualityScale scale)
    {
        // WR-36 (owner, 2026-12-09): "those segments should for example show the air quality segments".
        var bands = AirLayout.Bands(scale);
        Assert.Equal(6, bands.Count);
        Assert.Equal(
            [ColourRole.Accent, ColourRole.Accent, ColourRole.Caution, ColourRole.Caution, ColourRole.Critical, ColourRole.Critical],
            bands.Select(b => b.Role!.Value));
        Assert.Equal((0.0, 1.0), (bands[0].From, bands[^1].To));

        // Every index inside a band stands on its band's segment and the arc there is the band's colour.
        var edges = AirQualityRules.Breakpoints(scale);
        for (var index = 1.0; index < edges[^1] * 1.5; index += 7)
        {
            if (edges.Contains(index))
            {
                continue;
            }

            var share = AirQualityRules.ScalePosition(scale, index);
            var whole = Themia.Sdk.Bases.Gauge.GaugeSegments.Whole(bands);
            Assert.Equal((int)AirQualityRules.Band(scale, index), Themia.Sdk.Bases.Gauge.GaugeSegments.At(whole, share));
            Assert.Equal(AirQualityRules.ArcRole(AirQualityRules.Tone(AirQualityRules.Band(scale, index))), Themia.Sdk.Bases.Gauge.GaugeSegments.ArcRole(bands, share, null));
        }
    }

    [Fact]
    public void S11131_the_gauge_is_the_gauge_base_its_name_its_one_line_no_band_line()
    {
        // [S-17861] The gauge base's sizing: the widest index and its scale and the kind's name in the ring; no band's word
        // (owner, 2026-12-09, WR-36: "there should not be a second text line like the air quality uses for the "Fair" word").
        var sizing = AirLayout.Sizing(new AirQualityConfig { Style = AirQualityStyle.Gauge });

        Assert.Equal(Themia.Sdk.Bases.Gauge.GaugeLayout.Sizing(AirLayout.Gauge), sizing);
        Assert.True(AirLayout.Gauge.Title);
        Assert.Equal(1, AirLayout.Gauge.Lines);
        // [S-19680] Its least where the index is read (WR-99); the kind's descriptor holds the message over it ([S-19682]).
        Assert.Equal((90d, 80d, 220d, 170d), (sizing.Min.Width, sizing.Min.Height, sizing.Natural.Width, sizing.Natural.Height));
        var inner = (Themia.Sdk.Bases.Gauge.GaugeLayout.Natural(AirLayout.Gauge) / 2) - Themia.Sdk.Bases.Gauge.GaugeLayout.Stroke - Themia.Sdk.Bases.Gauge.GaugeLayout.Room;
        Assert.True(Themia.Sdk.Bases.Gauge.GaugeLayout.ValueWidth(AirLayout.Gauge) <= 2 * inner, "the widest index fits the ring");
    }
}
