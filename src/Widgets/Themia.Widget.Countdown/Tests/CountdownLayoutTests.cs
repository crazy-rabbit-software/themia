using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Countdown.Tests;

/// <summary>[S-1447] [S-1448] [S-11303] [S-11803] [S-18703] The countdown's item on the bases: its value width, its progress, its card.</summary>
public sealed class CountdownLayoutTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 12, 0, 0, TimeSpan.FromHours(2));

    [Fact]
    public void S1448_progress_runs_from_when_the_target_was_set_to_the_target()
    {
        var config = new CountdownConfig();
        config.Retarget(Now.AddHours(10), Now.AddHours(-30));
        Assert.Equal(0.75, CountdownLayout.Progress(config, Now)!.Value, 6);
        Assert.Equal(1, CountdownLayout.Progress(config, Now.AddDays(5)));
        Assert.Equal(0, CountdownLayout.Progress(config, Now.AddDays(-5)));

        // Unknown when it was set, set after the target, or no target at all: no bar.
        Assert.Null(CountdownLayout.Progress(new CountdownConfig { Target = Now }, Now));
        Assert.Null(CountdownLayout.Progress(new CountdownConfig { Target = Now, Created = Now.AddHours(1) }, Now));
        Assert.Null(CountdownLayout.Progress(new CountdownConfig(), Now));
    }

    [Fact]
    public void S1448_clone_keeps_the_creation_time()
    {
        var config = new CountdownConfig();
        config.Retarget(Now.AddHours(10), Now);
        Assert.Equal(Now, ((CountdownConfig)config.Clone()).Created);
    }

    [Fact]
    public void S1447_the_readout_is_sized_on_the_readings_shape_so_a_tick_does_not_move_it()
    {
        Assert.Equal("8d 8h", CountdownLayout.Shape("3d 5h"));
        Assert.Equal(CountdownLayout.Shape("3d 5h"), CountdownLayout.Shape("2d 9h"));
        Assert.NotEqual(CountdownLayout.Shape("3d 5h"), CountdownLayout.Shape("23h 59m"));
    }

    [Fact]
    public void S18703_the_value_is_sized_on_the_widest_reading_of_its_format()
    {
        Assert.Equal("88 days ago", CountdownLayout.Widest(CountdownFormat.Days, Locale.En));
        Assert.Equal("888 days ago", CountdownLayout.Widest(CountdownFormat.Days, Locale.En, dayFigures: 3));
        Assert.True(HeroFit.Ems(CountdownLayout.Widest(CountdownFormat.DaysHoursMinutesSeconds, Locale.En)) > HeroFit.Ems(CountdownLayout.Widest(CountdownFormat.DaysHoursMinutes, Locale.En)));
        Assert.Null(typeof(CountdownConfig).GetProperty("Size"));
    }

    [Fact]
    public void S11803_the_card_is_sized_for_its_own_targets_day_count_and_changes_with_the_target_not_the_clock()
    {
        var now = new DateTimeOffset(2026, 11, 12, 10, 42, 0, TimeSpan.Zero);
        CountdownConfig At(int days)
        {
            var config = new CountdownConfig();
            config.Retarget(now.AddDays(days), now);
            return config;
        }

        Assert.Equal(2, CountdownLayout.DayFigures(new CountdownConfig()));
        Assert.Equal(2, CountdownLayout.DayFigures(At(0)));
        Assert.Equal(2, CountdownLayout.DayFigures(At(40)));
        Assert.Equal(3, CountdownLayout.DayFigures(At(400)));
        Assert.Equal(4, CountdownLayout.DayFigures(At(4000)));

        // Days until a date need the figures that date needs: a near target is narrower than a far one,
        // and both narrower than sizing every countdown for 999 days.
        var near = CountdownLayout.Sizing(At(40), Locale.En).Natural.Width;
        var far = CountdownLayout.Sizing(At(400), Locale.En).Natural.Width;
        Assert.True(near <= far);
        Assert.True(HeroFit.Ems(CountdownLayout.Widest(CountdownFormat.Days, Locale.En, 2)) < HeroFit.Ems(CountdownLayout.Widest(CountdownFormat.Days, Locale.En, 3)));

        // A moment has no "ago": the Auto card is sized on a reading it can draw, not "in a moment ago" (in English its widest is "in a moment" itself).
        Assert.Equal("in a moment", CountdownLayout.Widest(CountdownFormat.Auto, Locale.En));

        // Within a day the reading is hours and minutes: the "88h 88m ago" a two-figure card holds.
        Assert.True(HeroFit.Ems(CountdownLayout.Widest(CountdownFormat.Auto, Locale.En)) >= HeroFit.Ems(CountdownLayout.Shape("23h 59m ago")));
    }

    [Fact]
    public void S18703_each_style_is_its_bases_card_and_no_progress_setting_is_left()
    {
        Assert.Equal(CountdownStyle.Row, new CountdownConfig().Style);
        Assert.Equal(60, CountdownLayout.Sizing(new CountdownConfig(), Locale.En).Natural.Height);
        Assert.Equal(30, CountdownLayout.Sizing(new CountdownConfig { Style = CountdownStyle.Thin }, Locale.En).Natural.Height);
        Assert.Equal(new SizeDip(110, 100), CountdownLayout.Sizing(new CountdownConfig { Style = CountdownStyle.Tile }, Locale.En).Natural);
        Assert.Equal(GaugeLayout.Sizing(CountdownLayout.Gauge(new CountdownConfig(), Locale.En)), CountdownLayout.Sizing(new CountdownConfig { Style = CountdownStyle.Gauge }, Locale.En));
        Assert.Null(typeof(CountdownConfig).GetProperty("ShowProgress"));
        Assert.Equal(4, ((IStyled)new CountdownConfig()).Styles.Count);
    }

    [Fact]
    public void S18703_the_item_reads_the_name_the_date_the_time_left_and_the_share_gone()
    {
        var config = new CountdownConfig { Label = "Trip", Format = CountdownFormat.DaysHoursMinutes };
        config.Retarget(Now.AddDays(3).AddHours(5), Now.AddDays(-1));
        var item = CountdownLayout.Item(config, Now, TimeZoneInfo.Utc, Locale.En)!;
        Assert.Equal("Trip", item.Title);
        Assert.Equal(CountdownFormatter.TargetLabel(config.Target!.Value, Now, TimeZoneInfo.Utc, Locale.En), item.Subtitle);
        Assert.Equal(CountdownFormatter.Read(config.Target.Value, Now, config.Format, Locale.En).Text, item.End!.Value);
        Assert.Equal(CountdownLayout.Progress(config, Now)!.Value, item.Bar!.To, 6);
        Assert.Empty(item.Controls);

        // Gone by: critical; untitled: "Untitled"; no creation time: no bar; no target: no item.
        Assert.Equal(ColourRole.Critical, CountdownLayout.Item(config, Now.AddDays(9), TimeZoneInfo.Utc, Locale.En)!.End!.Role);
        Assert.Equal(CountdownFormatter.Untitled(Locale.En), CountdownLayout.Item(new CountdownConfig { Target = Now.AddDays(1) }, Now, TimeZoneInfo.Utc, Locale.En)!.Title);
        Assert.Null(CountdownLayout.Item(new CountdownConfig { Target = Now.AddDays(1) }, Now, TimeZoneInfo.Utc, Locale.En)!.Bar);
        Assert.Null(CountdownLayout.Item(new CountdownConfig(), Now, TimeZoneInfo.Utc, Locale.En));
    }

    [Fact]
    public void S18703_on_the_gauge_the_arc_is_the_share_gone_and_the_name_under_it()
    {
        var config = new CountdownConfig { Label = "Trip" };
        config.Retarget(Now.AddHours(10), Now.AddHours(-30));
        var fill = CountdownLayout.Fill(config, Now, Locale.En)!;
        Assert.Equal(0.75, fill.Share!.Value, 6);
        Assert.Equal("Trip", fill.Title);
        Assert.Null(CountdownLayout.Fill(new CountdownConfig(), Now, Locale.En));
    }
}
