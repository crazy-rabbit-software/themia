using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-21830]..[S-21832] What comes that lasts whole days, how far off it is, and the days asked for to say it.</summary>
public sealed class ComingRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 23);

    private static CalendarEvent Days(string name, DateOnly first, int days, bool declined = false)
        => CalendarEvent.AllDayEvent(name, name, first, first.AddDays(days)) with { Declined = declined };

    private static string Name(ComingItem item) => item.Item.Event?.Subject ?? item.Item.Birthday!.Name;

    [Fact]
    public void S21830_the_next_leads_the_rest_follow_and_what_is_over_is_latest_first()
    {
        var coming = ComingRules.Of(
            [Days("Ski", new(2027, 3, 23), 6), Days("Mountains", new(2026, 12, 26), 2), Days("Summer", new(2026, 9, 14), 10), Days("Fair", new(2026, 12, 11), 2), Days("No", new(2026, 12, 24), 1, declined: true), Days("Far", new(2027, 6, 1), 1)],
            [new Birthday("Jonas", 12, 26, null), new Birthday("Mia", 12, 23, null)], Today);
        Assert.Equal("Mountains", Name(coming.Next!.Value));
        Assert.Equal(["Jonas", "Ski"], coming.After.Select(Name));
        Assert.Equal(["Fair", "Summer"], coming.Earlier.Select(Name));
        Assert.Equal((2, new DateOnly(2026, 12, 27)), (coming.Next.Value.Days, coming.Next.Value.Last));
    }

    [Fact]
    public void S21830_what_is_under_way_leads()
    {
        var coming = ComingRules.Of([Days("Trip", Today.AddDays(-2), 5), Days("Later", Today.AddDays(1), 1)], [], Today);
        Assert.Equal(("Trip", 1), (Name(coming.Next!.Value), coming.After.Count));
        Assert.Null(ComingRules.Of([], [], Today).Next);
    }

    [Fact]
    public void S21831_its_days_and_how_long_ago()
    {
        var trip = ComingRules.Of([Days("Trip", new(2026, 12, 26), 2)], [], Today).Next!.Value;
        Assert.Equal("Dec 26 – 27", ComingRules.Dates(Locale.En, trip));
        Assert.Equal("Dec 30 – Jan 2", ComingRules.Span(Locale.En, new(2026, 12, 30), new(2027, 1, 2)));
        Assert.Equal("Dec 26", ComingRules.Span(Locale.En, new(2026, 12, 26), new(2026, 12, 26)));

        // A language that writes the day first says both dates whole.
        Assert.Contains("26", ComingRules.Span(Locale.De, new(2026, 12, 26), new(2026, 12, 27)), StringComparison.Ordinal);
        Assert.Equal(2, ComingRules.Span(Locale.De, new(2026, 12, 26), new(2026, 12, 27)).Split("Dez").Length - 1);
        var over = ComingRules.Of([Days("Fair", new(2026, 12, 11), 2), Days("Summer", new(2026, 9, 14), 10)], [], Today).Earlier;
        Assert.Equal(["11 days ago", "3 months ago"], over.Select(i => ComingRules.Ago(Locale.En, i, Today)));
        Assert.Equal("In 3 days", ComingRules.Headline("in 3 days"));
    }

    [Fact]
    public void S21832_a_calendar_on_today_asks_for_what_comes_and_one_paged_away_for_its_own_days()
    {
        var (first, last) = (new DateOnly(2026, 12, 1), new DateOnly(2027, 1, 9));
        Assert.Equal((first, Today.AddDays(120)), ComingRules.Loads(first, last, Today, 120));
        Assert.Equal((Today, Today.AddDays(120)), ComingRules.Loads(new(2027, 1, 31), new(2027, 3, 6), Today, 120));
        Assert.Equal((new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30)), ComingRules.Loads(new(2026, 6, 1), new(2026, 6, 30), Today, 120));
        Assert.Equal((new DateOnly(2028, 1, 1), new DateOnly(2028, 12, 31)), ComingRules.Loads(new(2028, 1, 1), new(2028, 12, 31), Today, 120));
    }
}
