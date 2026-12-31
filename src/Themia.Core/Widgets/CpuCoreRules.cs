using System.Globalization;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-22610] Each logical processor's load, from <c>\Processor Information(*)\% Processor Time</c>:
/// the counter Task Manager's logical processors read, and the same measure (time not idle) as the
/// meter's total from <c>GetSystemTimes</c>, so the cores and the number agree.
/// </summary>
public static class CpuCoreRules
{
    /// <summary>
    /// The loads in processor order (group, then number), 0..1. Instances read <c>"0,7"</c>; the
    /// totals (<c>"_Total"</c>, <c>"0,_Total"</c>) and any name that is not a processor are left out,
    /// and a reading that is not a number stays none (that core is drawn unknown, never as 0 %).
    /// [S-24895] Every processor keeps the place it had: <paramref name="known"/> is those seen so far, one
    /// that comes is added to it, and one that is not in this read, or all of them where the read failed, has no number. So the graphs never change places or size.
    /// </summary>
    public static IReadOnlyList<double> Loads(IEnumerable<(string Instance, double Percent)> readings, SortedSet<(int Group, int Number)> known)
    {
        ArgumentNullException.ThrowIfNull(readings);
        ArgumentNullException.ThrowIfNull(known);
        var read = new Dictionary<(int, int), double>();
        foreach (var (instance, percent) in readings)
        {
            if (Parse(instance) is { } id && read.TryAdd(id, percent))
            {
                known.Add(id);
            }
        }

        return [.. known.Select(id => read.GetValueOrDefault(id, double.NaN) is var percent && double.IsFinite(percent) ? Math.Clamp(percent / 100, 0, 1) : double.NaN)];
    }

    /// <summary>A processor instance's group and number: <c>"1,3"</c> is (1, 3); a total or anything else is null.</summary>
    public static (int Group, int Number)? Parse(string? instance)
    {
        if (string.IsNullOrEmpty(instance))
        {
            return null;
        }

        var comma = instance.IndexOf(',', StringComparison.Ordinal);
        if (comma <= 0 || comma == instance.Length - 1)
        {
            return null;
        }

        return int.TryParse(instance.AsSpan(0, comma), NumberStyles.None, CultureInfo.InvariantCulture, out var group)
            && int.TryParse(instance.AsSpan(comma + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? (group, number)
            : null;
    }
}
