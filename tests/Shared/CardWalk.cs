using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21250] [S-21260] A card of the weather group's frame laid in every box from 20 to 800 with a measure of its own (half an em a letter).</summary>
internal static class CardWalk
{
    private const double Bar = 30;

    private static double Measure(AnswerText text, TypeStep step) => text.Runs.Sum(r => r.Text.Length * r.On(step).FontSize * 0.52);

    public static AnswerPlan Lay(AnswerSheet sheet, double width, double height)
        => AnswerPlan.Lay(sheet, new AnswerBox(width, height, AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? Bar : 0), Measure);

    /// <summary>Every piece on whole DIPs, inside the card and over no other; a higher or wider card of the same form has no fewer.</summary>
    public static void Check(AnswerSheet sheet)
    {
        Level(sheet);
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var plan = Lay(sheet, width, height);
                var body = height - (plan.Form == AnswerForm.Panel ? Bar : 0);
                Assert.NotEmpty(plan.Pieces);
                for (var i = 0; i < plan.Pieces.Count; i++)
                {
                    var piece = plan.Pieces[i];
                    var at = $"{width}x{height} {plan.Form} {piece.Part} '{piece.Text?.Words}' {piece.X},{piece.Y} {piece.Width}x{piece.Height}";
                    Assert.True(piece.X == Math.Round(piece.X) && piece.Y == Math.Round(piece.Y), at);
                    Assert.True(piece.X >= 0 && piece.Y >= 0 && piece.Right <= width && piece.Bottom <= body, at);
                    foreach (var other in plan.Pieces.Skip(i + 1))
                    {
                        // A row's figure and its line stand by their baselines: their line boxes may share the one DIP that holds no ink.
                        var slack = piece.Part == AnswerPart.Text && other.Part == AnswerPart.Text ? 1 : 0;
                        var apart = piece.Right <= other.X || other.Right <= piece.X || piece.Bottom - slack <= other.Y || other.Bottom - slack <= piece.Y;
                        Assert.True(apart, $"{at} over {other.Part} '{other.Text?.Words}' {other.X},{other.Y} {other.Width}x{other.Height}");
                    }
                }

                NoLess(plan, Lay(sheet, width, height + 10), $"{width}x{height} and 10 higher");
                NoLess(plan, Lay(sheet, width + 10, height), $"{width}x{height} and 10 wider");
            }
        }
    }

    /// <summary>
    /// [S-21182] The two sides of a line are one size: in every box of 100 to 600 by 60 to 300 the texts on one baseline, with a title bar and without
    /// one, fresh and old. A strip's line follows its sentence on Caption, and a quiet figure is the first of two lines on Caption.
    /// </summary>
    public static void Level(AnswerSheet fresh)
    {
        var uneven = new List<string>();
        foreach (var sheet in new[] { fresh, fresh with { Stale = "From 8:12 AM" } })
        {
            for (var width = 100; width <= 600; width += 10)
            {
                for (var height = 60; height <= 300; height += 10)
                {
                    foreach (var bar in AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? new[] { Bar, 0 } : [0])
                    {
                        var plan = AnswerPlan.Lay(sheet, new AnswerBox(width, height, bar), Measure);
                        var texts = plan.Pieces.Where(p => p.Text is not null && plan.Form != AnswerForm.Strip && !(sheet.QuietFigure && p.Step.SemiBold)).ToList();
                        uneven.AddRange(
                            from one in texts
                            from other in texts
                            where one.X < other.X && one.Step.FontSize != other.Step.FontSize && Math.Abs(Baseline(one) - Baseline(other)) <= 2
                            select $"{width}x{height} bar {bar}{(sheet.Stale is null ? "" : " old")}: '{one.Text}' {one.Step.FontSize}, '{other.Text}' {other.Step.FontSize}");
                    }
                }
            }
        }

        Assert.True(uneven.Count == 0, $"{uneven.Count}: {string.Join("; ", uneven.Take(12))}");

        static double Baseline(AnswerPiece text) => text.Y + (text.Step.LineHeight * 0.8);
    }

    /// <summary>A thing a card says, by any of <paramref name="Words"/>.</summary>
    internal sealed record Said(string Name, params string[] Words)
    {
        /// <summary>Whether the card's picture says it as well.</summary>
        public bool Pictured { get; init; }
    }

    /// <summary>A box that contains another says all that says, in every form: each of <paramref name="things"/> stays as the card grows.</summary>
    public static void KeepsSaying(AnswerSheet sheet, params Said[] things)
    {
        var lost = new List<string>();
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var plan = Lay(sheet, width, height);
                foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10) })
                {
                    var larger = Lay(sheet, w, h);
                    lost.AddRange(things.Where(t => Says(plan, t) && !Says(larger, t))
                        .Select(t => $"{t.Name}: {width}x{height} {plan.Form} has it, {w}x{h} {larger.Form} not"));
                }
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count} lost: {string.Join("; ", lost.Take(12))}");
    }

    private static bool Says(AnswerPlan plan, Said thing)
        => (thing.Pictured && plan.Pieces.Any(p => p.Part == AnswerPart.Picture))
            || Drawn(plan).Any(text => thing.Words.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase)));

    /// <summary>Every text the card draws: a row of facts as the wordings its width leaves it.</summary>
    public static IEnumerable<string> Drawn(AnswerPlan plan)
        => plan.Pieces.SelectMany(p => p.Text is { } text ? [text.Words] : p.Facts.SelectMany(f => Drawn(f, p.Width)));

    private static string[] Drawn(FactRow row, double width)
    {
        var type = FamilyType.Body;
        double[] names = [.. row.Names.Select(n => Measure(n, type))], values = [.. row.Values.Select(v => Measure(v.Text, type))];
        var boxes = FactRows.Of(row, width, names, values);
        Assert.True(names[boxes.Named] <= boxes.Name.Width && values[boxes.Said] <= boxes.Value.Width, $"'{row.Names[boxes.Named]}' and '{row.Values[boxes.Said].Text}' in {width}");
        return [row.Names[boxes.Named], row.Values[boxes.Said].Text];
    }

    /// <summary>The same card at another value draws the same parts at the same steps in every box: its form never follows the value.</summary>
    public static void Same(AnswerSheet one, AnswerSheet other)
    {
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var (a, b) = (Parts(Lay(one, width, height)), Parts(Lay(other, width, height)));
                Assert.True(a == b, $"{width}x{height}: {a} / {b}");
            }
        }

        static string Parts(AnswerPlan plan) => $"{plan.Form}: {string.Join(", ", plan.Pieces.Select(p => $"{p.Part} {p.Step} {p.Y} {p.Facts.Count}"))}";
    }

    private static void NoLess(AnswerPlan plan, AnswerPlan larger, string at)
        => Assert.True(plan.Form != larger.Form || larger.Pieces.Count >= plan.Pieces.Count, $"{at}: {plan.Pieces.Count} pieces, then {larger.Pieces.Count}");
}
