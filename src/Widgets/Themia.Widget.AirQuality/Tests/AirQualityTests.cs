using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;
using static Themia.Core.Tests.OnlineReplies;

namespace Themia.Widget.AirQuality.Tests;

/// <summary>
/// [S-5103]..[S-5106] [S-21239] [S-22961] The air quality widget: the index rules and their roles, and what a saved widget is
/// repaired to.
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
    public void S5104_a_bands_colour_is_the_accent_then_caution_then_critical_and_never_green()
    {
        Assert.Equal(ColourRole.Accent, AirQualityRules.ArcRole(AirTone.Good));
        Assert.Equal(ColourRole.Caution, AirQualityRules.ArcRole(AirTone.Caution));
        Assert.Equal(ColourRole.Critical, AirQualityRules.ArcRole(AirTone.Critical));
    }

    [Fact]
    public void S23391_it_is_a_bar_or_a_gauge_the_bar_on_a_new_card()
    {
        Assert.Equal(["bar", "gauge"], WidgetStyles.For(new Themia.Sdk.WidgetId("airQuality")).Select(s => s.Name));
        var config = new AirQualityConfig();
        Assert.Equal(MeterStyle.Bar, config.Style);
        config.Style = MeterStyle.Gauge;
        Assert.Equal(MeterStyle.Gauge, ((AirQualityConfig)config.Clone()).Style);
        Assert.Empty(config.Repair());

        // The system widgets' other styles are not this one's.
        config.Style = MeterStyle.Bars;
        Assert.Single(config.Repair());
        Assert.Equal(MeterStyle.Bar, config.Style);
    }

    [Theory]
    [InlineData(20, 0)]
    [InlineData(20.4, 0)]
    [InlineData(21, 1)]
    [InlineData(92, 4)]
    [InlineData(400, 5)]
    public void S23390_the_band_the_title_bar_names_is_the_lit_one(double index, int band)
    {
        foreach (var gauge in new[] { false, true })
        {
            var facts = AirIndexFacts.Of(Locale.En, AirQualityScale.European, index, gauge: gauge);
            Assert.Equal(band, Assert.IsType<MeterLevel>(facts.Picture).Held);
            var arch = Assert.Single(MeterLayout.Fit(facts, MeterWalk.Room(300, 160, facts: facts), MeterWalk.Ruler).Parts.OfType<MeterArch>());
            Assert.Equal(!gauge, arch.Straight);
            Assert.Equal(6, MeterArches.Track(arch, 2).Select(s => s.Role).Distinct().Count());
            Assert.Equal([arch.Regions[band].Role], MeterArches.Track(arch, 2).Where(s => s.Lit).Select(s => s.Role).Distinct());
            Assert.Empty(MeterArches.Value(arch, 2));
        }
    }

    [Theory]
    [InlineData(AirQualityScale.European, 0, 0.0)]
    [InlineData(AirQualityScale.European, 20, 1 / 6.0)]
    [InlineData(AirQualityScale.European, 50, 2.5 / 6)]
    [InlineData(AirQualityScale.Us, 100, 2 / 6.0)]
    [InlineData(AirQualityScale.Us, 300, 5 / 6.0)]
    [InlineData(AirQualityScale.Us, 500, 1.0)]
    public void S5104_an_index_has_its_place_on_six_equal_bands(AirQualityScale scale, double index, double fraction)
        => Assert.Equal(fraction, AirQualityRules.ScalePosition(scale, index), 6);

    [Fact]
    public void S21239_a_new_card_is_300_by_160_and_30_lower_without_its_bar()
    {
        var config = new AirQualityConfig();
        Assert.Equal((300, 160), (AirLayout.Sizing(config).Natural.Width, AirLayout.Sizing(config).Natural.Height));
        config.Head.Place = HeadPlace.Hidden;
        Assert.Equal((300, 130), (AirLayout.Sizing(config).Natural.Width, AirLayout.Sizing(config).Natural.Height));
        var copy = Assert.IsType<AirQualityConfig>(config.Clone());
        Assert.NotSame(config.Head, copy.Head);
        Assert.Equal(HeadPlace.Hidden, copy.Head.Place);
    }

    [Fact]
    public void S22961_the_bar_says_the_band_and_the_index_and_the_level_stands_among_the_six_bands()
    {
        var fair = AirIndexFacts.Of(Locale.En, AirQualityScale.European, 25);
        Assert.Equal(("Air quality", "25", "Fair"), (fair.Title, fair.Figure.Value, fair.Detail!.Value));
        var level = Assert.IsType<MeterLevel>(fair.Picture);
        Assert.Equal((6, AirQualityRules.ScalePosition(AirQualityScale.European, 25), false), (level.Regions.Count, level.Share, level.Arched));

        // The word is the band of the number that is written, never of the one before it was rounded.
        Assert.Equal(("20", AirIndexFacts.Of(Locale.En, AirQualityScale.European, 20).Detail), (AirIndexFacts.Of(Locale.En, AirQualityScale.European, 20.4).Figure.Value, AirIndexFacts.Of(Locale.En, AirQualityScale.European, 20.4).Detail));
        Assert.Contains("US", AirIndexFacts.Of(Locale.En, AirQualityScale.Us, 160).Tooltip, StringComparison.Ordinal);
    }

    [Fact]
    public void S22961_every_box_keeps_its_parts_apart_and_one_form_whatever_the_air()
        => MeterWalk.OneForm(_ => "#", [.. new double[] { 5, 25, 92, 310 }.Select(i => AirIndexFacts.Of(Locale.En, AirQualityScale.European, i))]);
}
