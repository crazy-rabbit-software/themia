using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-20820] What a calendar's card shows at its size, the richest first.</summary>
public enum CalendarForm
{
    /// <summary>The kind's own face under its head: the period, back and forward, the search.</summary>
    Headed,

    /// <summary>The face alone, from the card's top edge: the head gives its room to it.</summary>
    Bare,
}

/// <summary>[S-20820] The faces the calendar kinds draw.</summary>
public enum CalendarFaceKind
{
    Month,
    Year,

    /// <summary>[S-21880] A board of the day, the week or the agenda's small forms (<see cref="Boards.BoardSheet"/>), at every size.</summary>
    Board,

    Rows,
}

/// <summary>[S-20820] A calendar's form in its card, the face it draws there and what its head has room for.</summary>
public readonly record struct CalendarShape(CalendarForm Form, CalendarFaceKind Face, bool Arrows, bool Search);

/// <summary>
/// [S-20820] The calendars' forms by size (WR-156, WR-157): each kind's face under its head where both fit, without the head where
/// only the face does. What a face shows at its size is its board's or its card's own rule. Pure.
/// </summary>
public static class CalendarForms
{
    /// <summary>
    /// [S-20839] What the body of <paramref name="config"/>'s kind needs under a head: as much as it takes to show no less than it
    /// showed without one. The month and the year from their one least card ([S-21820]).
    /// </summary>
    public static HeadItem Need(CalendarKindConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        // [S-22902] A board's title bar stands from a system widget's least size on: under it the graph has its room.
        if (Boarded(config))
        {
            return new HeadItem(CardForms.Of(100), CardForms.Of(90) - HeadLayout.NaturalBand, Own: true);
        }

        return new HeadItem(CardForms.Of(CalendarBar.LeastWidth), CardForms.Of(BarHeight(config)) - HeadLayout.NaturalBand, Own: true);
    }

    /// <summary>[S-21888] The least card whose title bar has a figure.</summary>
    private const double FigureFrom = 280;

    /// <summary>[S-21888] Whether a title bar <paramref name="width"/> wide has room for a figure <paramref name="figure"/> wide beside its title, both arrows and the search: it never costs one of them.</summary>
    public static bool Figured(double width, double title, double figure, bool marked)
        => width >= CardForms.Of(FigureFrom)
            && width - (marked ? HeadMark : 0) >= HeadWidth(title * TitleShare, buttons: 3) + HeadForms.PhraseGap + HeadForms.PhraseEnd + figure;

    /// <summary>[S-21880] Whether the kind is drawn from boards, its own small forms among them.</summary>
    public static bool Boarded(CalendarKindConfig config) => config is CalendarDayConfig or CalendarWeekConfig or CalendarStripConfig or CalendarAgendaConfig or CalendarYearConfig;

    /// <summary>[S-23340] Whether the kind is a list of events where it has the room: the agenda and the day.</summary>
    public static bool Lists(CalendarKindConfig config) => config is CalendarAgendaConfig or CalendarDayConfig;

    /// <summary>What a head keeps free for the mark of a failed sync: its glyph and the family's 8 and 4.</summary>
    private const double HeadMark = FamilyShape.Icon + FamilySpace.S2 + FamilySpace.S1;

    /// <summary>[S-21820] Whether the kind's face is a card its own rule lays at every size: the month.</summary>
    public static bool IsCard(CalendarKindConfig config) => config is CalendarWidgetConfig;

    /// <summary>[S-21820] From which height on a card of <paramref name="config"/>'s has its bar.</summary>
    private static double BarHeight(CalendarKindConfig config) => config is CalendarWidgetConfig ? CalendarBar.MonthHeight : CalendarBar.LeastHeight;

    /// <summary>
    /// [S-20820] The form of <paramref name="config"/>'s kind in a card of <paramref name="width"/> by <paramref name="height"/>,
    /// its head's widest title <paramref name="title"/> wide (<see cref="WidestTitle"/>), its last sync failed or not, the widest phrase of its right end <paramref name="phrase"/> wide.
    /// </summary>
    public static CalendarShape Of(CalendarKindConfig config, double width, double height, double title, bool marked = false, double phrase = 0)
    {
        ArgumentNullException.ThrowIfNull(config);
        var head = config.Head.Place == HeadPlace.Hidden ? 0 : HeadLayout.NaturalBand;

        // [S-23802] The icon picked for the bar stands before all of it.
        var line = width - HeadForms.IconRoom(config.Head);
        if (Boarded(config))
        {
            var bar = HeadForms.Fit(width, height, head, title * TitleShare, Need(config)) == HeadForm.Bar;

            // [S-22902] What the bar says at its right end stands before its buttons do.
            var (turns, finds) = HeadButtons(line - (marked ? HeadMark : 0) - (phrase > 0 ? HeadForms.PhraseGap + HeadForms.PhraseEnd + phrase : 0), title);
            var lists = Lists(config) && Boards.AgendaBoard.Lists(width, height - (bar ? head : 0));
            return new CalendarShape(bar ? CalendarForm.Headed : CalendarForm.Bare, config is CalendarYearConfig ? CalendarFaceKind.Year : lists ? CalendarFaceKind.Rows : CalendarFaceKind.Board, turns, finds);
        }

        var (back, find) = HeadButtons(line - (marked ? HeadMark : 0), title);
        return new CalendarShape(CalendarBar.Shows(config.Head.Place, width, height, BarHeight(config)) ? CalendarForm.Headed : CalendarForm.Bare, CalendarFaceKind.Month, back, find);
    }

    /// <summary>[S-20823] The card's width a head needs for a title <paramref name="title"/> wide and <paramref name="buttons"/> of its buttons: back, forward, search.</summary>
    public static double HeadWidth(double title, int buttons)
        => (2 * FamilySpace.Inset) + title + (buttons > 0 ? FamilySpace.S1 + (buttons * FamilyShape.LineButton) : 0);

    /// <summary>[S-20823] The room a head of the card's <paramref name="width"/> leaves its title beside the buttons that stand and the mark of a failed sync.</summary>
    public static double TitleRoom(double width, CalendarShape shape, bool marked)
        => width - (marked ? HeadMark : 0) - HeadWidth(0, (shape.Arrows ? 2 : 0) + (shape.Search ? 1 : 0));

    /// <summary>
    /// [S-20823] The month's title, its date never cut: "December 2026", else "Dec 2026", else "Dec", the first that stands in <paramref name="room"/>;
    /// <paramref name="wide"/> measures it as the head draws it.
    /// </summary>
    public static string MonthTitle(DateOnly month, double room, Locale locale, Func<string, double> wide)
    {
        ArgumentNullException.ThrowIfNull(wide);
        var whole = LocaleFormat.Date(locale, month, DateStyle.MonthYear);
        var brief = LocaleFormat.MonthName(locale, month.Month, NameWidth.Short);
        var ladder = new[] { whole, whole.Replace(LocaleFormat.MonthName(locale, month.Month, NameWidth.Wide), brief, StringComparison.CurrentCultureIgnoreCase), brief };
        return ladder.FirstOrDefault(t => wide(t) <= room) ?? brief;
    }

    /// <summary>[S-20823] The share of a year's widest title, an estimate over its drawn width, that the buttons leave it.</summary>
    public const double TitleShare = 0.86;

    /// <summary>[S-20823] Whether back and forward, and the search, stand beside a title at most <paramref name="title"/> wide: the search is the first to leave.</summary>
    public static (bool Arrows, bool Search) HeadButtons(double width, double title)
        => (width >= HeadWidth(title * TitleShare, buttons: 2), width >= HeadWidth(title * TitleShare, buttons: 3));

    /// <summary>A line of text <paramref name="size"/> large, as the Caption's.</summary>
    public static double LineOf(double size) => size * FamilyType.Caption.LineHeight / FamilyType.Caption.FontSize;

    // ---- the mark of a failed sync ([S-20827]) ------------------------------------------------------------

    /// <summary>[S-20827] The room a card without a head gives the mark of a failed sync: its glyph and 2.</summary>
    public static double MarkRoom => FamilyShape.Icon + 2;

    /// <summary>[S-20827] Where the mark stands in a card of <paramref name="width"/> by <paramref name="height"/> without a head: what it takes from its end and from its top; neither where only its one text stands (20 × 20, 40 × 20).</summary>
    public static (double End, double Top) MarkAt(double width, double height)
    {
        const double low = 40;
        const double least = 56;
        const double wide = 100;
        return height < low ? (width >= least ? MarkRoom : 0, 0) : width >= wide ? (MarkRoom, 0) : (0, MarkRoom);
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
            // The day the list starts with.
            most = Enumerable.Range(1, 12).Max(m => HeroFit.Ems(LocaleFormat.Date(locale, new DateOnly(year, m, 28), DateStyle.WeekdayMonthDayShort)));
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
