namespace Themia.Core.Widgets;

/// <summary>[S-21551] One lap.</summary>
/// <param name="Number">Its number, from 1.</param>
/// <param name="Length">How long it was; the running lap's, so far.</param>
/// <param name="Running">The lap under way.</param>
/// <param name="Share">Its length against the longest lap's, 0..1: its column.</param>
public readonly record struct StopwatchLap(int Number, TimeSpan Length, bool Running, double Share);

/// <summary>[S-21551] What a stopwatch's laps say: their lengths, each against the longest.</summary>
public static class StopwatchLaps
{
    /// <summary>[S-21554] The most laps the chart shows, the last ones.</summary>
    public const int MostShown = 12;

    /// <summary>[S-21551] Every lap at <paramref name="now"/>, newest first, the lap under way on top; none before the first lap is taken.</summary>
    public static IReadOnlyList<StopwatchLap> Of(StopwatchState state, TimeSpan now)
    {
        var splits = state.Splits;
        if (splits.Length == 0)
        {
            return [];
        }

        var lengths = splits.Select((total, i) => total - (i > 0 ? splits[i - 1] : TimeSpan.Zero)).ToList();
        lengths.Add(state.CurrentLap(now));
        var longest = lengths.Max();
        return [.. lengths.Select((length, i) => new StopwatchLap(i + 1, length, Running: i == splits.Length, longest > TimeSpan.Zero ? length / longest : 0)).Reverse()];
    }
}
