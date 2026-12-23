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
    /// <summary>[S-20820] The least hours a timeline is worth: under it no day's course shows.</summary>
    public const int LeastHours = 3;

    /// <summary>[S-20824] A day's column of the week's hours is never narrower: an event's block holds about five letters of its name.</summary>
    public const double LeastDay = 52;

    /// <summary>[S-20829] The narrowest a row says an event's name and its time beside it; narrower, its cells (<see cref="EventCells"/>).</summary>
    public const double TimedRowWidth = 170;

    /// <summary>[S-20820] Rows of events are a list from three on; under them the next events say more than the day's first.</summary>
    public const int LeastRows = 3;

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

    /// <summary>
    /// [S-20820] The form of <paramref name="config"/>'s kind in a card of <paramref name="width"/> by <paramref name="height"/>,
    /// its head's widest title <paramref name="title"/> wide (<see cref="WidestTitle"/>).
    /// </summary>
    public static CalendarShape Of(CalendarKindConfig config, double width, double height, double title)
    {
        ArgumentNullException.ThrowIfNull(config);
        var head = config.Head.Place == HeadPlace.Hidden ? 0 : HeadLayout.NaturalBand;
        var row = ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default());
        var listed = width < TimedRowWidth ? CalendarFaceKind.Cells : CalendarFaceKind.Rows;
        var kind = config switch
        {
            CalendarYearConfig => CalendarFaceKind.Year,
            CalendarAgendaConfig => listed,
            CalendarDayConfig { Lists: true } => listed,
            CalendarDayConfig => width < LeastHoursWidth ? CalendarFaceKind.Cells : CalendarFaceKind.Hours,
            CalendarStripConfig => CalendarFaceKind.Strip,
            CalendarWeekConfig => WeekFace(width, height, head),
            _ => CalendarFaceKind.Month,
        };

        // The least card of the kind's face without its head: across and down.
        var lines = config is CalendarAgendaConfig agenda ? Math.Clamp(agenda.Lines, 1, 2) : 1;
        var rows = ItemSize.Optimal(FamilyShape.RowHeight(lines), ItemGrid.Default());
        var squares = CalendarSizing.YearCell(CalendarSizing.Year(numbers: false));
        var (across, down) = kind switch
        {
            CalendarFaceKind.Month => (LeastWeek, MonthLayouts.LeastMonth),
            CalendarFaceKind.Year => (squares.Width, squares.Height),
            CalendarFaceKind.Rows => (TimedRowWidth, row + ((LeastRows - 1) * rows)),
            CalendarFaceKind.Cells => (0, LeastRows * row),
            CalendarFaceKind.Hours => (LeastHoursWidth, LeastHours * row),
            CalendarFaceKind.Strip => (LeastWeek, CalendarSizing.LeastStrip),
            _ => (LeastWeekHours, CalendarSizing.WeekHoursOver + (LeastHours * row)),
        };

        // Under a head a month keeps its weekday letters and its numbers' size, a strip its whole band: they are never the
        // price of a title.
        var under = kind switch
        {
            CalendarFaceKind.Month => MonthLayouts.LeastHeadedMonth,
            CalendarFaceKind.Strip => CalendarSizing.StripBand(ItemGrid.Default()),
            _ => down,
        };
        var forms = new List<CalendarForm>(5);
        var needs = new List<FormNeed>(5);
        void Add(CalendarForm form, FormNeed need)
        {
            forms.Add(form);
            needs.Add(need);
        }

        if (head > 0)
        {
            Add(CalendarForm.Headed, Least(4, Math.Max(across, HeadWidth(title, buttons: 0)), head + under));
        }

        // Without a head the cells are the headline: the next events, as many as stand.
        if (head == 0 || kind != CalendarFaceKind.Cells)
        {
            Add(head > 0 ? CalendarForm.Bare : CalendarForm.Headed, Least(3, across, down));
        }

        if (kind is CalendarFaceKind.Month or CalendarFaceKind.Strip or CalendarFaceKind.Week or CalendarFaceKind.Year)
        {
            Add(CalendarForm.WeekRow, Least(2, LeastWeek, MonthLayouts.LeastCellHeight + FamilySpace.S2));
            Add(CalendarForm.WeekColumn, Least(1, MonthLayouts.LeastCellWidth, LeastWeekHeight));
        }

        Add(CalendarForm.Headline, new FormNeed(0, 0, 0, 0));
        var form = forms[FormFit.Fit(needs, width, height).Index];
        var (arrows, search) = HeadButtons(width, title);
        return new CalendarShape(form, kind, arrows, search);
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
    private static double LeastWeekHours => NarrowGutter + (CalendarSizing.WeekDays * LeastDay);

    /// <summary>
    /// The week's face: its hours where they hold its seven days and three hours under the head, else its strip (every day's
    /// marks over the chosen day's rows or hours).
    /// </summary>
    private static CalendarFaceKind WeekFace(double width, double height, double head)
    {
        var hours = Least(1, LeastWeekHours, head + CalendarSizing.WeekHoursOver + (LeastHours * ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default())));
        return FormFit.Fit([hours, new FormNeed(0, 0, 0, 0)], width, height).Index == 0 ? CalendarFaceKind.Week : CalendarFaceKind.Strip;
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

    /// <summary>The width of a day's two figures, <paramref name="size"/> large, in their pill.</summary>
    public static double FiguresOf(double size) => (2 * MonthLayouts.FigureAdvance * size) + FamilySpace.S1;

    /// <summary>The room a line of dots takes beside a number: three, 4 apart.</summary>
    public static double DotsBeside => (3 * CalendarFit.Dot) + (2 * FamilySpace.S1);

    private static readonly DayCellForm[] CellForms = [DayCellForm.Marked, DayCellForm.Line, DayCellForm.Marked, DayCellForm.Beside, DayCellForm.Named, DayCellForm.Number];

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
            Least(5, least, CellEdges + MonthLayouts.DotRoom + LineOf(MostNumber) + LineOf(FamilyType.Caption.FontSize)),
            Least(4, (InitialsEms * FamilyType.Caption.FontSize) + FiguresOf(MostNumber) + DotsBeside + (3 * FamilySpace.S1), low),
            Least(3, least, named + MonthLayouts.DotRoom),
            Least(2, letters + FiguresOf(NamedNumber) + (2 * FamilySpace.S1), low),
            Least(1, least, named),
            new(0, 0, 0, 0),
        ];
        var form = CellForms[FormFit.Fit(needs, width, height).Index];
        var across = (width - FamilySpace.S1) / (2 * MonthLayouts.FigureAdvance);
        var alone = (height - 1) / LineOf(1);
        var number = form switch
        {
            DayCellForm.Marked => Math.Min(Over(height - CellEdges - MonthLayouts.DotRoom), across),
            DayCellForm.Named => Math.Min(Math.Min(Over(height - CellEdges), NamedNumber), across),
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
        var end = form == CalendarForm.WeekRow ? width - MarkRoom >= LeastWeek : height < Low || width >= 100;
        return height < Low ? (width >= Narrow ? MarkRoom : 0, 0) : end ? (MarkRoom, 0) : (0, MarkRoom);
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
