using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;
using static Themia.Core.Tests.MessageBaseTests;

namespace Themia.Core.Tests;

/// <summary>[S-22522] [S-22526] [S-22528] The message base over the boxes of a card, each laid once: a larger one never says less, loses its button nor sets its words smaller.</summary>
public sealed class MessageBoxTests
{
    /// <summary>
    /// What a message drawn so says: every wording from the drawn one down, since a longer one says the shorter. Without the button it has, its
    /// longer wordings and its name are left out: they give way to it ([S-22526]).
    /// </summary>
    private static IEnumerable<string> Facts(MessageLay lay, MessageMeasure m) => All(lay, m).Where(f => !Yields(lay, m) || !(f == "the name" || Longer(f)));

    private static bool Yields(MessageLay lay, MessageMeasure m) => m.Labels is { Count: > 0 } && lay.Action.Width <= 0;

    private static bool Longer(string fact) => fact.StartsWith("wording", StringComparison.Ordinal);

    private static IEnumerable<string> All(MessageLay lay, MessageMeasure m)
    {
        if (Drawn(lay).Any())
        {
            yield return "that something is the matter";
        }

        if (lay.Sentence.Width > 0 && lay.Wording >= 0)
        {
            for (var n = lay.Wording; n < m.Wordings.Count; n++)
            {
                yield return $"wording {n}";
            }

            if (lay.Glyph.Width > 0)
            {
                yield return "the picture";
            }

            if (lay.Name.Width > 0)
            {
                yield return "the name";
            }

            // The type's step is one too: no larger card sets its words smaller.
            foreach (var step in new[] { 9, 12, 14 }.Where(s => (lay.Caption ? 12 : 14) * lay.Scale >= s - 0.001))
            {
                yield return $"words of {step}";
            }
        }

        if (lay.Detail.Width > 0)
        {
            yield return "the detail";
        }

        if (lay.Action.Width > 0)
        {
            yield return "the action";
            for (var n = lay.Label; n >= 0 && n < m.Labels!.Count; n++)
            {
                yield return $"label {n}";
            }
        }
    }

    [Fact]
    public void S22522_a_larger_card_never_says_less()
    {
        foreach (var (state, m) in Every)
        {
            BoxWalk.Contain(state, (w, h) => Facts(MessageLayout.Lay(w, h, m), m));
        }
    }

    /// <summary>The message laid once in every box of these sides, each beside the next wider and the next higher one.</summary>
    private static IEnumerable<(string At, MessageLay Lay, MessageLay Next)> Grown(int[] widths, int[] heights, MessageMeasure m)
    {
        var laid = widths.Select(w => heights.Select(h => MessageLayout.Lay(w, h, m)).ToArray()).ToArray();
        return from x in Enumerable.Range(0, widths.Length)
               from y in Enumerable.Range(0, heights.Length)
               from next in new[] { (X: x + 1, Y: y), (X: x, Y: y + 1) }
               where next.X < widths.Length && next.Y < heights.Length
               select ($"{widths[x]}x{heights[y]}", laid[x][y], laid[next.X][next.Y]);
    }

    /// <summary>
    /// Every half cell from 20 to <paramref name="fine"/>, where the forms change, then every cell to <paramref name="most"/>: skips the half cells of
    /// large boxes, whose neighbours are still held against each other.
    /// </summary>
    private static int[] Half(int fine, int most) => [.. Enumerable.Range(4, (fine / 5) - 3).Select(i => i * 5), .. Enumerable.Range((fine / 10) + 1, (most - fine) / 10).Select(i => i * 10)];

    [Fact]
    public void S22526_without_its_button_a_larger_card_never_says_less_either()
    {
        foreach (var (state, m) in Every.Where(e => e.Value.Labels is { Count: > 0 }))
        {
            foreach (var (at, lay, next) in Grown(BoxSides.Of(state), BoxSides.Of(state), m).Where(b => Yields(b.Lay, m) && Yields(b.Next, m)))
            {
                Check.True(!All(lay, m).Except(All(next, m)).Any(), $"{state} {at}: {lay} then {next}");
            }
        }
    }

    /// <summary>
    /// A box that shows the button never loses it in a larger one. "Start a list" stood in 110x100 and in no 160x100 nor 200x50. Only where the
    /// title bar comes between the two, which is the box's alone ([S-22528]), may what is left be too low for it: under 120 high, never above.
    /// </summary>
    [Fact]
    public void S22526_a_box_that_shows_the_button_never_loses_it_in_a_larger_one()
    {
        var list = Said(["Pick or start a list kept on this PC", "No list"], action: true) with { Labels = [new(92, 76)], Pictured = false };
        MessageMeasure[] kinds = [list, list with { ActionGlyph = false }, .. Every.Values.Where(m => m.Labels is { Count: > 0 })];
        var (widths, heights) = (Half(300, 410), Half(150, 310));
        var lost = new List<string>();
        foreach (var m in kinds)
        {
            // Under a bar the body is one a lower card without it has: each is laid once.
            var laid = new Dictionary<(double Width, double Body), bool>();
            bool Acts(double w, double body) => laid.TryGetValue((w, body), out var acts) ? acts : laid[(w, body)] = MessageLayout.Lay(w, body, m).Action.Width > 0;
            foreach (var item in new[] { HeadItem.Row(60, FamilyShape.Row1, lead: true), new HeadItem(60, 40, Own: true) })
            {
                var boxes = widths.Select(w => heights.Select(h => HeadForms.Fit(w, h, HeadLayout.NaturalBand, 90, item) == HeadForm.Bar).Select((bar, y) => (Bar: bar, Acts: Acts(w, bar ? heights[y] - HeadLayout.NaturalBand : heights[y]))).ToArray()).ToArray();
                for (var x = 0; x < widths.Length - 1; x++)
                {
                    for (var y = 0; y < heights.Length - 1; y++)
                    {
                        if (boxes[x][y].Acts && new[] { (X: x + 1, Y: y), (X: x, Y: y + 1) }.Any(n => !boxes[n.X][n.Y].Acts && (boxes[n.X][n.Y].Bar == boxes[x][y].Bar || heights[n.Y] >= 120)))
                        {
                            lost.Add($"{m.Wordings[^1].Caption.Width}/{m.Labels![^1].Small}/{m.ActionGlyph} {widths[x]}x{heights[y]} {item}");
                        }
                    }
                }
            }
        }

        Check.True(lost.Count == 0, $"{lost.Count}: {string.Join(", ", lost.Take(40))}");

        foreach (var (w, h) in new[] { (110, 100), (160, 100), (200, 50) })
        {
            Check.True(MessageLayout.Lay(w, h == 50 ? h : h - HeadLayout.NaturalBand, list).Action.Width > 0, $"{w}x{h}");
        }
    }

    /// <summary>A deleted note was at 14 in 180x60 and at 12 in 200x60: the same words never stand smaller in a larger box.</summary>
    [Fact]
    public void S22522_the_same_words_never_fall_a_step_in_a_larger_box()
    {
        static double Size(MessageLay lay) => (lay.Caption ? 12 : 14) * lay.Scale;
        var note = Said(["This note was deleted", "Deleted"], action: true) with { Labels = [new(114, 96)], Pictured = false };
        foreach (var (state, m) in Every.Append(new("deleted note", note)).Append(new("deleted note, no glyph", note with { ActionGlyph = false })))
        {
            foreach (var (at, lay, next) in Grown(Half(300, 510), Half(150, 270), m))
            {
                Check.True(next.Wording != lay.Wording || Size(next) >= Size(lay) - 0.001, $"{state} {at}: {lay} then {next}");
            }
        }
    }

    /// <summary>The bar stands by the box, whatever the body says: under it the message takes the wording that fits there.</summary>
    [Fact]
    public void S22528_under_a_title_bar_the_message_says_what_the_body_holds()
    {
        var band = HeadLayout.NaturalBand;
        foreach (var item in new[] { HeadItem.Row(60, FamilyShape.Row1, lead: true), new HeadItem(60, 40, Own: true) })
        {
            HeadForm Form(double w, double h) => HeadForms.Fit(w, h, band, 90, item);
            MessageLay At(double w, double h, MessageMeasure m) => MessageLayout.Lay(w, Form(w, h) == HeadForm.Bar ? h - band : h, m);
            foreach (var (state, m) in Every)
            {
                // Two cards alike in their bar: the larger says all the smaller does. Every cell to 300, every fourth above (BoxSides).
                var sides = BoxSides.Of(state);
                var boxes = sides.Select(w => sides.Select(h => (Bar: Form(w, h) == HeadForm.Bar, Facts: Facts(At(w, h, m), m).ToHashSet())).ToArray()).ToArray();
                Assert.Equal(2, boxes.SelectMany(b => b).Select(b => b.Bar).Distinct().Count());
                for (var x = 0; x < sides.Length; x++)
                {
                    for (var y = 0; y < sides.Length; y++)
                    {
                        var (bar, facts) = boxes[x][y];
                        Check.True(facts.Count > 0, $"{state} {sides[x]}x{sides[y]} is empty");
                        foreach (var next in new[] { (X: x + 1, Y: y), (X: x, Y: y + 1) }.Where(n => n.X < sides.Length && n.Y < sides.Length && boxes[n.X][n.Y].Bar == bar))
                        {
                            Check.True(facts.IsSubsetOf(boxes[next.X][next.Y].Facts), $"{state}: {sides[x]}x{sides[y]} says more than {sides[next.X]}x{sides[next.Y]}");
                        }
                    }
                }
            }
        }

        var under = MessageLayout.Lay(200, 100 - band, Failed);
        Assert.Equal((HeadForm.Bar, 0, true), (HeadForms.Fit(200, 100, band, 90, new HeadItem(60, 40, Own: true)), under.Wording, under.Action.Width > 0));
    }
}
