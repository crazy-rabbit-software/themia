using System.Text.Json.Serialization;
using Themia.Core.Habits;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Widget.HabitHistory;

/// <summary>
/// [S-19220] Which habit list a habit history shows, in which cadence, and as one grid or a grid per habit. The habits
/// themselves are the device-wide pool's (<c>habits.json</c>), the habit tracker's too: this config only points into it.
/// </summary>
public sealed class HabitHistoryConfig : WidgetConfig
{
    /// <summary>
    /// [S-1420] The list in the pool, or empty for "not chosen yet": the widget then takes the device's first list,
    /// creating one only if there is none. A list that was deleted is not replaced.
    /// </summary>
    public string ListId { get; set; } = string.Empty;

    /// <summary>[S-1422] The periods a cell stands for. Per widget, as the tracker's: the log keeps every cadence's keys.</summary>
    public HabitPeriod Period { get; set; } = HabitPeriod.Daily;

    /// <summary>[S-1422] The custom window, in minutes (1–1440). Read through <see cref="Cadence"/>, which clamps.</summary>
    public int CustomMinutes { get; set; } = HabitCadence.DefaultCustomMinutes;

    /// <summary>[S-19222] A grid per habit (its name over it) rather than one for the list: off by default.</summary>
    public bool PerHabit { get; set; }

    /// <summary>[S-19222] The habits' grids a new card shows with a grid per habit, 1..12 (a new one 4). The height follows.</summary>
    public int Rows { get; set; } = HabitHeatmap.DefaultRows;

    [JsonIgnore]
    public HabitCadence Cadence => new(Enum.IsDefined(Period) ? Period : HabitPeriod.Daily, CustomMinutes);

    /// <summary>[S-1422] 15 s for the short cadences, a minute otherwise: only so the current period's cell moves on by itself.</summary>
    [JsonIgnore]
    public TimeSpan TickInterval => HabitPeriods.TickInterval(Cadence.Period);

    public override WidgetConfig Clone() => new HabitHistoryConfig
    {
        ListId = ListId,
        Period = Period,
        CustomMinutes = CustomMinutes,
        PerHabit = PerHabit,
        Rows = Rows,
    };

    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        if (!Enum.IsDefined(Period))
        {
            repairs.Add($"habit history period {(int)Period} is unknown; reset to daily");
            Period = HabitPeriod.Daily;
        }

        if (CustomMinutes != Cadence.Minutes)
        {
            repairs.Add($"habit history interval {CustomMinutes} min is out of range; clamped to {Cadence.Minutes}");
            CustomMinutes = Cadence.Minutes;
        }

        if (Rows != HabitHeatmap.ClampRows(Rows))
        {
            repairs.Add($"habit history rows {Rows} are out of range; clamped to {HabitHeatmap.ClampRows(Rows)}");
            Rows = HabitHeatmap.ClampRows(Rows);
        }

        return repairs;
    }
}
