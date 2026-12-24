using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Tests;

/// <summary>[S-21661] What every card's face keeps in every box: whole DIPs, inside the card, nothing over another, every text on a step of the family's.</summary>
internal static class CardBoxes
{
    private static readonly TypeStep[] Steps = [FamilyType.Caption, CardFace.CaptionStrong, FamilyType.Body, FamilyType.BodyStrong, FamilyType.Title, FamilyType.Big28, PressMeasures.StepOf(PressStep.Least)];

    /// <summary>A text's width without a screen: a little over half its size a letter.</summary>
    public static double Wide(string text, TypeStep step) => text.Length * step.FontSize * (step.SemiBold ? 0.56 : 0.52);

    /// <summary>The sides walked: every step of the grid, and one off it.</summary>
    public static IEnumerable<double> Sides => Enumerable.Range(2, 79).Select(n => n * 10d).Append(33).Append(127).Order();

    /// <summary>What is wrong is written only where it is: a walk asks this hundreds of thousands of times.</summary>
    public static void Sound(IReadOnlyList<CardPart> parts, double width, double height, string at)
    {
        Hold(parts.Count > 0, () => "empty");
        foreach (var part in parts)
        {
            var b = part.Box;
            Hold(Whole(b.X) && Whole(b.Y) && Whole(b.Width) && Whole(b.Height), () => $"{part} is not on whole DIPs");
            Hold(b.X >= 0 && b.Y >= 0 && b.X + b.Width <= width && b.Y + b.Height <= height && b.Width > 0 && b.Height > 0, () => $"{part} leaves the card");
            switch (part)
            {
                case CardText text:
                    Hold(text.Runs.All(r => Steps.Contains(r.Step)), () => $"{part} is on no step");
                    break;
                case CardGlyph glyph:
                    Hold(glyph.Box is { Width: 16, Height: 16 } or { Width: ScaleFloor.Glyph, Height: ScaleFloor.Glyph }, () => $"{part} is no mark of 16, nor of the least 12");
                    break;
            }
        }

        for (var i = 0; i < parts.Count; i++)
        {
            for (var j = i + 1; j < parts.Count; j++)
            {
                var (a, b) = (parts[i].Box, parts[j].Box);
                if ((parts[i] is CardPlate && parts[j] is CardText && Holds(a, b)) || (parts[j] is CardPlate && parts[i] is CardText && Holds(b, a)))
                {
                    continue;
                }

                if (a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height)
                {
                    Assert.Fail($"{at}: {parts[i]} over {parts[j]}");
                }
            }
        }

        // A plate lies under the text that stands whole on it, and under nothing else.
        static bool Holds(GraphBox plate, GraphBox text)
            => text.X >= plate.X && text.Y >= plate.Y && text.X + text.Width <= plate.X + plate.Width && text.Y + text.Height <= plate.Y + plate.Height;

        static bool Whole(double value) => value == Math.Floor(value);

        void Hold(bool right, Func<string> wrong)
        {
            if (!right)
            {
                Assert.Fail($"{at}: {wrong()}");
            }
        }
    }

    /// <summary>What a box says, each thing with how large; a larger box says each at least as large.</summary>
    public static void Grows(Func<double, double, IReadOnlyDictionary<string, double>> says, string name)
    {
        var sides = Sides.ToList();
        var lost = new List<string>();
        for (var x = 0; x < sides.Count; x++)
        {
            for (var y = 0; y < sides.Count; y++)
            {
                var small = says(sides[x], sides[y]);
                if (x + 1 < sides.Count)
                {
                    Compare(small, sides[x + 1], sides[y], sides[x], sides[y]);
                }

                if (y + 1 < sides.Count)
                {
                    Compare(small, sides[x], sides[y + 1], sides[x], sides[y]);
                }
            }
        }

        Assert.True(lost.Count == 0, $"{name}: {lost.Count} lost: " + string.Join("; ", lost.Take(40)));

        void Compare(IReadOnlyDictionary<string, double> small, double w, double h, double fromW, double fromH)
        {
            var large = says(w, h);
            lost.AddRange(small.Where(s => !large.TryGetValue(s.Key, out var size) || size < s.Value).Select(s => $"{fromW}x{fromH} to {w}x{h}: {s.Key} {s.Value} to {(large.TryGetValue(s.Key, out var size) ? size : 0)}"));
        }
    }
}
