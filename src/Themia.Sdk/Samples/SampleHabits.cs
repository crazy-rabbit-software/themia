using Themia.Core.Habits;
using Themia.Core.Widgets;

namespace Themia.Sdk.Samples;

/// <summary>
/// [S-11850] The habit widgets' sample list (the tracker's rows, the history's grid): five habits with a year of uneven
/// history back from the sample moment, in the widget's own cadence. Data only; a view holds it in memory.
/// </summary>
public static class SampleHabits
{
    /// <summary>The sample list's id and name.</summary>
    public const string ListId = "preview-list";

    public const string ListName = "Daily";

    /// <summary>The five habits, each done on its own share of the last 370 periods of <paramref name="cadence"/>.</summary>
    public static Habit[] Of(HabitCadence cadence, TimeZoneInfo zone) => Of(cadence, zone, SampleDay.Now);

    /// <summary>The five habits as they stand at <paramref name="moment"/>.</summary>
    public static Habit[] Of(HabitCadence cadence, TimeZoneInfo zone, DateTimeOffset moment)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return
        [
            new("h1", "Drink water", History(cadence, zone, moment, 0, 9, 10)),
            new("h2", "Read 20 pages", History(cadence, zone, moment, 1, 6, 10)),
            new("h3", "Stretch", History(cadence, zone, moment, 2, 4, 10)),
            new("h4", "Walk 8000 steps", History(cadence, zone, moment, 3, 7, 10)),
            new("h5", "Journal", History(cadence, zone, moment, 4, 3, 10)),
        ];
    }

    /// <summary>A year of periods back from <paramref name="moment"/>, done on <paramref name="of"/> of every <paramref name="every"/>, the pattern shifted by <paramref name="seed"/>.</summary>
    public static string[] History(HabitCadence cadence, TimeZoneInfo zone, DateTimeOffset moment, int seed, int of, int every)
    {
        var keys = new List<string>();
        var cursor = HabitPeriods.At(moment, cadence, zone);

        for (var i = 0; i < 370; i++)
        {
            if ((((i * 7) + (seed * 3) + (i / 11)) % every) < of)
            {
                keys.Add(cursor.Key);
            }

            cursor = HabitPeriods.Previous(cursor, cadence, zone);
        }

        return [.. keys];
    }
}
