using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.AudioVisualizer.Tests;

/// <summary>The audio visualizer, split out of Music ([S-3200], [S-3205]), in six styles ([S-3216]).</summary>
public class AudioVisualizerTests
{

    private static readonly AudioVisualizerStyle[] Linear =
        [AudioVisualizerStyle.Bars, AudioVisualizerStyle.Mirrored, AudioVisualizerStyle.Wave, AudioVisualizerStyle.Led];

    /// <summary>
    /// Boxes of every shape the drawing's measure is checked over (a square, a strip, a column, a large
    /// panel), named: the layout is pure, so it is held over more shapes than the range draws.
    /// </summary>
    private static readonly Dictionary<string, (double Width, double Height)> Boxes = new()
    {
        ["XS"] = (120, 120),
        ["S"] = (200, 150),
        ["M"] = (320, 240),
        ["Wide"] = (480, 160),
        ["Tall"] = (200, 400),
        ["L"] = (560, 420),
        ["XL"] = (800, 560),
    };

    private static WidgetArea Tier(string name) => new(Boxes[name].Width, Boxes[name].Height);

    public static TheoryData<string> Tiers() => [.. Boxes.Keys];

    [Fact]
    public void S3200_the_config_round_trips_under_its_own_kind()
    {
        var json = JsonSerializer.Serialize<WidgetConfig>(new AudioVisualizerConfig(), StateJson.WidgetConfig);
        Assert.Contains("\"audioVisualizer\"", json, StringComparison.Ordinal);

        var back = JsonSerializer.Deserialize(json, StateJson.WidgetConfig);
        Assert.IsType<AudioVisualizerConfig>(back);
        Assert.Equal(new WidgetId("audioVisualizer"), back!.Kind);
        Assert.Empty(back.Repair());
        Assert.IsType<AudioVisualizerConfig>(back.Clone());
    }

    [Theory]
    [InlineData(AudioVisualizerStyle.Bars, "bars")]
    [InlineData(AudioVisualizerStyle.Mirrored, "mirrored")]
    [InlineData(AudioVisualizerStyle.Wave, "wave")]
    [InlineData(AudioVisualizerStyle.Led, "led")]
    [InlineData(AudioVisualizerStyle.Radial, "radial")]
    [InlineData(AudioVisualizerStyle.Waveform, "waveform")]
    public void S3216_every_style_round_trips_under_the_one_kind_and_stores_only_its_name(AudioVisualizerStyle style, string wire)
    {
        var config = new AudioVisualizerConfig { Style = style };

        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        var back = Assert.IsType<AudioVisualizerConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));

        Assert.Equal(style, back.Style);
        Assert.Equal(style, Assert.IsType<AudioVisualizerConfig>(back.Clone()).Style);
        Assert.Empty(back.Repair());

        // The discriminator and the style, nothing else.
        using var document = JsonDocument.Parse(json);
        Assert.Equal(["kind", "style"], document.RootElement.EnumerateObject().Select(p => p.Name));
        Assert.Equal(wire, document.RootElement.GetProperty("style").GetString());
    }

    [Fact]
    public void S3216_the_six_styles_in_menu_order_bars_first()
    {
        Assert.Equal(["bars", "mirrored", "wave", "led", "radial", "waveform"], WidgetStyles.For(new WidgetId("audioVisualizer")).Select(s => s.Name));
        Assert.Equal(AudioVisualizerStyle.Bars, ((AudioVisualizerConfig)WidgetConfig.CreateDefault(new WidgetId("audioVisualizer"))).Style);
    }

    [Fact]
    public void S3200_a_saved_visualizer_reads_back_and_an_unknown_style_is_the_bars()
    {
        Assert.IsType<AudioVisualizerConfig>(ConfigJson.Read("AudioVisualizer", """{"kind":"audioVisualizer"}"""));

        var config = Assert.IsType<AudioVisualizerConfig>(ConfigJson.Read("AudioVisualizer", """{"kind":"audioVisualizer","style":"lava"}"""));
        Assert.Equal(AudioVisualizerStyle.Bars, config.Style);
    }

    [Theory]
    [InlineData("XS", 12)]
    [InlineData("S", 24)]
    [InlineData("M", 24)]
    [InlineData("Wide", 48)]
    [InlineData("Tall", 24)]
    [InlineData("L", 48)]
    [InlineData("XL", 48)]
    public void S3205_the_bar_count_follows_the_run_along_the_long_side(string tier, int bars)
        => Assert.Equal(bars, VisualizerLayout.Plan(Tier(tier)).Bars);

    [Theory]
    [InlineData("XS", 12)]
    [InlineData("S", 24)]
    [InlineData("M", 24)]
    [InlineData("XL", 48)]
    public void S3216_led_columns_are_fewer_than_bars_so_a_cell_is_never_a_speck(string tier, int columns)
    {
        var plan = VisualizerLayout.Plan(Tier(tier), AudioVisualizerStyle.Led);
        Assert.Equal(columns, plan.Bars);
        Assert.True(plan.Thickness >= VisualizerLayout.MinLed);
    }

    [Fact]
    public void S3205_every_count_is_a_whole_group_of_the_analysers_bands()
        => Assert.All(VisualizerLayout.Counts, count => Assert.Equal(0, Spectrum.Bands % count));

    [Theory]
    [MemberData(nameof(Tiers))]
    public void S3205_the_linear_designs_fill_the_tile_edge_to_edge_and_are_never_hairlines(string tier)
    {
        var area = Tier(tier);

        foreach (var style in Linear)
        {
            var plan = VisualizerLayout.Plan(area, style);
            var along = area.Width;
            var across = area.Height;

            Assert.True(plan.Thickness >= (style == AudioVisualizerStyle.Wave ? VisualizerLayout.MinWaveStep - plan.Gap : VisualizerLayout.MinThickness), $"{tier} {style}: {plan.Thickness}");
            Assert.Equal(along, (plan.Bars * plan.Thickness) + ((plan.Bars - 1) * plan.Gap), 6);
            Assert.Equal(across, plan.Length, 6);
        }
    }

    [Fact]
    public void S11350_a_new_card_is_one_size_for_every_style()
    {
        var kind = ModuleCatalog.Of(new WidgetId("audioVisualizer"));
        foreach (var style in Enum.GetValues<AudioVisualizerStyle>())
        {
            var sizing = kind.Sizing(new AudioVisualizerConfig { Style = style });
            Assert.Equal((320d, 160d), (sizing.Natural.Width, sizing.Natural.Height));
        }
    }

    [Fact]
    public void S20870_a_wider_tile_draws_more_bars_and_they_are_never_thinner()
    {
        var m = VisualizerLayout.Plan(Tier("M"));
        var xl = VisualizerLayout.Plan(Tier("XL"));

        Assert.True(xl.Bars > m.Bars);
        Assert.True(xl.Thickness > m.Thickness);
        Assert.True(xl.Gap > m.Gap);
        Assert.InRange(xl.Gap, 2, 6);
    }

    [Theory]
    [MemberData(nameof(Tiers))]
    public void S3206_the_idle_baseline_is_the_same_few_dips_on_every_tile(string tier)
    {
        foreach (var style in new[] { AudioVisualizerStyle.Bars, AudioVisualizerStyle.Mirrored, AudioVisualizerStyle.Wave, AudioVisualizerStyle.Radial })
        {
            var plan = VisualizerLayout.Plan(Tier(tier), style);
            Assert.Equal(VisualizerLayout.Baseline, plan.Floor * plan.Length, 6);
        }

        // The LED columns idle on their first cell.
        var dots = VisualizerLayout.Plan(Tier(tier), AudioVisualizerStyle.Led);
        Assert.Equal(1, VisualizerLayout.LitCells(0, dots.Cells));
    }

    [Theory]
    [MemberData(nameof(Tiers))]
    public void S3216_led_cells_fill_each_column_exactly_and_stay_about_square(string tier)
    {
        var plan = VisualizerLayout.Plan(Tier(tier), AudioVisualizerStyle.Led);

        Assert.InRange(plan.Cells, 1, VisualizerLayout.MaxCells);
        Assert.Equal(plan.Length, (plan.Cells * plan.Cell) + ((plan.Cells - 1) * plan.Gap), 6);
        Assert.InRange(plan.Cell / plan.Thickness, 0.4, 2);
    }

    [Fact]
    public void S20889_a_taller_led_card_never_has_fewer_rows_and_a_new_one_keeps_its_twelve()
    {
        Assert.Equal((24, 12), (VisualizerLayout.Plan(new WidgetArea(320, 160), AudioVisualizerStyle.Led).Bars, VisualizerLayout.Plan(new WidgetArea(320, 160), AudioVisualizerStyle.Led).Cells));
        for (var width = 20; width <= 800; width += 20)
        {
            var before = 0;
            for (var height = 20; height <= 800; height += 10)
            {
                var plan = VisualizerLayout.Plan(new WidgetArea(width, height), AudioVisualizerStyle.Led);
                Assert.True(plan.Cells >= before, $"{width}x{height}: {plan.Cells} after {before}");
                Assert.InRange(plan.Cell, VisualizerLayout.MinCell - 1e-6, 20);
                before = plan.Cells;
            }
        }
    }

    [Theory]
    [InlineData(0.9f, 3, 3)]
    [InlineData(0.6f, 3, 2)]
    [InlineData(0.4f, 3, 1)]
    [InlineData(0f, 3, 1)]
    public void S20889_few_cells_light_the_nearest_count(float level, int cells, int lit) => Assert.Equal(lit, VisualizerLayout.LitCells(level, cells));

    [Theory]
    [InlineData(600, 20, false)]
    [InlineData(80, 20, false)]
    [InlineData(300, 100, false)]
    [InlineData(20, 80, true)]
    [InlineData(200, 800, true)]
    public void S20888_a_strips_ring_is_opened_to_a_line_from_edge_to_edge(double width, double height, bool upright)
    {
        var plan = VisualizerLayout.Plan(new WidgetArea(width, height), AudioVisualizerStyle.Radial);
        Assert.Equal((true, upright), (plan.Flat, plan.Upright));
        Assert.Equal(Math.Min(width, height), plan.Length, 6);
        Assert.True(plan.Thickness >= VisualizerLayout.MinThickness - 1e-6);
        Assert.Equal(Math.Max(width, height) / 2, VisualizerLayout.OpenedOffset(plan, plan.Bars - 1) + (plan.Thickness / 2), 6);
        Assert.False(VisualizerLayout.Plan(new WidgetArea(320, 160), AudioVisualizerStyle.Radial).Flat);
    }

    [Theory]
    [InlineData(0f, 10, 1)]
    [InlineData(0.05f, 10, 1)]
    [InlineData(0.1f, 10, 1)]
    [InlineData(0.11f, 10, 2)]
    [InlineData(0.5f, 10, 5)]
    [InlineData(1f, 10, 10)]
    [InlineData(3f, 10, 10)]
    [InlineData(float.NaN, 10, 1)]
    [InlineData(0.5f, 0, 0)]
    public void S3216_a_level_lights_its_share_of_the_cells_never_none_never_more(float level, int cells, int lit)
        => Assert.Equal(lit, VisualizerLayout.LitCells(level, cells));

    [Theory]
    [MemberData(nameof(Tiers))]
    public void S3216_the_ring_is_centred_and_a_full_spoke_reaches_the_nearer_edge(string tier)
    {
        var area = Tier(tier);
        var plan = VisualizerLayout.Plan(area, AudioVisualizerStyle.Radial);

        Assert.Equal(area.Width / 2, plan.CenterX, 6);
        Assert.Equal(area.Height / 2, plan.CenterY, 6);
        if (plan.Flat)
        {
            Assert.Equal("Wide", tier);
            return;
        }

        Assert.Equal(Math.Min(area.Width, area.Height) / 2, plan.Radius + plan.Length, 6);
        Assert.True(plan.Thickness >= VisualizerLayout.MinSpoke, $"{tier}: {plan.Thickness}");
        Assert.Contains(plan.Bars, VisualizerLayout.Counts);
    }

    [Fact]
    public void S3216_spokes_run_from_the_top_round_to_the_bottom_on_each_side_mirrored()
    {
        Assert.Equal(7.5, VisualizerLayout.SpokeAngle(0, 12, left: false), 6);
        Assert.Equal(172.5, VisualizerLayout.SpokeAngle(11, 12, left: false), 6);
        Assert.Equal(-7.5, VisualizerLayout.SpokeAngle(0, 12, left: true), 6);

        for (var i = 0; i < 24; i++)
        {
            Assert.InRange(VisualizerLayout.SpokeAngle(i, 24, false), 0, 180);
        }
    }

    [Fact]
    public void S3216_the_wave_passes_through_every_band_and_its_controls_stay_in_the_box()
    {
        double[] heights = [0, 100, 0, 100, 0, 50];
        var controls = new (double X, double Y)[3 * (heights.Length - 1)];

        VisualizerLayout.Wave(heights, 500, 100, controls);

        for (var i = 0; i < heights.Length - 1; i++)
        {
            Assert.Equal((i + 1) * 100, controls[(3 * i) + 2].X, 6);
            Assert.Equal(heights[i + 1], controls[(3 * i) + 2].Y, 6);
            Assert.InRange(controls[3 * i].Y, 0, 100);
            Assert.InRange(controls[(3 * i) + 1].Y, 0, 100);
            Assert.True(controls[3 * i].X < controls[(3 * i) + 1].X);
        }
    }

    [Fact]
    public void S3216_a_flat_wave_is_a_straight_line_and_a_short_one_writes_nothing()
    {
        double[] flat = [3, 3, 3, 3];
        var controls = new (double X, double Y)[9];
        VisualizerLayout.Wave(flat, 300, 100, controls);
        Assert.All(controls, c => Assert.Equal(3, c.Y, 6));

        var untouched = new (double X, double Y)[3];
        VisualizerLayout.Wave([5], 100, 100, untouched);
        Assert.All(untouched, c => Assert.Equal((0d, 0d), c));
    }

    [Fact]
    public void S3205_an_unmeasured_or_degenerate_tile_plans_safely()
    {
        foreach (var style in Enum.GetValues<AudioVisualizerStyle>())
        {
            var unmeasured = VisualizerLayout.Plan(default, style);
            Assert.Equal(VisualizerLayout.Counts[^1], unmeasured.Bars);
            Assert.Equal(1, unmeasured.Floor);

            // [S-3213] The waveform's count is points along its run, never fewer than its minimum.
            var tiny = VisualizerLayout.Plan(new WidgetArea(20, 20), style);
            Assert.Equal(style switch { AudioVisualizerStyle.Waveform => VisualizerLayout.MinScopePoints, AudioVisualizerStyle.Wave => 6, _ => 3 }, tiny.Bars);
            Assert.True(tiny.Thickness >= 0);
            Assert.InRange(tiny.Floor, 0, 1);
            Assert.True(tiny.Cell >= 0);
        }
    }

    [Fact]
    public void S3205_a_bar_is_the_loudest_band_of_its_group()
    {
        var bands = new float[Spectrum.Bands];
        bands[0] = 0.2f;
        bands[1] = 0.9f;
        bands[5] = 0.4f;
        bands[23] = 0.7f;
        var bars = new float[6];

        VisualizerLayout.Group(bands, bars);

        Assert.Equal([0.9f, 0.4f, 0, 0, 0, 0.7f], bars);
    }

    [Fact]
    public void S3205_grouping_clamps_bad_levels_and_reads_missing_bands_as_silence()
    {
        float[] bands = [float.NaN, 3f, -1f, float.PositiveInfinity];
        var bars = new float[4];
        VisualizerLayout.Group(bands, bars);
        Assert.Equal([0f, 1f, 0f, 0f], bars);

        var none = new float[] { 0.5f, 0.5f };
        VisualizerLayout.Group([], none);
        Assert.Equal([0f, 0f], none);
    }

    [Fact]
    public void S3205_all_24_bars_are_the_bands_themselves()
    {
        var bands = Enumerable.Range(0, Spectrum.Bands).Select(i => i / 24f).ToArray();
        var bars = new float[Spectrum.Bands];
        VisualizerLayout.Group(bands, bars);
        Assert.Equal(bands, bars);
    }

    [Fact]
    public void S20870_every_box_draws_at_least_three_bars_and_a_wider_one_never_fewer()
    {
        foreach (var style in Linear.Append(AudioVisualizerStyle.Waveform))
        {
            var before = 0;
            for (var width = 20; width <= 3840; width += 4)
            {
                var plan = VisualizerLayout.Plan(new WidgetArea(width, 60), style);
                Assert.True(plan.Bars >= Math.Max(3, before), $"{style} {width}: {plan.Bars} after {before}");
                before = plan.Bars;
            }

            for (var height = 20; height <= 800; height += 4)
            {
                Assert.True(VisualizerLayout.Plan(new WidgetArea(60, height), style).Length >= height - 0.001);
            }
        }

        Assert.Equal(3, VisualizerLayout.Plan(new WidgetArea(20, 20)).Bars);
    }

    [Fact]
    public void S20870_a_flat_strip_of_leds_still_shows_levels()
    {
        Assert.True(VisualizerLayout.Plan(new WidgetArea(20, 20), AudioVisualizerStyle.Led).Cells >= 3);
        Assert.True(VisualizerLayout.Plan(new WidgetArea(600, 20), AudioVisualizerStyle.Led).Cells >= 3);
        Assert.Equal(VisualizerLayout.FlatCells, VisualizerLayout.Plan(new WidgetArea(600, 40), AudioVisualizerStyle.Led).Cells);
    }

    [Fact]
    public void S20870_bars_between_the_bands_stand_on_the_line_between_their_neighbours()
    {
        var bands = new float[Spectrum.Bands];
        bands[0] = 1;
        bands[^1] = 0.5f;
        var bars = new float[48];
        VisualizerLayout.Group(bands, bars);
        Assert.Equal((1f, 0.5f), (bars[0], bars[^1]));
        Assert.InRange(bars[1], 0.4f, 0.7f);
        Assert.Equal(0, bars[10]);

        Array.Fill(bands, float.NaN);
        VisualizerLayout.Group(bands, bars);
        Assert.All(bars, b => Assert.Equal(0, b));
    }

    [Fact]
    public void S20871_a_narrow_waveform_shows_the_start_of_the_trace_at_the_same_grain()
    {
        Assert.Equal(1, VisualizerLayout.Plan(new WidgetArea(320, 160), AudioVisualizerStyle.Waveform).Share);
        var narrow = VisualizerLayout.Plan(new WidgetArea(20, 400), AudioVisualizerStyle.Waveform);
        Assert.Equal((VisualizerLayout.LeastShare, 2.0), (narrow.Share, narrow.Thickness));
        Assert.True(narrow.Bars >= VisualizerLayout.MinScopePoints);
    }

    [Fact]
    public void S3212_the_waveform_is_a_visualizer_style()
    {
        Assert.Contains(WidgetStyles.For(new WidgetId("audioVisualizer")), s => s.Value == (int)AudioVisualizerStyle.Waveform && s.Name == "waveform");
    }

    [Theory]
    [MemberData(nameof(Tiers))]
    public void S3213_the_line_runs_the_long_side_with_a_point_every_few_dips(string tier)
    {
        var area = Tier(tier);
        var plan = VisualizerLayout.Plan(area, AudioVisualizerStyle.Waveform);
        var along = area.Width;
        var across = area.Height;

        Assert.Equal(along, plan.Run);
        Assert.Equal(across, plan.Length);
        Assert.InRange(plan.Bars, VisualizerLayout.MinScopePoints, Oscilloscope.Points);
        Assert.True(plan.Bars == Oscilloscope.Points || plan.Run / (plan.Bars - 1) >= (VisualizerLayout.ScopeStep / 2) - 0.01, tier);
        Assert.InRange(plan.Thickness, 2, 4);
    }

    [Fact]
    public void S3213_a_larger_tile_draws_more_points_and_a_thicker_line_never_past_the_trace()
    {
        var xs = VisualizerLayout.Plan(Tier("XS"), AudioVisualizerStyle.Waveform);
        var xl = VisualizerLayout.Plan(Tier("XL"), AudioVisualizerStyle.Waveform);
        Assert.True(xl.Bars > xs.Bars);
        Assert.True(xl.Thickness > xs.Thickness);
        Assert.Equal(Oscilloscope.Points, xl.Bars);
    }
    [Theory]
    [InlineData(3, 1.5)]
    [InlineData(6, 3)]
    [InlineData(8, 4)]
    [InlineData(20, 4)]
    [InlineData(0, 0)]
    public void S3216_a_bar_is_round_while_thin_and_the_family_radius_once_thick(double thickness, double radius)
    {
        Assert.Equal(radius, VisualizerLayout.CornerRadius(thickness), 6);
        Assert.True(Themia.Sdk.Kit.FamilyShape.IsRadius(VisualizerLayout.CornerRadius(thickness), thickness, 100));
    }

    [Theory]
    [MemberData(nameof(Tiers))]
    public void S3213_the_waveform_line_is_the_family_stroke_or_track_never_between(string tier)
    {
        var area = Tier(tier);
        var plan = VisualizerLayout.Plan(area, AudioVisualizerStyle.Waveform);
        var across = Math.Min(area.Width, area.Height);
        Assert.Equal(across >= VisualizerLayout.ThickLineFrom ? 4 : 2, plan.Thickness);
    }

    [Fact]
    public void S3206_the_idle_stub_is_the_family_track()
        => Assert.Equal(Themia.Sdk.Kit.FamilyShape.Track, VisualizerLayout.Baseline);
}
