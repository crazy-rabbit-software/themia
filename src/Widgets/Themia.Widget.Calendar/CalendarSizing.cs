using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-17797] A small year's day in DIPs: its cell, the square in it and the gap after the square, each whole device pixels.</summary>
public readonly record struct YearDay(double Cell, double Side, double Gap);

/// <summary>
/// [S-11540]..[S-11546] The calendar's sizes, each style its own and from the config alone, on the
/// family's tokens (inset 12, the period's line 24 over every style but the agenda, [S-12481], rows 28/40): what a style
/// shows is its settings'; how many of the same item (a week's days, a timeline's hours, the chosen day's rows, a day
/// cell's chip lines) is what the card holds ([S-14410], [S-14502]). Every axis takes every grid cell ([S-14500]). Pure.
/// </summary>
public static class CalendarSizing
{
    /// <summary>[S-20045] The agenda: the rows a new card stands.</summary>
    public const int NaturalAgendaRows = 6;

    /// <summary>[S-569] [S-12481] [S-12834] The period's line (a tool line) and the gap under it, over every style but the agenda: its whole-cell band.</summary>
    public static double NavLine => LineRules.NaturalBand;

    /// <summary>[S-12481] Where a style with the period's line starts its drawing: the card's inset and the line.</summary>
    public static double ContentTop => FamilySpace.ContentTop + NavLine;

    /// <summary>
    /// [S-569] [S-12834] The period's line's band from the card's top edge: the card's inset, the line and the gap under it,
    /// whole grid cells. The year, the day and the day strip lay their items from its foot as from a card's top edge.
    /// </summary>
    public static double LineBand => ItemSize.Optimal(LineRules.BandOver, ItemGrid.Default());

    /// <summary>[S-569] A style's own sizing with the period's line over it: every height its band taller.</summary>
    public static WidgetSizing Lined(WidgetSizing face)
    {
        ArgumentNullException.ThrowIfNull(face);
        static SizeDip Taller(SizeDip size) => new(size.Width, size.Height + LineBand);
        return face with { Min = Taller(face.Min), Natural = Taller(face.Natural), Max = Taller(face.Max) };
    }

    /// <summary>[S-20045] The week strip: the chosen day's rows a new card stands.</summary>
    public const int NaturalStripRows = 3;

    public const int DefaultHours = 8;

    public const int MinHours = 4;

    public const int MaxHours = 16;

    /// <summary>[S-14810] The rows a day's list and the week strip are made for at their largest.</summary>
    public const int MostDayRows = 12;

    /// <summary>[S-11540] The agenda's widths: a row's start, title and colour bar read from 260.</summary>
    public static KitWidths AgendaWidths { get; } = new(260, 300, 520);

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
    /// the heading showed).
    /// </summary>
    public static WidgetSizing AgendaSizing(CalendarAgendaConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var shown = AgendaShown(config);
        var kit = KitSizing.Sizing(shown, addFooter: false, AgendaWidths);
        var least = KitSizing.Parts(shown, addFooter: false) + (2 * ItemSize.Optimal(shown.RowNatural, ItemGrid.Default()));
        return kit with
        {
            Min = new SizeDip(kit.Min.Width, least),
            Natural = new SizeDip(kit.Natural.Width, Math.Max(kit.Natural.Height, least)),
        };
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

        // [S-15789] Its least is one month's cell (WR-14: "a list's least is one item"), [S-17795] as many whole cells across
        // as its period's line needs to hold the year and both arrows whole (at one cell, 80, the year read "2…" between
        // them): whole cells, so the months still reach the card's right edge at its least.
        var least = new SizeDip(Math.Ceiling((YearLineWidth - LayoutMath.Tolerance) / cell.Width) * cell.Width, cell.Height);
        return WidgetSizing.Range(least, new SizeDip(fit.Columns * cell.Width, fit.Rows * cell.Height), new SizeDip(fit.Columns * cell.Width, fit.Rows * cell.Height));
    }

    /// <summary>
    /// [S-17795] The width the year's period's line needs, whole cells on the default grid: the card's inset either side, the
    /// year's four figures in the line's Body and back and forward beside it as the line lays them (<see cref="LineRules.Needs"/>).
    /// </summary>
    public static double YearLineWidth
    {
        get
        {
            LinePart[] arrows = [new(LinePartKind.Button, FamilyShape.LineButton, Paired: true), new(LinePartKind.Button, FamilyShape.LineButton, Paired: true)];
            var line = LineRules.Needs(FamilyType.EstimateWidth(FamilyType.Body, 4), arrows, [true, true]);
            return ItemGrid.Default().Whole((2 * FamilySpace.Inset) + line);
        }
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

    // ---- [S-11543] day --------------------------------------------------------------------------------

    /// <summary>[S-11543] An hour of a timeline the config sizes: a row of the family's.</summary>
    public const double Hour = FamilyShape.Row1;

    /// <summary>[S-11543] The day's band: one line, its item's own bar, or chips shared among several; none on a day without.</summary>
    public static DayBandFit DayBand(int items)
        => items <= 0 ? new DayBandFit(0, 0, false) : new DayBandFit(1, CalendarFit.DayBar, items > 1);

    /// <summary>[S-15671] A day's hours: a timeline never shows more.</summary>
    public const int HoursInDay = 24;

    /// <summary>
    /// [S-11543] [S-14502] [S-14810] [S-15671] The hours a timeline <paramref name="available"/> tall shows: every one it
    /// reaches at an hour's one fixed size (a row's optimal, whole cells), the last cut by the card's foot,
    /// <see cref="MinHours"/>..<see cref="HoursInDay"/> (the hours follow the card: a taller one shows more of the day).
    /// </summary>
    public static int HoursIn(double available, ItemGrid grid) => ItemSize.Count(available, Hour, grid, 1, HoursInDay);

    /// <summary>
    /// [S-15671] The day's hour rows in a room <paramref name="available"/> tall, from the first row's top to the card's foot:
    /// each an item at an hour's one fixed size, touching, every one the room reaches (<see cref="HoursIn"/>), the last cut by
    /// the foot, every edge on a whole device pixel.
    /// </summary>
    public static RowReach DayHours(double available, ItemGrid grid)
    {
        var room = double.IsFinite(available) ? Math.Max(0, available) : 0;
        return new RowReach(ItemSize.Optimal(Hour, grid), HoursIn(room, grid), grid.Raster) { Room = room };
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
        return WidgetSizing.Range(new(240, DayOver + hour), new(300, DayOver + (DefaultHours * hour)), new(480, DayOver + (MaxHours * hour)));
    }

    // ---- [S-11544] month ------------------------------------------------------------------------------

    /// <summary>[S-11544] The weeks a month shows: six, so every month is one height (its own weeks and the next days, dimmed).</summary>
    public const int MonthWeeks = 6;

    /// <summary>[S-11547] A day cell with titles: its padding and its number's line, over which the chip lines go.</summary>
    public static double MonthNumberLine => CalendarFit.MonthCellChrome + FamilyType.Caption.LineHeight;

    /// <summary>[S-11547] [S-17794] A column of the month with titles: at least where a chip line reads (WR-9).</summary>
    public static double MonthTitleColumn => ChipReadsColumn;

    /// <summary>
    /// [S-17794] The least letters of a title that make a chip line readable (WR-9, owner 2026-11-20: "A day cell keeps its
    /// small marks until it clearly holds a readable chip line"): eight, a word ("Standup", "Brunch w"); at the least sizes
    /// the audit read three or four ("Bru…", "Spri…") as no readable line.
    /// </summary>
    public const int ChipReadsLetters = 8;

    /// <summary>
    /// [S-17794] What a chip line takes besides its title, the widest of the calendar's chips (a meeting's line in the month):
    /// its 4 from the day's edge at both ends, its padding of 4 at both ends, its dot and the 4 after it.
    /// </summary>
    public const double ChipChrome = (2 * FamilySpace.S1) + (2 * FamilySpace.S1) + CalendarFit.Dot + FamilySpace.S1;

    /// <summary>
    /// [S-17794] The one width from which a day's column holds a readable chip line: its chrome and
    /// <see cref="ChipReadsLetters"/> Caption letters. The month with titles and the week with columns, whose faces are
    /// chips at every size (WR-18, [S-17681]), are never narrower: their least column is this.
    /// </summary>
    public static double ChipReadsColumn => ChipChrome + FamilyType.EstimateWidth(FamilyType.Caption, ChipReadsLetters);

    /// <summary>[S-11547] [S-16448] A new month with titles' column: wide enough for a chip that reads (<see cref="CalendarFit.ChipReadsFrom"/>).</summary>
    public const double MonthNaturalColumn = CalendarFit.ChipReadsFrom;

    /// <summary>[S-11547] The widest a month with titles' column grows.</summary>
    public const double MonthWidestColumn = 180;

    /// <summary>
    /// [S-12832] [S-14101] [S-14500] What stands over a month's weeks, each part whole grid cells from the card's top edge
    /// as the month lays it (<see cref="MonthLayouts.Plan"/>): the period's line with the card's inset over it, the weekday
    /// line.
    /// </summary>
    public static double MonthOver
        => ItemSize.Optimal(LineRules.BandOver, ItemGrid.Default()) + ItemSize.Optimal(FamilyType.Caption.LineHeight, ItemGrid.Default());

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
            double Weeks(int lines) => MonthOver + (MonthWeeks * ItemSize.Optimal(MonthNumberLine + (lines * CalendarFit.ChipLine), grid));
            return WidgetSizing.Range(
                new(grid.Whole(7 * MonthTitleColumn), Weeks(MonthPlan.MinLines)),
                new(7 * MonthNaturalColumn, Weeks(MonthPlan.DefaultLines)),
                new(7 * MonthWidestColumn, Weeks(MonthPlan.MaxLines)));
        }

        var week = MonthOver + (MonthWeeks * ItemSize.Optimal(FamilyShape.Row1, grid));

        // [S-15798] Its least is where a day's number is still read (WR-14: "sized down to where its smallest text is still
        // read"): a Caption number line of 16 in the cell's 4 over and under, in a column its two figures fit across;
        // [S-17680] the dots' own room under it (WR-20).
        var least = new SizeDip(
            grid.Whole((7 * (2 * FamilySpace.S1 + (2 * MonthLayouts.FigureAdvance * FamilyType.Caption.FontSize))) + 1),
            grid.Whole(MonthOver + (MonthWeeks * MonthLayouts.LeastDotRow)));
        return WidgetSizing.Range(least, new(300, week), new(420, week));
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

    /// <summary>[S-11545] The day strip's height over the chosen day's rows: its band on the default grid (100).</summary>
    public static double WeekRowsOver => StripBand(ItemGrid.Default());

    /// <summary>
    /// [S-11546] [S-17793] The week with titles' height over its hours: the card's inset and the period's line, the heads, the
    /// band's one line (whole cells on the default grid: the hours under it stand on grid lines and run to the card's foot).
    /// </summary>
    public static double WeekHoursOver => ContentTop + WeekHead + CalendarFit.ChipLine;

    /// <summary>[S-17793] The week's hour labels' column: the card's inset and the labels, the hour rows' own padding.</summary>
    public const double WeekGutter = FamilySpace.Inset + HourLabels;

    /// <summary>[S-14410] A day's column in the day strip: its weekday's letters over its number and its marks.</summary>
    public const double StripColumn = 40;

    /// <summary>[S-17685] The week's days: always its seven ([S-3637]: from its first day or from today).</summary>
    public const int WeekDays = CalendarPeriod.WeekDefaultDays;

    /// <summary>[S-17685] [S-17794] The least a column of the week with columns is: where a chip line reads (WR-9).</summary>
    public static double WeekLeastColumn => ChipReadsColumn;

    /// <summary>[S-17685] The widest a week's column is at a new card's largest.</summary>
    public const double WeekWidestColumn = 2 * WeekTitleColumn;

    /// <summary>[S-17685] The widest a strip's column is at a new card's largest.</summary>
    public const double StripWidestColumn = 3 * StripColumn;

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
        return WidgetSizing.Range(
            new(grid.Whole(WeekWidth(WeekLeastColumn, strip: false)), WeekHoursOver + (MinHours * hour)),
            new(WeekWidth(WeekTitleColumn, strip: false), WeekHoursOver + (WeekNaturalHours * hour)),
            new(WeekWidth(WeekWidestColumn, strip: false), WeekHoursOver + (MaxHours * hour)));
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
        return Lined(WidgetSizing.Range(
            new(WeekWidth(column, strip: true), WeekRowsOver + row),
            new(WeekWidth(column, strip: true), WeekRowsOver + (NaturalStripRows * row)),
            new(WeekWidth(StripWidestColumn, strip: true), WeekRowsOver + (MostDayRows * row))));
    }

    // ---- [S-17686] the day's list ------------------------------------------------------------------

    /// <summary>[S-17686] The day's list: the rows a new card stands.</summary>
    public const int NaturalDayRows = 5;

    /// <summary>
    /// [S-17686] The day's list under the period's line: its rows (the agenda's one-line rows, [S-2285]) at their one size
    /// from the line's foot, five of them a new card's height, the agenda's widths (260..520, a new one 300);
    /// as many rows as the card reaches show, the last cut by its foot.
    /// </summary>
    public static WidgetSizing DayListSizing(CalendarDayConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var row = ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default());
        return Lined(WidgetSizing.Range(
            new(AgendaWidths.Min, row),
            new(AgendaWidths.Natural, NaturalDayRows * row),
            new(AgendaWidths.Max, MostDayRows * row)));
    }

    // ---- the kind ---------------------------------------------------------------------------------

    /// <summary>[S-11540]..[S-11546] [S-17683] [S-19200] The sizing of <paramref name="config"/>'s kind and style.</summary>
    public static WidgetSizing Sizing(CalendarKindConfig config) => config switch
    {
        CalendarAgendaConfig agenda => AgendaSizing(agenda),
        CalendarYearConfig year => Lined(YearSizing(year.DrawsNumbers)),
        CalendarDayConfig day => day.Lists ? DayListSizing(day) : Lined(DaySizing()),
        CalendarWeekConfig week => WeekSizing(week),
        CalendarStripConfig strip => StripSizing(strip),
        CalendarWidgetConfig month => MonthSizing(month.ListsEvents),
        _ => throw new ArgumentOutOfRangeException(nameof(config), config?.GetType().Name, "not a calendar kind"),
    };
}
