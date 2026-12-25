using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Meeting.Tests;

/// <summary>[S-22941] Where the Next meeting's parts stand in every body.</summary>
public sealed class MeetingLayoutTests
{
    private const double Join = 47;

    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * 0.55);

    private static IReadOnlyList<MeetingSpot> Fit(MeetingSays says, double width, double height, bool bar = false)
        => MeetingLayout.Fit(says, new MeterRoom(width, height, bar ? 30 : 0), Join, Wide);

    private static readonly MeetingSays[] States =
    [
        MeetingWordsTests.Of(MeetingWordsTests.Review, 10.7), MeetingWordsTests.Of(MeetingWordsTests.Review, 11.3), MeetingWordsTests.Of(MeetingWordsTests.Review, -100),
        MeetingWordsTests.Of(MeetingWordsTests.Review with { Subject = "Design review of the new onboarding with the product and research teams", JoinUrl = null }, 9),
        MeetingWordsTests.Of(MeetingWordsTests.Review, 10.7, locale: Locale.De), MeetingWords.Waiting("Loading"),
    ];

    [Fact]
    public void S22941_every_part_stands_in_the_body_on_whole_dips_and_on_no_other()
    {
        foreach (var says in States)
        {
            foreach (var bar in new[] { false, true })
            {
                for (var width = 60; width <= 900; width += 10)
                {
                    for (var height = bar ? 80 : 40; height <= 400; height += 10)
                    {
                        var spots = Fit(says, width, height, bar);
                        var at = $"{says.Until} {width} x {height}, bar {bar}";
                        Assert.True(spots.Count > 0, at);
                        foreach (var spot in spots)
                        {
                            var b = spot.Box;
                            Assert.True(b.X >= 0 && b.Y >= 0 && b.X + b.Width <= width && b.Y + b.Height <= height - (bar ? 30 : 0), $"{at}: {spot.Slot} {b}");
                            Assert.True(b.X == Math.Floor(b.X) && b.Y == Math.Floor(b.Y), $"{at}: {spot.Slot} {b}");
                            Assert.All(spots.Where(o => o != spot), o => Assert.False(b.X < o.Box.X + o.Box.Width && o.Box.X < b.X + b.Width && b.Y < o.Box.Y + o.Box.Height && o.Box.Y < b.Y + b.Height, $"{at}: {spot.Slot} {b} on {o.Slot} {o.Box}"));
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S22941_the_title_bar_says_the_name_and_the_time_until_it_the_body_neither()
    {
        Assert.Equal([MeetingSlot.Time, MeetingSlot.Place, MeetingSlot.Join], Fit(States[0], 300, 90, bar: true).Select(s => s.Slot));
        Assert.Equal([MeetingSlot.Name, MeetingSlot.Until, MeetingSlot.Time, MeetingSlot.Place, MeetingSlot.Join], Fit(States[0], 300, 90).Select(s => s.Slot));
        Assert.Equal([MeetingSlot.Name, MeetingSlot.Until, MeetingSlot.Place, MeetingSlot.Join], Fit(States[0], 300, 60).Select(s => s.Slot));

        // A larger card says no more, at the same text sizes.
        Assert.Equal(Fit(States[0], 300, 90).Select(s => (s.Slot, s.Step)), Fit(States[0], 900, 400).Select(s => (s.Slot, s.Step)));
    }

    [Fact]
    public void S22941_the_least_card_says_the_time_until_it_whole()
    {
        // It said "1." of "18m" in 20 by 20.
        var spot = Assert.Single(Fit(States[0], 20, 20));
        Assert.Equal((MeetingSlot.Until, "18′"), (spot.Slot, spot.Text));
        Assert.True(Wide(spot.Text, spot.Step) <= spot.Box.Width);
        Assert.Equal(0, MeetingLayout.MarkRoom(20));
        Assert.True(MeetingLayout.MarkRoom(60) > 0);
    }

    [Fact]
    public void S22941_nothing_moves_while_the_minutes_run()
    {
        foreach (var (width, height) in new[] { (170.0, 60.0), (300, 60), (300, 90), (610, 130) })
        {
            GraphBox[] At(double hour) => [.. Fit(MeetingWordsTests.Of(MeetingWordsTests.Review, hour), width, height).Select(s => s.Box)];
            Assert.All(Enumerable.Range(2, 55), m => Assert.Equal(At(10 + (2 / 60d)), At(10 + (m / 60d))));
        }
    }
}
