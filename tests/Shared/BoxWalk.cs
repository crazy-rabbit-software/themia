using Xunit;

namespace Themia.Core.Tests;

/// <summary>What a card says over the boxes from 20 x 20 to 800 x 800: every cell of 10 to 300 both ways, every fourth above (<see cref="BoxSides"/>).</summary>
internal static class BoxWalk
{
    /// <summary>
    /// A card that contains another says all of it: <paramref name="says"/> names what a card of a width and a height says, a fact by the same name
    /// however it is worded ("the level" for "62%" and "62"). Fails with the first box that loses each fact.
    /// </summary>
    public static void Contain(string state, Func<double, double, IEnumerable<string>> says) => Contain(state, BoxSides.Of(state), says);

    /// <summary>The same over the boxes of <paramref name="sides"/>, in order: each against the next wider and the next higher one.</summary>
    public static void Contain(string state, int[] sides, Func<double, double, IEnumerable<string>> says)
    {
        var said = new HashSet<string>[sides.Length, sides.Length];
        var lost = new List<(string Fact, string Says)>();
        for (var x = 0; x < sides.Length; x++)
        {
            for (var y = 0; y < sides.Length; y++)
            {
                HashSet<string> here = [.. says(sides[x], sides[y])];
                said[x, y] = here;
                foreach (var (w, h) in new[] { (x - 1, y), (x, y - 1) }.Where(b => b is { Item1: >= 0, Item2: >= 0 }))
                {
                    lost.AddRange(said[w, h].Except(here).Select(fact => (fact, $"{fact}: {sides[w]}x{sides[h]} says it, {sides[x]}x{sides[y]} does not")));
                }
            }
        }

        Assert.True(lost.Count == 0, $"{state}: {string.Join("; ", lost.GroupBy(l => l.Fact).Select(g => $"{g.First().Says} ({g.Count()} such)"))}");
    }
}
