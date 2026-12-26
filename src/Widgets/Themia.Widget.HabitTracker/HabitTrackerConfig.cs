using System.Text.Json.Serialization;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.HabitTracker;
using Themia.Sdk.Parts;

namespace Themia.Core.Model;

/// <summary>[S-6074] The Habits rows that only some periods use.</summary>
public enum HabitsSetting
{
    /// <summary>The custom period's minutes: only under the custom period.</summary>
    Interval,
}

/// <summary>[S-22680] How the habit tracker draws its habits. Stored by name.</summary>
[JsonConverter(typeof(StyleJsonConverter<HabitTrackerStyle>))]
public enum HabitTrackerStyle
{
    /// <summary>A row a habit: its check and its name.</summary>
    List = 0,

    /// <summary>The list with each habit's last seven periods.</summary>
    Week = 1,

    /// <summary>The list with each habit's run.</summary>
    Run = 2,

    /// <summary>One large check a habit, side by side.</summary>
    Checks = 3,
}

/// <summary>
/// [S-1420] Which habit list a Habits widget shows, and how.
/// <para>
/// The habits themselves are not here. They live in the device-wide pool beside the state file
/// (<c>habits.json</c>, <see cref="Themia.Core.Habits.HabitListStore"/>), and this config only
/// points into it: two widgets can track the same list, a list outlives the widget that made it, and
/// copying a widget copies the pointer, never a second diverging copy of the history.
/// </para>
/// </summary>
public sealed class HabitTrackerConfig : WidgetConfig, IShownSettings<HabitsSetting>, IStyled, IKitRows, IHeaded, IShowsFormats
{
    /// <summary>[S-24370] What a mark says of its period, where periods are shorter than a day.</summary>
    WidgetFormats IShowsFormats.Formats => Period is HabitPeriod.Hourly or HabitPeriod.Custom ? WidgetFormats.Clock : WidgetFormats.None;

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>
    /// The list in the pool, or empty for "not chosen yet" — the widget then takes the device's
    /// first list, creating one only if there is none. A list that was deleted is not replaced:
    /// the widget asks for one rather than showing somebody else's habits.
    /// </summary>
    public string ListId { get; set; } = string.Empty;

    /// <summary>[S-6074] The rows the page offers: the custom minutes under the custom period. The value is kept for when the period comes back.</summary>
    [JsonIgnore]
    public IReadOnlyList<HabitsSetting> ShownSettings => Cadence.Period == HabitPeriod.Custom ? [HabitsSetting.Interval] : [];

    /// <summary>[S-1422] How often the boxes clear. Per widget, as in the original: the log keeps every cadence's keys.</summary>
    public HabitPeriod Period { get; set; } = HabitPeriod.Daily;

    /// <summary>[S-1422] The custom window, in minutes (1–1440). Read through <see cref="Cadence"/>, which clamps.</summary>
    public int CustomMinutes { get; set; } = HabitCadence.DefaultCustomMinutes;

    /// <summary>[S-22680] How the habits are drawn.</summary>
    public HabitTrackerStyle Style { get; set; }

    IReadOnlyList<StyleOption> IStyled.Styles => HabitStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (HabitTrackerStyle)value;
    }

    private static readonly IReadOnlyList<StyleOption> HabitStyles =
    [
        StyleOption.Of(HabitTrackerStyle.List, Str.Items_Style_List.Local(), 0xEA37),
        StyleOption.Of(HabitTrackerStyle.Week, HabitTrackerStr.HabitTracker_StyleWeek.Local(), 0xE787),
        StyleOption.Of(HabitTrackerStyle.Run, HabitTrackerStr.HabitTracker_StyleRun.Local(), 0xE8FD),
        StyleOption.Of(HabitTrackerStyle.Checks, HabitTrackerStr.HabitTracker_StyleChecks.Local(), 0xE73E),
    ];

    /// <summary>[S-20015] The habits a new card stands; its size alone decides how many are seen (root [S-19929]).</summary>
    public const int NaturalItems = HabitListPlan.Natural;

    int IKitRows.Rows => NaturalItems;

    /// <summary>A row is a habit's name: one line, no setting.</summary>
    int IKitRows.Lines
    {
        get => 1;
        set => ArgumentOutOfRangeException.ThrowIfNotEqual(value, 1);
    }

    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public HabitCadence Cadence => new(Enum.IsDefined(Period) ? Period : HabitPeriod.Daily, CustomMinutes);

    /// <summary>[S-1422] 15 s for the short cadences, a minute otherwise: only so a past period's tick clears by itself.</summary>
    [JsonIgnore]
    public TimeSpan TickInterval => HabitPeriods.TickInterval(Cadence.Period);

    public override WidgetConfig Clone() => new HabitTrackerConfig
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
        repairs.AddRange(Themia.Sdk.Bases.Head.RollUps.Repair(this, "habit tracker"));

        if (!Enum.IsDefined(Period))
        {
            repairs.Add($"habit period {(int)Period} is unknown; reset to daily");
            Period = HabitPeriod.Daily;
        }

        if (CustomMinutes != Cadence.Minutes)
        {
            repairs.Add($"habit interval {CustomMinutes} min is out of range; clamped to {Cadence.Minutes}");
            CustomMinutes = Cadence.Minutes;
        }

        return repairs;
    }
}
