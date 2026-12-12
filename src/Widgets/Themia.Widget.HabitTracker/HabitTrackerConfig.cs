using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.HabitTracker;
using Themia.Sdk.Parts;

namespace Themia.Core.Model;

/// <summary>[S-6408] The Habits widget's styles: the same list and log, three ways of drawing them.</summary>
[JsonConverter(typeof(StyleJsonConverter<HabitTrackerStyle>))]
public enum HabitTrackerStyle
{
    /// <summary>A row per habit: box, name, run and history dots ([S-1427]).</summary>
    Dots = 0,

    /// <summary>[S-6409] A calendar grid of the last weeks, per habit or for the whole list, by size.</summary>
    Heatmap = 1,

    /// <summary>[S-6410] The current period only: each name with its box, nothing else.</summary>
    Checklist = 2,
}

/// <summary>[S-6074] The Habits rows that only some styles or periods use.</summary>
public enum HabitsSetting
{
    /// <summary>The custom period's minutes: only under the custom period.</summary>
    Interval,

    /// <summary>[S-11531] Lines per row: the dots style's (a checklist row is one line).</summary>
    Lines,

    /// <summary>[S-11531] The run in words: the dots style's, while the run is shown.</summary>
    RunWords,

    /// <summary>[S-11532] A grid per habit: the heatmap's.</summary>
    PerHabit,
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
public sealed class HabitTrackerConfig : WidgetConfig, IStyled, IShownSettings<HabitsSetting>, IHasParts<HabitTrackerPart>
{
    /// <summary>
    /// The list in the pool, or empty for "not chosen yet" — the widget then takes the device's
    /// first list, creating one only if there is none. A list that was deleted is not replaced:
    /// the widget asks for one rather than showing somebody else's habits.
    /// </summary>
    public string ListId { get; set; } = string.Empty;

    /// <summary>[S-6408] Dots, heatmap or checklist: the widget's style.</summary>
    public HabitTrackerStyle Style { get; set; } = HabitTrackerStyle.Dots;

    private static readonly StyleOption[] HabitStyles =
    [
        StyleOption.Of(HabitTrackerStyle.Dots, HabitTrackerStr.Styles_Habits_Dots.Local(), 0xF127),
        StyleOption.Of(HabitTrackerStyle.Heatmap, HabitTrackerStr.Styles_Habits_Heatmap.Local(), 0xF232),
        StyleOption.Of(HabitTrackerStyle.Checklist, HabitTrackerStr.Styles_Habits_Checklist.Local(), 0xE9D5),
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => HabitStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (HabitTrackerStyle)value;
    }

    /// <summary>
    /// [S-6408] [S-6074] The rows the page offers: the custom minutes under the custom period, and
    /// the streak and history only on the dots, the one style that draws a run and a strip. The
    /// values are kept for when the period or the style comes back.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<HabitsSetting> ShownSettings
    {
        get
        {
            var shown = new List<HabitsSetting>();
            if (Cadence.Period == HabitPeriod.Custom)
            {
                shown.Add(HabitsSetting.Interval);
            }

            if (Style == HabitTrackerStyle.Dots)
            {
                if (PartRules.Shows(this, HabitTrackerPart.Streak))
                {
                    shown.Add(HabitsSetting.RunWords);
                }

                shown.Add(HabitsSetting.Lines);
            }

            if (Style == HabitTrackerStyle.Heatmap)
            {
                shown.Add(HabitsSetting.PerHabit);
            }

            return shown;
        }
    }

    /// <summary>[S-1422] How often the boxes clear. Per widget, as in the original: the log keeps every cadence's keys.</summary>
    public HabitPeriod Period { get; set; } = HabitPeriod.Daily;

    /// <summary>[S-1422] The custom window, in minutes (1–1440). Read through <see cref="Cadence"/>, which clamps.</summary>
    public int CustomMinutes { get; set; } = HabitCadence.DefaultCustomMinutes;

    /// <summary>[S-19000] The parts left out.</summary>
    [JsonConverter(typeof(PartsJsonConverter<HabitTrackerPart>))]
    public List<HabitTrackerPart> HiddenParts { get; set; } = [];

    /// <summary>[S-6408] [S-19002] The run is the Dots style's own.</summary>
    bool IHasParts<HabitTrackerPart>.Offers(HabitTrackerPart part) => Style == HabitTrackerStyle.Dots;

    /// <summary>[S-11530] The habits shown, 1..12 (a new one 4); more scroll inside them. The height follows.</summary>
    public int Rows { get; set; } = HabitSizing.DefaultRows;

    /// <summary>[S-11531] One line a row, or two (the rate, and the best run with the streaks): the dots style's.</summary>
    public int Lines { get; set; } = 1;

    /// <summary>[S-11531] The run spelled out ("12 days") rather than a number: off by default.</summary>
    public bool RunWords { get; set; }

    /// <summary>[S-11532] The heatmap: a grid per habit (its name over it) rather than one for the list.</summary>
    public bool PerHabit { get; set; }

    [JsonIgnore]
    public HabitCadence Cadence => new(Enum.IsDefined(Period) ? Period : HabitPeriod.Daily, CustomMinutes);

    /// <summary>[S-1422] 15 s for the short cadences, a minute otherwise: only so a past period's tick clears by itself.</summary>
    [JsonIgnore]
    public TimeSpan TickInterval => HabitPeriods.TickInterval(Cadence.Period);

    public override WidgetConfig Clone() => new HabitTrackerConfig
    {
        Style = Style,
        ListId = ListId,
        Period = Period,
        CustomMinutes = CustomMinutes,
        HiddenParts = [.. HiddenParts ?? []],
        Rows = Rows,
        Lines = Lines,
        RunWords = RunWords,
        PerHabit = PerHabit,
    };

    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        repairs.AddRange(PartRules.Repair<HabitTrackerPart, HabitTrackerParts>(this, "habit tracker"));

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

        if (Rows != HabitSizing.ClampRows(Rows))
        {
            repairs.Add($"habit rows {Rows} are out of range; clamped to {HabitSizing.ClampRows(Rows)}");
            Rows = HabitSizing.ClampRows(Rows);
        }

        if (Lines != Math.Clamp(Lines, 1, 2))
        {
            repairs.Add($"habit lines {Lines} are out of range; clamped to {Math.Clamp(Lines, 1, 2)}");
            Lines = Math.Clamp(Lines, 1, 2);
        }

        return repairs;
    }
}

/// <summary>[S-19000] A part of the habit tracker's face that can be left out.</summary>
public enum HabitTrackerPart
{
    /// <summary>The current run beside each habit (the Dots style's).</summary>
    Streak = 0,
}

/// <summary>[S-19001] The habit tracker's part table: the current run is a detail of each habit.</summary>
public sealed class HabitTrackerParts : IPartTable<HabitTrackerPart>
{
    private HabitTrackerParts()
    {
    }

    public static PartGroup Group(HabitTrackerPart part) => part switch
    {
        HabitTrackerPart.Streak => PartGroup.Details,
    };

    public static string Name(HabitTrackerPart part) => part switch
    {
        HabitTrackerPart.Streak => HabitTrackerStr.WidgetsB_Settings_Habits_Streaks_Label.Text(),
    };
}
