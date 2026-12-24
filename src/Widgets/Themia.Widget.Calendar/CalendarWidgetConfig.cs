using Themia.Sdk.Bases.Head;
using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Widget.Calendar;

namespace Themia.Core.Model;

/// <summary>
/// [S-17683] What the calendars by timespan share (owner, 2026-12-08: "there should be different calendar widgets for the
/// different timespans, one should be for the day, week, month, and also for the year."): one view over the synced
/// calendars (<c>CalendarView</c>), the accounts, calendars, colours and birthdays every calendar has ([S-561]), the Set up
/// sentence and keeping the face without an account ([S-12832]). Each kind is its own config with its own styles and
/// settings: <see cref="CalendarWidgetConfig"/> (the month, kind <c>calendar</c>), <see cref="CalendarWeekConfig"/>, <see cref="CalendarStripConfig"/>,
/// <see cref="CalendarDayConfig"/>, <see cref="CalendarYearConfig"/> and <see cref="CalendarAgendaConfig"/>.
/// </summary>
public abstract class CalendarKindConfig : CalendarConfig, IHeaded, IShownSettings<CalendarSetting>
{
    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up. Its title is the period's.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-20160] The head repaired, then the kind's own fields.</summary>
    protected override void RepairOwn(List<string> repairs) => repairs.AddRange(RollUps.Repair(this, $"{Kind}"));

    /// <summary>What every calendar and every kind of them shares onto <paramref name="copy"/>.</summary>
    protected T CopyKindTo<T>(T copy)
        where T : CalendarKindConfig
    {
        CopySharedTo(copy);
        copy.Head = Head.Clone();
        return copy;
    }

    /// <summary>[S-1862] What its Set up row says it waits for.</summary>
    [JsonIgnore]
    public override string? SetupSentence => CalendarStr.Calendar_Setup_Sentence.Text();

    /// <summary>[S-12832] Without an account it keeps its face (an empty month, today marked) under its own Set up row.</summary>
    [JsonIgnore]
    public override bool SetsUpInPlace => true;

    /// <summary>[S-3601] [S-6070] The kind's own lines on the selection's page, after the style, in menu order.</summary>
    [JsonIgnore]
    public virtual IReadOnlyList<CalendarSetting> ShownSettings => [];
}

/// <summary>[S-17684] The month's two looks: how booked a day is as a mark, or a day's events as lines of their names.</summary>
[JsonConverter(typeof(StyleJsonConverter<MonthStyle>))]
public enum MonthStyle
{
    /// <summary>"Month": the booked time as a mark under the day's number.</summary>
    Month = 0,

    /// <summary>"Events": the day's events as lines under its number.</summary>
    Events = 1,
}

/// <summary>[S-21890] The week's two looks: a track a day, or its hours.</summary>
[JsonConverter(typeof(StyleJsonConverter<WeekStyle>))]
public enum WeekStyle
{
    /// <summary>Each day a track over the same hours: where there is room in the week.</summary>
    Tracks = 0,

    /// <summary>The days as columns over the hours, from the first event's to the last's.</summary>
    Hours = 1,
}

/// <summary>
/// [S-17684] The month calendar (kind <c>calendar</c>): the month's weeks, its days' booked time as marks (a new one's) or their
/// events as lines of their names (Events). Its week start is the regional setting's; it has no line of its own.
/// </summary>
public sealed class CalendarWidgetConfig : CalendarKindConfig, IStyled
{
    private static readonly StyleOption[] MonthStyles =
    [
        StyleOption.Of(MonthStyle.Month, CalendarStr.Styles_Calendar_Month.Local(), 0xE787),
        StyleOption.Of(MonthStyle.Events, CalendarStr.Styles_Calendar_Events.Local(), 0xE8FD),
    ];

    /// <summary>[S-17684] Month or Events.</summary>
    public MonthStyle Style { get; set; } = MonthStyle.Month;

    IReadOnlyList<StyleOption> IStyled.Styles => MonthStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (MonthStyle)value;
    }

    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Month;

    /// <summary>[S-17684] Whether every day lists its events (the Events style).</summary>
    [JsonIgnore]
    public bool ListsEvents => Style == MonthStyle.Events;

    public override WidgetConfig Clone()
    {
        var copy = CopyKindTo(new CalendarWidgetConfig());
        copy.Style = Style;
        return copy;
    }
}

/// <summary>
/// [S-17685] [S-19200] What the week's two kinds share: the week's seven days from its first day or from today ([S-3637]),
/// its range, paging and keys (<see cref="CalendarStyle.Week"/>). The columns (<see cref="CalendarWeekConfig"/>) and the strip
/// (<see cref="CalendarStripConfig"/>) show other things of that week, so each is a widget of its own (WR-85).
/// </summary>
public abstract class CalendarWeekDaysConfig : CalendarKindConfig
{
    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Week;

    /// <summary>[S-3637] Where the first day is, the week's first day or today.</summary>
    public WeekFirstDay WeekFrom { get; set; } = WeekFirstDay.Week;

    /// <summary>[S-17685] Always the week's seven days, from where it starts.</summary>
    [JsonIgnore]
    public override CalendarPeriod Period => new(EffectiveWeekStart, CalendarPeriod.WeekDefaultDays, WeekFrom);

    [JsonIgnore]
    public override IReadOnlyList<CalendarSetting> ShownSettings => [CalendarSetting.WeekFrom];

    protected override void RepairOwn(List<string> repairs)
    {
        base.RepairOwn(repairs);
        if (!Enum.IsDefined(WeekFrom))
        {
            repairs.Add("calendar week first day was not a known one");
            WeekFrom = WeekFirstDay.Week;
        }
    }

    /// <summary>The shared keys and the week's first day onto <paramref name="copy"/>.</summary>
    protected T CopyWeekTo<T>(T copy)
        where T : CalendarWeekDaysConfig
    {
        CopyKindTo(copy);
        copy.WeekFrom = WeekFrom;
        return copy;
    }
}

/// <summary>
/// [S-17685] [S-21890] The week calendar (kind <c>calendarWeek</c>): when the week has room, its days as tracks (a new one's) or
/// as columns over the hours. The strip shows one day's events under the week, so it is a kind of its own (WR-85).
/// </summary>
public sealed class CalendarWeekConfig : CalendarWeekDaysConfig, IStyled
{
    private static readonly StyleOption[] WeekStyles =
    [
        StyleOption.Of(WeekStyle.Tracks, CalendarStr.Styles_Calendar_Tracks.Local(), 0xE8FD),
        StyleOption.Of(WeekStyle.Hours, CalendarStr.Styles_Calendar_Hours.Local(), 0xE8BF),
    ];

    /// <summary>[S-21890] Tracks or Hours.</summary>
    public WeekStyle Style { get; set; } = WeekStyle.Tracks;

    IReadOnlyList<StyleOption> IStyled.Styles => WeekStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (WeekStyle)value;
    }

    public override WidgetConfig Clone()
    {
        var copy = CopyWeekTo(new CalendarWeekConfig());
        copy.Style = Style;
        return copy;
    }
}

/// <summary>
/// [S-19200] The week strip (kind <c>calendarStrip</c>): the week's seven days' heads and marks, the chosen day's events as
/// rows beside or under them ([S-21836]). The week's Strip style it was (WR-85: a style says how, never what).
/// </summary>
public sealed class CalendarStripConfig : CalendarWeekDaysConfig
{
    // [S-20045] The chosen day's rows are its card's: none stored.
    public override WidgetConfig Clone()
        => CopyWeekTo(new CalendarStripConfig());
}

/// <summary>
/// [S-17686] [S-21884] The day calendar (kind <c>calendarDay</c>): one day, today until paged, on its hours. One look: a list of
/// a day's events is the agenda's.
/// </summary>
public sealed class CalendarDayConfig : CalendarKindConfig
{
    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Day;

    public override WidgetConfig Clone() => CopyKindTo(new CalendarDayConfig());
}

/// <summary>[S-19000] A part of the year's months that can be left out.</summary>
public enum CalendarYearPart
{
    /// <summary>[S-11542] The day numbers under the weekday letters; left out, the days are squares (a new card's).</summary>
    DayNumbers,
}

/// <summary>[S-19001] The year's part table: the day numbers are a detail of each month.</summary>
public sealed class CalendarYearParts : IPartTable<CalendarYearPart>
{
    public static PartGroup Group(CalendarYearPart part) => part switch
    {
        CalendarYearPart.DayNumbers => PartGroup.Details,
    };

    public static string Name(CalendarYearPart part) => part switch
    {
        CalendarYearPart.DayNumbers => CalendarStr.Calendar_YearNumbers.Text(),
    };

    public static bool StartsHidden(CalendarYearPart part) => part == CalendarYearPart.DayNumbers;
}

/// <summary>[S-17687] The year calendar (kind <c>calendarYear</c>): its twelve small months, squares or day numbers.</summary>
public sealed class CalendarYearConfig : CalendarKindConfig, IHasParts<CalendarYearPart>
{
    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Year;

    /// <summary>[S-19000] The parts left out; a new card leaves out the day numbers (squares).</summary>
    [JsonConverter(typeof(PartsJsonConverter<CalendarYearPart>))]
    public List<CalendarYearPart> HiddenParts { get; set; } = PartRules.Initial<CalendarYearPart, CalendarYearParts>();

    /// <summary>[S-11542] The day numbers under the weekday letters, or squares.</summary>
    [JsonIgnore]
    public bool DrawsNumbers => PartRules.Shows(this, CalendarYearPart.DayNumbers);

    protected override void RepairOwn(List<string> repairs)
    {
        base.RepairOwn(repairs);
        repairs.AddRange(PartRules.Repair<CalendarYearPart, CalendarYearParts>(this, "calendar year"));
    }

    public override WidgetConfig Clone()
    {
        var copy = CopyKindTo(new CalendarYearConfig());
        copy.HiddenParts = [.. HiddenParts ?? []];
        return copy;
    }
}

/// <summary>
/// [S-17688] The agenda (kind <c>calendarAgenda</c>): what is coming up, grouped by day, over its range ([S-3636]), its
/// count ([S-571]) and its items' size ([S-21898]); its card decides how many rows are seen ([S-20045]). The calendar's agenda style it was; not a timespan, so a widget of
/// its own beside the four.
/// </summary>
public sealed class CalendarAgendaConfig : CalendarKindConfig, IKitRows, IListDensity
{
    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Agenda;

    /// <summary>[S-571] How many entries it lists, 1 to 100.</summary>
    public int AgendaCount { get; set; } = CalendarPeriod.AgendaDefaultCount;

    /// <summary>[S-3636] How many days it covers, today first, 1 to 365.</summary>
    public int AgendaDays { get; set; } = CalendarPeriod.AgendaDefaultDays;

    /// <summary>[S-20045] The rows a new card stands; its size alone decides how many are seen (root [S-19929]).</summary>
    int IKitRows.Rows => CalendarSizing.NaturalAgendaRows;

    /// <summary>[S-21898] Its items' size: Dense new (the time over its end, the name over where and who).</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Dense;

    int IKitRows.Lines
    {
        get => ItemDensities.Lines(Density);
        set => Density = ItemDensities.WithLines(Density, value);
    }

    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public int EffectiveAgendaCount => Math.Clamp(AgendaCount, 1, 100);

    [JsonIgnore]
    public int EffectiveAgendaDays => Math.Clamp(AgendaDays, CalendarPeriod.AgendaMinDays, CalendarPeriod.AgendaMaxDays);

    [JsonIgnore]
    public override CalendarPeriod Period => new(EffectiveWeekStart, AgendaDays: EffectiveAgendaDays);

    [JsonIgnore]
    public override IReadOnlyList<CalendarSetting> ShownSettings => [CalendarSetting.AgendaRange, CalendarSetting.AgendaCount, CalendarSetting.AgendaSize];

    protected override void RepairOwn(List<string> repairs)
    {
        base.RepairOwn(repairs);
        if (AgendaCount != EffectiveAgendaCount)
        {
            repairs.Add($"calendar agenda count {AgendaCount} was out of range");
            AgendaCount = EffectiveAgendaCount;
        }

        if (AgendaDays != EffectiveAgendaDays)
        {
            repairs.Add($"calendar agenda days {AgendaDays} was out of range");
            AgendaDays = EffectiveAgendaDays;
        }

        if (!Enum.IsDefined(Density))
        {
            repairs.Add($"calendar agenda density {(int)Density} is unknown");
            Density = ItemDensity.Dense;
        }
    }

    public override WidgetConfig Clone()
    {
        var copy = CopyKindTo(new CalendarAgendaConfig());
        copy.AgendaCount = AgendaCount;
        copy.AgendaDays = AgendaDays;
        copy.Density = Density;
        return copy;
    }
}
