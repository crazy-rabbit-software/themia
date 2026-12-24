using Themia.Core.Model;
using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-1917] What follows <c>--render widget</c>: refused by name before anything is drawn, and the files it leaves.</summary>
public sealed class RenderArgumentsTests
{
    private const string Usage = "<Kind> <out.png> [w h] [--theme light|dark] [--state name] [--sizes WxH,..|range] [--hover fx,fy] [--own-item-text #RRGGBB] [--transparent]";

    private static string? Refused(params string[] rest) => RenderArguments.Refusal(["cpu", "a.png", .. rest], Usage, ["--theme", "--lang", "--icon-census"]);

    [Fact]
    public void S1917_what_the_usage_names_is_read()
    {
        Assert.Null(Refused());
        Assert.Null(Refused("300", "130"));
        Assert.Null(Refused("300", "130", "--theme", "dark", "--transparent", "--state", "sample", "--lang", "de", "--icon-census", "--own-item-text", "#FFFFFF"));
    }

    [Theory]
    [InlineData("no option --stat (has: --theme, --state, --sizes, --hover, --own-item-text, --transparent, --lang, --icon-census)", "--stat", "sample")]
    [InlineData("--state has no value (takes name)", "--state")]
    [InlineData("--state has no value (takes name)", "--state", "--transparent")]
    [InlineData("'sample' belongs to no option (a value is one argument: quote it where it has a space)", "--transparent", "sample")]
    [InlineData("'300' belongs to no option (a value is one argument: quote it where it has a space)", "300")]
    [InlineData("'300 10' is not a size (w h, each from 20 to 2000)", "300", "10")]
    public void S1917_what_it_does_not_name_is_refused_by_name(string said, params string[] rest)
        => Assert.Equal(said, Refused(rest));

    [Theory]
    [InlineData("range")]
    [InlineData("wrap,300x130,20x20,2000x2000")]
    [InlineData("100x100, Matrix")]
    public void S1917_sizes_that_are_read(string list) => Assert.Null(RenderArguments.SizesRefusal(list));

    [Theory]
    [InlineData("300x130,300x", "300x")]
    [InlineData("10x10", "10x10")]
    [InlineData("300x130,2001x20", "2001x20")]
    [InlineData("matrx", "matrx")]
    [InlineData("300x130,,range", "")]
    [InlineData("", "")]
    public void S1917_a_size_that_is_none_is_refused_with_what_there_is(string list, string item)
        => Assert.Equal($"--sizes cannot take '{item}' (takes WxH from 20 to 2000, or range, steps, matrix, wrap, separated by commas)", RenderArguments.SizesRefusal(list));

    [Fact]
    public void S1917_a_design_pair_that_cannot_be_read_is_refused_with_what_its_key_takes()
    {
        Assert.Null(RenderArguments.DesignRefusal(null));
        Assert.Null(RenderArguments.DesignRefusal("border=dashed,radius=4,vibrancy=1,preset=Midnight"));
        Assert.Equal("--design cannot take 'border=wavy' (takes None, Solid, Dashed, Dotted)", RenderArguments.DesignRefusal("radius=4,border=wavy"));
        Assert.Equal("--design cannot take 'vibrancy=much' (takes a number from 0 to 1)", RenderArguments.DesignRefusal("vibrancy=much"));
        Assert.StartsWith("--design cannot take 'raduis=4' (takes key=value, the keys: preset, border, ", RenderArguments.DesignRefusal("raduis=4"), StringComparison.Ordinal);
        Assert.StartsWith("--design cannot take 'solid' (takes key=value", RenderArguments.DesignRefusal("solid"), StringComparison.Ordinal);
    }

    [Fact]
    public void S1917_every_key_a_refusal_names_is_one_the_design_reads()
    {
        string[] values = ["1", "on", "default", "#112233", "None", "Solid", "Default", "FullColour", "Regular", "Theme"];
        foreach (var key in DesignText.Keys)
        {
            Assert.NotNull(DesignText.Takes(key));
            Assert.True(values.Any(v => DesignText.Apply(new DesignState(), $"{key}={v}").Count == 0), key);
        }
    }

    [Fact]
    public void S1917_what_an_earlier_render_left_at_the_paths_is_removed_and_nothing_else()
    {
        var folder = Directory.CreateTempSubdirectory("themia-render-files-").FullName;
        try
        {
            string At(string name) => Path.Combine(folder, name);
            string[] gone = ["a.png", "a.png.tree.json", "a-popup0.png", "a-popup12.png", "a.json"];
            string[] stay = ["ab.png", "a-popup.png", "a-popupx.png", "b.png", "notes.txt"];
            foreach (var name in gone.Concat(stay))
            {
                File.WriteAllText(At(name), name);
            }

            Assert.Empty(RenderArguments.Clear(["cpu", At("a.png"), "--layout-json", At("a.json")]));
            Assert.Equal(stay.Order(StringComparer.Ordinal), Directory.GetFiles(folder).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal));

            // A command line in the wrong order names no picture.
            Assert.Empty(RenderArguments.Clear([At("b.png"), At("notes.txt"), "--layout-json", At("notes.txt")]));
            Assert.True(File.Exists(At("notes.txt")));

            // One that is held open is said, not passed over.
            using (File.Open(At("b.png"), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.StartsWith(At("b.png") + ": ", Assert.Single(RenderArguments.Clear(["cpu", At("b.png")])), StringComparison.Ordinal);
            }

            Assert.Empty(RenderArguments.Clear(["cpu", At(Path.Combine("none", "c.png"))]));
            Assert.Empty(RenderArguments.Clear([]));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
