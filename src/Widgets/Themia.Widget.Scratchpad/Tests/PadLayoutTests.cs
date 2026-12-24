using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.Scratchpad.Tests;

/// <summary>[S-21711] [S-21712] What stands round the drawing in every box.</summary>
public sealed class PadLayoutTests
{
    private static PadAsk Ask(double w, double h, bool bare = false, bool tools = true, double head = 30, double aspect = 1.7, bool stays = false, double name = 74)
        => new(w, h, bare, tools, head, stays, aspect, 6, 3, (name, Math.Ceiling(name * 6 / 7)));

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
    [InlineData(160, 160, true, "Ink* Eraser")]
    [InlineData(200, 400, true, "Ink* Nib* Eraser")]
    [InlineData(300, 230, true, "Ink0 Ink1 Ink2 Ink3 Ink4 Ink5 Nib0 Nib1 Nib2 Eraser")]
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
                GraphBox[] parts = [plan.Pad, plan.Name, .. plan.Tools.Select(t => t.Box)];
                parts = [.. parts.Where(p => p.Width > 0 && p.Height > 0)];
                var body = h - (plan.Titled ? 30 : 0);
                var slack = bare ? PadLayout.Overhang : 0;
                foreach (var p in parts)
                {
                    Assert.True(new[] { p.X, p.Y, p.Width, p.Height }.All(v => v == Math.Round(v)), $"{w}x{h} {p}");
                    Assert.True(p.X >= -slack && p.Y >= 0 && p.X + p.Width <= w + slack && p.Y + p.Height <= body, $"{w}x{h} {p}");
                }

                for (var i = 0; i < parts.Length; i++)
                {
                    for (var j = i + 1; j < parts.Length; j++)
                    {
                        Assert.False(Meet(parts[i], parts[j]), $"{w}x{h} {parts[i]} {parts[j]}");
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
                said.UnionWith(["Undo", "FullScreen"]);
            }

            return said;
        }

        foreach (var (w, h) in Boxes())
        {
            Assert.True(Says(w, h).IsSubsetOf(Says(w + 10, h)), $"{w}x{h} wider");
            Assert.True(Says(w, h).IsSubsetOf(Says(w, h + 10)) || (h < 40 && w < 100), $"{w}x{h} higher");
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
    // 200 wide leaves 65 beside a drawing 75 wide, and 96 where that gives way to the name.
    [InlineData(200, 60, 120, false, true)]
    [InlineData(200, 60, 84, true, true)]
    [InlineData(200, 60, 74, true, true)]
    [InlineData(200, 60, 60, true, false)]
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
    public void S21711_a_taller_line_keeps_the_name()
    {
        for (var w = 200; w <= 800; w += 10)
        {
            for (var h = 20; h < 90; h += 10)
            {
                Assert.True(PadLayout.Lay(Ask(w, h)).Name.Width > 0, $"{w}x{h}");
            }
        }
    }

    private static IEnumerable<(double W, double H)> Boxes()
        => from w in Enumerable.Range(2, 79) from h in Enumerable.Range(2, 79) select (w * 10.0, h * 10.0);

    private static bool Meet(GraphBox a, GraphBox b)
        => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
}
