using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Xunit;

namespace Themia.Widget.Music.Tests;

/// <summary>[S-21081]..[S-21090] Now playing's arrangement, walked over every box a card can have.</summary>
public sealed class MusicLayoutTests
{
    private static readonly MusicPart[] All = [.. PartRules.All<MusicPart>()];

    private static readonly MusicSays Says = new(true, true, true, "Northern Lights", "Aurora Quartet", "Long Winter", "Windows Media Player", "1:14", "2:28 left", "88:88:88", "88:88:88 left")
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
        Elapsed = "43:11",
        Left = "1:19:19 left",
    };

    private static readonly MusicSays Hour = Says with { Elapsed = "1:02:30", Left = "1:19:19 left" };

    private static readonly MusicSays Two = Says with { Title = "Go" };

    /// <summary>Every state a card can be in, by name.</summary>
    private static readonly Dictionary<string, MusicSays> States = new(StringComparer.Ordinal)
    {
        ["sample"] = Says,
        ["long"] = Long,
        ["hour"] = Hour,
        ["short"] = Two,
        ["noArt"] = Says with { Covered = false },
        ["stream"] = Says with { Timed = false },
        ["streamNoArt"] = Says with { Timed = false, Covered = false },
        ["titleOnly"] = Says with { Artist = "", Album = "", Player = "" },
        ["idle"] = Says with { Track = false, Covered = false, Timed = false, Title = "", Artist = "", Album = "", Player = "" },
    };

    private static readonly MusicSays Idle = Says with { Track = false, Covered = false, Timed = false, Title = "", Artist = "", Album = "", Player = "" };

    /// <summary>Segoe UI as it is drawn: a little under half an em a character (the sample title, 15 characters at 20, measures 143).</summary>
    private static double Measure(string text, TypeStep step) => text.Length * step.FontSize * 0.475;

    /// <summary>The width of each letter of the walked titles in Segoe UI Semibold, in thousandths of an em: a wrapped line's letters are counted by it.</summary>
    private static readonly Dictionary<char, int> LetterWidths = new()
    {
        [' '] = 275, ['A'] = 671, ['C'] = 621, ['E'] = 518, ['G'] = 697, ['H'] = 735, ['K'] = 611, ['L'] = 489, ['M'] = 924, ['O'] = 756, ['Q'] = 756, ['S'] = 544,
        ['T'] = 552, ['U'] = 703, ['V'] = 642, ['W'] = 966, ['a'] = 522, ['b'] = 603, ['d'] = 603, ['e'] = 531, ['f'] = 345, ['g'] = 603, ['h'] = 582, ['i'] = 261,
        ['l'] = 261, ['m'] = 886, ['n'] = 584, ['o'] = 597, ['p'] = 603, ['r'] = 370, ['s'] = 431, ['t'] = 361, ['u'] = 584, ['v'] = 507, ['y'] = 508, ['…'] = 813,
    };

    /// <summary>A title as the app draws it; any other text by <see cref="Measure"/>.</summary>
    private static double Drawn(string text, TypeStep step) => step.SemiBold && text.All(LetterWidths.ContainsKey) ? text.Sum(c => LetterWidths[c]) * step.FontSize / 1000 : Measure(text, step);

    private static MusicLay AsDrawn(MusicStyle style, double w, double h, MusicSays says) => MusicLayout.Fit(style, All, says, w, h, Drawn);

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
            foreach (var says in States.Values)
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

    /// <summary>What a card says and can do, each with how much of it: the facts of its texts, the title's size, its cover, its progress and its buttons.</summary>
    private static Dictionary<string, double> Facts(MusicLay lay, MusicSays says)
    {
        var facts = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var s in lay.Spots)
        {
            if (s.Text.Length == 0)
            {
                facts[s.Slot is MusicSlot.Line or MusicSlot.Slider ? "progress" : s.Slot.ToString()] = s.Slot == MusicSlot.Slider ? 2 : 1;
                continue;
            }

            foreach (var (name, said) in new[] { ("title", says.Title), ("artist", says.Artist), ("album", says.Album), ("player", says.Player), ("elapsed", says.Elapsed), ("left", says.Left), ("idle", says.Nothing), ("no music", says.Nobody), ("hint", says.Hint) })
            {
                if (said.Length > 0 && s.Text.Contains(said, StringComparison.Ordinal))
                {
                    facts[name] = name == "title" ? s.Step!.Value.FontSize : 1;
                }
            }
        }

        // What an idle card says, the note alone the least of it.
        if (!says.Track)
        {
            return new(StringComparer.Ordinal) { ["said"] = facts.ContainsKey("hint") ? 3 : facts.ContainsKey("idle") ? 2 : facts.ContainsKey("no music") ? 1 : 0 };
        }

        return facts;
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21082_a_wider_or_a_higher_card_never_says_less(MusicStyle style)
    {
        // Every 10 from 20 to 800, both ways, every state: no step and no border left out.
        var wrong = new List<string>();
        foreach (var (state, says) in States)
        {
            var facts = new Dictionary<(double, double), Dictionary<string, double>>();
            for (double w = 20; w <= 800; w += 10)
            {
                for (double h = 20; h <= 800; h += 10)
                {
                    facts[(w, h)] = Facts(Fit(style, w, h, says), says);
                }
            }

            foreach (var ((w, h), said) in facts)
            {
                foreach (var (w2, h2) in new[] { (w + 10, h), (w, h + 10) }.Where(facts.ContainsKey))
                {
                    var next = facts[(w2, h2)];
                    // [S-21092] In the least boxes the cover stands in the title's place, the play button beside it: where the title comes, it has said what plays.
                    var named = !said.ContainsKey("title") && next.ContainsKey("title");
                    // [S-21087] A long line's album and player are counted by their letters, in a walk of their own.
                    var lost = said.Where(f => next.GetValueOrDefault(f.Key, -1) < f.Value && !(state == "long" && f.Key is "album" or "player") && !(f.Key is "Cover" or "PlayPause" && named)).Select(f => f.Key).ToList();
                    if (lost.Count > 0)
                    {
                        wrong.Add($"{style} {state} {w}x{h} -> {w2}x{h2} loses {string.Join(',', lost)}");
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(40))}");
    }

    /// <summary>Whether <paramref name="name"/> is read to its end in <paramref name="spot"/>: a name before another also has the room of the ellipsis after it.</summary>
    private static bool Whole(MusicSpot spot, string name)
    {
        var at = spot.Text.IndexOf(name, StringComparison.Ordinal);
        if (name.Length == 0 || at < 0)
        {
            return false;
        }

        var step = spot.Step!.Value;
        var end = at + name.Length;
        return Measure(spot.Text, step) <= spot.Width * spot.Lines || (end < spot.Text.Length && Measure(spot.Text[..end] + "…", step) <= spot.Width);
    }

    /// <summary>Every card from 20 to 800 in steps of 10, and the cards one step wider and one step higher.</summary>
    private static void Walk(MusicStyle style, MusicSays says, Action<string, MusicLay, MusicLay, double, bool> check, bool drawn = false)
    {
        var lays = new Dictionary<(double W, double H), MusicLay>();
        for (double w = 20; w <= 800; w += 10)
        {
            for (double h = 20; h <= 800; h += 10)
            {
                lays[(w, h)] = drawn ? AsDrawn(style, w, h, says) : Fit(style, w, h, says);
            }
        }

        foreach (var ((w, h), lay) in lays)
        {
            foreach (var next in new[] { (W: w + 10, H: h), (W: w, H: h + 10) }.Where(lays.ContainsKey))
            {
                check($"{style} '{says.Title}' {w}x{h} -> {next.W}x{next.H}", lay, lays[next], w, next.W > w);
            }
        }
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21082_a_title_on_two_lines_keeps_them_in_every_larger_card(MusicStyle style)
    {
        var wrong = new List<string>();
        foreach (var title in new[] { Says.Title, "Early Morning on the Harbour", "A Quiet Evening in the Garden Under Lanterns", Long.Title })
        {
            Walk(style, Long with { Title = title }, (at, lay, next, _, _) =>
            {
                if (lay.Of(MusicSlot.Title) is { Lines: 2 } && next.Of(MusicSlot.Title) is var larger && larger is not { Lines: 2 } && !(larger is not null && (Whole(larger, title) || Letters(next) >= 32)))
                {
                    wrong.Add(at);
                }
            });
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(40))}");
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21082_a_name_whole_in_a_card_is_whole_in_every_larger_one(MusicStyle style)
    {
        var wrong = new List<string>();
        foreach (var says in new[] { Says, States["noArt"], States["stream"] })
        {
            Walk(style, says, (at, lay, next, w, wider) =>
            {
                // The one step that costs letters: from a line of 20 to one of 30 the button gets its ground.
                if (!wider && w < 180 && lay.Of(MusicSlot.PlayPause) is { Bare: true })
                {
                    return;
                }

                foreach (var name in new[] { says.Title, says.Artist, says.Album, says.Player }.Where(n => lay.Spots.Any(s => Whole(s, n)) && !next.Spots.Any(s => Whole(s, n))))
                {
                    wrong.Add($"{at}: {name}");
                }
            });
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(60))}");
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21092_a_cover_never_cuts_the_title_nor_sets_it_smaller(MusicStyle style)
    {
        MusicPart[] bare = [.. All.Where(p => p != MusicPart.Cover)];
        var wrong = new List<string>();
        foreach (var says in new[] { Says, States["noArt"], States["stream"] })
        {
            for (double w = 20; w <= 800; w += 5)
            {
                for (double h = 20; h <= 800; h += 5)
                {
                    var lay = Fit(style, w, h, says);
                    if (lay.Of(MusicSlot.Cover) is null || lay.Of(MusicSlot.Title) is not { } title)
                    {
                        continue;
                    }

                    var alone = Fit(style, w, h, says, bare).Of(MusicSlot.Title)!;
                    // The Cover style says its title at 14 up to 520 wide ([S-21086]); without a picture the card is Side, at 20 from 300 x 160.
                    var own = style == MusicStyle.Cover && says.Covered && w >= 300 && h >= 160;
                    if ((!own && title.Step!.Value.FontSize < alone.Step!.Value.FontSize) || (Whole(alone, says.Title) && !Whole(title, says.Title)))
                    {
                        wrong.Add($"{style} {w}x{h}: {title.Step!.Value.FontSize} in {title.Width}, alone {alone.Step!.Value.FontSize} in {alone.Width}");
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(40))}");
    }

    [Fact]
    public void S21082_a_track_without_a_picture_says_its_title_from_60_wide()
    {
        foreach (var (says, shown) in new[] { (States["noArt"], All), (Says, All.Except([MusicPart.Cover]).ToArray()), (Long, [MusicPart.Title, MusicPart.Artist, MusicPart.Previous, MusicPart.PlayPause, MusicPart.Next]) })
        {
            for (double w = 60; w <= 800; w += 10)
            {
                for (double h = 60; h <= 800; h += 10)
                {
                    var lay = Fit(MusicStyle.Side, w, h, says, shown);
                    Assert.True(lay.Of(MusicSlot.Title) is not null && lay.Of(MusicSlot.PlayPause) is not null, $"{w}x{h}");
                }
            }
        }
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21082_a_card_from_100_wide_and_60_high_keeps_12_at_both_sides(MusicStyle style)
    {
        foreach (var says in States.Values)
        {
            for (double w = 100; w <= 800; w += 2)
            {
                foreach (var h in Heights.Where(h => h >= 60))
                {
                    var inner = Fit(style, w, h, says).Spots.Where(s => !s.Edge && s.Slot != MusicSlot.Note && !(s.Slot == MusicSlot.Line && s.X == 0)).ToList();

                    // A skip glyph's ink stands on the inset, and the button of the least Cover card on its picture's corner.
                    Assert.All(inner, s => Assert.True(s.X >= (s.Slot == MusicSlot.Previous ? 6 : 12) && w - s.Right >= (s.Slot == MusicSlot.Next || s.Width == MusicLayout.OnPicture ? 6 : 12), $"{style} {w}x{h}: {s.Slot} {s.X} {w - s.Right}"));
                }
            }
        }
    }

    /// <summary>How many letters of its title a card shows: a title on one line is cut in the middle of a word, one on two at the end of the last whole word, as the app draws it.</summary>
    private static int Letters(MusicLay lay)
    {
        if (lay.Of(MusicSlot.Title) is not { } title)
        {
            return 0;
        }

        var step = title.Step!.Value;
        var left = title.Text;
        for (var line = 1; line < title.Lines; line++)
        {
            var words = left.Split(' ');
            var first = words.Length;
            while (first > 1 && Drawn(string.Join(' ', words.Take(first)), step) > title.Width)
            {
                first--;
            }

            left = string.Join(' ', words.Skip(first));
        }

        var shown = left.Length;
        while (shown > 0 && Drawn(shown < left.Length ? left[..shown] + "…" : left, step) > title.Width)
        {
            shown = title.Lines > 1 && left.LastIndexOf(' ', shown - 1) is > 0 and var word ? word : shown - 1;
        }

        return title.Text.Length - left.Length + shown;
    }

    [Fact]
    public void S21082_the_walk_counts_the_letters_the_app_draws()
    {
        // As the pictures show them: two lines end at a whole word, one line in the middle of it.
        Assert.Equal("Variations on a Theme That".Length, Letters(AsDrawn(MusicStyle.Side, 270, 220, Long)));
        Assert.Equal("Variations on a Theme That Keeps".Length, Letters(AsDrawn(MusicStyle.Side, 400, 300, Long)));
        Assert.Equal(Long.Title.Length, Letters(AsDrawn(MusicStyle.Side, 400, 160, Long)));
    }

    [Fact]
    public void S21082_a_larger_card_shows_a_long_title_as_far_as_the_smaller_or_32_letters_of_it()
    {
        var wrong = new List<string>();
        foreach (var title in new[] { Long.Title, "A Quiet Evening Under Lanterns", "Early Morning on the Old Harbour", "Everything We Said That Saturday" })
        {
            Walk(MusicStyle.Side, Long with { Title = title }, (at, lay, next, w, wider) =>
            {
                var (had, has) = (Letters(lay), Letters(next));
                if (w >= 300 && next.Spots.Any(s => s.Slot == MusicSlot.Slider) && has < Math.Min(32, had))
                {
                    wrong.Add($"{at}: {had} -> {has}");
                }
            }, drawn: true);
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(60))}");
    }

    [Theory]
    [InlineData(300, 380)]
    [InlineData(360, 224)]
    [InlineData(400, 300)]
    [InlineData(510, 300)]
    [InlineData(600, 224)]
    public void S21082_the_title_is_large_where_one_of_32_letters_stands_whole_at_20(double w, double h)
    {
        foreach (var title in new[] { Says.Title, "A Quiet Evening Under Lanterns", "Early Morning on the Old Harbour", "Everything We Said That Saturday" })
        {
            var spot = Fit(MusicStyle.Side, w, h, Says with { Title = title }).Of(MusicSlot.Title)!;
            Assert.Equal(FamilyType.Title, spot.Step);
            Assert.True(Whole(spot, title), $"{w}x{h}: {title}");
        }

        foreach (var (low, tall) in new[] { (400d, 160d), (540d, 200d), (600d, 160d), (800d, 223d) })
        {
            Assert.Equal(FamilyType.BodyStrong, Fit(MusicStyle.Side, low, tall).Of(MusicSlot.Title)!.Step);
        }
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21082_the_titles_step_never_falls_when_a_side_grows(MusicStyle style)
    {
        var wrong = new List<string>();
        foreach (var says in new[] { Says, Long, States["noArt"] })
        {
            Walk(style, says, (at, lay, next, _, _) =>
            {
                if (lay.Of(MusicSlot.Title) is { } title && !(next.Of(MusicSlot.Title)?.Step!.Value.FontSize >= title.Step!.Value.FontSize))
                {
                    wrong.Add(at);
                }
            });
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(40))}");
    }

    [Fact]
    public void S21093_a_side_card_leaves_about_a_quarter_of_its_height_bare_at_most()
    {
        // Up to as high as wide and a half more: a higher one has the cover as wide as itself.
        var wrong = new List<string>();
        for (double w = 300; w <= 800; w += 5)
        {
            for (double h = 230; h <= Math.Min(800, w * 1.5); h += 5)
            {
                var bare = (h - Fit(MusicStyle.Side, w, h).Spots.Max(s => s.Bottom)) / h;
                if (bare > 0.3)
                {
                    wrong.Add($"{w}x{h}: {bare:0.00}");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(60))}");
    }

    [Fact]
    public void S21092_the_time_left_of_a_line_comes_where_32_letters_of_the_title_stand_beside_it()
    {
        foreach (var h in new double[] { 20, 30, 40, 59, 60, 90 })
        {
            var lay = Enumerable.Range((int)CardForms.Of(300), 601).Select(w => AsDrawn(MusicStyle.Side, w, CardForms.Of(h), Long)).First(l => l.Of(MusicSlot.Left) is not null);
            Assert.True(Letters(lay) >= 32, $"{h}: {Letters(lay)}");
        }
    }

    [Theory]
    [InlineData(300, 40)]
    [InlineData(312, 48)]
    [InlineData(390, 59)]
    [InlineData(800, 45)]
    public void S21092_a_wide_line_from_40_high_has_all_three_buttons_and_both_names(double w, double h)
    {
        var lay = Fit(MusicStyle.Side, w, h);
        Assert.True(lay.Of(MusicSlot.Previous) is not null && lay.Of(MusicSlot.Next) is not null && lay.Of(MusicSlot.PlayPause) is not null);
        Assert.True(lay.Of(MusicSlot.Byline)!.Y > lay.Of(MusicSlot.Title)!.Y);
        Assert.Null(lay.Of(MusicSlot.Line));
    }

    [Fact]
    public void S21084_a_narrow_cards_slider_takes_its_running_lines_place_and_moves_nothing_over_it()
    {
        for (double w = 160; w < 270; w += 10)
        {
            Assert.Null(Fit(MusicStyle.Side, w, 259).Of(MusicSlot.Slider));
            var (line, slider) = (Fit(MusicStyle.Side, w, 259), Fit(MusicStyle.Side, w, 260));
            Assert.NotNull(slider.Of(MusicSlot.Slider));
            Assert.Null(slider.Of(MusicSlot.Elapsed));
            Assert.NotNull(Fit(MusicStyle.Side, w, 294).Of(MusicSlot.Elapsed));
            foreach (var spot in line.Spots.Where(s => s.Slot != MusicSlot.Line))
            {
                Assert.True(Math.Abs(spot.Y - slider.Of(spot.Slot)!.Y) <= 1, $"{w}: {spot.Slot}");
            }
        }
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21087_the_album_never_stands_as_a_stub_under_a_cover(MusicStyle style)
    {
        for (double w = 100; w <= 800; w += 2)
        {
            foreach (var h in new double[] { 160, 200, 230, 240, 260, 294, 300, 330, 400, 800 })
            {
                foreach (var spot in Fit(style, w, h).Spots.Where(s => s.Text.Contains(Says.Album, StringComparison.Ordinal)))
                {
                    Assert.True(Whole(spot, Says.Album), $"{style} {w}x{h}: {spot.Text} in {spot.Width}");
                }
            }
        }
    }

    [Fact]
    public void S21087_a_tall_narrow_card_says_the_album_and_the_time_left()
    {
        for (double w = 100; w < 300; w += 5)
        {
            for (double h = 240; h <= 800; h += 10)
            {
                var facts = Facts(Fit(MusicStyle.Side, w, h), Says);
                Assert.True(facts.ContainsKey("album") && (h < 260 || facts.ContainsKey("left")), $"{w}x{h}");
            }
        }
    }

    [Fact]
    public void S21085_a_large_cover_leaves_long_names_the_room_a_lower_card_gave_them()
    {
        foreach (var name in new[] { Long.Artist, Long.Album })
        {
            for (double h = 200; h <= 800; h += 10)
            {
                Assert.True(Fit(MusicStyle.Side, 800, h, Long).Spots.Any(s => Whole(s, name)), $"800x{h}: {name}");
            }
        }
    }

    [Fact]
    public void S21083_buttons_alone_stand_at_the_right_end_from_100_wide()
    {
        foreach (var shown in new[] { new[] { MusicPart.Previous, MusicPart.PlayPause, MusicPart.Next }, [MusicPart.PlayPause] })
        {
            foreach (var h in Heights)
            {
                for (double w = 100; w <= 800; w += 10)
                {
                    var keys = Fit(MusicStyle.Side, w, h, null, shown).Spots;
                    Assert.Equal(shown.Length, keys.Count);
                    var hang = keys[^1].Slot == MusicSlot.Next ? (keys[^1].Width - 16) / 2 : 0;
                    Assert.Equal(w < 160 && h < 60 ? 6 : 12, w - keys[^1].Right + hang);
                    Assert.True(Math.Abs(h - keys[0].Bottom - keys[0].Y) <= 1);
                }
            }

            var small = Fit(MusicStyle.Side, 60, 60, null, [MusicPart.PlayPause]).Of(MusicSlot.PlayPause)!;
            Assert.Equal(60 - small.Right, small.X);
        }
    }

    [Fact]
    public void S21085_the_cover_of_a_wider_card_is_never_the_smaller()
    {
        // From 100 wide, where a card is a tile: under it the cover is the box's own side.
        var wrong = new List<string>();
        foreach (var says in States.Values.Where(s => s.Track))
        {
            Walk(MusicStyle.Side, says, (at, lay, next, w, wider) =>
            {
                if (wider && w >= CardForms.Of(100) && lay.Spots.Max(s => s.Bottom) >= 60 && lay.Of(MusicSlot.Cover) is { } cover && next.Of(MusicSlot.Cover) is { } larger && larger.Width < cover.Width && larger.Width != 20)
                {
                    // Down to 20 where a larger one would cut the title.
                    wrong.Add($"{at}: {cover.Width} -> {larger.Width}");
                }
            });
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(60))}");
    }

    [Fact]
    public void S21085_the_cover_of_a_higher_card_is_never_the_smaller()
    {
        var wrong = new List<string>();
        Walk(MusicStyle.Side, Says, (at, lay, next, w, wider) =>
        {
            if (!wider && w >= CardForms.Of(100) && lay.Spots.Max(s => s.Bottom) >= 60 && lay.Of(MusicSlot.Cover) is { } cover && next.Of(MusicSlot.Cover) is { } larger && larger.Width < cover.Width && larger.Width != 20)
            {
                wrong.Add($"{at}: {cover.Width} -> {larger.Width}");
            }
        });

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(60))}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.4)]
    [InlineData(-0.4)]
    public void S21087_a_title_that_just_fits_its_room_takes_one_line_and_leaves_none_empty(double off)
    {
        var room = Fit(MusicStyle.Side, 120, 300).Of(MusicSlot.Title)!.Width;
        double Tight(string text, TypeStep step) => text == Says.Title ? room + off : Measure(text, step);
        var lay = MusicLayout.Fit(MusicStyle.Side, All, Says, 120, 300, Tight);
        Assert.Equal(off > 0 ? 2 : 1, lay.Of(MusicSlot.Title)!.Lines);
        Assert.Equal(lay.Of(MusicSlot.Title)!.Bottom, lay.Of(MusicSlot.Byline)!.Y);
    }

    [Fact]
    public void S21083_a_button_is_pressed_in_32_wherever_its_card_is_as_high()
    {
        foreach (var style in new[] { MusicStyle.Side, MusicStyle.Cover })
        {
            for (double w = 40; w <= 800; w += 10)
            {
                for (double h = 40; h <= 800; h += 10)
                {
                    var lay = Fit(style, w, h);
                    var rooms = lay.Spots.Where(s => s.Slot is MusicSlot.Previous or MusicSlot.PlayPause or MusicSlot.Next && !s.Bare).Select(s =>
                    {
                        var (left, top, right, bottom) = MusicLayout.Reach(lay, s, w, h);
                        return (X: s.X - left, Y: s.Y - top, Right: s.Right + right, Bottom: s.Bottom + bottom);
                    }).ToList();
                    Assert.All(rooms, r => Assert.True(r.Right - r.X >= 32 && r.Bottom - r.Y >= 32 && r.X >= 0 && r.Y >= 0 && r.Right <= w && r.Bottom <= h, $"{style} {w}x{h}: {r}"));
                    Assert.All(rooms.Zip(rooms.Skip(1)), p => Assert.True(p.First.Right <= p.Second.X, $"{style} {w}x{h}: {p}"));
                }
            }
        }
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
        Assert.Superset(new HashSet<string> { "Cover", "title", "artist", "progress", "Previous", "PlayPause", "Next" }, Facts(lay, Says).Keys.ToHashSet());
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
        var lay = Fit(MusicStyle.Side, 240, 20, null, MusicPart.Bar, MusicPart.Elapsed, MusicPart.Length);
        Assert.NotNull(lay.Of(MusicSlot.Line));
        Assert.Null(lay.Of(MusicSlot.Slider));
        Assert.NotNull(lay.Of(MusicSlot.Elapsed));
        Assert.NotNull(lay.Of(MusicSlot.Left));
    }

    [Fact]
    public void S21085_the_cover_takes_the_room_a_larger_card_gives()
    {
        var last = 0d;
        for (double side = 210; side <= 800; side += 10)
        {
            var cover = Fit(MusicStyle.Side, side, side).Of(MusicSlot.Cover)!;
            Assert.True(cover.Width >= last && cover.Width == cover.Height, $"{side}: {cover.Width}x{cover.Height} after {last}");
            last = cover.Width;
        }
    }

    [Theory]
    [InlineData(110, 160)]
    [InlineData(150, 160)]
    [InlineData(150, 400)]
    [InlineData(160, 200)]
    [InlineData(200, 200)]
    [InlineData(200, 600)]
    public void S21085_a_narrow_card_high_enough_has_a_square_cover_over_its_names(double w, double h)
    {
        var lay = Fit(MusicStyle.Side, w, h);
        var cover = lay.Of(MusicSlot.Cover)!;
        Assert.True(cover.Width == cover.Height && cover.Width >= 36);
        Assert.True(cover.Bottom < lay.Of(MusicSlot.Title)!.Y);
    }

    [Fact]
    public void S21086_a_cover_card_too_flat_or_without_a_picture_is_drawn_as_side()
    {
        foreach (var (w, h, says) in new[] { (300d, 90d, Says), (600d, 230d, Says), (300d, 380d, Says with { Covered = false }) })
        {
            Assert.Equal(Fit(MusicStyle.Side, w, h, says).Spots, Fit(MusicStyle.Cover, w, h, says).Spots);
        }

        // Too low to seek in, it has the picture as high as it is and what the band of a higher card says.
        var flat = Fit(MusicStyle.Cover, 400, 130);
        Assert.True(flat.Of(MusicSlot.Cover) is { Width: 102, Height: 102 });
        Assert.NotNull(flat.Of(MusicSlot.Left));
        Assert.Null(flat.Of(MusicSlot.Elapsed));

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

    [Fact]
    public void S21087_the_album_follows_the_artist_only_where_eight_of_its_letters_stand()
    {
        Assert.Equal($"{Says.Artist} · {Says.Album}", Fit(MusicStyle.Side, 330, 60).Of(MusicSlot.Byline)!.Text);
        Assert.Equal(Says.Artist, Fit(MusicStyle.Side, 320, 60).Of(MusicSlot.Byline)!.Text);
        foreach (var (w, h) in new[] { (330d, 60d), (270d, 258d), (300d, 280d) })
        {
            // Under eight letters of it the album and its separator leave, and the artist stands.
            Assert.Equal(Long.Artist, Fit(MusicStyle.Side, w, h, Long).Of(MusicSlot.Byline)!.Text);
            Assert.Null(Fit(MusicStyle.Side, w, h, Long).Of(MusicSlot.Album));
        }

        Assert.Equal(Long.Album, Fit(MusicStyle.Side, 340, 300, Long).Of(MusicSlot.Album)!.Text);
        Assert.Equal($"{Long.Artist} · {Long.Album}", Fit(MusicStyle.Side, 600, 160, Long).Of(MusicSlot.Byline)!.Text);
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21087_no_name_behind_another_is_a_stub_and_no_less_of_the_line_stands_in_no_less_room(MusicStyle style)
    {
        var wrong = new List<string>();
        foreach (var says in new[] { Long, Says with { Artist = Long.Artist }, Says with { Album = Long.Album }, Long with { Album = "Nocturne" } })
        {
            Walk(style, says, (at, lay, next, w, _) =>
            {
                if (lay.Of(MusicSlot.Byline) is not { } line)
                {
                    return;
                }

                var had = Shown(line);
                foreach (var name in new[] { says.Album, says.Player })
                {
                    var from = line.Text.IndexOf($" · {name}", StringComparison.Ordinal);
                    if (from >= 0 && had < from + 3 + Math.Min(8, name.Length))
                    {
                        wrong.Add($"{at}: {had} letters of '{line.Text}'");
                    }
                }

                // Which form a card has is its box's alone; with no less room for the line it says no less of it, unless the album has its own.
                if (w >= 190 && next.Of(MusicSlot.Byline) is { } larger && next.Of(MusicSlot.Album) is null && Shown(larger) < had && larger.Width >= line.Width && larger.Step == line.Step)
                {
                    wrong.Add($"{at}: {had} -> {Shown(larger)}");
                }
            });
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: {string.Join('\n', wrong.Take(60))}");
    }

    /// <summary>How many letters of its one line a text shows before its ellipsis.</summary>
    private static int Shown(MusicSpot spot)
    {
        var shown = spot.Text.Length;
        while (shown > 0 && Measure(shown < spot.Text.Length ? spot.Text[..shown] + "…" : spot.Text, spot.Step!.Value) > spot.Width)
        {
            shown--;
        }

        return shown;
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Cover)]
    public void S21092_the_parts_are_the_boxs_alone_never_the_titles_or_the_tracks_length(MusicStyle style)
    {
        static MusicSlot[] Parts(MusicLay lay) => [.. lay.Spots.Select(s => s.Slot).Order()];
        for (double w = 20; w <= 800; w += 5)
        {
            for (double h = 20; h <= 800; h += 10)
            {
                var parts = Parts(Fit(style, w, h));
                foreach (var says in new[] { Two, Long, Hour })
                {
                    Assert.True(parts.SequenceEqual(Parts(Fit(style, w, h, says))), $"{style} {w}x{h}: '{says.Title}' {says.Left}");
                }
            }
        }
    }

    [Theory]
    [InlineData(20)]
    [InlineData(30)]
    [InlineData(39)]
    public void S21092_the_low_lines_are_one_ladder_by_width(double h)
    {
        for (var w = 60; w <= 800; w++)
        {
            var lay = Fit(MusicStyle.Side, w, h);
            Assert.Equal(w is < 90 or >= 130, lay.Of(MusicSlot.PlayPause) is not null);
            Assert.Equal(w >= 90, lay.Of(MusicSlot.Title) is not null);
            Assert.Equal(w is < 90 or >= 190, lay.Of(MusicSlot.Cover) is not null);

            // Without a picture its room is the title's.
            var bare = Fit(MusicStyle.Side, w, h, States["noArt"]);
            Assert.Equal(w >= 80, bare.Of(MusicSlot.Title) is not null);
            Assert.Equal(w >= 210, bare.Of(MusicSlot.Cover) is not null);
            Assert.Equal(w >= 280, lay.Of(MusicSlot.Byline) is not null);
            Assert.Equal(w >= 560, lay.Of(MusicSlot.Left) is not null);
        }
    }

    [Theory]
    [InlineData(20, 120)]
    [InlineData(30, 124)]
    [InlineData(60, 100)]
    [InlineData(90, 100)]
    [InlineData(100, 100)]
    [InlineData(140, 100)]
    [InlineData(200, 100)]
    [InlineData(300, 90)]
    public void S21092_a_new_part_never_cuts_the_title(double h, double from)
    {
        foreach (var style in new[] { MusicStyle.Side, MusicStyle.Cover })
        {
            for (var w = from; w <= 800; w++)
            {
                var title = Fit(style, w, h).Of(MusicSlot.Title)!;
                Assert.True(Whole(title, title.Text), $"{style} {w}x{h}: {title.Width}");
            }
        }
    }

    [Fact]
    public void S21082_a_line_too_short_for_a_name_is_the_cover_and_the_play_glyph()
    {
        var lay = Fit(MusicStyle.Side, 80, 20);
        Assert.Equal([MusicSlot.Cover, MusicSlot.PlayPause], lay.Spots.Select(s => s.Slot));
    }

    [Fact]
    public void S21092_a_narrow_box_shows_no_stub_of_a_name()
    {
        for (var w = 40; w < 90; w += 10)
        {
            for (var h = 40; h <= 800; h += 10)
            {
                Assert.Equal([MusicSlot.Cover, MusicSlot.PlayPause], Fit(MusicStyle.Side, w, h).Spots.Select(s => s.Slot));
            }
        }
    }

    [Fact]
    public void S21093_the_slider_and_the_buttons_follow_what_stands_over_them_at_every_size()
    {
        MusicSlot[] over = [MusicSlot.Cover, MusicSlot.Title, MusicSlot.Byline, MusicSlot.Album, MusicSlot.Player];
        foreach (var says in States.Values.Where(s => s.Timed))
        {
            for (double w = 160; w <= 800; w += 10)
            {
                for (double h = 130; h <= 800; h += 10)
                {
                    var lay = Fit(MusicStyle.Side, w, h, says);
                    if (lay.Of(MusicSlot.Slider) is not { } slider || (w < 270 && h < 294))
                    {
                        continue;
                    }

                    // Beside a cover of the whole height the column alone counts.
                    var foot = lay.Spots.Where(s => over.Contains(s.Slot) && s.X < slider.Right && s.Right > slider.X).Max(s => s.Bottom);
                    Assert.True(slider.Y == foot + 16, $"{w}x{h}: {slider.Y} under {foot}");
                }
            }
        }
    }

    [Fact]
    public void S21093_the_running_line_is_never_left_alone_at_the_foot()
    {
        foreach (var style in new[] { MusicStyle.Side, MusicStyle.Cover })
        {
            foreach (var says in States.Values)
            {
                for (double w = 100; w <= 800; w += 10)
                {
                    for (double h = 60; h <= 800; h += 10)
                    {
                        var lay = Fit(style, w, h, says);
                        if (lay.Of(MusicSlot.Line) is not { } line)
                        {
                            continue;
                        }

                        var foot = lay.Spots.Where(s => s.Slot != MusicSlot.Line && s.Y < line.Y).Max(s => s.Bottom);
                        Assert.True(line.Y - foot <= 10, $"{style} {w}x{h}: {line.Y} under {foot}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21087_a_title_wraps_at_its_words_only()
    {
        // One word wider than the card's room: one line, cut, never broken inside the word.
        Assert.Equal(1, Fit(MusicStyle.Side, 90, 160, Says with { Title = "Extraordinarily Bright" }).Of(MusicSlot.Title)!.Lines);
        Assert.Equal(2, Fit(MusicStyle.Side, 90, 160).Of(MusicSlot.Title)!.Lines);
    }

    [Theory]
    [InlineData(200, true)]
    [InlineData(300, false)]
    [InlineData(320, true)]
    public void S21091_the_player_has_its_line_whatever_the_title_which_wraps_only_in_the_room_left(double h, bool two)
    {
        foreach (var says in new[] { Says, Two, Long })
        {
            Assert.NotNull(Fit(MusicStyle.Side, 300, h, says).Of(MusicSlot.Player));
        }

        Assert.Equal(two ? 2 : 1, Fit(MusicStyle.Side, 300, h, Long).Of(MusicSlot.Title)!.Lines);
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

    [Fact]
    public void S21089_the_words_of_a_card_that_plays_nothing_are_never_cut()
    {
        foreach (var says in new[] { Idle, Idle with { Nothing = "Im Moment wird nichts wiedergegeben", Nobody = "Keine Musik" } })
        {
            for (double w = 20; w <= 800; w += 5)
            {
                for (double h = 20; h <= 200; h += 5)
                {
                    Assert.All(Fit(MusicStyle.Side, w, h, says).Spots.Where(s => s.Text.Length > 0), s => Assert.True(Measure(s.Text, s.Step!.Value) <= s.Width * s.Lines, $"{w}x{h}: {s.Text}"));
                }
            }
        }
    }

    [Fact]
    public void S21090_a_transparent_card_has_the_cards_own_parts_and_reaches_its_edges_at_every_size()
    {
        foreach (var says in States.Values)
        {
            for (double w = 20; w <= 800; w += 10)
            {
                for (double h = 20; h <= 800; h += 10)
                {
                    var bare = MusicLayout.FitBare(MusicStyle.Side, All, says, w, h, Measure).Spots;
                    string Said(MusicLay lay) => $"{w}x{h}: {string.Join(' ', Facts(lay, says).OrderBy(f => f.Key, StringComparer.Ordinal))}";
                    Assert.Equal(Said(Fit(MusicStyle.Side, w, h, says)), Said(new MusicLay(bare, 0, 0, 0)));
                    // A button alone is centred as the one object it is.
                    Assert.True(!says.Track || bare.Count == 1 || bare.Min(s => s.X) <= 0, $"{w}x{h}: {bare.Min(s => s.X)}");
                }
            }
        }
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
