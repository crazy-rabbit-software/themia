using System.Diagnostics;

namespace Themia.App.Shell;

/// <summary>
/// [S-23500] Debug only: where the time of a view switch goes, summed by stage and by kind of widget over a run of
/// <c>--check switch --times</c>. As <see cref="DragProfile"/>: every member is <see cref="ConditionalAttribute"/> on DEBUG, so a
/// Release build has no call to it, and off it is one branch.
/// </summary>
internal static class SwitchProfile
{
#if DEBUG
    private static readonly Dictionary<string, (double Ms, int Count)> Sums = new(StringComparer.Ordinal);
    private static long _mark;

    /// <summary>Whether the stages are being timed.</summary>
    public static bool On { get; set; }

    /// <summary>What each stage took since the last <see cref="Reset"/>, the longest first.</summary>
    public static IReadOnlyList<(string Stage, double Ms, int Count)> Stages
        => [.. Sums.Select(s => (s.Key, s.Value.Ms, s.Value.Count)).OrderByDescending(s => s.Ms)];

    /// <summary>Every stage back to nothing.</summary>
    public static void Reset() => Sums.Clear();
#endif

    /// <summary>The next <see cref="Lap"/> counts from here.</summary>
    [Conditional("DEBUG")]
    public static void Start()
    {
#if DEBUG
        if (On)
        {
            _mark = Stopwatch.GetTimestamp();
        }
#endif
    }

    /// <summary>The time since the last <see cref="Start"/> or <see cref="Lap"/> was spent in <paramref name="stage"/>.</summary>
    [Conditional("DEBUG")]
    public static void Lap(string stage)
    {
#if DEBUG
        if (On)
        {
            var now = Stopwatch.GetTimestamp();
            var (ms, count) = Sums.GetValueOrDefault(stage);
            Sums[stage] = (ms + ((now - _mark) * 1000.0 / Stopwatch.Frequency), count + 1);
            _mark = now;
        }
#endif
    }
}
