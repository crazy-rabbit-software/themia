using Xunit;

namespace Themia.Core.Tests;

/// <summary>What a card says over every box from 20 x 20 to 800 x 800, in steps of 10 both ways.</summary>
internal static class BoxWalk
{
    private const int Least = 2, Most = 80, Step = 10;

    /// <summary>
    /// A card that contains another says all of it: <paramref name="says"/> names what a card of a width and a height says, a fact by the same name
    /// however it is worded ("the level" for "62%" and "62"). Fails with the first box that loses each fact.
    /// </summary>
    public static void Contain(string state, Func<double, double, IEnumerable<string>> says)
    {
        var said = new Dictionary<(int W, int H), HashSet<string>>();
        for (var w = Least; w <= Most; w++)
        {
            for (var h = Least; h <= Most; h++)
            {
                said[(w, h)] = [.. says(w * Step, h * Step)];
            }
        }

        var lost = said
            .SelectMany(at => new[] { (W: at.Key.W + 1, at.Key.H), (at.Key.W, H: at.Key.H + 1) }
                .Where(said.ContainsKey)
                .SelectMany(next => at.Value.Except(said[next])
                    .Select(fact => (Fact: fact, Says: $"{fact}: {at.Key.W * Step}x{at.Key.H * Step} says it, {next.W * Step}x{next.H * Step} does not"))))
            .GroupBy(l => l.Fact)
            .Select(g => $"{g.First().Says} ({g.Count()} such)")
            .ToList();
        Assert.True(lost.Count == 0, $"{state}: {string.Join("; ", lost)}");
    }
}
