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

/// <summary>
/// [S-1420] Which habit list a Habits widget shows, and how.
/// <para>
/// The habits themselves are not here. They live in the device-wide pool beside the state file
/// (<c>habits.json</c>, <see cref="Themia.Core.Habits.HabitListStore"/>), and this config only
/// points into it: two widgets can track the same list, a list outlives the widget that made it, and
/// copying a widget copies the pointer, never a second diverging copy of the history.
/// </para>
/// </summary>
public sealed class HabitTrackerConfig : WidgetConfig, IShownSettings<HabitsSetting>, IHasParts<HabitTrackerPart>, IKitRows, IListLayout, IListDensity, IHeaded
{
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

    /// <summary>[S-19000] The parts left out: the run, the history dots or both (WR-85: what was the checklist).</summary>
    [JsonConverter(typeof(PartsJsonConverter<HabitTrackerPart>))]
    public List<HabitTrackerPart> HiddenParts { get; set; } = [];

    /// <summary>[S-20015] The habits a new card stands; its size alone decides how many are seen (root [S-19929]).</summary>
    public const int NaturalItems = HabitListPlan.Natural;

    int IKitRows.Rows => NaturalItems;

    /// <summary>The lines a row has are its density's: no setting of their own.</summary>
    int IKitRows.Lines
    {
        get => ItemDensities.Lines(Density);
        set => Density = ItemDensities.WithLines(Density, value);
    }

    bool IKitRows.OffersLines => false;

    /// <summary>[S-21953] The rows' height, every list's one setting: 30 with the name (a new card's), 40 with the best run or the month under it, 60 with both.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Compact;

    /// <summary>[S-21953] [S-21607] A habit has two item sizes: its name, and its name over one line.</summary>
    [JsonIgnore]
    public IReadOnlyList<ItemDensity> Densities => [ItemDensity.Compact, ItemDensity.Dense];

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
        HiddenParts = [.. HiddenParts ?? []],
        Density = Density,
        Head = Head.Clone(),
    };

    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        repairs.AddRange(PartRules.Repair<HabitTrackerPart, HabitTrackerParts>(this, "habit tracker"));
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

        repairs.AddRange(ListLayouts.Repair(this, "habit tracker", ItemDensity.Compact));
        return repairs;
    }
}

/// <summary>[S-19000] A part of the habit tracker's rows that can be left out (WR-85: both out is the current period only).</summary>
public enum HabitTrackerPart
{
    /// <summary>The current run as each row's value.</summary>
    Streak = 0,

    /// <summary>[S-1426] The history dots at each row's end.</summary>
    History = 1,
}

/// <summary>[S-19001] The habit tracker's part table: the run and the history are details of each habit.</summary>
public sealed class HabitTrackerParts : IPartTable<HabitTrackerPart>
{
    private HabitTrackerParts()
    {
    }

    public static PartGroup Group(HabitTrackerPart part) => part switch
    {
        HabitTrackerPart.Streak or HabitTrackerPart.History => PartGroup.Details,
    };

    public static string Name(HabitTrackerPart part) => part switch
    {
        HabitTrackerPart.Streak => HabitTrackerStr.WidgetsB_Settings_Habits_Streaks_Label.Text(),
        HabitTrackerPart.History => HabitTrackerStr.HabitTracker_Parts_History.Text(),
    };
}
