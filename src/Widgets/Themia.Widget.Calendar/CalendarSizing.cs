using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>
/// [S-11540]..[S-11546] The calendar's sizes, each style its own and from the config alone, on the
/// family's tokens (inset 12, the head over every style, [S-20230], rows 28/40): what a style
/// shows is its settings'; how many of the same item (a week's days, a timeline's hours, the chosen day's rows, a day
/// cell's chip lines) is what the card holds ([S-14410], [S-14502]). Every axis takes every grid cell ([S-14500]). Pure.
/// </summary>
public static class CalendarSizing
{
    /// <summary>[S-20045] The agenda: the items a new card stands.</summary>
    public const int NaturalAgendaRows = 5;

    /// <summary>[S-11540] A new agenda's width.</summary>
    public const double AgendaWidth = 300;

    /// <summary>[S-21898] A new agenda: its title bar over five items of its size, 300 by 230 for a new one.</summary>
    public static WidgetSizing AgendaSizing(CalendarAgendaConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return WidgetSizing.Of(AgendaWidth, NaturalAgendaRows * ItemSize.Optimal(ItemLayout.RowNatural(config.Drawn()), ItemGrid.Default()));
    }

    /// <summary>[S-17797] A line <paramref name="dips"/> thick on its nearest whole device pixel at <paramref name="scale"/>, never under one.</summary>
    public static double WholeLine(double dips, double scale)
    {
        var s = double.IsFinite(scale) && scale > 0 ? scale : 1;
        return Math.Max(1, Math.Round(Math.Max(0, dips) * s, MidpointRounding.AwayFromZero)) / s;
    }

    /// <summary>[S-21884] A new day: the headline over its field, 300 by 340 with its title bar.</summary>
    public static WidgetSizing DaySizing() => Card(300, 340);

    /// <summary>[S-21890] A new week: its seven tracks 300 by 230 with the title bar, its hours 770 by 430.</summary>
    public static WidgetSizing WeekSizing(CalendarWeekConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style == WeekStyle.Hours ? Card(770, 430) : Card(300, 230);
    }

    /// <summary>A body whose card is <paramref name="width"/> by <paramref name="height"/> with its title bar.</summary>
    private static WidgetSizing Card(double width, double height) => WidgetSizing.Of(width, height - HeadLayout.NaturalBand);

    // ---- [S-11544] month ------------------------------------------------------------------------------

    /// <summary>[S-11544] The weeks a month shows: six, so every month is one height (its own weeks and the next days, dimmed).</summary>
    public const int MonthWeeks = 6;

    // ---- lists and weeks ---------------------------------------------------------------------------

    /// <summary>[S-17685] The week's days: always its seven ([S-3637]: from its first day or from today).</summary>
    public const int WeekDays = CalendarPeriod.WeekDefaultDays;

    // ---- the kind ---------------------------------------------------------------------------------

    /// <summary>
    /// [S-11540]..[S-11546] [S-17683] [S-19200] The sizing of <paramref name="config"/>'s kind and style, [S-20230] with its head's
    /// band where it shows one: every style lays its items beside the head as from a card's top edge.
    /// </summary>
    public static WidgetSizing Sizing(CalendarKindConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(BodySizing(config), config.Head);
    }

    /// <summary>[S-21835] A new year whose days are numbers: all twelve, four a line.</summary>
    private static SizeDip NumbersYear
        => new(ItemSize.Optimal(YearBlock.Numbers.RoomOf(4) + (2 * FamilySpace.Inset), ItemGrid.Default()),
            ItemSize.Optimal(CalendarBar.Band + 60 + (3 * YearBlock.Numbers.PitchY), ItemGrid.Default()));

    /// <summary>The kind's own sizing, its head aside.</summary>
    public static WidgetSizing BodySizing(CalendarKindConfig config) => config switch
    {
        CalendarAgendaConfig agenda => AgendaSizing(agenda),
        CalendarYearConfig year => year.DrawsNumbers ? Card(NumbersYear.Width, NumbersYear.Height) : Card(330, 330),
        CalendarDayConfig => DaySizing(),
        CalendarWeekConfig week => WeekSizing(week),
        CalendarWidgetConfig { ListsEvents: true } => Card(910, MonthCard.LinesHeight),
        // Wide enough for each day's hours over its column.
        CalendarStripConfig => Card(StripCard.NewWidth, 230),
        CalendarWidgetConfig => Card(300, 230),
        _ => throw new ArgumentOutOfRangeException(nameof(config), config.GetType().Name, "not a calendar kind"),
    };
}
