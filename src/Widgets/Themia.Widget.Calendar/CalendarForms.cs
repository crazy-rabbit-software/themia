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

    /// <summary>The one thing it is about: today's date, or the next event.</summary>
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
}

/// <summary>[S-20820] A calendar's form in its card, the face it draws there and what its head has room for.</summary>
public readonly record struct CalendarShape(CalendarForm Form, CalendarFaceKind Face, bool Arrows, bool Search)
{
    /// <summary>[S-20824] The day columns of the week's hours (its seven, fewer in a narrow card).</summary>
    public int Days { get; init; } = CalendarSizing.WeekDays;
}

/// <summary>[S-20821] How a day stands in the row of the week, the richest first.</summary>
public enum WeekRowForm
{
    /// <summary>The weekday over the number over the day's dots.</summary>
    Marked,

    /// <summary>The weekday over the number.</summary>
    Named,

    /// <summary>The weekday beside the number: a strip with room across only.</summary>
    Beside,

    /// <summary>The number alone.</summary>
    Number,
}

/// <summary>
/// [S-20820] The calendars' forms by size (WR-156, WR-157), as data over <see cref="FormFit"/>: each kind's face under its head
/// where both fit, without the head where only the face does, the week as one row where seven days fit but no face, and else
/// the headline. A face is items of one size, never scaled, so a form's need is the least card that holds one whole unit of it
/// at the text floor (<see cref="Least"/>). Each form holds everything the next one shows. Pure.
/// </summary>
public static class CalendarForms
{
    /// <summary>[S-20820] The least hours a timeline is worth: under it no day's course shows.</summary>
    public const int LeastHours = 3;

    /// <summary>[S-20824] A day's column of the week's hours is never narrower: an event's block says how it starts.</summary>
    public const double LeastDay = 44;

    /// <summary>[S-20824] The fewest days a week of hours is; fewer are the strip's week over the chosen day's rows.</summary>
    public const int LeastDays = 3;

    /// <summary>[S-20820] The narrowest an event's row says its name in, and the narrowest that says its time beside it.</summary>
    public const double LeastRowWidth = 100, TimedRowWidth = 170;

    /// <summary>[S-20820] Rows of events are a list from three on; under them the next event says more than the day's first.</summary>
    public const int LeastRows = 3;

    /// <summary>[S-20824] The hour labels' column in a narrow week: "07".</summary>
    public const double NarrowGutter = FamilySpace.Inset + 24;

    /// <summary>[S-20822] A timeline of one day needs this beside its hours.</summary>
    public const double LeastHoursWidth = 110;

    /// <summary>The narrowest card seven days stand in a row in, each number whole.</summary>
    public static double LeastWeek => 7 * MonthLayouts.LeastCellWidth;

    /// <summary>
    /// [S-20820] The form of <paramref name="config"/>'s kind in a card of <paramref name="width"/> by <paramref name="height"/>,
    /// its head's widest title <paramref name="title"/> wide (<see cref="WidestTitle"/>).
    /// </summary>
    public static CalendarShape Of(CalendarKindConfig config, double width, double height, double title)
    {
        ArgumentNullException.ThrowIfNull(config);
        var head = config.Head.Place == HeadPlace.Hidden ? 0 : HeadLayout.NaturalBand;
        var row = ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default());
        var kind = config switch
        {
            CalendarYearConfig => CalendarFaceKind.Year,
            CalendarAgendaConfig => CalendarFaceKind.Rows,
            CalendarDayConfig day => day.Lists ? CalendarFaceKind.Rows : CalendarFaceKind.Hours,
            CalendarStripConfig => CalendarFaceKind.Strip,
            CalendarWeekConfig => WeekFace(width, height, head, title),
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
            CalendarFaceKind.Rows => (LeastRowWidth, row + ((LeastRows - 1) * rows)),
            CalendarFaceKind.Hours => (LeastHoursWidth, LeastHours * row),
            CalendarFaceKind.Strip => (LeastWeek, CalendarSizing.StripBand(ItemGrid.Default())),
            _ => (LeastWeekHours, CalendarSizing.WeekHoursOver + (LeastHours * row)),
        };

        // Under a head a month keeps its weekday letters and its numbers' size: they are never the price of a title.
        var under = kind == CalendarFaceKind.Month ? MonthLayouts.LeastHeadedMonth : down;
        var forms = new List<CalendarForm>(4);
        var needs = new List<FormNeed>(4);
        void Add(CalendarForm form, FormNeed need)
        {
            forms.Add(form);
            needs.Add(need);
        }

        if (head > 0)
        {
            Add(CalendarForm.Headed, Least(3, Math.Max(across, HeadWidth(title, buttons: 0)), head + under));
        }

        Add(head > 0 ? CalendarForm.Bare : CalendarForm.Headed, Least(2, across, down));
        if (kind is CalendarFaceKind.Month or CalendarFaceKind.Strip or CalendarFaceKind.Week)
        {
            Add(CalendarForm.WeekRow, Least(1, LeastWeek, MonthLayouts.LeastCellHeight + FamilySpace.S2));
        }

        Add(CalendarForm.Headline, new FormNeed(0, 0, 0, 0));
        var form = forms[FormFit.Fit(needs, width, height).Index];
        return new CalendarShape(form, kind, width >= HeadWidth(title, buttons: 3), width >= HeadWidth(title, buttons: 1))
        {
            Days = kind == CalendarFaceKind.Week ? WeekDays(width) : CalendarSizing.WeekDays,
        };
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

    // ---- the week ([S-20824]) ----------------------------------------------------------------------------

    /// <summary>The narrowest week of hours.</summary>
    private static double LeastWeekHours => NarrowGutter + (LeastDays * LeastDay);

    /// <summary>
    /// The week's face: its hours where they hold three days and three hours under the head, else its strip (every day's marks
    /// over the chosen day's rows): a taller strip that became hours without its head would lose it by growing.
    /// </summary>
    private static CalendarFaceKind WeekFace(double width, double height, double head, double title)
    {
        var across = Math.Max(LeastWeekHours, head > 0 ? HeadWidth(title, buttons: 0) : 0);
        var hours = Least(1, across, head + CalendarSizing.WeekHoursOver + (LeastHours * ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default())));
        return FormFit.Fit([hours, new FormNeed(0, 0, 0, 0)], width, height).Index == 0 ? CalendarFaceKind.Week : CalendarFaceKind.Strip;
    }

    /// <summary>[S-20824] The hour labels' column in a week <paramref name="width"/> wide: the long "07:00" where seven days still fit beside it.</summary>
    public static double WeekGutter(double width)
        => width >= CalendarSizing.WeekGutter + (CalendarSizing.WeekDays * LeastDay) ? CalendarSizing.WeekGutter : NarrowGutter;

    /// <summary>[S-20824] The whole days a week of hours holds in <paramref name="width"/>: seven, fewer from today on in a narrow card.</summary>
    public static int WeekDays(double width)
        => Math.Clamp((int)Math.Floor((width - WeekGutter(width) + LayoutMath.Tolerance) / LeastDay), LeastDays, CalendarSizing.WeekDays);

    // ---- the row of the week ([S-20821]) ------------------------------------------------------------------

    private static readonly WeekRowForm[] RowFormsInOrder = Enum.GetValues<WeekRowForm>();

    /// <summary>[S-20821] A weekday's initials beside its number, at the week row's natural size.</summary>
    public const double InitialsWidth = 20;

    /// <summary>[S-20821] A day's number in the week row at scale 1, over its weekday and its dots.</summary>
    public static TypeStep RowNumber => FamilyType.BodyStrong;

    /// <summary>[S-20821] How the week stands as one row in a card of <paramref name="width"/> by <paramref name="height"/>, and the one scale of it.</summary>
    public static (WeekRowForm Form, double Scale) WeekRow(double width, double height)
    {
        var number = (2 * MonthLayouts.FigureAdvance * RowNumber.FontSize) + FamilySpace.S1;
        var letters = FamilyType.Caption.FontSize;
        var named = FamilyType.Caption.LineHeight + RowNumber.LineHeight;
        FormNeed[] needs =
        [
            new(3, 7 * number, named + MonthLayouts.DotRoom, letters),
            new(2, 7 * number, named, letters) { Reads = RowNumber.FontSize },
            new(2, 7 * (InitialsWidth + FamilySpace.S1 + number), RowNumber.LineHeight, letters) { Reads = RowNumber.FontSize },
            new(1, 7 * number, RowNumber.LineHeight, RowNumber.FontSize),
        ];

        // The days tile the card, so the row keeps no inset across; down it keeps its 2.
        var fit = FormFit.Fit(needs, Outer(width - FamilySpace.S1), Outer(height - FamilySpace.S1));
        return (RowFormsInOrder[fit.Index], fit.Scale);
    }

    /// <summary>The length whose insets leave <paramref name="inner"/> (the inverse of <see cref="FamilySpace.InsetAt"/>'s two insets).</summary>
    private static double Outer(double inner)
    {
        inner = Math.Max(0, inner);
        var (low, high) = (inner, inner + (2 * FamilySpace.Inset));
        for (var i = 0; i < 40; i++)
        {
            var middle = (low + high) / 2;
            (low, high) = middle - (2 * FamilySpace.InsetAt(middle)) < inner ? (middle, high) : (low, middle);
        }

        return high;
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
            most = HeroFit.Ems(CalendarStr.Styles_Calendar_Agenda.Text());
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
