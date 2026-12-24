using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Faces;

/// <summary>[S-21476] A text of a date: today's and the widest the language has for it, which its place and step are held to, so a face is the same one every day.</summary>
public readonly record struct DateText(string Now, string Widest);

/// <summary>
/// [S-21476] [S-21477] What a date says of one day, in the region's words and order. <paramref name="Line"/> and <paramref name="LineShort"/>: the weekday
/// with the day and month ("Wednesday, December 23"); <paramref name="Full"/>: the day, month and year; <paramref name="YearWeek"/>: "2026, week 52"; <paramref name="YearWeekday"/> and <paramref name="YearWeekdayWide"/>: "2026, Wed" and "2026, Wednesday";
/// <paramref name="Rest"/>: "Week 52, 8 days left this year", <paramref name="Left"/> its second half alone; <paramref name="NumericYear"/>: the numeric date's year with what parts it.
/// </summary>
public sealed record DateSays(
    DateText Day,
    DateText Weekday,
    DateText WeekdayShort,
    DateText WeekdayNarrow,
    DateText Line,
    DateText LineShort,
    DateText MonthDay,
    DateText MonthDayShort,
    DateText Full,
    DateText Month,
    DateText MonthShort,
    DateText MonthYear,
    DateText Year,
    DateText Week,
    DateText YearWeek,
    DateText Rest,
    DateText Left,
    DateText WeekdayWeek,
    DateText YearWeekday,
    DateText YearWeekdayWide,
    DateText Numeric,
    DateText NumericDay,
    DateText NumericYear,
    bool YearFirst);

/// <summary>[S-21476] What a date's face is led by, and read by: the day (or the whole date) in figures, the weekday, or a small card's day with its month ("30. Sept.").</summary>
public enum DateShown
{
    Day,
    Weekday,
    MonthDay,
}

/// <summary>[S-21476] A date laid in its card: its lines, the size it is read by and what leads it.</summary>
public sealed record DatePlan(DateShown Look, double Size, IReadOnlyList<FaceLine> Lines);

/// <summary>
/// [S-21476] The date's faces as one rule over the card's size, as the clock's (<see cref="ClockFace"/>): the form that says most and, of
/// those, the largest step whose block fits; nothing is scaled, every place a whole DIP. The week and the days left in the year join last and leave
/// before the date itself loses a word. Pure: the view draws what this says.
/// </summary>
public static class DateFace
{
    private const double Mark = 40;


    /// <summary>The share of its room a number fills in height.</summary>
    private const double Fill = 0.82;

    /// <summary>From these heights the weekday may take 68 and 40.</summary>
    private const double HeroFrom = 180, BigFrom = 120;

    /// <summary>From here down a page's words are in Title.</summary>
    private const double Large = 300;

    /// <summary>[S-21476] The weekday with the date under it, at the left.</summary>
    public static DatePlan Written(DateSays says, double width, double height, bool bare, Func<string, TypeStep, double> measure, FacePlace place = FacePlace.Start)
        => new Laying(says, width, height, bare, measure, place).Written();

    /// <summary>[S-21476] A calendar page: the day of the month, large, with its words over and under it or beside it.</summary>
    public static DatePlan Page(DateSays says, double width, double height, bool bare, Func<string, TypeStep, double> measure, FacePlace place = FacePlace.Middle)
        => new Laying(says, width, height, bare, measure, place).Page();

    /// <summary>[S-21476] The region's numeric date, its year quieter.</summary>
    public static DatePlan Numbers(DateSays says, double width, double height, bool bare, Func<string, TypeStep, double> measure, FacePlace place = FacePlace.Middle)
        => new Laying(says, width, height, bare, measure, place).Numbers();

    private sealed class Laying(DateSays says, double w, double h, bool bare, Func<string, TypeStep, double> measure, FacePlace place)
    {
        private readonly double _side = FaceRules.SideOf(w, bare);
        private readonly double _inner = Math.Floor(w - (2 * FaceRules.SideOf(w, bare)));
        private readonly double _high = Math.Floor(h - (2 * FaceRules.FootOf(h, bare)));

        private Laying At(double width, double height) => new(says, width, height, bare, measure, place);

        /// <summary>The form of <paramref name="style"/>, whose <paramref name="most"/> is the detail that says all: what it depends on besides the card is the widest texts.</summary>
        private DatePlan Pick(string style, int most, Func<Laying, IEnumerable<FaceForm>> forms)
        {
            var form = FaceGrowth.Pick((style, bare, measure(says.Weekday.Widest, FamilyType.Hero136), says.Weekday.Widest, says.WeekdayShort.Widest, says.Rest.Widest, says.Full.Widest, says.Numeric.Widest), most, w, h, (x, y) => forms(At(x, y)))!;
            return new((DateShown)form.Look, form.Step.FontSize, form.Lay());
        }

        private const ColourRole Quiet = ColourRole.TextSecondary;

        private static TypeStep Caption => FamilyType.Caption;

        private double Wide(DateText text, TypeStep step) => Math.Max(measure(text.Now, step), measure(text.Widest, step));

        private FaceItem Item(string part, DateText text, TypeStep step, ColourRole role = ColourRole.TextPrimary, double gap = 0, bool figure = false)
            => new(part, [new(text.Now, step, role)], Wide(text, step), gap, figure);

        /// <summary>A line of two texts in one: <paramref name="led"/> strong in it, the rest quiet, in whatever order the language writes them.</summary>
        private FaceItem Two(string part, DateText whole, DateText led, TypeStep step, double gap = 0)
        {
            var strong = step with { SemiBold = true };
            var rest = FamilyType.Regular(step);
            var at = whole.Now.IndexOf(led.Now, StringComparison.Ordinal);
            List<FaceRun> runs = at < 0 ? [new(whole.Now, strong)]
                : [new(whole.Now[..at], rest, Quiet), new(led.Now, strong), new(whole.Now[(at + led.Now.Length)..], rest, Quiet)];
            runs.RemoveAll(r => r.Text.Length == 0);
            return new FaceItem(part, runs, Math.Max(FaceRules.Wide(runs, measure), measure(whole.Widest, strong)), gap);
        }

        private FaceForm Form(int detail, TypeStep step, DateShown look, FaceItem[] items, FacePlace? at = null)
            => new(detail, step, (int)look, false, () => FaceRules.Column(items, _side, _inner, h, at ?? place));

        /// <summary>Lines of words stand from the top inset, bare room at the foot; an object (a page, the numbers) and a card's one line stand in the middle.</summary>
        private FaceForm Written(int detail, TypeStep step, FaceItem[] items)
            => new(detail, step, (int)DateShown.Weekday, false, () => FaceRules.Column(items, _side, _inner, FaceRules.Height(items), place, FaceRules.FootOf(h, bare)));

        /// <summary>The least cards, the same in every style but for the numeric date's figures: a line of the smallest text.</summary>
        private IEnumerable<FaceForm> Strip(bool numbers)
        {
            var step = FaceRules.CaptionStrong;
            var side = FaceRules.StripSide(w, bare);
            var room = Math.Floor(w - (2 * side));
            (int Detail, FaceItem Line, DateShown Look)[] wordings = numbers
                ? [(NumberYearAt, Item("day", says.Numeric, step), DateShown.Day), (1, Item("day", says.NumericDay, step), DateShown.Day)]
                : [(MonthAt, Two("day", says.LineShort, says.MonthDayShort, Caption), DateShown.MonthDay), (WeekdayAt, With(says.WeekdayShort), DateShown.Day), (WeekdayAt, With(says.WeekdayNarrow), DateShown.Day)];
            foreach (var (detail, line, look) in wordings)
            {
                if (line.Held <= room)
                {
                    yield return new FaceForm(detail, step, (int)look, false, () => FaceRules.Column([line], side, room, h, FacePlace.Middle));
                }
            }

            yield return new FaceForm(0, step, (int)DateShown.Day, false, () => FaceRules.Column([Item("day", says.Day, step)], 0, w, h, FacePlace.Middle));

            FaceItem With(DateText weekday)
            {
                // The space goes with what follows it: a text block leaves it out at its end.
                List<FaceRun> runs = [new(weekday.Now, Caption, Quiet), new(" " + says.Day.Now, step)];
                return new FaceItem("day", runs, Wide(weekday, Caption) + Math.Max(measure(" " + says.Day.Now, step), measure(" " + says.Day.Widest, step)));
            }
        }

        /// <summary>How far down a face's order of facts it says all. Written and the page: the day, its weekday, the month, the year, the week, the days left; the numbers: the day, the month, the year, the weekday, the week.</summary>
        private const int WeekdayAt = 1, MonthAt = 2, YearAt = 3, WeekAt = 4, LeftAt = 5, NumberYearAt = 2, NumberWeekdayAt = 3, NumberWeekAt = 4;

        /// <summary>A small card: the weekday over the day, with its month where that fits.</summary>
        private IEnumerable<FaceForm> Narrow()
        {
            var step = FamilyType.Title;

            // The row of a lower card had the weekday whole, so a card too high for a row keeps it whole.
            var whole = Item("weekday", says.Weekday, Caption, Quiet);
            var weekday = h >= TwoLines && w >= FaceRules.Narrow && whole.Held <= _inner ? whole : Item("weekday", says.WeekdayShort, Caption, Quiet);

            // A month too long for its place in Title is said with the day in Body before the two lines fall to one.
            (int Detail, TypeStep Step, DateShown Look, FaceItem[] Items)[] forms =
            [
                (MonthAt, step, DateShown.MonthDay, [weekday, Item("day", says.MonthDayShort, step, gap: 6, figure: true)]),
                (MonthAt, step, DateShown.Day, [weekday, Item("day", says.Day, step, gap: 6, figure: true), Item("month", says.MonthShort, Caption, Quiet, 6)]),
                (MonthAt, FamilyType.BodyStrong, DateShown.MonthDay, [weekday, Item("day", says.MonthDayShort, FamilyType.BodyStrong)]),
                (WeekdayAt, step, DateShown.Day, [weekday, Item("day", says.Day, step, gap: 6, figure: true)]),
            ];
            foreach (var (detail, size, look, items) in forms)
            {
                if (w >= Mark && Fits(items, h - (2 * (bare ? 0 : FamilySpace.S1))))
                {
                    yield return Form(detail, size, look, items, FacePlace.Middle);
                }
            }
        }

        private bool Fits(IReadOnlyList<FaceItem> items, double room) => FaceRules.Height(items) <= room && items.All(i => i.Held <= _inner);

        // ---------------------------------------------------------------- written

        public DatePlan Written() => Pick("written", LeftAt, at => at.WrittenForms().Concat(at.WrittenLine()).Concat(at.Narrow()).Concat(at.Strip(numbers: false)));

        /// <summary>From here a card holds the weekday over the date.</summary>
        private const double TwoLines = 60;

        /// <summary>
        /// A card too low for two lines: the weekday and the date at the left, the year and the week at the right, each only where the two lines of a
        /// higher card hold it too.
        /// </summary>
        private IEnumerable<FaceForm> WrittenLine()
        {
            foreach (var (whole, led, all) in h is >= FaceRules.Strip and < TwoLines && w >= FaceRules.Narrow ? new[] { (says.Line, says.Weekday, true), (says.LineShort, says.WeekdayShort, false) } : [])
            {
                var line = Two("weekday", whole, led, FamilyType.Body);
                // The whole wording comes with everything the line says, so nothing goes when it does and it stays.
                foreach (var (detail, text) in all ? new[] { (WeekAt, says.YearWeek) } : [(WeekAt, says.YearWeek), (YearAt, says.Year)])
                {
                    if (Wide(says.Full, Caption) + (detail == WeekAt ? FamilySpace.S2 + Wide(says.Week, Caption) : 0) <= _inner && Ended(line, Item("year", text, Caption, Quiet)) is { } lines)
                    {
                        yield return new FaceForm(detail, FamilyType.BodyStrong, (int)DateShown.Weekday, false, () => lines);
                    }
                }

                if (!all && line.Held <= _inner)
                {
                    yield return Form(MonthAt, FamilyType.BodyStrong, DateShown.Weekday, [line], FacePlace.Start);
                }
            }
        }

        private static double Gap => FamilySpace.S3;

        private IEnumerable<FaceForm> WrittenForms()
        {
            if (w < FaceRules.Narrow || h < FaceRules.OneLine)
            {
                yield break;
            }

            // A low card: the weekday and the date on one line, the year and the week under it.
            FaceItem[] low = [Two("weekday", says.Line, says.Weekday, FamilyType.Title), Item("year", says.YearWeek, Caption, Quiet)];
            if (Fits(low, _high))
            {
                yield return Written(WeekAt, FamilyType.Title, low);
            }

            foreach (var step in new[] { FamilyType.Hero68 with { LineHeight = Math.Round(FamilyType.Hero68.LineHeight * 0.87) }, FamilyType.Big40 with { LineHeight = Math.Round(FamilyType.Big40.LineHeight * 0.925) }, FamilyType.Big28, FamilyType.Title, FamilyType.BodyStrong })
            {
                var size = FamilyType.BaseOf(step);
                if (h < (size > FamilyType.BigCap ? HeroFrom : size == FamilyType.BigCap ? BigFrom : 0))
                {
                    continue;
                }

                var weekday = Item("weekday", says.Weekday, step);
                var dated = size > FamilyType.BigCap ? FamilyType.Regular(FamilyType.Big28) : size == FamilyType.BigCap ? FamilyType.Regular(FamilyType.Title) : FamilyType.Body;
                foreach (var (words, fact, gap) in Words(dated))
                {
                    var full = Item("date", says.Full, words, Quiet);
                    var day = Item("date", says.MonthDay, words, Quiet);
                    List<(int Detail, FaceItem[] Items)> forms = [];
                    if (h >= FaceRules.Tall)
                    {
                        forms.Add((LeftAt, [weekday, full, Item("rest", says.Rest, fact, Quiet, gap)]));
                        forms.Add((LeftAt, [weekday, full, Item("week", says.Week, fact, Quiet, gap), Item("left", says.Left, fact, Quiet)]));
                        forms.Add((LeftAt, [weekday, day, Item("year", says.YearWeek, fact, Quiet, gap), Item("left", says.Left, fact, Quiet)]));
                    }

                    forms.Add((WeekAt, [weekday, full, Item("week", says.Week, fact, Quiet, gap)]));
                    forms.Add((WeekAt, [weekday, day, Item("year", says.YearWeek, fact, Quiet, gap)]));
                    forms.Add((YearAt, [weekday, full]));
                    forms.Add((MonthAt, [weekday, day]));
                    foreach (var (detail, items) in forms)
                    {
                        if (Fits(items, _high))
                        {
                            yield return Written(detail, step, items);
                        }
                    }

                    // A low card has no third line: the week stands at the end of the date's.
                    var week = Item("week", says.Week, words, Quiet);
                    if (size <= FamilyType.TitleSize && Fits([weekday, full], _high) && full.Held + FamilySpace.S2 + week.Held <= _inner)
                    {
                        yield return new FaceForm(WeekAt, step, (int)DateShown.Weekday, false, () =>
                        {
                            var lines = FaceRules.Column([weekday, full], _side, _inner, FaceRules.Height([weekday, full]), FacePlace.Start, FaceRules.FootOf(h, bare));
                            var wide = Math.Ceiling(week.Held);
                            return [lines[0], lines[1] with { Width = Math.Ceiling(full.Held) }, lines[1] with { Part = "week", Runs = week.Runs, X = _side + _inner - wide, Width = wide, Held = week.Held, Place = FacePlace.End }];
                        });
                    }
                }
            }
        }

        /// <summary>The steps of the date and of the facts under it, and the gap between: the roomiest of a high card first, a lower card's always there.</summary>
        private IEnumerable<(TypeStep Words, TypeStep Fact, double Gap)> Words(TypeStep dated)
        {
            if (h >= FaceRules.Tall)
            {
                yield return (dated, FamilyType.Body, FamilySpace.S2);
            }

            yield return (dated, Caption, 0);
            if (dated == FamilyType.Body)
            {
                yield return (Caption, Caption, 0);
            }
        }

        // ---------------------------------------------------------------- page

        public DatePlan Page() => Pick("page", WeekAt, at => at.PageForms().Concat(at.PageLine()).Concat(at.Narrow()).Concat(at.Strip(numbers: false)));

        /// <summary>From here a page's row says the year.</summary>
        private const double PageWide = 160;

        /// <summary>One line, in a card too low for two: the day, its weekday beside it, then the month and year.</summary>
        private IEnumerable<FaceForm> PageLine()
        {
            var step = FamilyType.Title;
            var day = Item("day", says.Day, step, figure: true);
            foreach (var (detail, weekday, month) in h is >= FaceRules.Strip and < TwoLines && w >= FaceRules.Narrow ? new[] { (YearAt, says.Weekday, says.MonthYear), (MonthAt, says.Weekday, says.Month), (MonthAt, says.WeekdayShort, says.MonthShort) } : [])
            {
                var name = Item("weekday", weekday, FamilyType.Body);
                var end = Item("month", month, Caption, Quiet);

                // The year only where the lines of a card a little higher hold it too.
                if ((detail < YearAt || w >= PageWide) && day.Held + name.Held + end.Held + (2 * Gap) <= _inner)
                {
                    yield return new FaceForm(detail, step, (int)DateShown.Day, false, () => FaceRules.Row(
                        [
                            .. FaceRules.Column([day], _side, day.Held, h, FacePlace.Start),
                            .. FaceRules.Column([name], _side + day.Held + Gap, _inner - day.Held - end.Held - (2 * Gap), h, FacePlace.Start),
                        ],
                        end,
                        _side,
                        _inner,
                        h));
                }
            }
        }

        /// <summary>The words over and under the day or beside it: where both hold the same step, beside it in a card twice as wide as high.</summary>
        private IEnumerable<FaceForm> PageForms()
            => w < FaceRules.Narrow || h < FaceRules.OneLine ? [] : w >= 2 * h ? PageRow().Concat(PageColumn()) : PageColumn().Concat(PageRow());

        private IEnumerable<FaceForm> PageColumn()
        {
            var classes = new[] { FamilyType.Regular(FamilyType.Title), FamilyType.Body, Caption }.Where(c => h >= (FamilyType.BaseOf(c) switch { >= FamilyType.TitleSize => Large, >= FamilyType.BodySize => FaceRules.Tall, _ => 0 })).ToList();
            foreach (var step in FaceRules.Figures.SkipLast(1))
            {
                // A day of 96 or more has words of Body over and under it at least, and room between.
                foreach (var words in classes.Where(c => c != Caption || FamilyType.BaseOf(step) < 96))
                {
                    var weekday = Item("weekday", says.Weekday, words, Quiet);
                    var week = FamilyType.BaseOf(words) > FamilyType.BodySize ? FamilyType.Body : words;
                    foreach (var gap in (h >= 200 ? new double[] { FamilySpace.S4, FamilySpace.S3, 6 } : h >= FaceRules.Tall ? [FamilySpace.S3, 6] : [6]).Where(g => g > 6 || FamilyType.BaseOf(step) < 96))
                    {
                        var day = Item("day", says.Day, step, gap: gap, figure: true);
                        (int Detail, FaceItem[] Items)[] forms =
                        [
                            (WeekAt, [weekday, day, Item("month", says.MonthYear, words, Quiet, gap), Item("week", says.Week, week, Quiet)]),
                            (YearAt, [weekday, day, Item("month", says.MonthYear, words, Quiet, gap)]),
                            (MonthAt, [weekday, day, Item("month", says.Month, words, Quiet, gap)]),
                        ];
                        foreach (var (detail, items) in forms)
                        {
                            if (Fits(items, _high) && Weeks(detail, step))
                            {
                                yield return Form(detail, step, DateShown.Day, items);
                            }
                        }
                    }
                }
            }
        }

        private IEnumerable<FaceForm> PageRow()
        {
            foreach (var step in FaceRules.Figures.SkipLast(1))
            {
                var number = Item("day", says.Day, step, figure: true);
                if (w < 160 || number.Height > (h - (bare ? 0 : FamilySpace.S4)) * Fill || number.Held > _inner / 2)
                {
                    continue;
                }

                var room = _inner - number.Held - FamilySpace.S4;
                var big = h >= FaceRules.Tall;
                foreach (var (name, words) in big ? new[] { (FamilyType.Title, FamilyType.Body), (FamilyType.BodyStrong, FamilyType.Body), (FamilyType.BodyStrong, Caption) } : [(FamilyType.BodyStrong, Caption)])
                {
                    var weekday = Item("weekday", says.Weekday, name);
                    (int Detail, FaceItem[] Items)[] forms =
                    [
                        (WeekAt, [weekday, Item("month", says.MonthYear, words, Quiet), Item("week", says.Week, words, Quiet)]),
                        (YearAt, [weekday, Item("month", says.MonthYear, words, Quiet)]),
                        (MonthAt, [weekday, Item("month", says.Month, words, Quiet)]),
                    ];
                    foreach (var (detail, items) in forms)
                    {
                        if (!Weeks(detail, step) || FaceRules.Height(items) > _high || items.Any(i => i.Held > room))
                        {
                            continue;
                        }

                        var wide = items.Max(i => i.Held);
                        var gap = FamilyType.BaseOf(step) >= 96 ? Math.Min(FamilySpace.S6, Math.Floor(_inner - number.Held - wide)) : FamilySpace.S4;
                        var x = FaceRules.Begin(_side, _inner, number.Held + gap + wide, place);
                        yield return new FaceForm(detail, step, (int)DateShown.Day, false, () =>
                        [
                            .. FaceRules.Column([number], x, number.Held, h, FacePlace.Middle),
                            .. FaceRules.Column(items, x + number.Held + gap, wide, h, FacePlace.Start),
                        ]);
                    }
                }
            }
        }

        /// <summary>The week joins a page whose day is 40 or larger: it never takes that size from it.</summary>
        private static bool Weeks(int detail, TypeStep step) => detail < WeekAt || FamilyType.BaseOf(step) >= FamilyType.BigCap;

        // ---------------------------------------------------------------- numbers

        /// <summary>The numeric date on one line, its year quiet and on whichever side the language writes it.</summary>
        private FaceItem Dated(TypeStep step, double gap = 0)
        {
            var year = new FaceRun(says.NumericYear.Now, FamilyType.Regular(step), Quiet);
            var day = new FaceRun(says.NumericDay.Now, step);
            return new FaceItem("day", says.YearFirst ? [year, day] : [day, year], Wide(says.NumericDay, step) + Wide(says.NumericYear, FamilyType.Regular(step)), gap, Figure: true);
        }

        public DatePlan Numbers() => Pick("numbers", NumberWeekAt, at => at.NumberForms().Concat(at.NumbersLine()).Concat(at.Strip(numbers: true)));

        /// <summary>A low or a narrow card in Body: the date with its weekday beside it, or its year under it.</summary>
        private IEnumerable<FaceForm> NumbersLine()
        {
            var step = FamilyType.BodyStrong;
            if (w < Mark || h < FaceRules.Strip)
            {
                yield break;
            }

            var date = Item("day", says.Numeric, step);
            foreach (var weekday in new[] { says.Weekday, says.WeekdayShort })
            {
                if (Ended(date, Item("weekday", weekday, Caption, Quiet)) is { } lines)
                {
                    yield return new FaceForm(NumberWeekdayAt, step, (int)DateShown.Day, false, () => lines);
                }
            }

            if (date.Held <= _inner)
            {
                yield return Form(NumberYearAt, step, DateShown.Day, [date], FacePlace.Middle);
            }

            FaceItem[] two = [Item("day", says.NumericDay, step), Item("year", says.Year, Caption, Quiet)];
            if (Fits(two, h - (2 * (bare ? 0 : FamilySpace.S1))))
            {
                yield return Form(NumberYearAt, step, DateShown.Day, two, FacePlace.Middle);
            }
        }

        /// <summary>A line with another beside it; null: the two do not fit.</summary>
        private List<FaceLine>? Ended(FaceItem line, FaceItem end)
            => line.Held + FamilySpace.S2 + end.Held > _inner ? null
                : FaceRules.Row(FaceRules.Column([line], _side, _inner - FamilySpace.S2 - end.Held, h, FacePlace.Start), end, _side, _inner, h);

        private IEnumerable<FaceForm> NumberForms()
        {
            if (w < FaceRules.Narrow || h < FaceRules.OneLine)
            {
                yield break;
            }

            foreach (var step in FaceRules.Figures.Skip(2))
            {
                foreach (var words in h >= FaceRules.Tall ? new[] { FamilyType.Body, Caption } : [Caption])
                {
                    var gap = words == Caption ? FamilySpace.S2 : FamilySpace.S4;
                    var date = Dated(step);
                    if (date.Height <= _high * Fill)
                    {
                        FaceItem[] tailed = [date, Item("weekday", says.Weekday, words, Quiet, gap)];
                        FaceItem[] full = [date, Item("weekday", says.WeekdayWeek, words, Quiet, gap)];
                        if (h >= FaceRules.Tall && Fits(full, _high))
                        {
                            yield return Form(NumberWeekAt, step, DateShown.Day, full);
                        }

                        if (Fits(tailed, _high))
                        {
                            yield return Form(NumberWeekdayAt, step, DateShown.Day, tailed);
                        }

                        if (Ended(date, Item("weekday", says.Weekday, Caption, Quiet)) is { } line)
                        {
                            yield return new FaceForm(NumberWeekdayAt, step, (int)DateShown.Day, false, () => line);
                        }

                        if (date.Held <= _inner)
                        {
                            yield return Form(NumberYearAt, step, DateShown.Day, [date]);
                        }
                    }

                    // The year on a line of its own lets the day stand larger in a narrow card, up to 40: over it a wide card's one line is the date's own form.
                    var day = Item("day", says.NumericDay, step, figure: true);
                    FaceItem[] two = [day, Item("year", measure(says.YearWeekdayWide.Widest, FamilyType.Body) <= _inner ? says.YearWeekdayWide : says.YearWeekday, words, Quiet, gap)];
                    if (FamilyType.BaseOf(step) <= FamilyType.BigCap)
                    {
                        FaceItem[] three = [.. two, Item("week", says.Week, words, Quiet)];
                        if (h >= FaceRules.Tall && Fits(three, _high))
                        {
                            yield return Form(NumberWeekAt, step, DateShown.Day, three);
                        }

                        if (Fits(two, _high))
                        {
                            yield return Form(NumberWeekdayAt, step, DateShown.Day, two);
                        }
                    }
                }
            }
        }
    }
}
