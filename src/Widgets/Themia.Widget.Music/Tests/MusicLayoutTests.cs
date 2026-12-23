using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Xunit;

namespace Themia.Widget.Music.Tests;

/// <summary>[S-21081]..[S-21090] Now playing's arrangement, walked over every box a card can have.</summary>
public sealed class MusicLayoutTests
{
    private static readonly MusicPart[] All = [.. PartRules.All<MusicPart>()];

    private static readonly MusicSays Says = new(true, true, true, "Northern Lights", "Aurora Quartet", "Long Winter", "Windows Media Player", "1:14", "2:28 left", "8:88", "8:88 left")
    {
        Nothing = "Nothing playing",
        Nobody = "No music",
        Hint = "Start a song in any player",
    };

    private static readonly MusicSays Long = Says with
    {
        Title = "Variations on a Theme That Keeps Going Long After the Card Ends",
        Artist = "The Northern Lights Chamber Orchestra",
        Album = "Collected Recordings, Volume Two",
        ElapsedWidest = "88:88",
        LeftWidest = "88:88 left",
    };

    private static readonly MusicSays Idle = Says with { Track = false, Covered = false, Timed = false, Title = "", Artist = "", Album = "", Player = "" };

    /// <summary>Segoe UI as it is drawn: a little under half an em a character (the sample title, 15 characters at 20, measures 143).</summary>
    private static double Measure(string text, TypeStep step) => text.Length * step.FontSize * 0.475;

    private static MusicLay Fit(MusicStyle style, double w, double h, MusicSays? says = null, params MusicPart[] shown)
        => MusicLayout.Fit(style, shown.Length > 0 ? shown : All, says ?? Says, w, h, Measure);

    /// <summary>The part sets a card is walked in: every part, each part hidden alone, each alone, and the sets the folds make.</summary>
    private static IEnumerable<MusicPart[]> Sets()
    {
        yield return All;
        foreach (var part in All)
        {
            yield return [.. All.Where(p => p != part)];
            yield return [part];
        }

        yield return [MusicPart.Elapsed, MusicPart.Bar, MusicPart.Length];
        yield return [MusicPart.Previous, MusicPart.PlayPause, MusicPart.Next];
        yield return [MusicPart.Title, MusicPart.Artist, MusicPart.Album];
        yield return [MusicPart.Cover, MusicPart.Bar];
        yield return [MusicPart.Bar, MusicPart.Previous, MusicPart.PlayPause, MusicPart.Next];
    }

    private static readonly double[] Widths = [20, 25, 30, 39, 40, 48, 59, 60, 80, 99, 100, 110, 140, 159, 160, 200, 230, 259, 260, 300, 340, 399, 400, 500, 640, 800];
    private static readonly double[] Heights = [20, 25, 29, 30, 40, 59, 60, 80, 99, 100, 110, 129, 130, 140, 159, 160, 180, 199, 200, 240, 260, 300, 380, 500, 800];

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21081_every_part_stands_whole_in_the_box_on_whole_dips_and_over_no_other(MusicStyle style)
    {
        var wrong = new List<string>();
        foreach (var set in Sets())
        {
            foreach (var says in new[] { Says, Long, Idle, Says with { Covered = false }, Says with { Timed = false } })
            {
                foreach (var w in Widths)
                {
                    foreach (var h in Heights)
                    {
                        var spots = Fit(style, w, h, says, set).Spots;
                        var at = $"{style} {w}x{h} [{string.Join(',', set)}] '{says.Title}' covered {says.Covered} timed {says.Timed}";
                        if (spots.Count == 0)
                        {
                            wrong.Add($"{at}: empty");
                        }

                        foreach (var s in spots)
                        {
                            if (s.X < 0 || s.Y < 0 || s.Right > w || s.Bottom > h || s.Width < 1 || s.Height < 1)
                            {
                                wrong.Add($"{at}: {s.Slot} at {s.X},{s.Y} {s.Width}x{s.Height} leaves the box");
                            }

                            if (s.X % 1 != 0 || s.Y % 1 != 0)
                            {
                                wrong.Add($"{at}: {s.Slot} at {s.X},{s.Y} is off the whole DIP");
                            }
                        }

                        foreach (var (a, b) in spots.SelectMany((a, i) => spots.Skip(i + 1).Select(b => (a, b))))
                        {
                            // The play button may stand on the picture; the slider's band only on the air over a line of text.
                            var onPicture = a.Slot == MusicSlot.Cover && a.Edge && (b.Slot == MusicSlot.PlayPause || b.Slot == MusicSlot.Line);
                            if (!onPicture && a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom)
                            {
                                wrong.Add($"{at}: {a.Slot} {a.X},{a.Y} {a.Width}x{a.Height} over {b.Slot} {b.X},{b.Y} {b.Width}x{b.Height}");
                            }
                        }

                        if (spots.GroupBy(s => s.Slot).Any(g => g.Count() > 1))
                        {
                            wrong.Add($"{at}: a slot stands twice");
                        }
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(25))}");
    }

    /// <summary>What a card says and can do: the facts of its texts, its cover, its progress and its buttons.</summary>
    private static HashSet<string> Facts(MusicLay lay)
    {
        var facts = new HashSet<string>();
        foreach (var s in lay.Spots)
        {
            if (s.Text.Length == 0)
            {
                facts.Add(s.Slot is MusicSlot.Line or MusicSlot.Slider ? "progress" : s.Slot.ToString());
                continue;
            }

            foreach (var (name, said) in new[] { ("title", Says.Title), ("artist", Says.Artist), ("album", Says.Album), ("player", Says.Player), ("elapsed", Says.Elapsed), ("left", Says.Left) })
            {
                if (s.Text.Contains(said, StringComparison.Ordinal))
                {
                    facts.Add(name);
                }
            }
        }

        return facts;
    }

    private static bool Banded(double w, double h) => h >= MusicLayout.CoverFrom && w >= 100 && w <= MusicLayout.CoverWidest * h;

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21082_a_wider_or_a_higher_card_never_says_less(MusicStyle style)
    {
        var wrong = new List<string>();
        for (double w = 60; w <= 800; w += 10)
        {
            for (double h = 60; h <= 600; h += 10)
            {
                var facts = Facts(Fit(style, w, h));
                foreach (var (w2, h2) in new[] { (w + 10, h), (w, h + 10) })
                {
                    // Where the Cover style is still drawn as Side ([S-21086]) the next box is another arrangement, not a larger one.
                    if (style == MusicStyle.Cover && !Banded(w, h) && Banded(w2, h2))
                    {
                        continue;
                    }

                    // The cover alone may leave: a tile has one, the row it widens into has it again from 200 ([S-21092]).
                    var lost = facts.Where(f => f != "Cover").Except(Facts(Fit(style, w2, h2))).ToList();
                    if (lost.Count > 0)
                    {
                        wrong.Add($"{style} {w}x{h} -> {w2}x{h2} loses {string.Join(',', lost)}");
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(40))}");
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21083_type_stays_on_its_steps_and_buttons_keep_their_sizes(MusicStyle style)
    {
        TypeStep[] steps = [FamilyType.Caption, FamilyType.Caption with { SemiBold = true }, FamilyType.Body, FamilyType.BodyStrong, FamilyType.Title];
        double[] buttons = [MusicLayout.Button, MusicLayout.OnPicture, MusicLayout.InLine];
        foreach (var w in Widths)
        {
            foreach (var h in Heights)
            {
                foreach (var spot in Fit(style, w, h).Spots)
                {
                    Assert.True(spot.Text.Length == 0 || steps.Contains(spot.Step!.Value), $"{w}x{h}: {spot.Slot}");
                    if (spot.Slot is MusicSlot.PlayPause or MusicSlot.Previous or MusicSlot.Next && !spot.Bare)
                    {
                        Assert.True(spot.Width == spot.Height && buttons.Contains(spot.Width), $"{w}x{h}: {spot.Slot} {spot.Width}x{spot.Height}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21082_the_new_side_card_is_the_cover_the_two_lines_and_the_three_buttons()
    {
        var lay = Fit(MusicStyle.Side, MusicLayout.SideWidth, MusicLayout.SideHeight);
        Assert.Superset(new HashSet<string> { "Cover", "title", "artist", "progress", "Previous", "PlayPause", "Next" }, Facts(lay));
        Assert.Equal((12d, 36d), (lay.Of(MusicSlot.Cover)!.X, lay.Of(MusicSlot.Cover)!.Width));
    }

    [Fact]
    public void S21084_the_progress_is_only_read_on_a_low_card_and_seeks_on_a_higher_one()
    {
        Assert.NotNull(Fit(MusicStyle.Side, 300, 100).Of(MusicSlot.Line));
        Assert.NotNull(Fit(MusicStyle.Side, 300, 130).Of(MusicSlot.Slider));
        Assert.NotNull(Fit(MusicStyle.Cover, 300, 190).Of(MusicSlot.Line));
        Assert.NotNull(Fit(MusicStyle.Cover, 300, 200).Of(MusicSlot.Slider));
    }

    [Fact]
    public void S21084_a_line_too_low_for_the_thumb_reads_the_progress_beside_its_times()
    {
        var lay = Fit(MusicStyle.Side, 200, 20, null, MusicPart.Bar, MusicPart.Elapsed, MusicPart.Length);
        Assert.NotNull(lay.Of(MusicSlot.Line));
        Assert.Null(lay.Of(MusicSlot.Slider));
        Assert.NotNull(lay.Of(MusicSlot.Elapsed));
        Assert.NotNull(lay.Of(MusicSlot.Left));
    }

    [Fact]
    public void S21085_the_cover_takes_the_room_a_larger_card_gives()
    {
        var last = 0d;
        for (double side = 160; side <= 800; side += 10)
        {
            // None under 200 wide beside the names ([S-21092]); once there it only grows.
            var cover = Fit(MusicStyle.Side, side, side).Of(MusicSlot.Cover)?.Width ?? 0;
            Assert.True(cover >= last, $"{side}: {cover} after {last}");
            last = cover;
        }

        Assert.True(last > 0);
    }

    [Fact]
    public void S21086_a_cover_card_too_flat_or_without_a_picture_is_drawn_as_side()
    {
        foreach (var (w, h, says) in new[] { (300d, 90d, Says), (600d, 200d, Says), (300d, 380d, Says with { Covered = false }) })
        {
            Assert.Equal(Fit(MusicStyle.Side, w, h, says).Spots, Fit(MusicStyle.Cover, w, h, says).Spots);
        }

        Assert.True(Fit(MusicStyle.Cover, 300, 380).Of(MusicSlot.Cover) is { X: 0, Y: 0, Width: 300, Edge: true });
    }

    [Fact]
    public void S21087_a_hidden_part_closes_up_and_the_next_name_takes_its_place()
    {
        var noTitle = Fit(MusicStyle.Side, 300, 60, null, [.. All.Where(p => p != MusicPart.Title)]);
        Assert.Contains(noTitle.Spots, s => s.Text == Says.Artist && s.Step == FamilyType.BodyStrong);
        var noCover = Fit(MusicStyle.Side, 300, 60, null, [.. All.Where(p => p != MusicPart.Cover)]);
        Assert.Equal(FamilySpace.Inset, noCover.Of(MusicSlot.Title)!.X);
    }

    [Theory]
    [InlineData(MusicStyle.Side, 20)]
    [InlineData(MusicStyle.Side, 30)]
    [InlineData(MusicStyle.Side, 60)]
    [InlineData(MusicStyle.Side, 100)]
    [InlineData(MusicStyle.Side, 130)]
    [InlineData(MusicStyle.Cover, 60)]
    [InlineData(MusicStyle.Cover, 100)]
    [InlineData(MusicStyle.Cover, 160)]
    public void S21092_a_short_and_a_sixty_letter_title_show_the_same_parts_at_every_width(MusicStyle style, double h)
    {
        MusicSlot[] Parts(MusicLay lay) => [.. lay.Spots.Select(s => s.Slot).Distinct().Order()];
        var sixty = Says with { Title = "Sixty letters of a title that no row of any width would hold" };
        Assert.Equal(60, sixty.Title.Length);
        var shorter = Says with { Title = "Go" };
        for (var w = 100; w <= 400; w++)
        {
            Assert.Equal(Parts(Fit(style, w, h, shorter)), Parts(Fit(style, w, h, sixty)));
        }
    }

    [Theory]
    [InlineData(20, 100)]
    [InlineData(30, 160)]
    [InlineData(60, 110)]
    public void S21092_a_row_has_its_names_alone_until_200_wide_and_the_cover_always_from_there(double h, double names)
    {
        for (var w = names; w <= 400; w++)
        {
            var lay = Fit(MusicStyle.Side, w, h);
            Assert.NotNull(lay.Of(MusicSlot.Title));
            Assert.Equal(w >= 200, lay.Of(MusicSlot.Cover) is not null);
            Assert.Equal(h >= 60 && w >= 260, lay.Of(MusicSlot.Next) is not null);
        }
    }

    [Fact]
    public void S21082_a_line_too_short_for_a_name_shows_the_play_glyph_not_a_stub()
    {
        var lay = Fit(MusicStyle.Side, 60, 20);
        Assert.Null(lay.Of(MusicSlot.Title));
        Assert.NotNull(lay.Of(MusicSlot.PlayPause));
    }

    [Theory]
    [InlineData(200, 400, true)]
    [InlineData(400, 400, true)]
    [InlineData(800, 800, true)]
    [InlineData(200, 800, false)]
    [InlineData(300, 800, false)]
    public void S21093_the_deck_stands_at_the_foot_until_the_room_over_it_grows_large_then_follows_the_names(double w, double h, bool foot)
    {
        var lay = Fit(MusicStyle.Side, w, h);
        var last = lay.Spots.Max(s => s.Bottom);
        if (foot)
        {
            Assert.Equal(h - FamilySpace.Inset, last);
            return;
        }

        var over = lay.Spots.Where(s => s.Slot is MusicSlot.Cover or MusicSlot.Title or MusicSlot.Byline or MusicSlot.Album or MusicSlot.Player).Max(s => s.Bottom);
        Assert.Equal(over + 16, lay.Of(MusicSlot.Slider)!.Y);
        Assert.True(last < h - FamilySpace.Inset);
    }

    [Fact]
    public void S21087_a_title_wraps_at_its_words_only()
    {
        // One word wider than the card's room: one line, cut, never broken inside the word.
        Assert.Equal(1, Fit(MusicStyle.Side, 60, 160, Says with { Title = "Northernmost Lights" }).Of(MusicSlot.Title)!.Lines);
        Assert.Equal(2, Fit(MusicStyle.Side, 80, 160).Of(MusicSlot.Title)!.Lines);
    }

    [Fact]
    public void S21089_an_idle_card_is_words_alone_no_button_no_bar_no_grey_square()
    {
        foreach (var w in Widths)
        {
            foreach (var h in Heights)
            {
                Assert.All(Fit(MusicStyle.Side, w, h, Idle).Spots, s => Assert.True(s.Slot is MusicSlot.Say or MusicSlot.Hint or MusicSlot.Note, $"{w}x{h}: {s.Slot}"));
            }
        }

        Assert.Equal(["Nothing playing", "Start a song in any player"], Fit(MusicStyle.Side, 300, 60, Idle).Spots.Select(s => s.Text));
        Assert.Equal(MusicSlot.Note, Assert.Single(Fit(MusicStyle.Side, 20, 20, Idle).Spots).Slot);
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21090_a_transparent_card_takes_its_inset_back_and_stays_in_its_box(MusicStyle style)
    {
        var bare = MusicLayout.FitBare(style, All, Says, 300, 60, Measure);
        Assert.Equal(0, bare.Of(MusicSlot.Cover)!.X);
        foreach (var w in Widths)
        {
            foreach (var h in Heights)
            {
                foreach (var spot in MusicLayout.FitBare(style, All, Says, w, h, Measure).Spots)
                {
                    // A bare skip button hangs its own air over the edge; its glyph stands on it.
                    var over = spot.Slot is MusicSlot.Previous or MusicSlot.Next ? MusicLayout.Overhang : 0;
                    Assert.True(spot.X >= -over && spot.Y >= 0 && spot.Right <= w + over && spot.Bottom <= h, $"{style} {w}x{h}: {spot.Slot} {spot.X},{spot.Y} {spot.Width}x{spot.Height}");
                }
            }
        }
    }
}
