using System.Text.RegularExpressions;
using Themia.Core.Tests;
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

        var track = Assert.IsType<FactTrack>(card.Picture);
        Assert.Equal(0, track.Now);
        var up = Assert.Single(track.Stretches);
        Assert.True(up.From > 0 && up.To > up.From && up.To <= 1);
    }

    [Fact]
    public void S22450_while_it_is_up_its_set_says_since_when_and_the_track_starts_light()
    {
        var card = Card(MoonTimeKind.Set, At(12, 23, 21));

        Assert.Contains("up since ", Say(card.Context), StringComparison.Ordinal);
        Assert.Equal(0, Assert.IsType<FactTrack>(card.Picture).Stretches[0].From);
        Assert.Equal("tomorrow", card.Says!.Ways[0]);
        Assert.StartsWith("tomorrow, ", Say(card.Context), StringComparison.Ordinal);
    }

    [Fact]
    public void S22451_a_phase_is_a_date_counted_in_days_never_hours()
    {
        var eve = Card(MoonTimeKind.NextFull, Eve);
        Assert.Equal(["Dec 24"], eve.Figures.Select(f => f.Text));
        Assert.Equal("tomorrow", eve.Note!.Ways[0]);
        Assert.StartsWith("up tonight from ", Say(eve.Context), StringComparison.Ordinal);

        // The day itself, from its first minute to its last.
        foreach (var hour in new[] { 0, 12, 23 })
        {
            var today = Card(MoonTimeKind.NextFull, At(12, 24, hour, 30));
            Assert.Equal("Today", today.Figures[0].Text);
            Assert.Null(today.Note);
            Assert.StartsWith("up ", Say(today.Context), StringComparison.Ordinal);
            Assert.DoesNotContain("lit", Say(today.Context), StringComparison.Ordinal);

            // The other phase's card names it: "100% lit, shrinking" would be at odds with a moon that is full.
            var other = Say(Card(MoonTimeKind.NextNew, At(12, 24, hour, 30)).Context);
            Assert.Contains("Full moon today", other, StringComparison.Ordinal);
            Assert.DoesNotContain("lit", other, StringComparison.Ordinal);
        }

        Assert.NotEqual("Today", Card(MoonTimeKind.NextFull, At(12, 25, 0, 30)).Figures[0].Text);
    }

    [Fact]
    public void S22451_a_phase_s_short_figure_is_the_days_to_go_and_its_day_has_none()
    {
        Assert.Null(Card(MoonTimeKind.NextFull, At(12, 24, 12)).ShortFigure);
        Assert.Equal("14d", Card(MoonTimeKind.NextFull, At(12, 10, 12)).ShortFigure);
    }

    /// <summary>[S-22451] The ring fills to the card's own phase and is whole on its day.</summary>
    [Fact]
    public void S22451_the_cycle_fills_from_one_phase_to_the_next()
    {
        double Over(int day) => Assert.IsType<FactCycle>(Card(MoonTimeKind.NextFull, At(12, day, 12)).Picture).Over;
        for (var day = 1; day < 23; day++)
        {
            Assert.InRange(Over(day), 0, 1);
            Assert.True(Over(day) < Over(day + 1), $"December {day}");
        }

        Assert.Equal(1, Over(24));
        Assert.InRange(Over(26), 0, 0.2);
    }

    [Fact]
    public void S22450_every_time_holds_in_every_box_through_a_month_and_near_the_pole()
    {
        foreach (var kind in Enum.GetValues<MoonTimeKind>())
        {
            for (var day = 1; day <= 29; day += 7)
            {
                foreach (var latitude in new[] { -33.9, 78.2 })
                {
                    MeterWalk.Holds(Card(kind, At(12, day, (day * 5) % 24, 41), latitude));
                }
            }
        }
    }

    [Theory]
    [InlineData(23, 10)]
    [InlineData(23, 22)]
    [InlineData(24, 12)]
    [InlineData(30, 10)]
    public void S22451_every_preview_state_keeps_its_parts_apart_in_every_box(int day, int hour)
        => Assert.All(Enum.GetValues<MoonTimeKind>(), kind => MeterWalk.Holds(Card(kind, At(12, day, hour))));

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

    /// <summary>Digits, weekdays and months alike, so two states of one card are compared by their form.</summary>
    private static string Plain(string text) => Regex.Replace(Regex.Replace(Regex.Replace(text, "[0-9]+", "0"), "(Mon|Tue|Wed|Thu|Fri|Sat|Sun)", "Day"), "(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)", "Month")
        .Replace("PM", "AM", StringComparison.Ordinal);

    [Theory]
    [InlineData(MoonTimeKind.NextFull, 1, 14, 5, 14)]
    [InlineData(MoonTimeKind.NextNew, 1, 10, 9, 3)]
    public void S22451_a_phase_card_keeps_its_form_whatever_the_date_is(MoonTimeKind kind, int month, int day, int otherMonth, int otherDay)
    {
        // As many days before each: a narrow date and a wide one. What differs by the moon itself (tonight's rise, the cycle) is left out.
        var (one, other) = (Card(kind, At(month, day, 12)), Card(kind, At(otherMonth, otherDay, 12)));
        Assert.All(one.Figures.Concat(other.Figures), f => Assert.NotEmpty(f.Held));
        MeterWalk.Same(one with { Picture = null }, other with { Picture = null }, Plain, least: 69);
    }

    [Fact]
    public void S22450_every_live_wording_of_a_rise_and_a_set_says_how_wide_it_can_get()
    {
        for (var day = 1; day <= 28; day++)
        {
            foreach (var kind in new[] { MoonTimeKind.Rise, MoonTimeKind.Set })
            {
                var card = Card(kind, At(12, day, 12));
                Assert.All(card.Figures, f => Assert.NotEmpty(f.Held));
                Assert.All(card.Context.Append(card.Says!).Where(w => w.Ways[0].Any(char.IsDigit)), w => Assert.NotEmpty(w.Held));
            }
        }
    }
}
