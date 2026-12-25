using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Tests;

/// <summary>[S-21181] What every card on the answer frame is held to, walked over its boxes.</summary>
internal static class CardWalk
{
    /// <summary>Text at half its size a letter, as the family's font has it on the whole.</summary>
    public static double Measure(AnswerText text, TypeStep step) => text.Runs.Sum(r => r.Text.Length * r.On(step).FontSize * 0.52);

    /// <summary>The bar a card of this size has.</summary>
    public static double Bar(double width, double height) => width >= AnswerPlan.PanelWidth && height >= AnswerPlan.PanelHeight ? 30 : 0;

    /// <summary>Every piece on whole DIPs, inside the card and over no other, fresh and old, on a card and on none.</summary>
    public static void Check(AnswerSheet fresh)
    {
        foreach (var (sheet, bare) in from s in new[] { fresh, fresh with { Stale = "From 8:12 AM" } } from b in new[] { false, true } select (s, b))
        {
            foreach (var (width, height) in Boxes(20, 800))
            {
                var bar = Bar(width, height);
                var pieces = AnswerPlan.Lay(sheet, new AnswerBox(width, height, bar, bare), Measure).Pieces;
                Assert.NotEmpty(pieces);
                for (var i = 0; i < pieces.Count; i++)
                {
                    var piece = pieces[i];
                    var at = $"{width}x{height} {(bare ? "bare " : "")}{piece.Part} '{piece.Text?.Words}' {piece.X},{piece.Y} {piece.Width}x{piece.Height}";
                    Assert.True(piece.X == Math.Round(piece.X) && piece.Y == Math.Round(piece.Y), at);
                    Assert.True(piece.X >= 0 && piece.Y >= 0 && piece.Right <= width && piece.Bottom <= height - bar, at);
                    foreach (var other in pieces.Skip(i + 1))
                    {
                        // Two texts of a line stand by their baselines: their line boxes may share the one DIP that holds no ink.
                        var slack = piece.Part == AnswerPart.Text && other.Part == AnswerPart.Text ? 1 : 0;
                        var apart = piece.Right <= other.X || other.Right <= piece.X || piece.Bottom - slack <= other.Y || other.Bottom - slack <= piece.Y;
                        Assert.True(apart, $"{at} over {other.Part} '{other.Text?.Words}' {other.X},{other.Y} {other.Width}x{other.Height}");
                    }
                }
            }
        }
    }

    /// <summary>A box that contains another of its form says all that says: each of <paramref name="things"/> (any of its words) stays as the card grows.</summary>
    public static void KeepsSaying(AnswerSheet sheet, params string[][] things)
    {
        var lost = new List<string>();
        foreach (var (width, height) in Boxes(20, 600))
        {
            var plan = Lay(width, height);
            foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10) })
            {
                var larger = Lay(w, h);
                lost.AddRange(things.Where(t => larger.Form == plan.Form && Says(plan, t) && !Says(larger, t)).Select(t => $"{t[0]}: {width}x{height} {plan.Form} has it, {w}x{h} not"));
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count} lost: {string.Join("; ", lost.Take(12))}");

        AnswerPlan Lay(double width, double height) => AnswerPlan.Lay(sheet, new AnswerBox(width, height, Bar(width, height)), Measure);
        static bool Says(AnswerPlan plan, string[] words) => plan.Pieces.Any(p => p.Text is { } text && words.Any(w => text.Words.Contains(w, StringComparison.Ordinal)));
    }

    private static IEnumerable<(double Width, double Height)> Boxes(int least, int most)
        => from w in Enumerable.Range(least / 10, (most - least) / 10) from h in Enumerable.Range(least / 10, (most - least) / 10) select (w * 10.0, h * 10.0);
}
