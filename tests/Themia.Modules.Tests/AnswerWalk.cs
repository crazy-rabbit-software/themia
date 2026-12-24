using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Tests;

/// <summary>[S-21181] What a card on the answer frame says at every size, read from the words it draws.</summary>
internal static class AnswerWalk
{
    /// <summary>Text at a little over half its size a letter, as the family's font has it on the whole.</summary>
    public static double Measure(AnswerText text, TypeStep step) => text.Runs.Sum(r => r.Text.Length * r.On(step).FontSize * 0.55);

    /// <summary>
    /// [S-21182] The boxes in which two states of one card differ in their parts, their steps or in which wording of <paramref name="wordings"/> (the
    /// same places in both sheets) stands, from 20 to 800: a card has one form whatever today's value is.
    /// </summary>
    public static IReadOnlyList<string> Differences(AnswerSheet one, AnswerSheet other, Func<AnswerSheet, IEnumerable<AnswerText>> wordings)
    {
        var differ = new List<string>();
        foreach (var bar in new[] { 30, 0 })
        {
            for (var width = 20; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    if (AnswerPlan.FormOf(width, height) is AnswerForm.Dot or AnswerForm.Tag || (width < 80 && AnswerPlan.FormOf(width, height) == AnswerForm.Stack))
                    {
                        // The figure alone, or over the narrowest stack: one too wide goes down a step, then stands without its picture.
                        continue;
                    }

                    string Form(AnswerSheet sheet)
                    {
                        var said = wordings(sheet).Select(w => w.Words).ToList();
                        var plan = AnswerPlan.Lay(sheet, new AnswerBox(width, height, AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? bar : 0), Measure);
                        return string.Join(" / ", plan.Pieces.Select(p => $"{p.Part} {p.Step.FontSize} {(p.Text is null ? -1 : said.IndexOf(p.Text.Words))}"));
                    }

                    if (Form(one) != Form(other))
                    {
                        differ.Add($"bar {bar}, {width}x{height}: {Form(one)} | {Form(other)}");
                    }
                }
            }
        }

        return differ;
    }

    /// <summary>
    /// The facts of <paramref name="facts"/> (a part of a wording each) that a box ten wider or ten higher no longer draws, with a title bar and
    /// without one, from 20 to 800.
    /// </summary>
    public static IReadOnlyList<string> Losses(AnswerSheet sheet, params string[] facts)
    {
        var lost = new List<string>();
        foreach (var bar in new[] { 30, 0 })
        {
            var drawn = new Dictionary<(int Width, int Height), string>();
            for (var width = 20; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    var plan = AnswerPlan.Lay(sheet, new AnswerBox(width, height, AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? bar : 0), Measure);
                    drawn[(width, height)] = string.Join(" / ", plan.Pieces.SelectMany(p => p.Facts.SelectMany(f => f.Values.Select(v => v.Text)).Append(p.Text?.Words)).Where(w => !string.IsNullOrEmpty(w)));
                }
            }

            foreach (var ((width, height), said) in drawn)
            {
                foreach (var larger in new[] { (width + 10, height), (width, height + 10) }.Where(drawn.ContainsKey))
                {
                    lost.AddRange(facts
                        .Where(f => said.Contains(f, StringComparison.Ordinal) && !drawn[larger].Contains(f, StringComparison.Ordinal))
                        .Select(f => $"bar {bar}, {width}x{height} says '{f}' ({said}), {larger.Item1}x{larger.Item2} not ({drawn[larger]})"));
                }
            }
        }

        return lost;
    }
}
