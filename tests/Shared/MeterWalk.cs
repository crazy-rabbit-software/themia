using Themia.Sdk.Bases.Head;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>A meter kind's facts laid at every box from 20 x 20 to 800 x 800, by what is drawn there ([S-20958], [S-20959]).</summary>
internal static class MeterWalk
{
    /// <summary>About as wide as Segoe UI writes: narrow letters, wide ones, figures all alike.</summary>
    private static double Ruler(string text, MeterStep step)
    {
        var size = step switch { MeterStep.Least => 9, MeterStep.Caption or MeterStep.CaptionStrong => 12, MeterStep.Body or MeterStep.BodyStrong => 14, MeterStep.Title => 20, _ => 28 };
        return Math.Ceiling(text.Sum(c => " .,:il()/".Contains(c, StringComparison.Ordinal) ? 0.27 : "MWm%".Contains(c, StringComparison.Ordinal) ? 0.85 : 0.54) * size);
    }

    private static MeterFace Fit(MeterFacts facts, double width, double height, bool hidden = false)
    {
        var bar = !hidden && width >= MeterLayout.Body.Width && height - HeadLayout.NaturalBand >= MeterLayout.Body.Height ? HeadLayout.NaturalBand : 0;
        var face = MeterLayout.Fit(facts, new MeterRoom(width, height, bar, !hidden), Ruler);
        Assert.All(face.Parts, p => Assert.True(p.Box.X >= 0 && p.Box.X + p.Box.Width <= width + 1 && p.Box.Y + p.Box.Height <= height - bar + 1, $"{width}x{height}: {p}"));
        return face;
    }

    /// <summary>The states of one card have one form in every box: the same parts on the same lines, their texts alike once <paramref name="blank"/> took what is live out of them.</summary>
    public static void OneForm(Func<string, string> blank, params MeterFacts[] states)
    {
        string Form(MeterFace face) => string.Join(" | ", face.Parts.Select(p => p switch
        {
            MeterText t => $"{t.Box.Y} {string.Concat(t.Runs.Select(r => $"{r.Step}:{blank(r.Text)}"))}",
            MeterLines l => $"{l.Box} {string.Join(", ", l.Rows.Select(r => r.Fact.Name))}",
            _ => $"{p.GetType().Name} {p.Box}",
        }));

        for (var width = 20.0; width <= 800; width += 10)
        {
            for (var height = 20.0; height <= 800; height += 10)
            {
                var forms = states.Select(s => Form(Fit(s, width, height))).Distinct().ToList();
                Assert.True(forms.Count == 1, $"{width}x{height}: {string.Join(" <> ", forms)}");
            }
        }
    }

    /// <summary>A box that holds another says all of <paramref name="things"/> the smaller one says, each thing by any of its ways, and keeps its rows and its graph.</summary>
    public static void NeverLess(MeterFacts facts, params (string Thing, string[] Ways)[] things)
    {
        HashSet<string> Says(double width, double height, bool hidden)
        {
            var face = Fit(facts, width, height, hidden);
            var rows = face.Parts.OfType<MeterLines>().SelectMany(l => l.Rows).ToList();
            var said = string.Join(" | ", face.Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text))).Concat(rows.Select(r => $"{r.Fact.Name} {string.Concat(r.Fact.Values.Select(v => v.Text))}")));
            return
            [
                .. things.Where(t => t.Ways.Any(way => said.Contains(way, StringComparison.Ordinal))).Select(t => t.Thing),
                .. rows.Select(r => $"the row {r.Fact.Values[0].Text}"),
                .. face.Parts.Any(p => p is MeterGraph) || (facts.Share is not null && face.Parts.Any(p => p is MeterTrack)) ? ["the graph or the track"] : Array.Empty<string>(),
            ];
        }

        var less = new List<(string Lost, string At)>();
        foreach (var hidden in new[] { false, true })
        {
            for (var width = 20.0; width < 800; width += 10)
            {
                for (var height = 20.0; height < 800; height += 10)
                {
                    var here = Says(width, height, hidden);
                    foreach (var (dw, dh) in new[] { (10, 0), (0, 10) })
                    {
                        less.AddRange(here.Except(Says(width + dw, height + dh, hidden)).Select(lost => ($"{(hidden ? "no bar, " : string.Empty)}{(dw > 0 ? "wider" : "taller")} loses {lost}", $"{width}x{height}")));
                    }
                }
            }
        }

        Assert.True(less.Count == 0, string.Join("; ", less.GroupBy(l => l.Lost).Select(g => $"{g.Key} ({g.Count()}) at {string.Join(" ", g.Select(l => l.At).Take(12))}")));
    }
}
