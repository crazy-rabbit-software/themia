using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Widget.Calendar;

namespace Themia.Core.Model;

/// <summary>
/// [S-17683] What the calendars by timespan share (owner, 2026-12-08: "there should be different calendar widgets for the
/// different timespans, one should be for the day, week, month, and also for the year."): one view over the synced
/// calendars (<c>CalendarView</c>), the accounts, calendars, colours and birthdays every calendar has ([S-561]), the Set up
/// sentence and keeping the face without an account ([S-12832]). Each kind is its own config with its own styles and
/// settings: <see cref="CalendarWidgetConfig"/> (the month, kind <c>calendar</c>), <see cref="CalendarWeekConfig"/>,
/// <see cref="CalendarDayConfig"/>, <see cref="CalendarYearConfig"/> and <see cref="CalendarAgendaConfig"/>.
/// </summary>
public abstract class CalendarKindConfig : CalendarConfig, IShownSettings<CalendarSetting>
{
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

/// <summary>[S-17684] The month's two looks: a day's events as dots, or as lines of their titles.</summary>
[JsonConverter(typeof(StyleJsonConverter<MonthStyle>))]
public enum MonthStyle
{
    /// <summary>"Dots": a dot an event under the day's number. Named <c>month</c> on the wire, the calendar's month style it was.</summary>
    Month = 0,

    /// <summary>"Events": the day's events as lines under its number.</summary>
    Events = 1,
}

/// <summary>[S-17685] The week's two looks: seven day columns with their events at their times, or the day strip.</summary>
[JsonConverter(typeof(StyleJsonConverter<WeekStyle>))]
public enum WeekStyle
{
    /// <summary>The week's seven days as columns, a band of all-day bars over an hour grid with the timed events ([S-11546]).</summary>
    Columns = 0,

    /// <summary>The seven days' heads and marks, the chosen day's events as rows under them ([S-11545]).</summary>
    Strip = 1,
}

/// <summary>[S-17686] The day's two looks: its events as a list in time order, or on its hours.</summary>
[JsonConverter(typeof(StyleJsonConverter<DayStyle>))]
public enum DayStyle
{
    /// <summary>The day's events as rows, the all-day ones first, then by start.</summary>
    List = 0,

    /// <summary>The all-day band over the day's hours, the timed events at their times ([S-11543]).</summary>
    Timeline = 1,
}

/// <summary>
/// [S-17684] The month calendar (kind <c>calendar</c>): the month's six weeks, its days' events as dots (a new one's) or as
/// lines of their titles (Events). Its week start is the regional setting's; it has no line of its own.
/// </summary>
public sealed class CalendarWidgetConfig : CalendarKindConfig, IStyled
{
    private static readonly StyleOption[] MonthStyles =
    [
        StyleOption.Of(MonthStyle.Month, CalendarStr.Styles_Calendar_Dots.Local(), 0xE787),
        StyleOption.Of(MonthStyle.Events, CalendarStr.Styles_Calendar_Events.Local(), 0xE8FD),
    ];

    /// <summary>[S-17684] Dots or Events.</summary>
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
        var copy = CopySharedTo(new CalendarWidgetConfig());
        copy.Style = Style;
        return copy;
    }
}

/// <summary>
/// [S-17685] The week calendar (kind <c>calendarWeek</c>): the week's seven days from its first day or from today
/// ([S-3637]), as columns over the hours (a new one's) or as the day strip with the chosen day's rows.
/// </summary>
public sealed class CalendarWeekConfig : CalendarKindConfig, IStyled
{
    private static readonly StyleOption[] WeekStyles =
    [
        StyleOption.Of(WeekStyle.Columns, CalendarStr.Styles_Calendar_Columns.Local(), 0xE8C0),
        StyleOption.Of(WeekStyle.Strip, CalendarStr.Styles_Calendar_Strip.Local(), 0xE8FD),
    ];

    /// <summary>[S-17685] Columns or Strip.</summary>
    public WeekStyle Style { get; set; } = WeekStyle.Columns;

    IReadOnlyList<StyleOption> IStyled.Styles => WeekStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (WeekStyle)value;
    }

    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Week;

    /// <summary>[S-3637] Where the first column is, the week's first day or today.</summary>
    public WeekFirstDay WeekFrom { get; set; } = WeekFirstDay.Week;

    /// <summary>[S-11545] [S-14500] The strip: the chosen day's rows a new card stands (its natural height), 1..12.</summary>
    public int WeekRows { get; set; } = CalendarSizing.DefaultWeekRows;

    /// <summary>[S-17685] Whether it draws the day strip.</summary>
    [JsonIgnore]
    public bool Strip => Style == WeekStyle.Strip;

    /// <summary>[S-17685] Always the week's seven days, from where it starts.</summary>
    [JsonIgnore]
    public override CalendarPeriod Period => new(EffectiveWeekStart, CalendarPeriod.WeekDefaultDays, WeekFrom);

    [JsonIgnore]
    public override IReadOnlyList<CalendarSetting> ShownSettings => Strip
        ? [CalendarSetting.WeekFrom, CalendarSetting.WeekRows]
        : [CalendarSetting.WeekFrom];

    protected override void RepairOwn(List<string> repairs)
    {
        if (!Enum.IsDefined(WeekFrom))
        {
            repairs.Add("calendar week first day was not a known one");
            WeekFrom = WeekFirstDay.Week;
        }

        if (WeekRows != CalendarSizing.ClampWeekRows(WeekRows))
        {
            repairs.Add($"calendar week rows {WeekRows} were out of range");
            WeekRows = CalendarSizing.ClampWeekRows(WeekRows);
        }
    }

    public override WidgetConfig Clone()
    {
        var copy = CopySharedTo(new CalendarWeekConfig());
        copy.Style = Style;
        copy.WeekFrom = WeekFrom;
        copy.WeekRows = WeekRows;
        return copy;
    }
}

/// <summary>
/// [S-17686] The day calendar (kind <c>calendarDay</c>): one day, today until paged, its events as a list (a new one's) or
/// on its hours.
/// </summary>
public sealed class CalendarDayConfig : CalendarKindConfig, IStyled
{
    private static readonly StyleOption[] DayStyles =
    [
        StyleOption.Of(DayStyle.List, CalendarStr.Styles_Calendar_List.Local(), 0xE8FD),
        StyleOption.Of(DayStyle.Timeline, CalendarStr.Styles_Calendar_Timeline.Local(), 0xE8BF),
    ];

    /// <summary>[S-17686] List or Timeline.</summary>
    public DayStyle Style { get; set; } = DayStyle.List;

    IReadOnlyList<StyleOption> IStyled.Styles => DayStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (DayStyle)value;
    }

    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Day;

    /// <summary>[S-17686] The list: the rows a new card stands (its natural height), 1..12; the card shows what it holds.</summary>
    public int Rows { get; set; } = CalendarSizing.DefaultDayRows;

    /// <summary>[S-17686] Whether it lists the day's events.</summary>
    [JsonIgnore]
    public bool Lists => Style == DayStyle.List;

    [JsonIgnore]
    public override IReadOnlyList<CalendarSetting> ShownSettings => Lists ? [CalendarSetting.DayRows] : [];

    protected override void RepairOwn(List<string> repairs)
    {
        if (Rows != CalendarSizing.ClampWeekRows(Rows))
        {
            repairs.Add($"calendar day rows {Rows} were out of range");
            Rows = CalendarSizing.ClampWeekRows(Rows);
        }
    }

    public override WidgetConfig Clone()
    {
        var copy = CopySharedTo(new CalendarDayConfig());
        copy.Style = Style;
        copy.Rows = Rows;
        return copy;
    }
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

    protected override void RepairOwn(List<string> repairs) => repairs.AddRange(PartRules.Repair<CalendarYearPart, CalendarYearParts>(this, "calendar year"));

    public override WidgetConfig Clone()
    {
        var copy = CopySharedTo(new CalendarYearConfig());
        copy.HiddenParts = [.. HiddenParts ?? []];
        return copy;
    }
}

/// <summary>
/// [S-17688] The agenda (kind <c>calendarAgenda</c>): what is coming up, grouped by day, over its range ([S-3636]), its
/// count ([S-571]), its rows and their lines ([S-11540]). The calendar's agenda style it was; not a timespan, so a widget of
/// its own beside the four.
/// </summary>
public sealed class CalendarAgendaConfig : CalendarKindConfig, IKitRows
{
    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Agenda;

    /// <summary>[S-571] How many entries it lists, 1 to 100.</summary>
    public int AgendaCount { get; set; } = CalendarPeriod.AgendaDefaultCount;

    /// <summary>[S-3636] How many days it covers, today first, 1 to 365.</summary>
    public int AgendaDays { get; set; } = CalendarPeriod.AgendaDefaultDays;

    /// <summary>[S-11540] The rows a page shows, 1..20 (a new one 6); the height follows them.</summary>
    public int Rows { get; set; } = CalendarSizing.DefaultAgendaRows;

    /// <summary>[S-11540] One line a row, or two (the span, where and who on the second).</summary>
    public int Lines { get; set; } = 1;

    [JsonIgnore]
    public int EffectiveAgendaCount => Math.Clamp(AgendaCount, 1, 100);

    [JsonIgnore]
    public int EffectiveAgendaDays => Math.Clamp(AgendaDays, CalendarPeriod.AgendaMinDays, CalendarPeriod.AgendaMaxDays);

    [JsonIgnore]
    public override CalendarPeriod Period => new(EffectiveWeekStart, AgendaDays: EffectiveAgendaDays);

    [JsonIgnore]
    public override IReadOnlyList<CalendarSetting> ShownSettings => [CalendarSetting.AgendaRange, CalendarSetting.AgendaCount, CalendarSetting.AgendaRows];

    protected override void RepairOwn(List<string> repairs)
    {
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

        if (Rows != KitSizing.ClampRows(Rows) || Lines != KitSizing.ClampLines(Lines))
        {
            repairs.Add($"calendar agenda rows {Rows} or lines {Lines} were out of range");
            Rows = KitSizing.ClampRows(Rows);
            Lines = KitSizing.ClampLines(Lines);
        }
    }

    public override WidgetConfig Clone()
    {
        var copy = CopySharedTo(new CalendarAgendaConfig());
        copy.AgendaCount = AgendaCount;
        copy.AgendaDays = AgendaDays;
        copy.Rows = Rows;
        copy.Lines = Lines;
        return copy;
    }
}
