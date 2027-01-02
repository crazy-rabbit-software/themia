using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Services.Accounts;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.Calendar;

[assembly: ThemiaWidgetFamily]
[assembly: ThemiaWidget("calendar", typeof(CalendarModule))]
[assembly: ThemiaWidget("calendarWeek", typeof(CalendarWeekModule))]
[assembly: ThemiaWidget("calendarStrip", typeof(CalendarStripModule))]
[assembly: ThemiaWidget("calendarDay", typeof(CalendarDayModule))]
[assembly: ThemiaWidget("calendarYear", typeof(CalendarYearModule))]
[assembly: ThemiaWidget("calendarAgenda", typeof(CalendarAgendaModule))]

namespace Themia.Widget.Calendar;

/// <summary>
/// [S-17683] The calendars by timespan, one family (owner, 2026-12-08: "there should be different calendar widgets for the
/// different timespans, one should be for the day, week, month, and also for the year."): each kind its own module and
/// config over the one view (<see cref="CalendarView"/>), sizing and menu. SPEC.md beside this file.
/// </summary>
public abstract class CalendarKindModule : IWidgetModule
{
    /// <summary>[S-3620]..[S-3625] [S-11923] What every calendar publishes and follows: the one view draws them all.</summary>
    internal static LinkUse CalendarLinks => LinkUse.Of(
        [LinkTopicId.SelectedDate, LinkTopicId.VisibleRange, LinkTopicId.HoveredEvent, LinkTopicId.HoveredDate, LinkTopicId.HoveredPerson],
        [LinkTopicId.SelectedDate, LinkTopicId.HoveredEvent, LinkTopicId.HoveredDate, LinkTopicId.HoveredPerson]);

    /// <summary>[S-560] Where every calendar's events come from.</summary>
    internal static IReadOnlyList<ProviderId> CalendarProviders => [HostProviders.Microsoft, HostProviders.Google, HostProviders.CalDav];

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public abstract WidgetDescriptor Descriptor { get; }

    /// <summary>[S-3719] [S-7513] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => CalendarMenu.Lines(menu, (CalendarKindConfig)config, SettingsHost.Office);

    public FrameworkElement CreateView(IWidgetHost host) => new CalendarView(host);
}

/// <summary>[S-17684] The month (kind <c>calendar</c>): its weeks as numbers with dots or as a wall calendar.</summary>
public sealed class CalendarModule : CalendarKindModule
{
    public override WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("calendar"),
        ConfigType = typeof(CalendarWidgetConfig),
        CreateDefault = () => new CalendarWidgetConfig(),
        Json = CalendarJsonContext.Default,
        Keywords = ["calendar", "events", "meetings", "appointments", "schedule", "outlook", "birthdays", "month calendar", "wall calendar", "holidays", "overview"],
        Providers = CalendarProviders,
        Label = CalendarStr.Styles_Calendar_Month.Local(),
        Description = CalendarStr.Calendar_Desc_Month.Local(),
        Glyph = Glyphs.Calendar,
        Sizing = c => CalendarSizing.Sizing((CalendarKindConfig)c),
        Traits = WidgetTraits.HasItems | WidgetTraits.TitleButtons,
        Colours = static _ => [CommonSlots.Main(Str.Widget_Colours_TodayAndEvents)],
        Links = CalendarLinks,
        Add = new(AddFolderId.CalendarMail, 0, 0, Popular: 3),
        Merges = [new MergeFrom("calendarHeader") { Fold = MergeFold.Under }],
    };
}

/// <summary>[S-17685] [S-19201] The week (kind <c>calendarWeek</c>): its seven days, their events as blocks or with their names.</summary>
public sealed class CalendarWeekModule : CalendarKindModule
{
    public override WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("calendarWeek"),
        ConfigType = typeof(CalendarWeekConfig),
        CreateDefault = () => new CalendarWeekConfig(),
        Json = CalendarJsonContext.Default,
        Keywords = ["calendar", "week calendar", "week", "planner", "week planner", "schedule", "events", "plan"],
        Providers = CalendarProviders,
        Label = CalendarStr.Styles_Calendar_Week.Local(),
        Description = CalendarStr.Calendar_Desc_Week.Local(),
        Glyph = Glyphs.WeekPlanner,
        Sizing = c => CalendarSizing.Sizing((CalendarKindConfig)c),
        Traits = WidgetTraits.HasItems | WidgetTraits.TitleButtons,
        Colours = static _ => [CommonSlots.Events],
        Links = CalendarLinks,
        Add = new(AddFolderId.CalendarMail, 0, 3),
    };
}

/// <summary>[S-19200] The week strip (kind <c>calendarStrip</c>): the week's days at a glance, the chosen day's events under them.</summary>
public sealed class CalendarStripModule : CalendarKindModule
{
    public override WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("calendarStrip"),
        ConfigType = typeof(CalendarStripConfig),
        CreateDefault = () => new CalendarStripConfig(),
        Json = CalendarJsonContext.Default,
        Keywords = ["calendar", "week strip", "week", "days", "chosen day", "schedule", "events"],
        Providers = CalendarProviders,
        Label = CalendarStr.Styles_Calendar_Strip.Local(),
        Description = CalendarStr.Calendar_Desc_Strip.Local(),
        Glyph = Glyphs.Calendar,
        Sizing = c => CalendarSizing.Sizing((CalendarKindConfig)c),
        Traits = WidgetTraits.HasItems | WidgetTraits.TitleButtons,
        Colours = static _ => [CommonSlots.Events],
        Links = CalendarLinks,
        Add = new(AddFolderId.CalendarMail, 0, 4),
    };
}

/// <summary>[S-17686] The day (kind <c>calendarDay</c>): one day's events in time order, with Join.</summary>
public sealed class CalendarDayModule : CalendarKindModule
{
    public override WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("calendarDay"),
        ConfigType = typeof(CalendarDayConfig),
        CreateDefault = () => new CalendarDayConfig(),
        Json = CalendarJsonContext.Default,
        Keywords = ["calendar", "day calendar", "today", "day", "timeline", "schedule", "events", "meetings", "up next", "join", "online meetings"],
        Providers = CalendarProviders,
        Label = CalendarStr.Styles_Calendar_Day.Local(),
        Description = CalendarStr.Calendar_Desc_Day.Local(),
        Glyph = Glyphs.Calendar,
        Sizing = c => CalendarSizing.Sizing((CalendarKindConfig)c),
        Traits = WidgetTraits.HasItems | WidgetTraits.TitleButtons,
        Colours = static _ => [CommonSlots.Events],
        Links = CalendarLinks,
        Add = new(AddFolderId.CalendarMail, 0, 5),

        // [S-22915] The Meetings list's job is the day's now, a placed one becomes it.
        Merges = [new MergeFrom("meetings"), new MergeFrom("upNext")],
    };
}

/// <summary>[S-17687] The year (kind <c>calendarYear</c>): its twelve small months.</summary>
public sealed class CalendarYearModule : CalendarKindModule
{
    public override WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("calendarYear"),
        ConfigType = typeof(CalendarYearConfig),
        CreateDefault = () => new CalendarYearConfig(),
        Json = CalendarJsonContext.Default,
        Keywords = ["calendar", "year calendar", "year", "months", "overview", "holidays"],
        Providers = CalendarProviders,
        Label = CalendarStr.Styles_Calendar_Year.Local(),
        Description = CalendarStr.Calendar_Desc_Year.Local(),
        Glyph = Glyphs.Calendar,
        Sizing = c => CalendarSizing.Sizing((CalendarKindConfig)c),
        Traits = WidgetTraits.HasItems | WidgetTraits.TitleButtons,
        Colours = static _ => [CommonSlots.Main(Str.Widget_Colours_TodayAndEvents)],
        Links = CalendarLinks,
        Add = new(AddFolderId.CalendarMail, 0, 6),
    };
}

/// <summary>[S-17688] The agenda (kind <c>calendarAgenda</c>): what is coming up, by day.</summary>
public sealed class CalendarAgendaModule : CalendarKindModule
{
    public override WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("calendarAgenda"),
        ConfigType = typeof(CalendarAgendaConfig),
        CreateDefault = () => new CalendarAgendaConfig(),
        Json = CalendarJsonContext.Default,
        Keywords = ["calendar", "agenda", "upcoming", "next", "events", "schedule", "appointments"],
        Providers = CalendarProviders,
        Label = CalendarStr.Styles_Calendar_Agenda.Local(),
        Description = CalendarStr.Calendar_Desc_Agenda.Local(),
        Glyph = Glyphs.Calendar,
        Sizing = c => CalendarSizing.Sizing((CalendarKindConfig)c),
        Traits = WidgetTraits.HasItems | WidgetTraits.TitleButtons,
        Colours = static _ => [CommonSlots.Events],
        Links = CalendarLinks,
        Add = new(AddFolderId.CalendarMail, 0, 7),
    };
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(CalendarWidgetConfig))]
[JsonSerializable(typeof(CalendarWeekConfig))]
[JsonSerializable(typeof(CalendarStripConfig))]
[JsonSerializable(typeof(CalendarDayConfig))]
[JsonSerializable(typeof(CalendarYearConfig))]
[JsonSerializable(typeof(CalendarAgendaConfig))]
internal sealed partial class CalendarJsonContext : JsonSerializerContext;
