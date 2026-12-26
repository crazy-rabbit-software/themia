using System.Text.Json.Serialization;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Widget.HabitHistory;

/// <summary>[S-21170] How the history shows its habits. Stored by name.</summary>
[JsonConverter(typeof(StyleJsonConverter<HabitHistoryStyle>))]
public enum HabitHistoryStyle
{
    /// <summary>The weeks as columns of squares, a day the shade of the share done.</summary>
    Squares = 0,

    /// <summary>A row for each habit, its last days as cells.</summary>
    Rows = 1,

    /// <summary>The weeks as dots, the larger the more was done.</summary>
    Dots = 2,

    /// <summary>A column a day, a block for each habit done.</summary>
    Blocks = 3,
}

/// <summary>
/// [S-19220] Which habit list a habit history shows, in which cadence, and in which style. The habits
/// themselves are the device-wide pool's (<c>habits.json</c>), the habit tracker's too: this config only points into it.
/// </summary>
public sealed class HabitHistoryConfig : WidgetConfig, IStyled, IHeaded, IShowsFormats
{
    /// <summary>[S-24370] What a mark says of its period, where periods are shorter than a day; the weeks of days it draws as columns.</summary>
    WidgetFormats IShowsFormats.Formats => Period switch
    {
        HabitPeriod.Hourly or HabitPeriod.Custom => WidgetFormats.Clock,
        HabitPeriod.Daily when Style is HabitHistoryStyle.Squares or HabitHistoryStyle.Dots => WidgetFormats.WeekStart,
        _ => WidgetFormats.None,
    };

    private static readonly IReadOnlyList<StyleOption> HistoryStyles =
    [
        StyleOption.Of(HabitHistoryStyle.Squares, HabitHistoryStr.HabitHistory_StyleSquares.Local(), 0xE80A),
        StyleOption.Of(HabitHistoryStyle.Rows, HabitHistoryStr.HabitHistory_StyleRows.Local(), 0xE8FD),
        StyleOption.Of(HabitHistoryStyle.Dots, HabitHistoryStr.HabitHistory_StyleDots.Local(), 0xF0E2),
        StyleOption.Of(HabitHistoryStyle.Blocks, HabitHistoryStr.HabitHistory_StyleBlocks.Local(), 0xE9D2),
    ];

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>
    /// [S-1420] The list in the pool, or empty for "not chosen yet": the widget then takes the device's first list,
    /// creating one only if there is none. A list that was deleted is not replaced.
    /// </summary>
    public string ListId { get; set; } = string.Empty;

    /// <summary>[S-1422] The periods a square stands for. Per widget, as the tracker's: the log keeps every cadence's keys.</summary>
    public HabitPeriod Period { get; set; } = HabitPeriod.Daily;

    /// <summary>[S-1422] The custom window, in minutes (1–1440). Read through <see cref="Cadence"/>, which clamps.</summary>
    public int CustomMinutes { get; set; } = HabitCadence.DefaultCustomMinutes;

    /// <summary>[S-21170] How the days are drawn.</summary>
    public HabitHistoryStyle Style { get; set; }

    IReadOnlyList<StyleOption> IStyled.Styles => HistoryStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (HabitHistoryStyle)value;
    }

    [JsonIgnore]
    public HabitCadence Cadence => new(Enum.IsDefined(Period) ? Period : HabitPeriod.Daily, CustomMinutes);

    /// <summary>[S-1422] 15 s for the short cadences, a minute otherwise: only so the current period's square moves on by itself.</summary>
    [JsonIgnore]
    public TimeSpan TickInterval => HabitPeriods.TickInterval(Cadence.Period);

    public override WidgetConfig Clone() => new HabitHistoryConfig
    {
        ListId = ListId,
        Period = Period,
        CustomMinutes = CustomMinutes,
        Style = Style,
        Head = Head.Clone(),
    };

    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        repairs.AddRange(Themia.Sdk.Bases.Head.RollUps.Repair(this, "habit history"));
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

        return repairs;
    }
}
