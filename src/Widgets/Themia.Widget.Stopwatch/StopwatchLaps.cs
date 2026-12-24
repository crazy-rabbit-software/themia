using System.Collections.Immutable;

namespace Themia.Core.Widgets;

/// <summary>[S-21552] What a finished lap is among the others.</summary>
public enum LapMark
{
    None = 0,
    Fastest = 1,
    Slowest = 2,
}

/// <summary>[S-21551] One lap as the table and the strip show it.</summary>
/// <param name="Number">Its number, from 1.</param>
/// <param name="Length">How long it was; the running lap's, so far.</param>
/// <param name="Total">Where it ended from the start; the running lap's is the time counted.</param>
/// <param name="Running">The lap under way.</param>
/// <param name="Mark">Fastest or slowest of the finished laps.</param>
/// <param name="Share">Its length against the longest lap's, 0..1: its bar.</param>
public readonly record struct StopwatchLap(int Number, TimeSpan Length, TimeSpan Total, bool Running, LapMark Mark, double Share);

/// <summary>[S-21554] One lap of the strip: its share of the laps drawn, its number where there is room for it.</summary>
public readonly record struct LapSegment(double Share, int Number, bool Numbered, bool Running);

/// <summary>[S-21551]..[S-21554] What a stopwatch's laps say: their lengths and running totals, the fastest and the slowest, the average, the strip.</summary>
public static class StopwatchLaps
{
    /// <summary>[S-21552] The fewest finished laps of which one is called the fastest: of two, both would be marked.</summary>
    public const int LeastMarked = 3;

    /// <summary>[S-21554] The most laps the strip shows, the last ones.</summary>
    public const int MostSegments = 12;

    /// <summary>[S-21554] The least room a lap's number is given, laps counted alike: with less a lap, every second or third one has its number.</summary>
    public const double LeastNumbered = 20;

    private static readonly TimeSpan Tenth = TimeSpan.FromMilliseconds(100);

    /// <summary>[S-21551] Every lap at <paramref name="now"/>, newest first, the lap under way on top; none before the first lap is taken.</summary>
    public static IReadOnlyList<StopwatchLap> Of(StopwatchState state, TimeSpan now)
    {
        var splits = state.Splits;
        if (splits.Length == 0)
        {
            return [];
        }

        var lengths = Lengths(splits);
        var current = state.CurrentLap(now);
        var longest = lengths.Append(current).Max();
        var (fastest, slowest) = Marks(lengths);
        var laps = new List<StopwatchLap>(splits.Length + 1)
        {
            new(splits.Length + 1, current, state.Elapsed(now), Running: true, LapMark.None, Share(current, longest)),
        };
        for (var i = lengths.Length - 1; i >= 0; i--)
        {
            var mark = i == fastest ? LapMark.Fastest : i == slowest ? LapMark.Slowest : LapMark.None;
            laps.Add(new StopwatchLap(i + 1, lengths[i], splits[i], Running: false, mark, Share(lengths[i], longest)));
        }

        return laps;
    }

    /// <summary>[S-21553] The average of the finished laps; null before the first.</summary>
    public static TimeSpan? Average(StopwatchState state)
        => state.Splits is { Length: > 0 } splits ? splits[^1] / splits.Length : null;

    /// <summary>
    /// [S-21554] The strip of a bar <paramref name="width"/> wide with <paramref name="gap"/> between two segments: the last
    /// <see cref="MostSegments"/> laps, oldest first, each as long as the lap. Which laps have their number follows how many there are, never how long
    /// one was: even steps back from the lap under way, so no number is missing in between.
    /// </summary>
    public static IReadOnlyList<LapSegment> Segments(StopwatchState state, TimeSpan now, double width, double gap)
    {
        var laps = Of(state, now).Take(MostSegments).Reverse().ToList();
        if (laps.Count == 0)
        {
            return [];
        }

        var total = laps.Sum(l => l.Length.TotalSeconds);
        var step = Math.Max(1, (int)Math.Ceiling(LeastNumbered * laps.Count / Math.Max(1, width + gap)));
        return
        [
            .. laps.Select((lap, i) => new LapSegment(
                total > 0 ? lap.Length.TotalSeconds / total : 1.0 / laps.Count, lap.Number, (laps.Count - 1 - i) % step == 0, lap.Running)),
        ];
    }

    private static TimeSpan[] Lengths(ImmutableArray<TimeSpan> splits)
        => [.. splits.Select((total, i) => total - (i > 0 ? splits[i - 1] : TimeSpan.Zero))];

    /// <summary>
    /// [S-21552] The fastest and the slowest by index, -1 where none is marked. Compared by the tenth, as they are written: of
    /// two alike the earlier one keeps the mark, and laps all alike have none.
    /// </summary>
    private static (int Fastest, int Slowest) Marks(TimeSpan[] lengths)
    {
        if (lengths.Length < LeastMarked)
        {
            return (-1, -1);
        }

        var (low, high) = (0, 0);
        for (var i = 1; i < lengths.Length; i++)
        {
            low = Tenths(lengths[i]) < Tenths(lengths[low]) ? i : low;
            high = Tenths(lengths[i]) > Tenths(lengths[high]) ? i : high;
        }

        return Tenths(lengths[low]) == Tenths(lengths[high]) ? (-1, -1) : (low, high);
    }

    private static long Tenths(TimeSpan length) => length.Ticks / Tenth.Ticks;

    private static double Share(TimeSpan length, TimeSpan longest) => longest > TimeSpan.Zero ? length / longest : 0;
}
