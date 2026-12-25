using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>What the arrangements of small cards are tested with: a measure of text, and every box.</summary>
internal static class PlacedParts
{
    /// <summary>Roughly what the type draws: enough to decide what fits, the same for every test.</summary>
    public static double Wide(string text, TypeStep step) => text.Length == 0 ? 0 : Math.Ceiling(text.Length * step.FontSize * 0.52);

    /// <summary>Every width and height from 20 to 800, a step of 10, and the edges of the forms.</summary>
    public static IEnumerable<(double Width, double Height)> Boxes()
    {
        double[] all = [.. Enumerable.Range(2, 79).Select(i => i * 10.0), 29, 59, 99, 119, 149, 159, 259, 379, 599];
        return all.SelectMany(w => all.Select(h => (w, h)));
    }
}
