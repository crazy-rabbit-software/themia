using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.Scratchpad.Tests;

/// <summary>[S-21711] [S-21712] What stands round the drawing in every box.</summary>
public sealed class PadLayoutTests
{
    private static PadAsk Ask(double w, double h, bool bare = false, bool tools = true, double head = 30, double aspect = 1.7, bool stays = false, double name = 74, double draw = 34)
        => new(w, h, bare, tools, head, stays, Ink(170, aspect), 6, 3, new(Both(name), Both(draw), Both(65)));

    private static (double Body, double Small) Both(double wide) => (wide, Math.Ceiling(wide * 6 / 7));

    private static PadInk Ink(double wide, double aspect) => aspect > 0 ? new(wide, wide / aspect, new(wide + 24, (wide / aspect) + 24)) : default;

    private static string Tools(PadPlan plan)
        => string.Join(' ', plan.Tools.Select(t => t.Index == PadToolBox.Chosen ? $"{t.Tool}*" : t.Tool is PadTool.Ink or PadTool.Nib ? $"{t.Tool}{t.Index}" : $"{t.Tool}"));

    [Theory]
    [InlineData(20, 20, false, "")]
    [InlineData(60, 60, false, "")]
    [InlineData(80, 20, false, "FullScreen")]
    [InlineData(300, 30, false, "FullScreen")]
    [InlineData(300, 60, false, "FullScreen")]
    [InlineData(110, 100, false, "Ink* FullScreen")]
    [InlineData(160, 100, false, "Ink* Eraser Undo FullScreen")]
    [InlineData(200, 100, false, "Ink* Nib* Eraser Undo FullScreen")]
    [InlineData(300, 130, false, "Ink0 Ink1 Ink2 Ink3 Ink4 Ink5 Nib* Eraser Undo FullScreen")]
    [InlineData(400, 130, false, "Ink0 Ink1 Ink2 Ink3 Ink4 Ink5 Nib0 Nib1 Nib2 Eraser Undo FullScreen")]
    [InlineData(160, 160, true, "Ink* Eraser Undo")]
    [InlineData(200, 400, true, "Ink* Nib* Eraser Undo")]
    [InlineData(300, 230, true, "Ink0 Ink1 Ink2 Ink3 Ink4 Ink5 Nib* Eraser Undo")]
    [InlineData(320, 230, true, "Ink0 Ink1 Ink2 Ink3 Ink4 Ink5 Nib0 Nib1 Nib2 Eraser Undo")]
    public void S21712_the_tools_of_a_box(double w, double h, bool titled, string tools)
    {
        var plan = PadLayout.Lay(Ask(w, h));
        Assert.Equal((titled, tools), (plan.Titled, Tools(plan)));
    }

    [Theory]
    [InlineData(false, 12, 288)]
    [InlineData(true, 0, 300)]
    public void S21716_the_first_and_the_last_glyph_stand_on_the_inset_and_on_the_edges_of_a_transparent_card(bool bare, double from, double to)
    {
        var tools = PadLayout.Lay(Ask(300, 230, bare)).Tools;
        Assert.Equal((from, to), (tools[0].Box.X + PadLayout.Overhang, tools[^1].Box.X + tools[^1].Box.Width - PadLayout.Overhang));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21711_every_part_of_every_box_is_whole_inside_and_clear_of_the_others(bool bare)
    {
        foreach (var (w, h) in Boxes())
        {
            foreach (var aspect in new[] { 0, 0.4, 1.7, 9 })
            {
                var plan = PadLayout.Lay(Ask(w, h, bare, aspect: aspect));
                GraphBox[] parts = [plan.Pad, plan.Name, plan.Hint, .. plan.Tools.Select(t => t.Box)];
                parts = [.. parts.Where(p => p.Width > 0 && p.Height > 0)];
                var body = h - (plan.Titled ? 30 : 0);
                var slack = bare ? PadLayout.Overhang : 0;
                foreach (var p in parts)
                {
                    Check.True(new[] { p.X, p.Y, p.Width, p.Height }.All(v => v == Math.Round(v)), $"{w}x{h} {p}");
                    Check.True(p.X >= -slack && p.Y >= 0 && p.X + p.Width <= w + slack && p.Y + p.Height <= body, $"{w}x{h} {p}");
                }

                for (var i = 0; i < parts.Length; i++)
                {
                    for (var j = i + 1; j < parts.Length; j++)
                    {
                        Check.False(Meet(parts[i], parts[j]), $"{w}x{h} {parts[i]} {parts[j]}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21711_a_larger_box_never_has_fewer_tools_nor_loses_the_name()
    {
        static HashSet<string> Says(double w, double h)
        {
            var plan = PadLayout.Lay(Ask(w, h));
            var said = plan.Tools.Select(t => $"{t.Tool}").ToHashSet();
            if (plan.Titled)
            {
                said.Add("FullScreen");
            }

            return said;
        }

        foreach (var (w, h) in Boxes())
        {
            Check.True(Says(w, h).IsSubsetOf(Says(w + 10, h)), $"{w}x{h} wider");
            Check.True(Says(w, h).IsSubsetOf(Says(w, h + 10)) || (h < 40 && w < 100), $"{w}x{h} higher");
        }
    }

    [Fact]
    public void S21711_with_its_tools_off_a_pad_is_its_title_bar_and_the_drawing()
    {
        foreach (var (w, h) in Boxes())
        {
            Assert.Empty(PadLayout.Lay(Ask(w, h, tools: false)).Tools);
        }

        Assert.Equal(new GraphBox(0, 0, 300, 200), PadLayout.Lay(Ask(300, 230, tools: false)).Pad);
    }

    [Fact]
    public void S21711_a_hidden_title_bar_gives_its_tools_to_the_row_and_a_rolled_up_one_stays()
    {
        Assert.Equal("Ink0 Ink1 Ink2 Ink3 Ink4 Ink5 Nib0 Nib1 Nib2 Eraser Undo FullScreen", Tools(PadLayout.Lay(Ask(400, 300, head: 0))));
        Assert.True(PadLayout.Lay(Ask(300, 30, stays: true)).Titled);
    }

    [Theory]
    [InlineData(300, 60, 74, true, false)]
    // 200 wide leaves a drawing the room its name does not take; the name's step is the one it has in the highest line.
    [InlineData(200, 60, 120, false, true)]
    [InlineData(200, 60, 84, true, true)]
    [InlineData(200, 60, 74, true, true)]
    [InlineData(200, 60, 60, true, true)]
    [InlineData(200, 20, 74, true, true)]
    public void S21711_the_name_in_a_line_stands_whole_smaller_where_it_must_or_not_at_all(double w, double h, double name, bool stands, bool small)
    {
        var plan = PadLayout.Lay(Ask(w, h, name: name));
        Assert.Equal((stands, small), (plan.Name.Width > 0, plan.Strip));
    }

    [Fact]
    public void S21715_an_empty_pad_too_small_for_words_is_a_pencil_and_a_low_one_says_draw()
    {
        Assert.True(PadLayout.Lay(Ask(20, 20, aspect: 0)).Pencil);
        Assert.False(PadLayout.Lay(Ask(20, 20)).Pencil);
        Assert.True(PadLayout.Lay(Ask(80, 20, aspect: 0)).SaysDraw);
        Assert.False(PadLayout.Lay(Ask(300, 30, aspect: 0)).SaysDraw);
    }

    [Fact]
    public void S21715_a_word_that_does_not_stand_whole_is_the_pencil()
    {
        var german = PadLayout.Lay(Ask(80, 20, aspect: 0, draw: 60));
        Assert.Equal((true, false), (german.Pencil, german.SaysDraw));
        Assert.True(german.Pad.Width > 0 && german.Name.Width <= 0);
    }

    [Fact]
    public void S21715_an_empty_line_says_where_to_draw_beside_its_name()
    {
        var wide = PadLayout.Lay(Ask(300, 30, aspect: 0));
        Assert.True(wide.Name.Width >= 74 && wide.Hint.Width >= 65 && wide.Hint.X >= wide.Name.X + wide.Name.Width);
        Assert.True(PadLayout.Lay(Ask(200, 30, aspect: 0, name: 300)).SaysDraw);
    }

    [Fact]
    public void S21713_a_larger_card_never_shows_the_drawing_smaller()
    {
        foreach (var bare in new[] { false, true })
        {
            foreach (var (wide, aspect) in new[] { (170.0, 1.7), (40, 0.3), (280, 1.5), (600, 2), (90, 9), (700, 0.8) })
            {
                double At(double w, double h) => PadLayout.Lay(Ask(w, h, bare) with { Ink = Ink(wide, aspect) }).Scale;
                foreach (var (w, h) in Boxes())
                {
                    var here = At(w, h);
                    Check.True(here is > 0 and <= 1, $"{w}x{h}");
                    Check.True(At(w + 10, h) >= here - 1e-9, $"{wide}/{aspect} {w}x{h} wider");
                    Check.True(At(w, h + 10) >= here - 1e-9, $"{wide}/{aspect} {w}x{h} higher");
                }
            }
        }
    }

    /// <summary>
    /// The drawing's ink from each edge of the card: the inset the tools stand on at least, and at the sides or over and under exactly that where it is
    /// as large as the card alone lets it be; on a Transparent card the edges, as the title bar and the tools.
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public void S21713_the_drawing_stands_on_the_inset_of_the_tools(bool bare, bool tools)
    {
        var made = new SizeDip(300, 200);
        foreach (var points in new double[][] { [0.1, 0.1, 0.9, 0.9], [0.1, 0.4, 0.9, 0.6], [0.4, 0.1, 0.6, 0.9], [0.1, 0.1, 0.3, 0.3] })
        {
            List<InkStroke> strokes = [new InkStroke { Width = 4, Points = [.. points] }];
            var ink = PadFrame.Ink(strokes, made);
            var tight = 0;
            foreach (var (w, h) in Boxes())
            {
                var plan = PadLayout.Lay(Ask(w, h, bare, tools) with { Ink = PadFrame.Needs(strokes, made) });
                if (!plan.Draws)
                {
                    continue;
                }

                var inset = tools ? plan.Tools[0].Box.X + PadLayout.Overhang : bare ? 0 : 12;
                var body = h - (plan.Titled ? 30 : 0);
                var view = PadFrame.Drawn(strokes, made, plan);
                var (left, top) = (view.Frame.X + (ink.X * view.Scale), view.Frame.Y + (ink.Y * view.Scale));
                var (right, bottom) = (w - left - (ink.Width * view.Scale), body - top - (ink.Height * view.Scale));
                Check.True(left >= inset - 1e-6 && right >= inset - 1e-6 && bottom >= inset - 1e-6 && top >= (plan.Titled ? 0 : inset) - 1e-6, $"{w}x{h} {left} {top} {right} {bottom}");
                if (view.Scale < 1 && Math.Abs((ink.Width * view.Scale) - (w - (2 * inset))) < 1e-6)
                {
                    tight++;
                    Check.True(Math.Abs(left - inset) < 1e-6 && Math.Abs(right - inset) < 1e-6, $"{w}x{h} {left} {right}");
                }
            }

            Assert.True(tight > 0 || ink.Width < 100);
        }
    }

    [Fact]
    public void S21711_a_higher_line_never_says_the_name_smaller()
    {
        foreach (var name in new[] { 60.0, 74, 84, 120 })
        {
            for (var w = 200; w <= 800; w += 10)
            {
                for (var h = 30; h < 80; h += 10)
                {
                    Check.True(PadLayout.Lay(Ask(w, h, name: name)).Strip || !PadLayout.Lay(Ask(w, h + 10, name: name)).Strip, $"{name} {w}x{h}");
                }
            }
        }
    }

    [Fact]
    public void S21711_a_taller_line_keeps_the_name()
    {
        for (var w = 200; w <= 800; w += 10)
        {
            for (var h = 20; h < 90; h += 10)
            {
                Check.True(PadLayout.Lay(Ask(w, h)).Name.Width > 0, $"{w}x{h}");
            }
        }
    }

    /// <summary>Every cell to 300, over it every fourth to 800 (<see cref="BoxSides"/>), and each side of the pad's own turn at 400.</summary>
    private static readonly int[] Sides = BoxSides.Of(0).Turning(400);

    private static IEnumerable<(double W, double H)> Boxes() => from w in Sides from h in Sides select ((double)w, (double)h);

    private static bool Meet(GraphBox a, GraphBox b)
        => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
}
