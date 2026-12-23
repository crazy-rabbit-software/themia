using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-20820] What a calendar's card shows at its size, the richest first.</summary>
public enum CalendarForm
{
    /// <summary>The kind's own face under its head: the period, back and forward, the search.</summary>
    Headed,

    /// <summary>The face alone, from the card's top edge: the head gives its room to it.</summary>
    Bare,

    /// <summary>The week as one row of seven days.</summary>
    WeekRow,

    /// <summary>[S-20828] The week as one column of seven days.</summary>
    WeekColumn,

    /// <summary>The one thing it is about: today, or the next events (<see cref="EventCells"/>).</summary>
    Headline,
}

/// <summary>[S-20820] The faces the calendar kinds draw.</summary>
public enum CalendarFaceKind
{
    Month,
    Hours,
    Strip,
    Week,
    Year,
    Rows,

    /// <summary>[S-20829] A list or a timeline too narrow for its rows: its events with their times over their names.</summary>
    Cells,
}

/// <summary>[S-20820] A calendar's form in its card, the face it draws there and what its head has room for.</summary>
public readonly record struct CalendarShape(CalendarForm Form, CalendarFaceKind Face, bool Arrows, bool Search);

/// <summary>[S-20821] How one day stands in a cell of its own: of the week's row or column, or alone in its card.</summary>
public enum DayCellForm
{
    /// <summary>The weekday over the number over the day's dots.</summary>
    Marked,

    /// <summary>The weekday, the number and the dots beside each other: a low, wide cell.</summary>
    Line,

    /// <summary>The weekday beside the number.</summary>
    Beside,

    /// <summary>The weekday over the number.</summary>
    Named,

    /// <summary>The number alone.</summary>
    Number,
}

/// <summary>[S-20821] A day's cell as laid: its form and the sizes of its number and of its weekday's letters.</summary>
public readonly record struct DayCell(DayCellForm Form, double Number, double Letters);

/// <summary>
/// [S-20820] The calendars' forms by size (WR-156, WR-157), as data over <see cref="FormFit"/>: each kind's face under its head
/// where both fit, without the head where only the face does, the week as one row or one column where seven days fit but no
/// face, and else the headline. A face is items of one size, never scaled, so a form's need is the least card that holds one
/// whole unit of it at the text floor (<see cref="Least"/>). Each form holds everything the next one shows. Pure.
/// </summary>
public static class CalendarForms
{
    /// <summary>[S-20839] The least hours a day's timeline is worth: half a working day; under it the next events say more.</summary>
    public const int LeastHours = 5;

    /// <summary>[S-20824] A day's column of the week's hours is never narrower: an event's block holds about five letters of its name.</summary>
    public const double LeastDay = 52;

    /// <summary>[S-20829] The narrowest a row says an event's name and its time beside it; narrower, its cells (<see cref="EventCells"/>).</summary>
    public const double TimedRowWidth = 170;

    /// <summary>[S-20824] The hour labels' column in a narrow week: "07".</summary>
    public const double NarrowGutter = FamilySpace.Inset + 24;

    /// <summary>[S-20822] A timeline of one day needs this beside its hours.</summary>
    public const double LeastHoursWidth = 110;

    /// <summary>[S-20824] The hours a tall week strip shows under it at least, in place of the chosen day's rows.</summary>
    public const int StripHours = 8;

    /// <summary>The narrowest card seven days stand in a row in, each number whole.</summary>
    public static double LeastWeek => 7 * MonthLayouts.LeastCellWidth;

    /// <summary>[S-20828] The lowest card seven days stand under each other in, each number whole, and the narrowest.</summary>
    public static double LeastWeekHeight => 7 * MonthLayouts.LeastCellHeight;

    /// <summary>[S-20828] A week's day as narrow as it stands beside the mark of a failed sync: its two figures, a pixel more at either side.</summary>
    private const double TightDay = 13;

    /// <summary>
    /// [S-20839] What the body of <paramref name="config"/>'s kind needs under a head: as much as it takes to show no less than it
    /// showed without one. A list, the strip and the week's strip from a new card's height up; a month with its dots; a day's
    /// timeline with its band and its least hours. A head too narrow for its widest title <paramref name="title"/> (beside the mark
    /// of a failed sync, <paramref name="marked"/>) has none.
    /// </summary>
    public static HeadItem Need(CalendarKindConfig config, double title, bool marked = false)
    {
        ArgumentNullException.ThrowIfNull(config);
        var squares = CalendarSizing.YearCell(CalendarSizing.Year(numbers: false));
        var hour = ItemSize.Optimal(CalendarSizing.Hour, ItemGrid.Default());
        var (across, down) = config switch
        {
            CalendarYearConfig => (squares.Width, squares.Height),
            CalendarAgendaConfig or CalendarDayConfig { Lists: true } => (EventCells.CellWidth, CalendarSizing.BodySizing(config).Natural.Height),
            CalendarDayConfig => (LeastHoursWidth, CalendarSizing.DayOver + (LeastHours * hour)),
            CalendarStripConfig or CalendarWeekConfig => (EventCells.CellWidth, CalendarSizing.StripNatural),
            _ => (LeastWeek, MonthLayouts.LeastHeadedMonth),
        };
        var mark = marked && config is not CalendarYearConfig ? HeadMark : 0;
        return new HeadItem(Math.Max(across, HeadWidth(title * TitleShare, buttons: 0) + mark), down, Own: true);
    }

    /// <summary>What a head keeps free for the mark of a failed sync: its glyph and the family's 8 and 4.</summary>
    private const double HeadMark = FamilyShape.Icon + FamilySpace.S2 + FamilySpace.S1;

    /// <summary>
    /// [S-20839] Whether a strip's chosen day stands in rows under it: from a new strip's height and a row's width. A week wide enough
    /// for its hours keeps the cells until they come, which say the same events.
    /// </summary>
    public static bool StripRows(CalendarKindConfig config, double width, double height)
        => width >= TimedRowWidth && height + LayoutMath.Tolerance >= Full(config)
            && !(config is CalendarWeekConfig && width + LayoutMath.Tolerance >= LeastWeekHours);

    /// <summary>[S-20839] The height from which the kind stands as in a new card: its body's need, under its head where it has one.</summary>
    public static double Full(CalendarKindConfig config) => Need(config, 0).Height + (config.Head.Place == HeadPlace.Hidden ? 0 : HeadLayout.NaturalBand);

    /// <summary>
    /// [S-20820] The form of <paramref name="config"/>'s kind in a card of <paramref name="width"/> by <paramref name="height"/>,
    /// its head's widest title <paramref name="title"/> wide (<see cref="WidestTitle"/>), its last sync failed or not.
    /// </summary>
    public static CalendarShape Of(CalendarKindConfig config, double width, double height, double title, bool marked = false)
    {
        ArgumentNullException.ThrowIfNull(config);
        var head = config.Head.Place == HeadPlace.Hidden ? 0 : HeadLayout.NaturalBand;
        var full = height + LayoutMath.Tolerance >= Full(config);
        var hour = ItemSize.Optimal(CalendarSizing.Hour, ItemGrid.Default());
        var kind = config switch
        {
            CalendarYearConfig => CalendarFaceKind.Year,
            CalendarAgendaConfig or CalendarDayConfig { Lists: true } => full && width >= TimedRowWidth ? CalendarFaceKind.Rows : CalendarFaceKind.Cells,
            CalendarDayConfig => width >= LeastHoursWidth && height + LayoutMath.Tolerance >= LeastHours * hour ? CalendarFaceKind.Hours : CalendarFaceKind.Cells,
            CalendarStripConfig => CalendarFaceKind.Strip,
            CalendarWeekConfig => WeekFace(width, height, head),
            _ => CalendarFaceKind.Month,
        };
        var (arrows, search) = HeadButtons(width - (marked ? HeadMark : 0), title);
        if (HeadForms.Fit(width, height, head, title * TitleShare, Need(config, title, marked)) == HeadForm.Bar)
        {
            return new CalendarShape(CalendarForm.Headed, kind, arrows, search);
        }

        // [S-20839] Without a head: the least card of the kind's face, across and down; the events' cells are the headline.
        var squares = CalendarSizing.YearCell(CalendarSizing.Year(numbers: false));
        var (across, down) = kind switch
        {
            CalendarFaceKind.Month => (LeastWeek, MonthLayouts.LeastMonth),
            CalendarFaceKind.Year => (squares.Width, squares.Height),
            CalendarFaceKind.Strip => (LeastWeek, CalendarSizing.LeastStrip),
            _ => (0, 0),
        };
        var week = kind is CalendarFaceKind.Month or CalendarFaceKind.Strip or CalendarFaceKind.Week or CalendarFaceKind.Year;
        (CalendarForm Form, FormNeed Need)[] forms =
        [
            .. kind == CalendarFaceKind.Cells ? ((CalendarForm, FormNeed)[])[] : [(CalendarForm.Bare, Least(3, across, down))],
            .. week ? [(CalendarForm.WeekRow, Least(2, LeastWeek, MonthLayouts.LeastCellHeight + FamilySpace.S2)), (CalendarForm.WeekColumn, Least(1, MonthLayouts.LeastCellWidth, LeastWeekHeight))]
                : ((CalendarForm, FormNeed)[])[],
            (CalendarForm.Headline, new FormNeed(0, 0, 0, 0)),
        ];
        return new CalendarShape(forms[FormFit.Fit([.. forms.Select(f => f.Need)], width, height).Index].Form, kind, arrows, search);
    }

    /// <summary>
    /// The need of a form whose items keep their size: legible from a card of <paramref name="width"/> by
    /// <paramref name="height"/> on, whatever its insets take (its items carry their own).
    /// </summary>
    public static FormNeed Least(int detail, double width, double height)
        => new(detail, FamilySpace.Within(width) * Exact, FamilySpace.Within(height) * Exact, ScaleFloor.Text);

    /// <summary>The fit lets a text half a pixel under the floor pass; a unit that stands whole or not at all has no such slack.</summary>
    private static double Exact => ScaleFloor.Text / (ScaleFloor.Text - LayoutMath.Tolerance);

    /// <summary>[S-20823] The card's width a head needs for a title <paramref name="title"/> wide and <paramref name="buttons"/> of its buttons: back, forward, search.</summary>
    public static double HeadWidth(double title, int buttons)
        => (2 * FamilySpace.Inset) + title + (buttons > 0 ? FamilySpace.S1 + (buttons * FamilyShape.LineButton) : 0);

    /// <summary>[S-20823] The share of a year's widest title, an estimate over its drawn width, that the buttons leave it.</summary>
    public const double TitleShare = 0.86;

    /// <summary>[S-20823] Whether back and forward, and the search, stand beside a title at most <paramref name="title"/> wide: the search is the first to leave.</summary>
    public static (bool Arrows, bool Search) HeadButtons(double width, double title)
        => (width >= HeadWidth(title * TitleShare, buttons: 2), width >= HeadWidth(title * TitleShare, buttons: 3));

    // ---- the week ([S-20824]) ----------------------------------------------------------------------------

    /// <summary>The narrowest week of hours: its seven days, or a wider card would show fewer of them than a narrower one.</summary>
    public static double LeastWeekHours => NarrowGutter + (CalendarSizing.WeekDays * LeastDay);

    /// <summary>
    /// [S-20824] [S-20839] The week's face: its hours where they hold its seven days and, under the head, as many hours as a new
    /// card's, or the strip under it said more of the day; else its strip (every day's marks over the chosen day's rows or hours).
    /// </summary>
    private static CalendarFaceKind WeekFace(double width, double height, double head)
    {
        var hours = head + CalendarSizing.WeekHoursOver + (CalendarSizing.WeekNaturalHours * ItemSize.Optimal(CalendarSizing.Hour, ItemGrid.Default()));
        return width + LayoutMath.Tolerance >= LeastWeekHours && height + LayoutMath.Tolerance >= hours ? CalendarFaceKind.Week : CalendarFaceKind.Strip;
    }

    /// <summary>[S-20824] The hour labels' column in a week <paramref name="width"/> wide: the long "07:00" where seven days still fit beside it.</summary>
    public static double WeekGutter(double width)
        => width >= CalendarSizing.WeekGutter + (CalendarSizing.WeekDays * LeastDay) ? CalendarSizing.WeekGutter : NarrowGutter;

    // ---- a day in a cell ([S-20821]) ----------------------------------------------------------------------

    /// <summary>[S-20821] A day's number in a week's row or column, and alone in a small card, at its largest.</summary>
    public const double MostNumber = 14, MostAlone = 24;

    /// <summary>[S-20821] The number's size where its weekday comes over it or beside it: under it the number has the cell to itself.</summary>
    public const double NamedNumber = 11;

    /// <summary>What a cell of several lines keeps over and under them: 2 each.</summary>
    private const double CellEdges = FamilySpace.S1;

    /// <summary>[S-20821] The width of a weekday's two letters at the text floor, and the narrowest the number stands beside them.</summary>
    public const double InitialsEms = 1.5;

    /// <summary>A line of text <paramref name="size"/> large, as the Caption's.</summary>
    public static double LineOf(double size) => size * FamilyType.Caption.LineHeight / FamilyType.Caption.FontSize;

    /// <summary>[S-20836] A Caption's words a step smaller, where that is what a word or a title's five letters take.</summary>
    public static TypeStep SmallWords => FamilyType.Caption with { FontSize = SmallSize, LineHeight = LineOf(SmallSize) };

    /// <summary>The size of <see cref="SmallWords"/>, over the text floor (9).</summary>
    public const double SmallSize = 10.5;

    /// <summary>[S-20934] The words of one of several events at once in a narrow week, at the text floor, and the narrowest they are drawn in: three letters.</summary>
    public static TypeStep LeastWords => FamilyType.Caption with { FontSize = ScaleFloor.Text, LineHeight = LineOf(ScaleFloor.Text) };

    /// <summary>The room of three letters at the text floor and what cuts them.</summary>
    public const double LeastLetters = 22;

    /// <summary>The width of a day's two figures, <paramref name="size"/> large, in their pill.</summary>
    public static double FiguresOf(double size) => (2 * MonthLayouts.FigureAdvance * size) + FamilySpace.S1;

    /// <summary>The room a line of dots takes beside a number: three, 4 apart.</summary>
    public static double DotsBeside => (3 * CalendarFit.Dot) + (2 * FamilySpace.S1);

    private static readonly DayCellForm[] CellForms = [DayCellForm.Marked, DayCellForm.Line, DayCellForm.Marked, DayCellForm.Line, DayCellForm.Beside, DayCellForm.Named, DayCellForm.Number];

    /// <summary>
    /// [S-20821] A day in a cell of <paramref name="width"/> by <paramref name="height"/>, its number at most
    /// <paramref name="most"/> large. The forms follow each other so that neither a larger cell nor a wider one ever loses the
    /// weekday or the dots, or draws a smaller number.
    /// </summary>
    public static DayCell CellOf(double width, double height, double most = MostNumber)
    {
        var letters = InitialsEms * NamedNumber * FamilyType.Caption.FontSize / MostNumber;
        var low = MonthLayouts.LeastCellHeight;
        var least = MonthLayouts.LeastCellWidth;
        var named = CellEdges + LineOf(ScaleFloor.Text) + LineOf(NamedNumber);
        FormNeed[] needs =
        [
            Least(6, least, CellEdges + MonthLayouts.DotRoom + LineOf(MostNumber) + LineOf(FamilyType.Caption.FontSize)),
            Least(5, (InitialsEms * FamilyType.Caption.FontSize) + FiguresOf(MostNumber) + DotsBeside + (3 * FamilySpace.S1), low),
            Least(4, least, named + MonthLayouts.DotRoom),
            Least(3, ScaleFloor.Text + FiguresOf(NamedNumber) + DotsBeside + (3 * FamilySpace.S1), low),
            Least(2, letters + FiguresOf(NamedNumber) + (2 * FamilySpace.S1), low),
            Least(1, least, named),
            new(0, 0, 0, 0),
        ];
        var fit = FormFit.Fit(needs, width, height).Index;
        var form = CellForms[fit];
        var across = (width - FamilySpace.S1) / (2 * MonthLayouts.FigureAdvance);
        var alone = (height - 1) / LineOf(1);
        var number = form switch
        {
            DayCellForm.Marked => Math.Min(Over(height - CellEdges - MonthLayouts.DotRoom), across),
            DayCellForm.Named => Math.Min(Math.Min(Over(height - CellEdges), NamedNumber), across),
            DayCellForm.Line when fit > 1 => Math.Min(NamedNumber, alone),
            DayCellForm.Line => Math.Min(Math.Min(MostNumber, alone), (width - DotsBeside - (4 * FamilySpace.S1)) / ((InitialsEms * FamilyType.Caption.FontSize / MostNumber) + (2 * MonthLayouts.FigureAdvance))),
            DayCellForm.Beside => Math.Min(NamedNumber, alone),
            _ => Math.Min(Math.Min(NamedNumber, alone), across),
        };
        number = Math.Clamp(number, ScaleFloor.Text, Math.Max(ScaleFloor.Text, most));
        return new DayCell(form, number, Math.Clamp(number * FamilyType.Caption.FontSize / MostNumber, ScaleFloor.Text, Math.Max(FamilyType.Caption.FontSize, most * 0.6)));
    }

    /// <summary>The number's size with its weekday over it in <paramref name="room"/>: the letters 12 to its 14, never under the floor.</summary>
    private static double Over(double room)
    {
        var both = room / LineOf(1 + (FamilyType.Caption.FontSize / MostNumber));
        return both * FamilyType.Caption.FontSize / MostNumber >= ScaleFloor.Text ? both : (room - LineOf(ScaleFloor.Text)) / LineOf(1);
    }

    // ---- the mark of a failed sync ([S-20827]) ------------------------------------------------------------

    /// <summary>[S-20827] The room a card without a head gives the mark of a failed sync: its glyph and 2.</summary>
    public static double MarkRoom => FamilyShape.Icon + 2;

    /// <summary>[S-20827] Where the mark stands in a small card of <paramref name="width"/> by <paramref name="height"/>: what it takes from its end and from its top; neither where only its one text stands (20 × 20, 40 × 20).</summary>
    public static (double End, double Top) MarkAt(CalendarForm form, double width, double height)
    {
        const double Low = 40;
        const double Narrow = 56;
        var end = form == CalendarForm.WeekRow ? width - MarkRoom >= TightWeek : height < Low || width >= 100;
        return height < Low ? (width >= Narrow ? MarkRoom : 0, 0) : end ? (MarkRoom, 0) : (0, MarkRoom);
    }

    /// <summary>The narrowest seven days stand in beside the mark of a failed sync.</summary>
    public const double TightWeek = 7 * TightDay;

    /// <summary>
    /// [S-20930] The mark's own room on a face without a head: at its end, or over it where that would cost the face its width;
    /// null where the face stands beside neither (it is a smaller form then).
    /// </summary>
    public static (double End, double Top)? MarkBeside(CalendarFaceKind face, double width, double height)
    {
        var (across, down) = face switch
        {
            CalendarFaceKind.Month => (TightWeek, MonthLayouts.LeastMonth),
            CalendarFaceKind.Strip => (TightWeek, CalendarSizing.LeastStrip),
            _ => (0, 0),
        };
        return width - MarkRoom + LayoutMath.Tolerance >= across ? (MarkRoom, 0) : height - MarkRoom + LayoutMath.Tolerance >= down ? (0, MarkRoom) : null;
    }

    // ---- the head's title ([S-20823]) ----------------------------------------------------------------------

    private static (CalendarStyle Layout, int Year, int Days, Locale Locale, double Width)? _title;

    /// <summary>
    /// [S-20823] The widest title the head of <paramref name="layout"/> says in <paramref name="year"/> in the language, so its
    /// buttons and the head itself never come and go as the calendar pages.
    /// </summary>
    public static double WidestTitle(CalendarStyle layout, int year, int days, Locale locale)
    {
        if (_title is { } held && (held.Layout, held.Year, held.Days, held.Locale) == (layout, year, days, locale))
        {
            return held.Width;
        }

        var span = new CalendarPeriod(WeekStartDay.Sunday, days, WeekFirstDay.Today);
        var most = 0.0;
        if (layout == CalendarStyle.Agenda)
        {
            // One word, never a longer one to leave room for: whole.
            most = HeroFit.Ems(CalendarStr.Styles_Calendar_Agenda.Text()) / TitleShare;
        }
        else
        {
            for (var month = 1; month <= 12; month++)
            {
                for (var day = layout == CalendarStyle.Month ? 28 : 20; day <= 28; day++)
                {
                    var on = new DateOnly(year, month, day);
                    most = Math.Max(most, HeroFit.Ems(CalendarRules.Title(layout, on, on, span, locale)));
                }
            }
        }

        var width = Math.Ceiling(most * FamilyType.BodyStrong.FontSize);
        _title = (layout, year, days, locale, width);
        return width;
    }
}
