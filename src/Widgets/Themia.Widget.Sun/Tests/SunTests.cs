using Themia.Core.Astronomy;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Core.Localization;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Sun.Tests;

/// <summary>
/// [S-11110] [S-11111] [S-6045] [S-6046] The sun graphic: its sizes, its styles' repair and the day bar.
/// </summary>
public sealed class SunTests
{
    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    [Fact]
    public void S6045_an_unknown_sun_style_is_repaired_to_the_arc()
    {
        var config = (SunConfig)ConfigJson.Read("Sun", """{ "kind": "sun", "style": "numbers" }""");

        Assert.Equal(SunStyle.Arc, config.Style);
    }

    [Fact]
    public void S6046_the_day_bar_places_sunrise_sunset_and_now_by_their_share_of_the_local_day()
    {
        var now = new DateTimeOffset(2026, 6, 21, 12, 0, 0, TimeSpan.FromHours(2));
        var times = new Themia.Core.Astronomy.SunTimes(new DateTimeOffset(2026, 6, 21, 6, 0, 0, TimeSpan.FromHours(2)), new DateTimeOffset(2026, 6, 21, 21, 0, 0, TimeSpan.FromHours(2)), PolarState.None);

        var bar = SunDayBar.Of(now, times, Zurich);
        Assert.Equal(0.25, bar.Rise!.Value, 6);
        Assert.Equal(21 / 24d, bar.Set!.Value, 6);
        Assert.Equal(0.5, bar.Now, 6);
        Assert.True(bar.NowLit);
        Assert.Equal((0.25, 21 / 24d), (Math.Round(bar.Daylight.From, 6), Math.Round(bar.Daylight.To, 6)));
    }

    [Fact]
    public void S6046_a_spring_forward_day_is_23_hours_across_and_the_polar_states_light_all_or_nothing()
    {
        // 29 March 2026: 02:00 is 03:00 in Zurich. 12:00 local is 11 real hours in, of 23.
        var noon = new DateTimeOffset(2026, 3, 29, 12, 0, 0, TimeSpan.FromHours(2));
        var none = new Themia.Core.Astronomy.SunTimes(null, null, PolarState.None);
        Assert.Equal(11 / 23d, SunDayBar.Of(noon, none, Zurich).Now, 6);

        var day = SunDayBar.Of(noon, new Themia.Core.Astronomy.SunTimes(null, null, PolarState.Day), Zurich);
        Assert.Equal((0d, 1d), day.Daylight);
        Assert.True(day.NowLit);

        var night = SunDayBar.Of(noon, new Themia.Core.Astronomy.SunTimes(null, null, PolarState.Night), Zurich);
        Assert.Equal((0d, 0d), night.Daylight);
        Assert.False(night.NowLit);

        // A sunrise that is not on this day has no tick.
        Assert.Null(SunDayBar.Share(noon.AddDays(-2), noon.AddHours(-12), noon.AddHours(11)));
    }

    [Fact]
    public void S11111_S15808_the_arc_is_up_to_480_wide_its_natural_height_half_its_content_s_width_down_to_64_by_40()
    {
        var sizing = SunLayout.Sizing(new SunConfig());

        Assert.Equal(new Themia.Sdk.SizeDip(280, 24 + 128), sizing.Natural);
        // [S-15808] WR-14: a drawing with no text goes down to where its 12 marker still reads, over the grid's 32.
        Assert.Equal(new Themia.Sdk.SizeDip(64, 40), sizing.Min);
        Assert.Equal((480.0, 24 + 228.0), (sizing.Max.Width, sizing.Max.Height));
        Assert.Empty(sizing.Problems());
    }

    [Fact]
    public void S11111_S15808_the_day_bar_is_one_dot_tall_in_the_inset_at_one_height_down_to_64_wide()
    {
        var sizing = SunLayout.Sizing(new SunConfig { Style = SunStyle.DayBar });

        Assert.True(sizing.FixedHeight);
        Assert.Equal(24 + SunLayout.Dot, sizing.Natural.Height);
        Assert.Equal((64.0, 280.0, 480.0), (sizing.Min.Width, sizing.Natural.Width, sizing.Max.Width));
    }

    [Fact]
    public void S15812_the_day_bar_s_dot_stands_at_its_share_of_the_card_never_cut_at_its_sides()
    {
        Assert.Equal(128, SunLayout.DotAt(0.5, 256), 9);
        Assert.Equal(SunLayout.Dot / 2, SunLayout.DotAt(0, 256), 9);
        Assert.Equal(256 - (SunLayout.Dot / 2), SunLayout.DotAt(1, 256), 9);
        Assert.Equal(64, SunLayout.DotAt(0.25, 256), 9);
    }
    [Fact]
    public void S11110_S19860_the_sun_s_styles_are_the_arc_the_day_bar_and_the_three_bases_the_arc_first()
    {
        Assert.Equal([SunStyle.Arc, SunStyle.DayBar, SunStyle.ThinRow, SunStyle.Row, SunStyle.Tile], Enum.GetValues<SunStyle>());
        Assert.Equal(SunStyle.Arc, new SunConfig().Style);
        Assert.Equal([null, null, ItemBase.Thin, ItemBase.Row, ItemBase.Tile], Enum.GetValues<SunStyle>().Select(SunFace.BaseOf));

        // A base style round-trips by its name, and its base is the picker's (no base line beside it).
        var tile = (SunConfig)ConfigJson.Read("Sun", """{ "kind": "sun", "style": "tile" }""");
        Assert.Equal(SunStyle.Tile, tile.Style);
        Assert.Equal(SunStyle.Tile, ((SunConfig)tile.Clone()).Style);
        Assert.False(((IItemBase)tile).OffersBase);
    }

    [Fact]
    public void S19860_the_item_is_what_comes_next_its_time_the_value_the_one_after_and_the_day_s_length_its_detail()
    {
        // Zurich at noon on the longest day: the sunset is next, then tomorrow's sunrise; the day almost 16 hours long.
        var noon = new DateTimeOffset(2026, 6, 21, 12, 0, 0, TimeSpan.FromHours(2));
        var item = SunFace.Item(Locale.En, noon, 47.37, 8.54, Zurich);
        Assert.Equal("Sunset", item.Title);
        Assert.Equal((ItemEndKind.Reading, " PM"), (item.End!.Kind, item.End.Unit));
        Assert.StartsWith("9:", item.End.Value, StringComparison.Ordinal);
        Assert.StartsWith("Sunrise 5:", item.Subtitle, StringComparison.Ordinal);
        Assert.EndsWith("daylight", item.Subtitle, StringComparison.Ordinal);
        Assert.Contains("15h 5", item.Subtitle, StringComparison.Ordinal);

        // Before dawn the sunrise is next and the sunset after it.
        var early = SunFace.Item(Locale.En, noon.AddHours(-9), 47.37, 8.54, Zurich);
        Assert.Equal("Sunrise", early.Title);
        Assert.StartsWith("Sunset 9:", early.Subtitle, StringComparison.Ordinal);

        // Inside the polar circle at midsummer nothing sets: the day's length under "Daylight", no detail.
        var polar = SunFace.Item(Locale.En, noon, 78.2, 15.6, Zurich);
        Assert.Equal(("Daylight", string.Empty), (polar.Title, polar.Subtitle));
        Assert.Equal("24h", polar.End!.Value + polar.End.Unit);
    }

    [Fact]
    public void S19860_a_base_style_s_card_is_its_base_s_and_holds_its_widest_detail()
    {
        var row = SunFace.Sizing(ItemBase.Row, Locale.En);
        Assert.Equal(60, row.Natural.Height);
        Assert.Equal(30, SunFace.Sizing(ItemBase.Thin, Locale.En).Natural.Height);
        Assert.Equal((110, 100), (SunFace.Sizing(ItemBase.Tile, Locale.En).Natural.Width, SunFace.Sizing(ItemBase.Tile, Locale.En).Natural.Height));

        // The row's least holds its widest detail whole; the thin row and the tile carry none.
        Assert.True(SunFace.Sizing(ItemBase.Thin, Locale.En).Min.Width < row.Min.Width);
        Assert.True(row.Min.Width >= ItemLayout.WidestLine(["Sunrise 10:58 PM · 18h 56m daylight"]));
        Assert.Equal([true, false, false], new[] { ItemBase.Row, ItemBase.Thin, ItemBase.Tile }.Select(SunFace.Detailed));
        Assert.Equal(row, SunLayout.Sizing(new SunConfig { Style = SunStyle.Row }));
    }
}
