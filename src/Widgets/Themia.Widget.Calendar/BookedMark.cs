namespace Themia.Widget.Calendar;

/// <summary>[S-21823] A length shared among calendars by their booked time: whole DIPs, 1 between two, none under 1, together no longer than the whole; each with its
/// calendar's place among them, as one may leave where not all have room. Pure.</summary>
public static class BookedMark
{
    public static IReadOnlyList<(int Index, double From, double Length)> Split(double length, IReadOnlyList<TimeSpan> times)
    {
        ArgumentNullException.ThrowIfNull(times);
        var total = times.Sum(t => t.TotalMinutes);
        var parts = new List<(int Index, double From, double Length)>();
        if (total <= 0 || length <= 0)
        {
            return parts;
        }

        var whole = Math.Round(length);
        var until = 0.0;
        for (var i = 0; i < times.Count; i++)
        {
            until += times[i].TotalMinutes;
            var from = parts.Count == 0 ? 0 : parts[^1].From + parts[^1].Length + 1;
            var after = times.Count - 1 - i;

            // Each calendar still to come keeps its 1 and the 1 before it.
            var end = i == times.Count - 1 ? whole : Math.Min(Math.Max(Math.Round(whole * until / total), from + 1), whole - (2 * after));
            if (end > from)
            {
                parts.Add((i, from, end - from));
            }
        }

        return parts;
    }
}
