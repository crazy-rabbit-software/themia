using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21007] What every arrangement of a level's card keeps, whatever its box: whole DIPs, inside the card, no part over another, even sides.</summary>
internal static class PlacedParts
{
    /// <summary>Roughly what the type draws: enough to decide what fits, the same for every test.</summary>
    public static double Wide(string text, TypeStep step) => text.Length == 0 ? 0 : Math.Ceiling(text.Length * step.FontSize * 0.52);

    /// <summary>Every box a plan draws, named.</summary>
    public static List<(string Name, GraphBox Box)> Of(LevelPlan plan)
    {
        var all = new List<(string, GraphBox)>();
        foreach (var level in plan.Levels)
        {
            all.AddRange(level.Texts.Select(t => (t.Says.Text, Drawn(t))));
            all.Add(("rail", level.Rail));
            all.Add(("button", level.Button));
            all.Add(("glyph", level.Glyph));
        }

        all.AddRange(plan.Captions.Select(t => (t.Says.Text, Drawn(t))));
        all.AddRange(plan.Rows.Select(r => ("rows " + r.Key, r.Box)));
        return [.. all.Where(p => p.Item2.Width > 0 && p.Item2.Height > 0)];
    }

    /// <summary>The words themselves in the box they are given.</summary>
    private static GraphBox Drawn(LevelText text)
    {
        var wide = Math.Min(text.Box.Width, Wide(text.Says.Text, text.Step));
        var x = text.Across switch
        {
            TextSide.Centre => text.Box.X + ((text.Box.Width - wide) / 2),
            TextSide.End => text.Box.X + text.Box.Width - wide,
            _ => text.Box.X,
        };
        return new GraphBox(x, text.Box.Y, wide, text.Box.Height);
    }

    /// <summary>The boxes of a card <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static void Hold(LevelPlan plan, double width, double height)
    {
        var at = $"{width}x{height}";
        foreach (var box in plan.Levels.SelectMany(l => l.Texts.Select(t => t.Box).Append(l.Rail).Append(l.Button).Append(l.Glyph)).Concat(plan.Captions.Select(c => c.Box)).Concat(plan.Rows.Select(r => r.Box)))
        {
            Assert.True(box.X == Math.Floor(box.X) && box.Y == Math.Floor(box.Y), $"{at}: {box} is off the whole DIP");
        }

        var parts = Of(plan);
        foreach (var (name, box) in parts)
        {
            Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= height, $"{at}: {name} {box} leaves the card");
        }

        for (var i = 0; i < parts.Count; i++)
        {
            for (var j = i + 1; j < parts.Count; j++)
            {
                var (a, b) = (parts[i].Box, parts[j].Box);
                var across = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
                var down = Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y);

                // A slider's band is higher than its rail, and a text's line than its letters: two of them may touch by that air.
                Assert.True(across <= 0 || down <= 4, $"{at}: {parts[i].Name} {a} lies on {parts[j].Name} {b}");
            }
        }
    }

    /// <summary>A card that contains another says all of it: <paramref name="says"/> names what a card of a size says, every fact alike however it is worded.</summary>
    public static void Contain(string what, Func<double, double, IEnumerable<string>> says)
    {
        var said = new Dictionary<(int, int), HashSet<string>>();
        for (var w = 2; w <= 80; w++)
        {
            for (var h = 2; h <= 80; h++)
            {
                said[(w, h)] = [.. says(w * 10, h * 10)];
            }
        }

        var lost = said.SelectMany(at => new[] { (at.Key.Item1 + 1, at.Key.Item2), (at.Key.Item1, at.Key.Item2 + 1) }
            .Where(said.ContainsKey)
            .SelectMany(next => at.Value.Except(said[next]).Select(fact => (Fact: fact, Says: $"{fact}: {at.Key.Item1 * 10}x{at.Key.Item2 * 10} says it, {next.Item1 * 10}x{next.Item2 * 10} does not"))))
            .GroupBy(l => l.Fact)
            .Select(g => $"{g.First().Says} ({g.Count()} such)")
            .ToList();
        Assert.True(lost.Count == 0, $"{what}: {string.Join("; ", lost)}");
    }

    /// <summary>Every width and height from 20 to 800, a step of 10, and the edges of the forms.</summary>
    public static IEnumerable<(double Width, double Height)> Boxes()
    {
        double[] all = [.. Enumerable.Range(2, 79).Select(i => i * 10.0), 29, 59, 99, 119, 149, 159, 259, 379, 599];
        return all.SelectMany(w => all.Select(h => (w, h)));
    }
}
