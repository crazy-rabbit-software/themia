using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Music.Tests;

/// <summary>[S-21081] [S-22640] Now playing's one arrangement, at every size, in every set of parts that matters.</summary>
public sealed class MusicLayoutTests
{
    private static readonly MusicSays Track = new(true, true, true, "Northern Lights", "Aurora Quartet", "Long Winter", string.Empty, "1:14", "2:28 left", "8:88", "8:88 left");

    private static readonly MusicSays Idle = new(false, false, false, string.Empty, string.Empty, string.Empty, string.Empty, "0:00", "0:00 left", "8:88", "8:88 left") { Nothing = "Nothing playing", Nobody = "No music", Hint = "Start a song in any player" };

    private static readonly MusicPart[] All = [.. PartRules.All<MusicPart>()];

    private static double Wide(string text, TypeStep step) => text.Length * step.FontSize * 0.55;

    private static IReadOnlyList<MusicSpot> Fit(double width, double height, MusicStyle style = MusicStyle.Side, MusicSays? says = null, MusicPart[]? shown = null, bool hidden = false)
    {
        var parts = shown ?? All;
        var bar = !hidden && MusicLayout.Least(parts, width, height).Width == 0 ? 30 : 0;
        return MusicLayout.Fit(style, parts, says ?? Track, new MeterRoom(width, height, bar, !hidden), Wide);
    }

    private static MusicSpot? Of(IReadOnlyList<MusicSpot> spots, MusicSlot slot) => spots.SingleOrDefault(s => s.Slot == slot);

    [Theory]
    [InlineData(MusicStyle.Side, false)]
    [InlineData(MusicStyle.Side, true)]
    [InlineData(MusicStyle.Cover, false)]
    [InlineData(MusicStyle.Cover, true)]
    public void S21081_at_every_size_every_part_stands_inside_the_card_and_none_over_another(MusicStyle style, bool hidden)
    {
        MusicPart[][] sets = [All, [.. All.Except([MusicPart.Cover])], [.. All.Except([MusicPart.Bar])], [MusicPart.Title], [MusicPart.Previous, MusicPart.PlayPause, MusicPart.Next], [MusicPart.Bar], [MusicPart.Cover]];
        foreach (var shown in sets)
        {
            foreach (var says in new[] { Track, Track with { Timed = false }, Idle })
            {
                for (var w = 20; w <= 640; w += 20)
                {
                    for (var h = 20; h <= 420; h += 10)
                    {
                        var spots = Fit(w, h, style, says, shown, hidden);
                        var body = !hidden && MusicLayout.Least(shown, w, h).Width == 0 ? h - 30 : h;
                        Assert.All(spots, s => Assert.True(s.Box is { X: >= 0, Y: >= 0, Width: >= 1, Height: >= 1 } && s.Box.X + s.Box.Width <= w && s.Box.Y + s.Box.Height <= body, $"{s.Slot} at {w}x{h}: {s.Box} in {body}"));
                        for (var i = 0; i < spots.Count; i++)
                        {
                            for (var j = i + 1; j < spots.Count; j++)
                            {
                                var (a, b) = (spots[i].Box, spots[j].Box);
                                Assert.False(a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height, $"{spots[i].Slot} over {spots[j].Slot} at {w}x{h}");
                            }
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S22640_a_new_card_has_a_system_widget_s_margins_and_is_filled_by_the_cover_and_the_bar()
    {
        var spots = Fit(300, 130);
        Assert.Equal(new(12, 12, 76, 76), Of(spots, MusicSlot.Cover)!.Box);
        var bar = Of(spots, MusicSlot.Bar)!.Box;
        Assert.Equal((100, 288, 88), (bar.X, bar.X + bar.Width, bar.Y + bar.Height));

        // The song is the title bar's: the body never says it again.
        Assert.Null(Of(spots, MusicSlot.Title));
        Assert.Equal("Aurora Quartet", Of(spots, MusicSlot.Byline)!.Text);
    }

    [Fact]
    public void S22640_with_the_title_bar_hidden_the_song_has_a_whole_line_of_the_body()
    {
        var spots = Fit(300, 130, hidden: true);
        var (title, cover) = (Of(spots, MusicSlot.Title)!, Of(spots, MusicSlot.Cover)!.Box);
        Assert.Equal((cover.X + cover.Width + 12, 288), (title.Box.X, title.Box.X + title.Box.Width));
        Assert.True(title.Box.Y + title.Box.Height <= Of(spots, MusicSlot.PlayPause)!.Box.Y);
    }

    [Fact]
    public void S22640_what_stands_and_where_never_follows_the_song()
    {
        var other = Track with { Title = "Variations on a Theme That Keeps Going Long After the Card Ends", Artist = "The Northern Lights Chamber Orchestra", Album = "Two" };
        foreach (var (w, h) in new[] { (300, 130), (200, 40), (130, 130), (460, 190), (300, 300), (90, 90) })
        {
            Assert.Equal(Fit(w, h).Select(s => (s.Slot, s.Box)), Fit(w, h, says: other).Select(s => (s.Slot, s.Box)));
        }
    }

    [Theory]
    [InlineData(300, 130)]
    [InlineData(460, 190)]
    [InlineData(200, 300)]
    public void S21083_the_buttons_are_one_size_at_the_right_edge_in_order(double width, double height)
    {
        var spots = Fit(width, height);
        var (previous, play, next) = (Of(spots, MusicSlot.Previous)!.Box, Of(spots, MusicSlot.PlayPause)!.Box, Of(spots, MusicSlot.Next)!.Box);
        Assert.All([previous, play, next], b => Assert.Equal((28, 28), (b.Width, b.Height)));
        Assert.True(previous.X < play.X && play.X < next.X);
        Assert.Equal(width - 12, next.X + next.Width);
    }

    [Fact]
    public void S22640_a_larger_card_is_the_same_one_larger()
    {
        MusicSlot[] Slots(double w, double h) => [.. Fit(w, h).Select(s => s.Slot).Order()];
        Assert.Equal(Slots(300, 130), Slots(460, 190));
        Assert.Equal(Slots(300, 130), Slots(900, 400));
        Assert.Equal(Fit(300, 130).Single(s => s.Slot == MusicSlot.Byline).Step, Fit(900, 400).Single(s => s.Slot == MusicSlot.Byline).Step);
    }

    [Fact]
    public void S16507_a_cover_alone_is_the_whole_card_without_a_title_bar()
    {
        var spot = Assert.Single(Fit(160, 160, shown: [MusicPart.Cover]));
        Assert.Equal((MusicSlot.Cover, new(0, 0, 160, 160), true), (spot.Slot, spot.Box, spot.Edge));
    }

    [Fact]
    public void S21084_a_song_without_a_length_and_a_card_without_the_bar_have_none()
    {
        Assert.Null(Of(Fit(300, 130, says: Track with { Timed = false }), MusicSlot.Bar));
        Assert.Null(Of(Fit(300, 130, shown: [.. All.Except([MusicPart.Bar])]), MusicSlot.Bar));
    }

    [Fact]
    public void S21089_nothing_playing_is_one_quiet_line_shorter_where_it_does_not_fit()
    {
        Assert.Equal(["Nothing playing", "Start a song in any player"], Fit(300, 130, says: Idle).Select(s => s.Text));
        Assert.Equal(["No music"], Fit(80, 40, says: Idle).Select(s => s.Text));
    }

    [Fact]
    public void S22640_the_title_bar_says_the_time_played_and_left_held_at_the_song_s_widest()
    {
        static string[] Said(IReadOnlyList<IReadOnlyList<MeterRun>> words) => [.. words.Select(w => string.Concat(w.Select(r => r.Text)))];
        var (words, held) = MusicWords.Times(Track, All);
        Assert.Equal(["1:14   2:28 left", "1:14"], Said(words));
        Assert.Equal(["8:88   8:88 left", "8:88"], Said(held));
        Assert.Equal(["2:28 left"], Said(MusicWords.Times(Track, [MusicPart.Length]).Words));
        Assert.Empty(MusicWords.Times(Track, [MusicPart.Bar]).Words);
        Assert.Empty(MusicWords.Times(Track with { Timed = false }, All).Words);
    }
}
