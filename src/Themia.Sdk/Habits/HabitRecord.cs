using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Core.Habits;

/// <summary>
/// [S-21930] A habit list's log read once for everything the habit widgets say about it: which habit was done how many periods ago,
/// since when anything was logged, each habit's run and best run, and the shares over a window. A period is named by how long ago
/// it was, 0 the current one. Periods before the first tick are no data: a window reaches no further back than that. Pure.
/// </summary>
public sealed class HabitRecord
{
    /// <summary>[S-21930] The window every share is over, in periods.</summary>
    public const int Window = 30;

    /// <summary>[S-21930] The most weeks a history shows, a year of days and the week it ends in.</summary>
    public const int MostWeeks = 53;

    /// <summary>The most periods read back.</summary>
    public const int MostPeriods = MostWeeks * 7;

    private readonly bool[][] _done;

    private HabitRecord(IReadOnlyList<Habit> habits, IReadOnlyList<HabitBucket> periods, bool[][] done, int since, IReadOnlyList<int> runs, IReadOnlyList<int> bests)
        => (Habits, Periods, _done, Since, Runs, Bests) = (habits, periods, done, since, runs, bests);

    /// <summary>The habits, in the list's order.</summary>
    public IReadOnlyList<Habit> Habits { get; }

    /// <summary>The periods, by how long ago each was: the current one first.</summary>
    public IReadOnlyList<HabitBucket> Periods { get; }

    /// <summary>[S-21930] How many periods there are since the first tick of any habit, that one and the current one counted; 0 with none, at most <see cref="Periods"/>' count.</summary>
    public int Since { get; }

    /// <summary>[S-1423] Each habit's current run.</summary>
    public IReadOnlyList<int> Runs { get; }

    /// <summary>[S-1424] Each habit's best run.</summary>
    public IReadOnlyList<int> Bests { get; }

    /// <summary>Read <paramref name="habits"/> back from <paramref name="current"/>, <paramref name="periods"/> of them.</summary>
    public static HabitRecord Of(IReadOnlyList<Habit> habits, HabitBucket current, HabitCadence cadence, TimeZoneInfo zone, int periods = MostPeriods)
    {
        ArgumentNullException.ThrowIfNull(habits);
        ArgumentNullException.ThrowIfNull(zone);

        var back = new HabitBucket[Math.Max(1, periods)];
        back[0] = current;
        for (var i = 1; i < back.Length; i++)
        {
            back[i] = HabitPeriods.Previous(back[i - 1], cadence, zone);
        }

        var logs = habits.Select(h => HabitRules.Log(h.Log)).ToList();
        var first = logs.SelectMany(log => log)
            .Select(key => HabitPeriods.TryParse(key, cadence, zone, out var bucket) ? bucket.Start : DateTimeOffset.MaxValue)
            .DefaultIfEmpty(DateTimeOffset.MaxValue)
            .Min();
        return new HabitRecord(
            habits,
            back,
            [.. logs.Select(log => back.Select(b => log.Contains(b.Key)).ToArray())],
            back.TakeWhile(b => b.Start >= first).Count(),
            [.. logs.Select(log => HabitRules.Streak(log, current, cadence, zone))],
            [.. logs.Select(log => HabitRules.BestStreak(log, current, cadence, zone))]);
    }

    /// <summary>Whether habit <paramref name="habit"/> was done <paramref name="ago"/> periods ago.</summary>
    public bool Done(int habit, int ago) => ago >= 0 && ago < Periods.Count && _done[habit][ago];

    /// <summary>How many habits were done <paramref name="ago"/> periods ago.</summary>
    public int DoneAt(int ago) => Enumerable.Range(0, Habits.Count).Count(h => Done(h, ago));

    /// <summary>[S-21930] The periods a window of <paramref name="window"/> has data for: all of it, or those since the first tick; the current one at least.</summary>
    public int Held(int window) => Math.Clamp(Since, 1, Math.Max(1, window));

    /// <summary>[S-21930] The share of every habit in <paramref name="window"/> periods that was done, in whole per cent.</summary>
    public int Percent(int window = Window) => Share(Held(window));

    private int Share(int count)
        => Whole(Enumerable.Range(0, count).Sum(DoneAt), count * Habits.Count);

    private static int Whole(int done, int of) => of <= 0 ? 0 : (int)Math.Round(100.0 * done / of, MidpointRounding.AwayFromZero);
}

/// <summary>[S-21930] The words the habit widgets share for a count and a share. Pure.</summary>
public static class HabitWords
{
    /// <summary>"3/5".</summary>
    public static string Count(Locale locale, int done, int count) => $"{LocaleFormat.Integer(locale, done)}/{LocaleFormat.Integer(locale, count)}";
}
