using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-17797] A small year's day in DIPs: its cell, the square in it and the gap after the square, each whole device pixels.</summary>
public readonly record struct YearDay(double Cell, double Side, double Gap);

/// <summary>
/// [S-11540]..[S-11546] The calendar's sizes, each style its own and from the config alone, on the
/// family's tokens (inset 12, the head over every style, [S-20230], rows 28/40): what a style
/// shows is its settings'; how many of the same item (a week's days, a timeline's hours, the chosen day's rows, a day
/// cell's chip lines) is what the card holds ([S-14410], [S-14502]). Every axis takes every grid cell ([S-14500]). Pure.
/// </summary>
public static class CalendarSizing
{
    /// <summary>[S-20045] The agenda: the rows a new card stands.</summary>
    public const int NaturalAgendaRows = 6;

    /// <summary>[S-20045] The week strip: the chosen day's rows a new card stands.</summary>
    public const int NaturalStripRows = 3;

    public const int DefaultHours = 8;

    public const int MinHours = 4;

    public const int MaxHours = 16;

    /// <summary>[S-11540] A new agenda's width.</summary>
    public const double AgendaWidth = 300;

    public static int ClampHours(int hours) => Math.Clamp(hours, MinHours, MaxHours);

    /// <summary>[S-11540] The agenda's rows as drawn, in their lines.</summary>
    public static KitRowsChoice AgendaShown(CalendarAgendaConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return new KitRowsChoice(NaturalAgendaRows, KitSizing.ClampLines(config.Lines));
    }

    /// <summary>
    /// [S-11540] [S-17796] The agenda: the kit list's sizing of its rows, its least its first item in view (WR-14: "a list's
    /// least is one item"): the day's heading, a row of the list's own pitch, and one event's row under it (at one row only
    /// the heading showed), under the head ([S-20230]).
    /// </summary>
    public static WidgetSizing AgendaSizing(CalendarAgendaConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var shown = AgendaShown(config);
        var kit = KitSizing.Sizing(shown, addFooter: false, AgendaWidth);
        var least = KitSizing.Parts(shown, addFooter: false) + (2 * ItemSize.Optimal(shown.RowNatural, ItemGrid.Default()));
        return WidgetSizing.Of(kit.Natural.Width, Math.Max(kit.Natural.Height, least));
    }

    // ---- [S-11542] year ------------------------------------------------------------------------

    /// <summary>[S-11542] A small year's day: a square.</summary>
    public const double YearSquare = FamilySpace.S2;

    /// <summary>
    /// [S-17797] A small year's day on whole device pixels at <paramref name="scale"/> (owner, 2026-12-09: "the year calendar also
    /// does not look pixel perfect, i mean the individual day cells"): the cell (<paramref name="cell"/> DIPs) a whole count of
    /// pixels, the gap between two squares the hairline on its nearest whole pixel (never under one), the square the rest; so every
    /// square is the same pixels wide and every gap the same, at 100 % 7 and 1, at 150 % 10 and 2, at 200 % 14 and 2.
    /// </summary>
    public static YearDay YearDayOn(double cell, double scale)
    {
        var s = double.IsFinite(scale) && scale > 0 ? scale : 1;
        var pixels = Math.Max(2, Math.Round(Math.Max(0, cell) * s, MidpointRounding.AwayFromZero));
        var gap = Math.Min(pixels - 1, WholeLine(FamilyShape.Hairline, s) * s);
        return new YearDay(pixels / s, (pixels - gap) / s, gap / s);
    }

    /// <summary>[S-17797] A line <paramref name="dips"/> thick on its nearest whole device pixel at <paramref name="scale"/>, never under one.</summary>
    public static double WholeLine(double dips, double scale)
    {
        var s = double.IsFinite(scale) && scale > 0 ? scale : 1;
        return Math.Max(1, Math.Round(Math.Max(0, dips) * s, MidpointRounding.AwayFromZero)) / s;
    }

    /// <summary>
    /// [S-15780] The padding inside a month's cell round its small month: the cells stand edge to edge (WR-3), the inset's
    /// place is theirs.
    /// </summary>
    public const double YearPad = FamilySpace.S2;

    /// <summary>[S-11542] What a year draws: always twelve months (a new one 4 × 3); squares, or with <paramref name="numbers"/> the numbers under the weekday letters.</summary>
    public static YearFit Year(bool numbers)
        => numbers
            ? new YearFit(12, 4, 3, FamilyType.Caption.LineHeight, true, true)
            : new YearFit(12, 4, 3, YearSquare, false, false);

    /// <summary>[S-11542] A small month at its own size: its name over its six weeks (and the weekday letters with numbers).</summary>
    public static SizeDip YearMonth(YearFit fit)
    {
        ArgumentNullException.ThrowIfNull(fit);
        return new SizeDip(7 * fit.DayCell, FamilyType.Caption.LineHeight + ((fit.Weekdays ? 7 : 6) * fit.DayCell));
    }

    /// <summary>[S-15780] A month's cell, its one size: its small month and the padding round it, whole grid cells.</summary>
    public static SizeDip YearCell(YearFit fit)
    {
        var month = YearMonth(fit);
        var grid = ItemGrid.Default();
        return new SizeDip(ItemSize.Optimal(month.Width + (2 * YearPad), grid), ItemSize.Optimal(month.Height + (2 * YearPad), grid));
    }

    /// <summary>
    /// [S-11542] [S-15780] The year at a new card's size: its months' cells 4 × 3, touching from the card's top edge. The
    /// card's size is the user's (no Size setting, [S-2449] retired): a larger card shows more of the months a line
    /// (<see cref="YearCells"/>), never larger months.
    /// </summary>
    public static WidgetSizing YearSizing(bool numbers)
    {
        var fit = Year(numbers);
        var cell = YearCell(fit);

        return WidgetSizing.Of(fit.Columns * cell.Width, fit.Rows * cell.Height);
    }

    /// <summary>
    /// [S-15780] The twelve months in a box <paramref name="width"/> × <paramref name="height"/> (the card's, from its top
    /// edge) on <paramref name="grid"/> (docs/WIDGET-RULES.md WR-4, WR-6; replaces [S-15672], whose months shared the card and
    /// grew with it: WR-9's grid of the card is the month's alone): each month's cell its one size (its small month and the
    /// padding round it in whole grid cells) at every size of the card, the cells touching from the card's left and top edges,
    /// as many a line as the width holds whole (1..12, [S-16438]: no month in a line's middle cut by the right edge while
    /// later months stand under it, WR-4), the months in reading order on as many lines as they take, the last line the
    /// card reaches cut by its foot.
    /// </summary>
    public static CellReach YearCells(YearFit fit, double width, double height, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(fit);
        var month = YearMonth(fit);
        return ItemSize.Wrapped(width, height, month.Width + (2 * YearPad), month.Height + (2 * YearPad), grid, 1, fit.Months);
    }

    /// <summary>
    /// [S-20825] The first month (1..12) a card holding <paramref name="shown"/> of the twelve, <paramref name="across"/> a line,
    /// draws: whole lines of the year, <paramref name="month"/>'s among them, none of them empty.
    /// </summary>
    public static int YearFrom(int shown, int across, int month)
    {
        shown = Math.Clamp(shown, 1, 12);
        across = Math.Clamp(across, 1, shown);
        if (shown == 12)
        {
            return 1;
        }

        var line = (Math.Clamp(month, 1, 12) - 1) / across;
        var held = shown / across;
        return Math.Clamp(((line - held + 1) * across) + 1, 1, 13 - shown);
    }

    /// <summary>
    /// [S-20825] How many months a line has where <paramref name="columns"/> stand across and <paramref name="lines"/> down: where
    /// all twelve stand, the most that leaves every line even (6 + 6, 4 + 4 + 4, never 10 + 2); else every one that stands.
    /// </summary>
    public static int YearAcross(int columns, int lines)
    {
        columns = Math.Clamp(columns, 1, 12);
        for (var across = columns; across >= 1; across--)
        {
            if (12 % across == 0 && 12 / across <= lines)
            {
                return across;
            }
        }

        return columns;
    }

    // ---- [S-11543] day --------------------------------------------------------------------------------

    /// <summary>[S-11543] An hour of a timeline the config sizes: a row of the family's.</summary>
    public const double Hour = FamilyShape.Row1;

    /// <summary>[S-11543] The day's band: one line, its item's own bar, or chips shared among several; none on a day without.</summary>
    public static DayBandFit DayBand(int items)
        => items <= 0 ? new DayBandFit(0, 0, false) : new DayBandFit(1, CalendarFit.DayBar, items > 1);

    /// <summary>[S-15671] A day's hours: a timeline never shows more.</summary>
    public const int HoursInDay = 24;

    /// <summary>
    /// [S-11543] [S-14502] [S-15671] [S-20822] The hours a timeline <paramref name="available"/> tall shows: the whole ones it
    /// holds at an hour's least (a row's optimal, whole cells), 1..<see cref="HoursInDay"/> (the hours follow the card: a
    /// taller one shows more of the day).
    /// </summary>
    public static int HoursIn(double available, ItemGrid grid)
        => double.IsFinite(available) ? Math.Clamp((int)Math.Floor((available + LayoutMath.Tolerance) / ItemSize.Optimal(Hour, grid)), 1, HoursInDay) : 1;

    /// <summary>
    /// [S-15671] [S-20822] The day's hour rows in a room <paramref name="available"/> tall, from the first row's top to the card's
    /// foot: whole hours alike (<see cref="HoursIn"/>), touching, sharing the room, so none is cut by the foot and nothing is
    /// left under the last; every edge on a whole device pixel.
    /// </summary>
    public static RowReach DayHours(double available, ItemGrid grid)
    {
        var room = double.IsFinite(available) ? Math.Max(0, available) : 0;
        var hours = HoursIn(room, grid);
        return new RowReach(Math.Max(ItemSize.Optimal(Hour, grid), room / hours), hours, grid.Raster) { Room = room };
    }

    /// <summary>
    /// [S-15671] [S-15789] The day's band row over its hours: a row of the day's one size (an hour's, whole cells on
    /// <paramref name="grid"/>, WR-6) on the card's top edge, its line centred in it, the inset its own padding; taller only
    /// where its lines need it; none without an all-day item.
    /// </summary>
    public static double DayBandRow(DayBandFit band, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(band);
        return band.Lines > 0 ? ItemSize.Optimal(Math.Max(Hour, band.Lines * band.LineHeight), grid) : 0;
    }

    /// <summary>[S-11543] [S-15671] The day's height over its hours: its band row on the card's top edge (the hours run to the foot).</summary>
    public static double DayOver => DayBandRow(DayBand(1), ItemGrid.Default());

    /// <summary>
    /// [S-11543] [S-14500] [S-15789] The day: 240..480 wide (a new one 300), its height <see cref="DefaultHours"/> hours, its
    /// least one (WR-14: "a list's least is one item"), at most 16 a new card's largest.
    /// </summary>
    public static WidgetSizing DaySizing()
    {
        var hour = ItemSize.Optimal(Hour, ItemGrid.Default());
        return WidgetSizing.Of(300, DayOver + (DefaultHours * hour));
    }

    // ---- [S-11544] month ------------------------------------------------------------------------------

    /// <summary>[S-11544] The weeks a month shows: six, so every month is one height (its own weeks and the next days, dimmed).</summary>
    public const int MonthWeeks = 6;

    /// <summary>[S-11547] A day cell with titles: its padding and its number's line, over which the chip lines go.</summary>
    public static double MonthNumberLine => CalendarFit.MonthCellChrome + FamilyType.Caption.LineHeight;

    /// <summary>[S-11547] [S-16448] A new month with titles' column: wide enough for a chip that reads (<see cref="CalendarFit.ChipReadsFrom"/>).</summary>
    public const double MonthNaturalColumn = CalendarFit.ChipReadsFrom;

    /// <summary>
    /// [S-12832] [S-14101] [S-14500] What stands over a month's weeks beside the head, whole grid cells as the month lays it
    /// (<see cref="MonthLayouts.Plan"/>): the weekday line.
    /// </summary>
    public static double MonthOver
        => ItemSize.Optimal(FamilyType.Caption.LineHeight, ItemGrid.Default());

    /// <summary>
    /// [S-11544] The month with dots: seven columns of 260 / 7 at least (a new one the least), its weekday letters and six
    /// weeks of 28 at least. [S-11547] With titles: seven columns of 56 at least (a new one 100, where a chip leads with its
    /// time), six weeks of a number line and a new one's chip lines. [S-14101] [S-14500] (owner, 2026-11-20: "the calendar
    /// does not always stretch the contents to the top and bottom although it would be easily possible"): every cell
    /// between, the days' columns and the weeks sharing the card evenly, its chip lines what a week holds.
    /// </summary>
    public static WidgetSizing MonthSizing(bool events)
    {
        var grid = ItemGrid.Default();
        if (events)
        {
            return WidgetSizing.Of(7 * MonthNaturalColumn, MonthOver + (MonthWeeks * ItemSize.Optimal(MonthNumberLine + (MonthPlan.DefaultLines * CalendarFit.ChipLine), grid)));
        }

        return WidgetSizing.Of(300, MonthOver + (MonthWeeks * ItemSize.Optimal(FamilyShape.Row1, grid)));
    }

    // ---- [S-11545] [S-11546] week -------------------------------------------------------------------

    /// <summary>[S-11546] A column of the week with titles: at least this wide ([S-2281]).</summary>
    public const double WeekTitleColumn = CalendarFit.WeekTitlesFrom;

    /// <summary>[S-11546] The hour labels' column beside the week's grid: "07:00".</summary>
    public const double HourLabels = 44;

    /// <summary>[S-11545] The most a day's marks take: three marks 4 apart, then a Caption line for its "+n".</summary>
    public static double MarksRoom => CalendarFit.MarksHeight([CalendarFit.WeekMarks + 1]);

    /// <summary>[S-11545] A column's head: its weekday line over its number and the family's 4.</summary>
    public static double WeekHead => FamilyType.Caption.LineHeight + FamilyType.BodyStrong.LineHeight + FamilySpace.S1;

    /// <summary>[S-11545] The day strip: the heads over the most the marks take.</summary>
    public static double Strip => WeekHead + MarksRoom;

    /// <summary>
    /// [S-11545] [S-12815] The day strip's band on <paramref name="grid"/>: its day items from the card's top edge, their heads
    /// at the card's inset over their marks, grown to end on a grid line, the chosen day's rows right under it.
    /// </summary>
    public static double StripBand(ItemGrid grid) => grid.Whole(FamilySpace.Inset + Strip);

    /// <summary>[S-20833] The lowest strip: 2 over its heads and as much under three marks; its "+n" from <see cref="CountedStrip"/> on.</summary>
    public static double LeastStrip => WeekHead + CalendarFit.MarksHeight([CalendarFit.WeekMarks]) + FamilySpace.S1;

    /// <summary>[S-20833] The lowest strip that says how many more a day has under its marks.</summary>
    public static double CountedStrip => Strip + FamilySpace.S1;

    /// <summary>[S-20833] The least height under the strip that one line of the chosen day's next event stands in, as far from the foot as the head is from the top.</summary>
    public const double StripLine = 28;

    /// <summary>[S-20839] A new strip's height beside its head: its band and its chosen day's rows.</summary>
    public static double StripNatural => WeekRowsOver + (NaturalStripRows * ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default()));

    /// <summary>
    /// [S-20833] The strip's band in a card <paramref name="height"/> tall (<see cref="StripBand"/> where that and a line under it
    /// stand; else the whole card) and the room over its heads: the card's inset, less in a lower card.
    /// </summary>
    public static (double Band, double Top) StripIn(double height, ItemGrid grid)
    {
        var whole = StripBand(grid);
        if (height + LayoutMath.Tolerance >= whole + StripLine)
        {
            return (whole, FamilySpace.Inset);
        }

        // The inset over the heads gives the line its room before the line leaves.
        if (height + LayoutMath.Tolerance >= CountedStrip + StripLine)
        {
            var band = height - StripLine;
            return (band, FamilySpace.Inset * (band - Strip) / (whole - Strip));
        }

        var held = height + LayoutMath.Tolerance >= CountedStrip ? Strip : LeastStrip - FamilySpace.S1;
        return (height, Math.Clamp((height - held) / 2, FamilySpace.S1 / 2, FamilySpace.Inset + FamilySpace.S1));
    }

    /// <summary>
    /// [S-20834] The room of a list whose <paramref name="lines"/> lines, <paramref name="pitch"/> each, run past it, without the
    /// sliver of a last line (<see cref="ItemSize.IsSliver"/>): that little stays free at the foot.
    /// </summary>
    public static double Unslivered(double room, double pitch, int lines)
    {
        if (!(pitch > 0) || !double.IsFinite(room) || (lines * pitch) <= room + LayoutMath.Tolerance)
        {
            return room;
        }

        var over = room % pitch;
        return ItemSize.IsSliver(over, pitch) && room > pitch ? room - over : room;
    }

    /// <summary>[S-11545] The day strip's height over the chosen day's rows: its band on the default grid (100).</summary>
    public static double WeekRowsOver => StripBand(ItemGrid.Default());

    /// <summary>
    /// [S-11546] [S-17793] The week with titles' height over its hours beside the head: the days' heads, the
    /// band's one line (whole cells on the default grid: the hours under it stand on grid lines and run to the card's foot).
    /// </summary>
    public static double WeekHoursOver => ItemGrid.Default().Whole(WeekHead + CalendarFit.ChipLine);

    /// <summary>[S-17793] The week's hour labels' column: the card's inset and the labels, the hour rows' own padding.</summary>
    public const double WeekGutter = FamilySpace.Inset + HourLabels;

    /// <summary>[S-14410] A day's column in the day strip: its weekday's letters over its number and its marks.</summary>
    public const double StripColumn = 40;

    /// <summary>[S-17685] The week's days: always its seven ([S-3637]: from its first day or from today).</summary>
    public const int WeekDays = CalendarPeriod.WeekDefaultDays;

    /// <summary>
    /// [S-14410] [S-15780] [S-17685] [S-17793] The width the week takes with its seven columns <paramref name="column"/> wide:
    /// with columns the hour labels' column (<see cref="WeekGutter"/>) and the days to the card's right edge; the strip its
    /// days alone, edge to edge.
    /// </summary>
    public static double WeekWidth(double column, bool strip)
        => strip ? WeekDays * column : WeekGutter + (WeekDays * column);

    /// <summary>[S-17685] A new week's hours: six, so its large check (twice it) and its least stand on one work area.</summary>
    public const int WeekNaturalHours = 6;

    /// <summary>
    /// [S-11546] [S-17685] The week: its seven days as columns at every size (WR-18: a week is its seven days), sharing the
    /// card's width as the month's do (a grid of the card, WR-9): 96 a column new (728), from where a chip reads ([S-17794],
    /// 620); its height its hours (a new one 6), every hour its one size, as many as the card reaches.
    /// </summary>
    public static WidgetSizing WeekSizing(CalendarWeekConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var grid = ItemGrid.Default();
        var hour = ItemSize.Optimal(Hour, grid);
        return WidgetSizing.Of(WeekWidth(WeekTitleColumn, strip: false), WeekHoursOver + (WeekNaturalHours * hour));
    }

    /// <summary>
    /// [S-11545] [S-19200] The week strip: its seven days at every size, 40 a column new and least (280), its height its chosen
    /// day's rows (three in a new one), as many as the card reaches.
    /// </summary>
    public static WidgetSizing StripSizing(CalendarStripConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var grid = ItemGrid.Default();
        var row = ItemSize.Optimal(FamilyShape.Row1, grid);
        var column = ItemSize.Optimal(StripColumn, grid);
        return WidgetSizing.Of(WeekWidth(column, strip: true), WeekRowsOver + (NaturalStripRows * row));
    }

    // ---- [S-17686] the day's list ------------------------------------------------------------------

    /// <summary>[S-17686] The day's list: the rows a new card stands.</summary>
    public const int NaturalDayRows = 5;

    /// <summary>
    /// [S-17686] The day's list under the head: its rows (the agenda's one-line rows, [S-2285]) at their one size
    /// from the head's foot, five of them a new card's height, the agenda's widths (260..520, a new one 300);
    /// as many rows as the card reaches show, the last cut by its foot.
    /// </summary>
    public static WidgetSizing DayListSizing(CalendarDayConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var row = ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default());
        return WidgetSizing.Of(AgendaWidth, NaturalDayRows * row);
    }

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

    /// <summary>The kind's own sizing, its head aside.</summary>
    public static WidgetSizing BodySizing(CalendarKindConfig config) => config switch
    {
        CalendarAgendaConfig agenda => AgendaSizing(agenda),
        CalendarYearConfig year => YearSizing(year.DrawsNumbers),
        CalendarDayConfig day => day.Lists ? DayListSizing(day) : DaySizing(),
        CalendarWeekConfig week => WeekSizing(week),
        CalendarStripConfig strip => StripSizing(strip),
        CalendarWidgetConfig month => MonthSizing(month.ListsEvents),
        _ => throw new ArgumentOutOfRangeException(nameof(config), config.GetType().Name, "not a calendar kind"),
    };
}
