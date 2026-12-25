using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>A meter kind's facts laid at every box from 20 x 20 to 800 x 800, in both layouts, by what is drawn there ([S-20958], [S-22602]).</summary>
internal static class MeterWalk
{
    /// <summary>About as wide as Segoe UI writes: narrow letters, wide ones, figures all alike.</summary>
    public static double Ruler(string text, MeterStep step)
    {
        var size = step switch { MeterStep.Least => 9, MeterStep.Caption or MeterStep.CaptionStrong => 12, MeterStep.Body or MeterStep.BodyStrong => 14, MeterStep.Title => 20, _ => 28 };
        return Math.Ceiling(text.Sum(c => " .,:il()/".Contains(c, StringComparison.Ordinal) ? 0.27 : "MWm%".Contains(c, StringComparison.Ordinal) ? 0.85 : 0.54) * size);
    }

    public static MeterRoom Room(double width, double height, bool hidden = false, bool gauge = false, MeterFacts? facts = null)
        => new(width, height, !hidden && double.IsFinite(MeterLayout.Body(width, height, facts).Width) ? HeadLayout.NaturalBand : 0, !hidden, Style: gauge ? MeterStyle.Gauge : MeterStyle.Bars);

    /// <summary>The face in a box: every part inside the card, on whole DIPs, none on another, no text cut but a name.</summary>
    public static MeterFace Fit(MeterFacts facts, double width, double height, bool hidden = false, bool gauge = false, bool level = false)
    {
        var room = Room(width, height, hidden, gauge, facts);
        room = level ? room with { Style = MeterStyle.Bar } : room;
        var face = MeterLayout.Fit(facts, room, Ruler);
        var tall = height - room.Bar;
        for (var i = 0; i < face.Parts.Count; i++)
        {
            var (part, box) = (face.Parts[i], face.Parts[i].Box);
            string Where() => $"{facts.Title} {width}x{height}{(gauge ? " gauge" : string.Empty)}{(hidden ? " no bar" : string.Empty)}: {Said(part)} {box}";
            Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= tall, $"past the card: {Where()}");
            Assert.True(box.X == Math.Floor(box.X) && box.Y == Math.Floor(box.Y), $"no whole DIPs: {Where()}");
            if (part is not MeterArch && face.Parts.OfType<MeterArch>().LastOrDefault(a => !a.Straight) is { } band)
            {
                Assert.True(box.X >= band.Box.X + band.Stroke && box.X + box.Width <= band.Box.X + band.Box.Width - band.Stroke && box.Y >= band.Box.Y + band.Stroke, $"on the gauge: {Where()}");
            }

            foreach (var other in face.Parts.Skip(i + 1).Where(p => part is not MeterArch { Straight: false } && p is not MeterArch { Straight: false }))
            {
                var o = other.Box;
                Assert.False(box.X < o.X + o.Width && o.X < box.X + box.Width && box.Y < o.Y + o.Height && o.Y < box.Y + box.Height, $"on {Said(other)} {o}: {Where()}");
            }
        }

        return face;
    }

    /// <summary>[S-22611] A single value's card on the meters' card: in every box its parts stand apart inside it.</summary>
    public static void Holds(Themia.Sdk.Facts.FactCard card) => Holds(FactMeter.Of(card));

    /// <summary>In every box the parts stand apart inside it; under 40 wide a figure like "1012" has no shorter form and is cut there.</summary>
    public static void Holds(MeterFacts facts)
    {
        foreach (var (width, height, hidden, _) in Boxes().Where(b => !b.Gauge && b.Width >= 40))
        {
            Fit(facts, width, height, hidden);
        }
    }

    /// <summary>[S-22608] All a card says in a box: its body's texts and, under a title bar, the answer at the bar's end.</summary>
    public static IReadOnlyList<string> Told(MeterFacts facts, double width, double height, bool hidden = false, bool gauge = false)
        => [.. Fit(facts, width, height, hidden, gauge).Parts.Select(Said), .. Room(width, height, hidden, gauge, facts).Bar > 0 ? [string.Concat(MeterLayout.Overview(facts).Words[0].Select(r => r.Text))] : Array.Empty<string>()];

    public static string Said(MeterPart part) => part switch
    {
        MeterText t => string.Concat(t.Runs.Select(r => r.Text)),
        _ => part.GetType().Name,
    };

    /// <summary>Every box of a card, both layouts, the title bar shown and hidden.</summary>
    public static IEnumerable<(double Width, double Height, bool Hidden, bool Gauge)> Boxes(int step = 10)
        => from gauge in new[] { false, true }
           from hidden in new[] { false, true }
           from width in Enumerable.Range(0, (780 / step) + 1)
           from height in Enumerable.Range(0, (780 / step) + 1)
           select (20.0 + (width * step), 20.0 + (height * step), hidden, gauge);

    /// <summary>The states of one card have one form in every box: the same parts on the same lines, their texts alike once <paramref name="blank"/> took what is live out of them.</summary>
    public static void OneForm(Func<string, string> blank, params MeterFacts[] states)
    {
        string Form(MeterFace face) => string.Join(" | ", face.Parts.Select(p => p switch
        {
            MeterText t => $"{t.Box.Y} {string.Concat(t.Runs.Select(r => $"{r.Step}:{blank(r.Text)}"))}",
                _ => $"{p.GetType().Name} {p.Box}",
        }));

        foreach (var (width, height, hidden, gauge) in Boxes())
        {
            var forms = states.Select(s => Form(Fit(s, width, height, hidden, gauge))).Distinct().ToList();
            Assert.True(forms.Count == 1, $"{width}x{height}{(gauge ? " gauge" : string.Empty)}: {string.Join(" <> ", forms)}");
        }
    }

    /// <summary>[S-20959] In every box from 100 x 50 on, <paramref name="always"/> is said; not where the user hid the title bar, whose card is its graph alone.</summary>
    public static void Keeps(MeterFacts facts, params (string Thing, string[] Ways)[] always)
    {
        foreach (var (width, height, hidden, gauge) in Boxes().Where(b => b is { Width: >= 100, Height: >= 50 } && (facts.Bare || !b.Hidden)))
        {
            var said = string.Join(" | ", Told(facts, width, height, hidden, gauge));
            Assert.All(always, a => Assert.True(a.Ways.Any(way => said.Contains(way, StringComparison.Ordinal)), $"{width}x{height}{(gauge ? " gauge" : string.Empty)} without {a.Thing}: {said}"));
        }
    }
}
