using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Meeting.Tests;

/// <summary>[S-22941] Where the next event's parts stand in every body.</summary>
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
    public void S23353_the_body_says_the_name_then_where_and_who_then_the_notes()
    {
        Assert.Equal([MeetingSlot.Name, MeetingSlot.Place, MeetingSlot.Join], Fit(States[0], 300, 90, bar: true).Select(s => s.Slot));
        var natural = Fit(States[0], 300, 150, bar: true);
        Assert.Equal([MeetingSlot.Name, MeetingSlot.Place, MeetingSlot.Join, MeetingSlot.Notes], natural.Select(s => s.Slot));
        Assert.Equal("Room 4.12 · Ana Silva", natural[1].Text);
        Assert.Equal(3, natural[3].Lines);

        // Without a title bar the time until it and when it is lead.
        Assert.Equal([MeetingSlot.Name, MeetingSlot.Until, MeetingSlot.Time, MeetingSlot.Place, MeetingSlot.Join], Fit(States[0], 300, 90).Select(s => s.Slot));
        Assert.Equal([MeetingSlot.Name, MeetingSlot.Until, MeetingSlot.Place, MeetingSlot.Join], Fit(States[0], 300, 60).Select(s => s.Slot));

        // A larger card has more lines of the notes, at the same text sizes.
        var large = Fit(States[0], 900, 400, bar: true);
        Assert.Equal(natural.Select(s => (s.Slot, s.Step)), large.Select(s => (s.Slot, s.Step)));
        Assert.True(large[3].Lines > 3);
    }

    [Fact]
    public void S23353_what_an_event_lacks_leaves_no_hole()
    {
        MeetingSays Says(Func<Themia.Core.Office.CalendarEvent, Themia.Core.Office.CalendarEvent> change) => MeetingWordsTests.Of(change(MeetingWordsTests.Review), 10.7);
        Assert.Equal([MeetingSlot.Name, MeetingSlot.Who, MeetingSlot.Join, MeetingSlot.Notes], Fit(Says(e => e with { Location = null }), 300, 150, bar: true).Select(s => s.Slot));
        Assert.Equal([MeetingSlot.Name, MeetingSlot.Notes], Fit(Says(e => e with { Location = null, Organizer = null, JoinUrl = null }), 300, 150, bar: true).Select(s => s.Slot));
        Assert.Equal([MeetingSlot.Name], Fit(Says(e => e with { Location = null, Organizer = null, JoinUrl = null, Notes = null }), 300, 150, bar: true).Select(s => s.Slot));

        // Too long for one line, where and who have one each; a long name a second one.
        var spots = Fit(Says(e => e with { Subject = "Design review of the new onboarding, second round", Location = "Conference centre, north wing, room 4.12" }), 300, 200, bar: true);
        Assert.Equal((2, MeetingSlot.Place, MeetingSlot.Who), (spots[0].Lines, spots[1].Slot, spots[2].Slot));

        // Beside the texts there is no room for Join: it stands under them.
        var narrow = Fit(States[0], 120, 240, bar: true);
        var (join, place) = (narrow.Single(s => s.Slot == MeetingSlot.Join), narrow.Single(s => s.Slot == MeetingSlot.Place));
        Assert.True(join.Box.Y >= place.Box.Y + place.Box.Height);

        // Narrower without a title bar: how long until it and the whole name, on as many lines as it takes.
        var slim = Fit(States[0], 60, 160);
        Assert.Equal([MeetingSlot.Until, MeetingSlot.Name], slim.Select(s => s.Slot));
        Assert.True(slim[1].Lines > 1);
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
