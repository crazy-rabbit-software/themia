namespace Themia.Core.Widgets;

/// <summary>
/// [S-20932] The width of cells beside each other whose texts are not alike (a strip's events, its habits): none is cut while
/// another has room to spare. Pure.
/// </summary>
public static class ColumnShares
{
    /// <summary>
    /// <paramref name="room"/> shared among columns wanting <paramref name="wants"/>: each its own and an even part of what is left
    /// over, or, where they want more, the widest ones as much less as it takes.
    /// </summary>
    public static IReadOnlyList<double> Of(IReadOnlyList<double> wants, double room)
    {
        ArgumentNullException.ThrowIfNull(wants);
        var spare = room - wants.Sum();
        if (spare >= 0)
        {
            return [.. wants.Select(w => w + (spare / wants.Count))];
        }

        var most = 0.0;
        var left = room;
        var rest = wants.Count;
        foreach (var want in wants.Order())
        {
            most = left / rest;
            if (want > most)
            {
                break;
            }

            left -= want;
            rest--;
        }

        return [.. wants.Select(w => Math.Min(w, most))];
    }
}
