using Themia.Sdk.Facts;
using Themia.Sdk.WinUI;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.MoonTimes.Tests;

/// <summary>[S-11125] [S-14695] [S-22450] [S-22451] The moon's times, a single metric each.</summary>
public sealed class MoonMetricTests
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("+1", TimeSpan.FromHours(1), null, null);

    /// <summary>The day before the full moon of December 2026.</summary>
    private static readonly DateTimeOffset Eve = At(12, 23, 10, 42);

    private static DateTimeOffset At(int month, int day, int hour, int minute = 0) => new(2026, month, day, hour, minute, 0, TimeSpan.FromHours(1));

    private static FactCard Card(MoonTimeKind kind, DateTimeOffset now, double latitude = 47.37) => MoonTimeRules.Card(kind, now, latitude, 8.54, Zone);

    private static string Say(IEnumerable<FactWords> words) => string.Join(", ", words.Select(w => w.Ways[0]));

    [Fact]
    public void S22450_before_it_rises_the_card_says_when_and_until_when_it_is_up()
    {
        var card = Card(MoonTimeKind.Rise, Eve);

        Assert.StartsWith("in ", card.Note!.Ways[0], StringComparison.Ordinal);
        Assert.StartsWith("up until ", Say(card.Context), StringComparison.Ordinal);
        Assert.EndsWith("99% lit", Say(card.Context), StringComparison.Ordinal);
        Assert.Equal(["Up for", "Full moon", "New moon"], card.Rows.Select(r => r.Row.Name));

        var track = Assert.IsType<FactTrack>(card.Picture);
        Assert.Equal(0, track.Now);
        var up = Assert.Single(track.Stretches);
        Assert.Equal(track.Own!.At, up.From);
        Assert.True(up.To > up.From && up.To <= 1);
    }

    [Fact]
    public void S22450_while_it_is_up_its_set_says_since_when_and_the_track_starts_light()
    {
        var card = Card(MoonTimeKind.Set, At(12, 23, 21));

        Assert.StartsWith("up since ", Say(card.Context), StringComparison.Ordinal);
        Assert.Equal(0, Assert.IsType<FactTrack>(card.Picture).Stretches[0].From);
        Assert.StartsWith("tomorrow, in ", Say(card.Line!), StringComparison.Ordinal);
    }

    [Fact]
    public void S22451_a_phase_is_a_date_counted_in_days_never_hours()
    {
        var eve = Card(MoonTimeKind.NextFull, Eve);
        Assert.Equal(["Thu, Dec 24", "Dec 24"], eve.Figures.Select(f => f.Text));
        Assert.Equal("tomorrow", eve.Note!.Ways[0]);
        Assert.StartsWith("up tonight from ", Say(eve.Context), StringComparison.Ordinal);

        // The day itself, from its first minute to its last.
        foreach (var hour in new[] { 0, 12, 23 })
        {
            var today = Card(MoonTimeKind.NextFull, At(12, 24, hour, 30));
            Assert.Equal("Today", today.Figures[0].Text);
            Assert.Null(today.Note);
            Assert.Contains("100% lit now", Say(today.Context), StringComparison.Ordinal);
        }

        Assert.NotEqual("Today", Card(MoonTimeKind.NextFull, At(12, 25, 0, 30)).Figures[0].Text);
    }

    [Fact]
    public void S22451_a_new_moon_after_a_full_one_says_the_full_one_comes_first()
    {
        Assert.StartsWith("full moon first, tomorrow", Say(Card(MoonTimeKind.NextNew, Eve).Context), StringComparison.Ordinal);
        Assert.DoesNotContain("full moon", Say(Card(MoonTimeKind.NextNew, At(12, 28, 12)).Context), StringComparison.Ordinal);
    }

    [Fact]
    public void S22451_the_cycle_is_five_phases_with_the_own_one_named_and_the_others_by_date()
    {
        foreach (var kind in new[] { MoonTimeKind.NextFull, MoonTimeKind.NextNew })
        {
            for (var day = 1; day <= 30; day++)
            {
                var cycle = Assert.IsType<FactCycle>(Card(kind, At(11, day, 12)).Picture);
                Assert.Equal(5, cycle.Phases.Count);
                Assert.Equal(kind == MoonTimeKind.NextFull ? "Full" : "New", Assert.Single(cycle.Phases, p => p.Own).Label);
                Assert.Equal(cycle.Phases.OrderBy(p => p.At), cycle.Phases);
                Assert.All(cycle.Phases, p => Assert.InRange(p.At, 0, 1));
            }
        }
    }

    [Fact]
    public void S22450_every_time_holds_in_every_box_through_a_month_and_near_the_pole()
    {
        foreach (var kind in Enum.GetValues<MoonTimeKind>())
        {
            for (var day = 1; day <= 29; day += 4)
            {
                foreach (var latitude in new[] { 47.37, -33.9, 78.2 })
                {
                    FactPlans.Hold(Card(kind, At(12, day, (day * 5) % 24, 42), latitude));
                }
            }
        }
    }

    [Fact]
    public void S22450_a_moon_that_does_not_rise_or_set_near_the_pole_is_no_reading_with_its_reason()
    {
        var off = Enumerable.Range(1, 28).Select(d => Card(MoonTimeKind.Rise, At(12, d, 12), 85)).Where(c => c.Off is not null).ToList();
        Assert.NotEmpty(off);
        Assert.All(off, c => Assert.Contains(Assert.Single(c.Off!).Ways[0], new[] { "up day and night", "not today" }));
    }

    [Fact]
    public void S14695_a_time_card_is_its_kind_and_its_menu_the_place()
    {
        Assert.Equal(MoonTimeKind.Set, new MoonsetConfig().Time);
        var menu = new WidgetMenuLines(() => { });
        ((IWidgetModule)new MoonriseModule()).MenuLines(menu, new MoonriseConfig());
        Assert.NotEmpty(menu.Lines);
    }
}
