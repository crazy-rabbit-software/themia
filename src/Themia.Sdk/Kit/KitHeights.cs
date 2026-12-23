using Themia.Core.Widgets;

namespace Themia.Sdk.Kit;

/// <summary>
/// [S-21609] Where the lines of a kit list stand: its rows at the plan's one height and its groups' headings at theirs (30 in every item
/// size, <see cref="KitPlan.HeadingHeight"/>), touching, every edge on a whole device pixel. Pure.
/// </summary>
public sealed class KitHeights
{
    private readonly double[] _starts;

    /// <param name="headings">Per line, whether it is a heading.</param>
    public KitHeights(KitPlan plan, IReadOnlyList<bool> headings)
    {
        ArgumentNullException.ThrowIfNull(headings);
        _starts = new double[headings.Count + 1];
        var over = 0;
        for (var line = 1; line <= headings.Count; line++)
        {
            over += headings[line - 1] ? 1 : 0;
            var at = ((line - over) * plan.RowHeight) + (over * plan.HeadingHeight);
            _starts[line] = plan.Reach.Pitch > 0 ? ItemSize.OnPixels(at, plan.Reach.Scale) : at;
        }
    }

    /// <summary>The lines' length together.</summary>
    public double Total => _starts[^1];

    /// <summary>Where line <paramref name="line"/> starts; past the last, where that ends.</summary>
    public double Start(int line) => _starts[Math.Clamp(line, 0, _starts.Length - 1)];

    /// <summary>Line <paramref name="line"/>'s height.</summary>
    public double Height(int line) => Start(line + 1) - Start(line);
}
