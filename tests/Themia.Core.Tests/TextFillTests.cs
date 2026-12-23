using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20760] Words that wrap to their card and fill it, measured here at 10 a letter.</summary>
public sealed class TextFillTests
{
    private const double Letter = 10;

    /// <summary>The lines <paramref name="text"/> takes set at a width, a word never broken.</summary>
    private static (double Width, int Lines) Wrap(string text, double set)
    {
        var (lines, used, widest) = (1, 0.0, 0.0);
        foreach (var word in text.Split(' '))
        {
            var wide = word.Length * Letter;
            var next = used > 0 ? used + Letter + wide : wide;
            if (used > 0 && next > set + 0.01)
            {
                (lines, next) = (lines + 1, wide);
            }

            (used, widest) = (next, Math.Max(widest, next));
        }

        return (widest, lines);
    }

    private const string Long = "the best time to plant a tree was twenty years ago the second best time is now";

    [Fact]
    public void S20760_a_text_is_set_at_the_width_it_is_largest_at()
    {
        (double, double) At(double set)
        {
            var (wide, lines) = Wrap(Long, set);
            return (wide, lines * 28.0);
        }

        foreach (var (width, height) in new[] { (400.0, 400.0), (800.0, 60.0), (120.0, 600.0) })
        {
            var set = TextFill.Fit(width, height, 60, Long.Length * Letter, At);
            var best = Enumerable.Range(6, Long.Length).Max(n => At(n * Letter) is var (w, h) ? Math.Min(width / w, height / h) : 0);
            Assert.InRange(set.Scale, best * 0.93, best + 0.001);
        }
    }

    [Fact]
    public void S20760_the_lines_of_its_own_card_are_kept_while_the_text_is_about_as_large_there()
    {
        static (double, double) At(double set) => Wrap(Long, set) is var (w, l) ? (w, l * 28.0) : default;
        var own = TextFill.Fit(300, 112, 60, 780, At, held: 200, hold: 0.5);
        Assert.Equal(200, own.Width);
        Assert.NotEqual(200, TextFill.Fit(2000, 40, 60, 780, At, held: 200, hold: 0.9).Width);
    }

    [Fact]
    public void S20760_a_script_without_spaces_breaks_at_any_character()
    {
        Assert.Equal(["Buy", "milk"], TextFill.Words("Buy  milk"));
        Assert.Equal(["今", "日", "OK"], TextFill.Words("今日OK"));
    }
}
