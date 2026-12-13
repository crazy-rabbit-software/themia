using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;
using Themia.Sdk.Parts;

namespace Themia.Widget.Music.Tests;

/// <summary>
/// [S-16502] Now playing's one plan: the shown set and the style decide its face and its sizing. Every style, every element
/// hidden on its own and some sets together: at its least, natural and large boxes and boxes off its proportions, every
/// shown element is drawn (WR-7: nothing gives way), each inside the card's inset, none over another, the block reaching the
/// inset on the axis that stops it (WR-1..WR-3), its least at the floor (WR-14); a hidden element takes no room.
/// </summary>
public sealed class MusicPlanTests
{
    private const double Tolerance = 0.01;
    private static readonly string Template = MusicPlan.TimeTemplate(TimeSpan.FromSeconds(222));

    private static readonly MusicStyle[] Styles = Enum.GetValues<MusicStyle>();

    /// <summary>The sets the tests walk: all, each element hidden alone, and the few sets the owner named.</summary>
    public static TheoryData<MusicStyle, string> Sets()
    {
        var data = new TheoryData<MusicStyle, string>();
        var sets = new List<string> { "all" };
        sets.AddRange(PartRules.All<MusicPart>().Select(e => $"-{e}"));
        sets.AddRange(["cover", "title", "playPause", "title,artist", "elapsed,bar,length", "previous,playPause,next", "cover,title,playPause",
            "title,artist,album,previous,playPause,next", "cover,elapsed,bar,length", "elapsed,length", "bar", "length"]);
        foreach (var style in Styles)
        {
            foreach (var set in sets)
            {
                data.Add(style, set);
            }
        }

        return data;
    }

    private static List<MusicPart> Parse(string set)
    {
        if (set == "all")
        {
            return [.. PartRules.All<MusicPart>()];
        }

        if (set.StartsWith('-'))
        {
            var hidden = Enum.Parse<MusicPart>(set[1..], ignoreCase: true);
            return [.. PartRules.All<MusicPart>().Where(e => e != hidden)];
        }

        return [.. set.Split(',').Select(n => Enum.Parse<MusicPart>(n, ignoreCase: true))];
    }

    /// <summary>The parts an element set draws in a style, whatever the size.</summary>
    private static HashSet<MusicSlot> Expected(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        bool Has(MusicPart e) => shown.Contains(e);
        var parts = new HashSet<MusicSlot>();
        var column = shown.Any(e => e != MusicPart.Cover);
        if (!column)
        {
            parts.Add(MusicSlot.Cover);
            return parts;
        }

        if (Has(MusicPart.Cover) && style != MusicStyle.Strip)
        {
            parts.Add(MusicSlot.Cover);
            if (style == MusicStyle.FullArt)
            {
                parts.Add(MusicSlot.Scrim);
            }
        }

        var sub = Has(MusicPart.Artist) || Has(MusicPart.Album);
        if (style == MusicStyle.Strip)
        {
            if (Has(MusicPart.Title) || sub)
            {
                parts.Add(MusicSlot.Line);
            }
        }
        else
        {
            if (Has(MusicPart.Title))
            {
                parts.Add(MusicSlot.Title);
            }

            if (sub)
            {
                parts.Add(MusicSlot.Subtitle);
            }
        }

        foreach (var (element, part) in new[]
        {
            (MusicPart.Elapsed, MusicSlot.Elapsed), (MusicPart.Bar, MusicSlot.Bar), (MusicPart.Length, MusicSlot.Length),
            (MusicPart.Previous, MusicSlot.Previous), (MusicPart.PlayPause, MusicSlot.PlayPause), (MusicPart.Next, MusicSlot.Next),
        })
        {
            if (Has(element))
            {
                parts.Add(part);
            }
        }

        if (Has(MusicPart.Elapsed) && Has(MusicPart.Length) && !Has(MusicPart.Bar))
        {
            parts.Add(MusicSlot.Slash);
        }

        return parts;
    }

    /// <summary>The boxes a set is checked in: its least, its natural, its large, and boxes off its proportions.</summary>
    private static IEnumerable<SizeDip> Boxes(WidgetSizing sizing)
    {
        var n = sizing.Natural;
        yield return sizing.Min;
        yield return n;
        yield return SizeStretch.Large(sizing);
        yield return new(n.Width * 3, n.Height);
        yield return new(n.Width, n.Height * 3);
        yield return new(Math.Max(sizing.Min.Width, n.Width * 0.8), n.Height * 1.4);
        yield return new(900, 300);
        yield return new(350, 70);
        yield return new(520, 600);
    }

    [Theory]
    [MemberData(nameof(Sets))]
    public void S16502_every_shown_element_is_drawn_in_the_inset_at_every_size_and_none_over_another(MusicStyle style, string set)
    {
        var shown = Parse(set);
        var sizing = SizeStretch.Relax(MusicPlan.Sizing(style, shown));
        Assert.Empty(sizing.Problems());
        var expected = Expected(style, shown);
        foreach (var box in Boxes(sizing).Select(sizing.Fit))
        {
            var laid = MusicPlan.Lay(style, shown, box.Width, box.Height, Template);
            Assert.True(expected.SetEquals(laid.Parts.Keys), $"{style} {set} {box}: {string.Join(",", laid.Parts.Keys)} for {string.Join(",", expected)}");

            foreach (var (part, b) in laid.Parts)
            {
                var band = part is MusicSlot.Scrim || (part == MusicSlot.Cover && laid.Band);
                var inset = band ? 0 : MusicPlan.Inset;
                Assert.True(b.X >= inset - Tolerance && b.Y >= inset - Tolerance && b.Right <= box.Width - inset + Tolerance && b.Bottom <= box.Height - inset + Tolerance,
                    $"{style} {set} {box}: {part} {b} out of the inset");
                Assert.True(b.Width > 0 && b.Height > 0, $"{style} {set} {box}: {part} empty");
            }

            var drawn = laid.Parts.Where(p => p.Key is not (MusicSlot.Scrim or MusicSlot.Cover) || !laid.Band).ToList();
            foreach (var (a, ab) in drawn)
            {
                foreach (var (b, bb) in drawn.Where(p => p.Key > a))
                {
                    var across = Math.Min(ab.Right, bb.Right) - Math.Max(ab.X, bb.X);
                    var down = Math.Min(ab.Bottom, bb.Bottom) - Math.Max(ab.Y, bb.Y);
                    Assert.False(across > Tolerance && down > Tolerance, $"{style} {set} {box}: {a} {ab} over {b} {bb}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Sets))]
    public void S16502_the_natural_box_is_scale_one_the_least_the_floor_and_the_block_reaches_the_inset(MusicStyle style, string set)
    {
        var shown = Parse(set);
        var sizing = SizeStretch.Relax(MusicPlan.Sizing(style, shown));
        var natural = MusicPlan.Lay(style, shown, sizing.Natural.Width, sizing.Natural.Height, Template);
        if (natural.Band)
        {
            Assert.Equal(new MusicBox(0, 0, sizing.Natural.Width, sizing.Natural.Height), natural[MusicSlot.Cover]);
            return;
        }

        Assert.InRange(natural.Scale, 1 - 0.02, 1 + 0.02);
        var floor = MusicPlan.Floor(style, shown);
        // [WR-14] At its least card every shown part is drawn at the floor or over it, whatever the track's length (an
        // hour-long one's "1:02:30" is the widest), and the least card is no more than the floor and its pixel to spare.
        foreach (var template in new[] { Template, MusicPlan.TimeTemplate(TimeSpan.Zero), MusicPlan.WidestTemplate })
        {
            var least = MusicPlan.Lay(style, shown, sizing.Min.Width, sizing.Min.Height, template);
            Assert.True(least.Scale >= floor - 1e-9, $"{style} {set} {template}: {least.Scale} under the floor {floor}");
        }

        var widest = MusicPlan.Lay(style, shown, sizing.Min.Width, sizing.Min.Height, MusicPlan.WidestTemplate);
        if (sizing.Min.Width > WidgetSizing.LeastScaled && sizing.Min.Height > WidgetSizing.LeastScaled)
        {
            Assert.InRange(widest.Scale, floor, floor + 0.06);
        }

        // [WR-14] The floor: a time's Caption at 9, else the Body text at 9; a button's glyph at 12.
        Assert.True(floor * 16 >= 12 - Tolerance || !shown.Any(e => e is MusicPart.Previous or MusicPart.PlayPause or MusicPart.Next));

        // [WR-1..WR-3] On the axis that stops it the block reaches the inset at both ends; centred on the other.
        foreach (var box in Boxes(sizing).Select(sizing.Fit))
        {
            var laid = MusicPlan.Lay(style, shown, box.Width, box.Height, Template);
            var ink = laid.Parts.Where(p => p.Key != MusicSlot.Scrim && !(p.Key == MusicSlot.Cover && laid.Band)).Select(p => p.Value).ToList();
            var (left, top) = (ink.Min(b => b.X), ink.Min(b => b.Y));
            var (right, bottom) = (box.Width - ink.Max(b => b.Right), box.Height - ink.Max(b => b.Bottom));
            if (laid.Band)
            {
                // Full art: the column stands on the foot's inset across the card.
                Assert.InRange(bottom, MusicPlan.Inset - Tolerance, MusicPlan.Inset + Tolerance);
                Assert.InRange(left, MusicPlan.Inset - Tolerance, MusicPlan.Inset + Tolerance);
                continue;
            }

            var tall = Math.Abs(top - MusicPlan.Inset) < 0.5 && Math.Abs(bottom - MusicPlan.Inset) < 0.5;
            var wide = Math.Abs(left - MusicPlan.Inset) < 0.5;
            Assert.True(tall || wide, $"{style} {set} {box}: the block reaches neither axis ({left:0.0} {top:0.0} {right:0.0} {bottom:0.0})");
            if (!tall)
            {
                Assert.InRange(top - bottom, -0.5, 0.5);
            }

            // Where the height stops it, a line or a bar takes the width the scale leaves: the block reaches the far inset too.
            var elastic = shown.Any(e => e is MusicPart.Title or MusicPart.Artist or MusicPart.Album or MusicPart.Bar);
            if (!(style == MusicStyle.Stacked && laid.Has(MusicSlot.Cover)) && elastic)
            {
                Assert.InRange(right, MusicPlan.Inset - 0.5, MusicPlan.Inset + 0.5);
            }

            if (style == MusicStyle.Stacked && laid.Has(MusicSlot.Cover) && !wide)
            {
                Assert.InRange(left - right, -0.5, 0.5);
            }
        }
    }

    [Fact]
    public void S16502_hiding_an_element_closes_its_room()
    {
        foreach (var style in Styles)
        {
            var all = MusicPlan.Sizing(style, PartRules.All<MusicPart>());
            foreach (var hidden in PartRules.All<MusicPart>())
            {
                var less = MusicPlan.Sizing(style, [.. PartRules.All<MusicPart>().Where(e => e != hidden)]);
                Assert.True(less.Natural.Width <= all.Natural.Width + Tolerance && less.Natural.Height <= all.Natural.Height + Tolerance, $"{style} -{hidden}");
                Assert.True(less.Min.Width <= all.Min.Width + Tolerance && less.Min.Height <= all.Min.Height + Tolerance, $"{style} -{hidden}");
            }
        }

        // A line, a group or a cover hidden shrinks the face: the title's line, the progress line, the transport, the cover.
        var side = MusicPlan.Sizing(MusicStyle.Side, PartRules.All<MusicPart>());
        Assert.Equal(side.Natural.Height - 12, MusicPlan.Sizing(MusicStyle.Side, [.. PartRules.All<MusicPart>().Where(e => e != MusicPart.Title)]).Natural.Height);
        var noProgress = PartRules.All<MusicPart>().Where(e => e is not (MusicPart.Elapsed or MusicPart.Bar or MusicPart.Length)).ToList();
        Assert.Equal(side.Natural.Height - 8 - 16, MusicPlan.Sizing(MusicStyle.Side, noProgress).Natural.Height);
        var noCover = PartRules.All<MusicPart>().Where(e => e != MusicPart.Cover).ToList();
        Assert.Equal(side.Natural.Width - 64 - 12, MusicPlan.Sizing(MusicStyle.Side, noCover).Natural.Width);
    }

    [Fact]
    public void S16503_the_side_cover_is_as_tall_as_the_column_at_its_left()
    {
        var sizing = SizeStretch.Relax(MusicPlan.Sizing(MusicStyle.Side, PartRules.All<MusicPart>()));

        // The inset, the title over the artist line (the transport beside them), 8, the progress line, the inset: 88; the
        // cover 64 beside a column of 300.
        Assert.Equal(new SizeDip(12 + 64 + 12 + 300 + 12, 12 + 20 + 20 + 8 + 16 + 12), sizing.Natural);
        foreach (var (w, h) in new[] { (400.0, 88.0), (900.0, 300.0), (350.0, 96.0), (600.0, 400.0) })
        {
            var laid = MusicPlan.Lay(MusicStyle.Side, PartRules.All<MusicPart>(), w, h, Template);
            var cover = laid[MusicSlot.Cover];
            Assert.Equal(cover.Width, cover.Height, 6);
            Assert.Equal(MusicPlan.Inset, cover.X, 6);
            Assert.Equal(cover.Y, laid[MusicSlot.Title].Y, 6);
            Assert.Equal(cover.Bottom, laid[MusicSlot.Length].Bottom, 6);
            Assert.True(laid[MusicSlot.Title].X > cover.Right);
            Assert.Equal(w - MusicPlan.Inset, laid[MusicSlot.Next].Right, 6);
        }
    }

    [Fact]
    public void S16504_stacked_keeps_its_proportions_the_cover_a_square_over_the_column()
    {
        foreach (var (w, h) in new[] { (244.0, 320.0), (520.0, 600.0), (900.0, 300.0) })
        {
            var laid = MusicPlan.Lay(MusicStyle.Stacked, PartRules.All<MusicPart>(), w, h, Template);
            var cover = laid[MusicSlot.Cover];
            Assert.Equal(cover.Width, cover.Height, 6);
            Assert.Equal(cover.Width, laid[MusicSlot.Length].Right - laid[MusicSlot.Elapsed].X, 6);
            Assert.True(laid[MusicSlot.Title].Y > cover.Bottom);

            // [S-16517] The transport stands beside the texts at the column's end, under the cover's right edge.
            Assert.Equal(cover.Right, laid[MusicSlot.Next].Right, 6);
            Assert.True(laid[MusicSlot.Previous].X > laid[MusicSlot.Title].Right);
        }
    }

    [Fact]
    public void S16505_full_art_the_cover_is_the_band_and_the_column_stands_over_the_scrim_at_its_foot()
    {
        foreach (var (w, h) in new[] { (300.0, 224.0), (900.0, 300.0), (300.0, 600.0) })
        {
            var laid = MusicPlan.Lay(MusicStyle.FullArt, PartRules.All<MusicPart>(), w, h, Template);
            Assert.True(laid.Band);
            Assert.Equal(new MusicBox(0, 0, w, h), laid[MusicSlot.Cover]);
            var scrim = laid[MusicSlot.Scrim];
            Assert.Equal(h, scrim.Bottom, 6);
            Assert.True(scrim.Y < laid[MusicSlot.Title].Y);
            Assert.Equal(h - MusicPlan.Inset, laid[MusicSlot.Length].Bottom, 6);
            Assert.Equal(w - MusicPlan.Inset, laid[MusicSlot.Next].Right, 6);

            // The art keeps a third of the room over the column in sight; the column grows as one block until the width or
            // its two thirds stop it (the audit of 2026-11-23: at 900 x 300 it had kept to 115 of 300 DIP).
            var room = h - (2 * MusicPlan.Inset);
            Assert.True(laid[MusicSlot.Title].Y >= MusicPlan.Inset + (room * (1 - MusicPlan.FootShare)) - Tolerance);
            var column = laid[MusicSlot.Length].Bottom - laid[MusicSlot.Title].Y;
            if (w / h > 2)
            {
                // A wide card: its share of the height stops the column, never a fixed fraction under it.
                Assert.InRange(column, (room * MusicPlan.FootShare) - 0.5, (room * MusicPlan.FootShare) + 0.5);
            }
        }
    }

    [Fact]
    public void S16506_the_strip_is_one_line_centred_down_with_no_cover()
    {
        var sizing = SizeStretch.Relax(MusicPlan.Sizing(MusicStyle.Strip, PartRules.All<MusicPart>()));
        Assert.Equal(12 + 28 + 12, sizing.Natural.Height);
        var laid = MusicPlan.Lay(MusicStyle.Strip, PartRules.All<MusicPart>(), 600, 60, Template);
        Assert.False(laid.Has(MusicSlot.Cover));
        var middle = laid[MusicSlot.PlayPause].Y + (laid[MusicSlot.PlayPause].Height / 2);
        foreach (var part in new[] { MusicSlot.Line, MusicSlot.Elapsed, MusicSlot.Bar, MusicSlot.Length, MusicSlot.Previous, MusicSlot.Next })
        {
            Assert.Equal(middle, laid[part].Y + (laid[part].Height / 2), 6);
        }

        Assert.True(laid[MusicSlot.Line].Right < laid[MusicSlot.Elapsed].X && laid[MusicSlot.Length].Right < laid[MusicSlot.Previous].X);
    }

    [Fact]
    public void S19335_on_cells_stretched_across_the_strips_seek_bar_takes_the_room_the_stretch_adds()
    {
        // The stretch check of 2026-12-13: on cells 1.34 wider the strip kept its parts where they were and left 92 DIP empty
        // between the length and the transport (16 where the view was made).
        var all = PartRules.All<MusicPart>();
        var fit = MusicFit.None with { Line = 160 };
        var plain = MusicPlan.Lay(MusicStyle.Strip, all, 506, 52, Template, fit);
        var wider = MusicPlan.Lay(MusicStyle.Strip, all, 506 * 1.34, 52, Template, fit, across: 1.34);
        static double Hole(MusicLayout laid) => laid[MusicSlot.Previous].X - laid[MusicSlot.Length].Right;

        Assert.Equal(plain.Scale, wider.Scale, 9);
        Assert.Equal(Hole(plain), Hole(wider), 6);
        Assert.Equal(plain[MusicSlot.Line].Width, wider[MusicSlot.Line].Width, 6);
        Assert.Equal(plain[MusicSlot.Bar].Width + (506 * 0.34), wider[MusicSlot.Bar].Width, 6);
        Assert.Equal((506 * 1.34) - MusicPlan.Inset, wider[MusicSlot.Next].Right, 6);

        // On square cells nothing moves.
        var square = MusicPlan.Lay(MusicStyle.Strip, all, 506, 52, Template, fit, across: 1);
        foreach (var (slot, box) in plain.Parts)
        {
            Assert.Equal(box, square[slot]);
        }
    }

    [Theory]
    [InlineData(MusicStyle.Side, 350, 97)]
    [InlineData(MusicStyle.Side, 900, 300)]
    [InlineData(MusicStyle.Stacked, 520, 600)]
    [InlineData(MusicStyle.FullArt, 600, 200)]
    [InlineData(MusicStyle.Strip, 350, 70)]
    [InlineData(MusicStyle.Strip, 900, 300)]
    public void S16516_a_face_with_nothing_to_take_the_width_is_as_wide_as_its_words_and_stands_centred_on_its_ink(MusicStyle style, double w, double h)
    {
        // The audit of 2026-11-23: a title alone, or the texts over the transport, left the room after a short title as a
        // band of up to 490 DIP (WR-3) and stood its block on its boxes, not its ink (WR-1, WR-4).
        var ink = new Dictionary<MusicSlot, LineInk>
        {
            [MusicSlot.Title] = new(4, 2), [MusicSlot.Line] = new(4, 2), [MusicSlot.Subtitle] = new(3, 4),
        };
        var fit = MusicFit.None with { Title = 100, Subtitle = 80, Line = 100, Ink = ink };
        foreach (var shown in new MusicPart[][]
        {
            [MusicPart.Title],
            [MusicPart.Title, MusicPart.Artist, MusicPart.PlayPause],
            [MusicPart.PlayPause],
        })
        {
            var laid = MusicPlan.Lay(style, shown, w, h, Template, fit);
            var drawn = laid.Parts.Values.ToList();
            var (left, right) = (drawn.Min(b => b.X), w - drawn.Max(b => b.Right));
            var (top, foot) = (drawn.Min(b => b.Y), h - drawn.Max(b => b.Bottom));
            if (shown.Contains(MusicPart.PlayPause))
            {
                // [S-16517] The transport stands at the end, on the card's inset; the texts, where shown, at the start.
                Assert.InRange(right, MusicPlan.Inset - 0.5, MusicPlan.Inset + 0.5);
                Assert.True(shown.Length == 1 || Math.Abs(left - MusicPlan.Inset) < 0.5, $"{style} {w}x{h}: texts start at {left}");
            }
            else
            {
                Assert.InRange(left - right, -0.5, 0.5);
            }

            // Centred down on its ink where it does not fill the height; its ink on the inset where it does.
            var first = laid.Parts.Where(p => p.Value.Y <= top + 0.5).Select(p => ink.TryGetValue(p.Key, out var i) ? i.Over : 0).Min() * laid.Scale;
            var last = laid.Parts.Where(p => p.Value.Bottom >= h - foot - 0.5).Select(p => ink.TryGetValue(p.Key, out var i) ? i.Under : 0).Min() * laid.Scale;
            // Its first ink on the top inset and its last on the foot's where the height stops it (the leading folds into the inset).
            var filled = Math.Abs(top + first - MusicPlan.Inset) < 0.5 && Math.Abs(foot + last - MusicPlan.Inset) < 0.5;
            Assert.True(filled || Math.Abs((top + first) - (foot + last)) < 0.5, $"{style} {string.Join(",", shown)} {w}x{h}: {top}+{first} / {foot}+{last}");
            Assert.True(filled || Math.Abs(right - MusicPlan.Inset) < 0.5, $"{style} {string.Join(",", shown)} {w}x{h}: fills neither axis");
            if (laid.Has(MusicSlot.Title))
            {
                Assert.True(laid[MusicSlot.Title].Width / laid.Scale <= 100 + 1e-6 || shown.Length > 1);
            }
        }
    }

    [Theory]
    [InlineData(488, 640)]
    [InlineData(520, 600)]
    [InlineData(244, 320)]
    [InlineData(900, 300)]
    public void S16516_stacked_with_its_cover_stands_on_its_ink_the_progress_lines_last_ink_on_the_foots_inset(double w, double h)
    {
        // The gap check of 2026-11-23: stacked was centred on its boxes, so the times' room under their figures stood over
        // the foot's inset (18 at 488 x 640, 17.6 at 520 x 600) and the block a little high.
        var ink = new Dictionary<MusicSlot, LineInk>
        {
            [MusicSlot.Title] = new(4, 2), [MusicSlot.Subtitle] = new(3, 4), [MusicSlot.Elapsed] = new(3, 4), [MusicSlot.Length] = new(3, 4),
        };
        var fit = MusicFit.None with { Title = 100, Subtitle = 80, Ink = ink };
        var laid = MusicPlan.Lay(MusicStyle.Stacked, PartRules.All<MusicPart>(), w, h, Template, fit);
        var cover = laid[MusicSlot.Cover];
        var top = cover.Y;
        var foot = h - laid[MusicSlot.Length].Bottom + (ink[MusicSlot.Length].Under * laid.Scale);
        var filled = Math.Abs(top - MusicPlan.Inset) < 0.5 && Math.Abs(foot - MusicPlan.Inset) < 0.5;
        Assert.True(filled || Math.Abs(top - foot) < 0.5, $"{w}x{h}: top {top}, foot {foot}");
        Assert.True(top >= MusicPlan.Inset - 0.5 && foot >= MusicPlan.Inset - 0.5, $"{w}x{h}: over the inset {top}/{foot}");
        Assert.InRange(cover.X - (w - cover.Right), -0.5, 0.5);
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Stacked)]
    [InlineData(MusicStyle.FullArt)]
    [InlineData(MusicStyle.Strip)]
    public void S16517_the_transport_stands_right_of_the_texts_on_their_lines_right_aligned_and_the_progress_under_them(MusicStyle style)
    {
        // Owner, 2026-11-23: "for the now playing widget move the action buttons on the right side of the text and right align them".
        foreach (var (w, h) in new[] { (420.0, 120.0), (900.0, 300.0), (600.0, 600.0) })
        {
            var laid = MusicPlan.Lay(style, PartRules.All<MusicPart>(), w, h, Template);
            var text = style == MusicStyle.Strip ? laid[MusicSlot.Line] : laid[MusicSlot.Title];
            var lastText = style == MusicStyle.Strip ? laid[MusicSlot.Line] : laid[MusicSlot.Subtitle];
            Assert.True(laid[MusicSlot.Previous].X >= text.Right - Tolerance, $"{style} {w}x{h}: the transport is not right of the texts");

            // Right-aligned: on the card's inset, or the stacked block's end.
            var end = style == MusicStyle.Stacked ? laid[MusicSlot.Cover].Right : w - MusicPlan.Inset;
            Assert.Equal(end, laid[MusicSlot.Next].Right, 6);

            // On the texts' lines: centred down the texts' block.
            var textsMiddle = (text.Y + lastText.Bottom) / 2;
            Assert.Equal(textsMiddle, laid[MusicSlot.PlayPause].Y + (laid[MusicSlot.PlayPause].Height / 2), 6);

            // The progress line under them, across the column (not the strip: one line).
            if (style != MusicStyle.Strip)
            {
                Assert.True(laid[MusicSlot.Bar].Y >= laid[MusicSlot.PlayPause].Bottom - Tolerance);
                Assert.Equal(text.X, laid[MusicSlot.Elapsed].X, 6);
                Assert.Equal(laid[MusicSlot.Next].Right, laid[MusicSlot.Length].Right, 6);
            }
        }

        // The transport alone stands right-aligned; without it the texts take the width.
        var alone = MusicPlan.Lay(style, [MusicPart.Previous, MusicPart.PlayPause, MusicPart.Next], 900, 120, Template);
        Assert.Equal(900 - MusicPlan.Inset, alone[MusicSlot.Next].Right, 6);
        var texts = MusicPlan.Lay(style, [MusicPart.Title, MusicPart.Artist], 400, 88, Template);
        var title = style == MusicStyle.Strip ? texts[MusicSlot.Line] : texts[MusicSlot.Title];
        Assert.Equal(400 - MusicPlan.Inset, title.Right, 6);
    }

    [Theory]
    [InlineData(MusicStyle.Side)]
    [InlineData(MusicStyle.Stacked)]
    [InlineData(MusicStyle.Strip)]
    public void S17103_now_playing_is_no_taller_than_where_its_block_stands_the_inset_from_its_top_and_foot(MusicStyle style)
    {
        // Owner, 2026-11-23: "the now playing widget right now can be resized in the height as well for example, generally
        // speaking this is good but the height resize should be limited to not exceed where the spacings at the bottom or top
        // are not the same as they are in the other widgets too."
        var sizing = SizeStretch.Relax(MusicPlan.Sizing(style, PartRules.All<MusicPart>()));
        Assert.Equal(StretchRoom.Face, sizing.Room);
        Assert.Equal(SizeStretch.Ceiling, sizing.Max.Width);

        foreach (var width in new[] { sizing.Natural.Width, sizing.Natural.Width * 1.5, sizing.Natural.Width * 2, 900 })
        {
            var most = sizing.MostHeight(width);
            Assert.Equal(new SizeDip(width, most), sizing.Fit(new SizeDip(width, most + 200)));

            // At its most height the block stands the inset (and the natural's rounding, a DIP or so scaled) over its top and
            // under its foot.
            var laid = MusicPlan.Lay(style, PartRules.All<MusicPart>(), width, most, Template);
            var slack = 3 * width / sizing.Natural.Width;
            Assert.InRange(laid.Parts.Values.Min(b => b.Y), MusicPlan.Inset - 0.5, MusicPlan.Inset + slack);
            Assert.InRange(most - laid.Parts.Values.Max(b => b.Bottom), MusicPlan.Inset - 0.5, MusicPlan.Inset + slack);
        }
    }

    [Fact]
    public void S16507_a_cover_alone_fills_the_card_and_goes_down_to_the_grids_least()
    {
        foreach (var style in Styles)
        {
            var sizing = SizeStretch.Relax(MusicPlan.Sizing(style, [MusicPart.Cover]));
            Assert.Equal(new SizeDip(MusicPlan.CoverSide, MusicPlan.CoverSide), sizing.Natural);
            Assert.Equal(new SizeDip(WidgetSizing.LeastScaled, WidgetSizing.LeastScaled), sizing.Min);
            var laid = MusicPlan.Lay(style, [MusicPart.Cover], 300, 200, Template);
            Assert.True(laid.Band);
            Assert.Equal(new MusicBox(0, 0, 300, 200), Assert.Single(laid.Parts).Value);
        }
    }

    [Fact]
    public void S16510_the_times_hold_their_template_and_the_length_ends_on_the_line()
    {
        // WR-15: the elapsed time and the length stand in the template's box whatever they say, the length at the line's end.
        Assert.Equal("8:88", MusicPlan.TimeTemplate(TimeSpan.FromSeconds(222)));
        Assert.Equal("88:88", MusicPlan.TimeTemplate(TimeSpan.FromMinutes(12)));
        Assert.Equal("8:88:88", MusicPlan.TimeTemplate(TimeSpan.FromSeconds(3750)));
        Assert.Equal("88:88", MusicPlan.TimeTemplate(TimeSpan.Zero));
        Assert.True(MusicPlan.TimeWidth("8:88:88") > MusicPlan.TimeWidth("8:88"));

        foreach (var style in Styles)
        {
            var laid = MusicPlan.Lay(style, PartRules.All<MusicPart>(), 600, 300, Template);
            var elapsed = laid[MusicSlot.Elapsed];
            var length = laid[MusicSlot.Length];
            Assert.Equal(MusicPlan.TimeWidth(Template) * laid.Scale, length.Width, 6);
            Assert.Equal(elapsed.Width, length.Width, 6);
            Assert.Equal(laid[MusicSlot.Bar].Right + (MusicPlan.TimeGap * laid.Scale), length.X, 6);
        }

        // The box holds the widest figures at Caption: 0.58 em a figure, the colon 0.25, and the slack.
        Assert.True(MusicPlan.TimeWidth("8:88") >= Math.Ceiling(((3 * 0.58) + 0.25) * 12));
    }

    [Fact]
    public void S16502_the_large_check_box_draws_the_same_parts_larger()
    {
        foreach (var style in Styles)
        {
            var sizing = SizeStretch.Relax(MusicPlan.Sizing(style, PartRules.All<MusicPart>()));
            var natural = MusicPlan.Lay(style, PartRules.All<MusicPart>(), sizing.Natural.Width, sizing.Natural.Height, Template);
            var large = SizeStretch.Large(sizing);
            var big = MusicPlan.Lay(style, PartRules.All<MusicPart>(), large.Width, large.Height, Template);
            Assert.Equal(natural.Parts.Keys.Order(), big.Parts.Keys.Order());
            Assert.True(big.Scale > natural.Scale, $"{style}");

            // The natural's shape drawn larger keeps its proportions: a line is as long at the large box as at the natural
            // (the strip at twice its natural had cut its title to its least while the face grew taller).
            var beside = (3 * MusicPlan.Button) + (2 * MusicPlan.ButtonGap) + MusicPlan.HeadGap;
            var (line, length) = style switch
            {
                MusicStyle.Strip => (MusicSlot.Line, MusicPlan.LineNatural),
                MusicStyle.Stacked => (MusicSlot.Title, MusicPlan.StackSide - beside),
                MusicStyle.FullArt => (MusicSlot.Title, MusicPlan.ArtColumn - beside),
                _ => (MusicSlot.Title, MusicPlan.ColumnNatural - beside),
            };
            Assert.True(big[line].Width / big.Scale >= length - 0.5, $"{style}: {big[line].Width / big.Scale}");
        }
    }
}
