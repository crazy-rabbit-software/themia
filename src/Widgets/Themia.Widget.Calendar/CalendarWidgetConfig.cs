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

/// <summary>[S-22920] The week's two looks: its events with their names, or as blocks.</summary>
[JsonConverter(typeof(StyleJsonConverter<WeekStyle>))]
public enum WeekStyle
{
    /// <summary>The days across, their events down the hours with their start and name.</summary>
    Hours = 0,

    /// <summary>The same as blocks alone.</summary>
    Blocks = 1,
}

/// <summary>[S-22910] The day's two looks.</summary>
[JsonConverter(typeof(StyleJsonConverter<DayStyle>))]
public enum DayStyle
{
    /// <summary>The day as one thick bar, its events regions of it.</summary>
    Bar = 0,

    /// <summary>The events down the hours, with their times, their names and Join.</summary>
    Timeline = 1,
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
/// [S-17685] [S-21890] The week calendar (kind <c>calendarWeek</c>): its events with their start and name (a new one's) or as
/// blocks. The strip shows how long each day is booked, so it is a kind of its own (WR-85).
/// </summary>
public sealed class CalendarWeekConfig : CalendarWeekDaysConfig, IStyled
{
    private static readonly StyleOption[] WeekStyles =
    [
        StyleOption.Of(WeekStyle.Hours, CalendarStr.Styles_Calendar_Names.Local(), 0xE8BF),
        StyleOption.Of(WeekStyle.Blocks, CalendarStr.Styles_Calendar_Blocks.Local(), 0xE8FD),
    ];

    /// <summary>[S-22920] With names or blocks.</summary>
    public WeekStyle Style { get; set; } = WeekStyle.Hours;

    /// <summary>[S-22925] The first hour of a day it shows, 0 to 23.</summary>
    public int FromHour { get; set; } = DayHours.Default.From;

    /// <summary>[S-22925] The hour its days end at, 24 midnight.</summary>
    public int ToHour { get; set; } = DayHours.Default.To;

    /// <summary>[S-22925] The hours its days show.</summary>
    [JsonIgnore]
    public DayHours Hours
    {
        get => new DayHours(FromHour, ToHour) is { Valid: true } hours ? hours : DayHours.Default;
        set => (FromHour, ToHour) = (value.From, value.To);
    }

    /// <summary>[S-22926] The days of the week it shows ("mon" to "sun"), Monday first; absent for all seven.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? Days { get; set; }

    /// <summary>[S-22926] The days it shows as <see cref="AlarmDays"/>' mask, never none: the last one stays.</summary>
    [JsonIgnore]
    public int ShownDays
    {
        get => AlarmDays.Mask(Days) is > 0 and var mask ? mask : AlarmDays.Every;
        set => Days = value is 0 ? Days : value == AlarmDays.Every ? null : AlarmDays.Of(value);
    }

    [JsonIgnore]
    public override IReadOnlyList<CalendarSetting> ShownSettings => [CalendarSetting.WeekFrom, CalendarSetting.ShownDays, CalendarSetting.DayHours];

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
        (copy.FromHour, copy.ToHour) = (FromHour, ToHour);
        copy.Days = Days is null ? null : [.. Days];
        return copy;
    }

    protected override void RepairOwn(List<string> repairs)
    {
        base.RepairOwn(repairs);
        if (!new DayHours(FromHour, ToHour).Valid)
        {
            repairs.Add("calendar week hours were not a part of a day");
            Hours = DayHours.Default;
        }

        if (Days is not null && !Days.SequenceEqual(AlarmDays.Normalized(Days) ?? [], StringComparer.Ordinal))
        {
            repairs.Add("calendar week days were not days of the week");
        }

        Days = ShownDays == AlarmDays.Every ? null : AlarmDays.Of(ShownDays);
    }
}

/// <summary>
/// [S-19200] The week strip (kind <c>calendarStrip</c>): how long each of the week's days is booked, a bar a day ([S-22922]). The week's Strip style it was (WR-85: a style says how, never what).
/// </summary>
public sealed class CalendarStripConfig : CalendarWeekDaysConfig
{
    public override WidgetConfig Clone()
        => CopyWeekTo(new CalendarStripConfig());
}

/// <summary>
/// [S-17686] [S-22910] [S-22912] The day calendar (kind <c>calendarDay</c>): one day, today until paged, as a thick bar or as a timeline with Join
/// (owner, 2026-12-25: "meeting should be removed completely and its functionality should be put into the normal day widget").
/// </summary>
public sealed class CalendarDayConfig : CalendarKindConfig, IStyled
{
    private static readonly StyleOption[] DayStyles =
    [
        StyleOption.Of(DayStyle.Bar, CalendarStr.Styles_Calendar_Bar.Local(), 0xE9D9),
        StyleOption.Of(DayStyle.Timeline, CalendarStr.Styles_Calendar_Timeline.Local(), 0xE8FD),
    ];

    /// <summary>[S-22910] The bar or the timeline.</summary>
    public DayStyle Style { get; set; } = DayStyle.Bar;

    /// <summary>[S-22914] Only the events one can join online: the Meetings widget's job, now the day's.</summary>
    public bool JoinOnly { get; set; }

    IReadOnlyList<StyleOption> IStyled.Styles => DayStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (DayStyle)value;
    }

    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Day;

    public override WidgetConfig Clone()
    {
        var copy = CopyKindTo(new CalendarDayConfig());
        copy.Style = Style;
        copy.JoinOnly = JoinOnly;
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
/// count ([S-571]), every event one look ([S-22900]); its card decides how many rows are seen ([S-20045]). The calendar's agenda style it was; not a timespan, so a widget of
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

    /// <summary>[S-20045] The rows a new card stands; its size alone decides how many are seen (root [S-19929]).</summary>
    int IKitRows.Rows => CalendarSizing.NaturalAgendaRows;

    /// <summary>[S-22900] Every event has its two lines.</summary>
    int IKitRows.Lines
    {
        get => 2;
        set { } // ignore: a row's lines are not the user's to choose
    }

    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public int EffectiveAgendaCount => Math.Clamp(AgendaCount, 1, 100);

    [JsonIgnore]
    public int EffectiveAgendaDays => Math.Clamp(AgendaDays, CalendarPeriod.AgendaMinDays, CalendarPeriod.AgendaMaxDays);

    [JsonIgnore]
    public override CalendarPeriod Period => new(EffectiveWeekStart, AgendaDays: EffectiveAgendaDays);

    [JsonIgnore]
    public override IReadOnlyList<CalendarSetting> ShownSettings => [CalendarSetting.AgendaRange, CalendarSetting.AgendaCount];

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
    }

    public override WidgetConfig Clone()
    {
        var copy = CopyKindTo(new CalendarAgendaConfig());
        copy.AgendaCount = AgendaCount;
        copy.AgendaDays = AgendaDays;
        return copy;
    }
}
