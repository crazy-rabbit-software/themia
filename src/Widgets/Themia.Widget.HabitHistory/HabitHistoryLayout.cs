using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Habits;

/// <summary>[S-21940] What a habit history shows under its figure, the least first.</summary>
public enum HabitHistoryForm
{
    /// <summary>The figure alone.</summary>
    Lines,

    /// <summary>The last days as bars.</summary>
    Bars,

    /// <summary>One grid of weeks, with the room its months, its legend and the habits least done first.</summary>
    Weeks,

    /// <summary>Each habit's name and run, the first ones over weeks of their own.</summary>
    Habits,
}

/// <summary>[S-21941] A grid of weeks: its first square's corner, a square's side and the gap to the next, how many weeks stand, the newest the last.</summary>
/// <param name="Months">The months' names stand over it.</param>
/// <param name="Letters">Where the weekdays' letters stand; 0: none.</param>
public readonly record struct HabitWeeks(double X, double Y, double Cell, double Gap, int Weeks, bool Months = false, double Letters = 0)
{
    /// <summary>From one square to the next.</summary>
    public double Step => Cell + Gap;

    public double Width => Weeks <= 0 ? 0 : (Weeks * Step) - Gap;

    public double Height => (HabitHistoryLayout.Days * Step) - Gap;
}

/// <summary>[S-21940] The bars of the last days: their box, a bar's step (its width and 2) and how many stand, the current one the last.</summary>
public readonly record struct HabitBarsFit(GraphBox Box, double Step, int Count);

/// <summary>[S-21940] What the texts of a card need, each at its widest wording: the pure rule asks no text itself.</summary>
/// <param name="Head">The figure's own ways.</param>
/// <param name="Legend">The legend with its two words.</param>
/// <param name="Least">"Least:" on Caption with the room a name keeps after it.</param>
public readonly record struct HistoryTexts(HabitTexts Head, double Legend, double Least);

/// <summary>[S-21942] Where a habit's row has its parts, the same in every row; an empty box is not drawn. Pure.</summary>
/// <param name="Two">The name stands over its bar and figure.</param>
/// <param name="Brief">The figure is "10/30", not "10 of 30".</param>
public readonly record struct HabitRowPlan(bool Two, bool Brief, GraphBox Name, GraphBox Bar, GraphBox Count, GraphBox Run, GraphBox Best, GraphBox Year)
{
    /// <summary>
    /// A row <paramref name="width"/> wide and <paramref name="pitch"/> high (0: the titles' line). The bar takes the room between the names and the figure, and is never under
    /// <see cref="HabitHistoryLayout.LeastBar"/>: with less room the longest name is cut. <paramref name="name"/>, <paramref name="count"/>, <paramref name="brief"/>: the
    /// widest name and figure of all the rows; <paramref name="columns"/>: Run and Best stand, and with <paramref name="yearly"/> the year.
    /// </summary>
    public static HabitRowPlan Of(double width, double pitch, double name, double count, double brief, bool columns, bool yearly)
    {
        const double Side = FamilySpace.Inset;
        var (body, caption) = (Math.Ceiling(FamilyType.Body.LineHeight), Math.Ceiling(FamilyType.Caption.LineHeight));
        if (width < CardForms.Of(HabitHistoryLayout.OneLineRow))
        {
            var room = width - (2 * Side);
            return new(true, true, new(Side, 2, room, caption), new(Side, 2 + caption + CardForms.Middle(caption, FamilyShape.Track), Math.Max(1, room - brief - FamilySpace.S2), FamilyShape.Track),
                new(Side + room - brief, 2 + caption, brief, caption), default, default, default);
        }

        var end = width - Side;
        GraphBox Column(bool stands, double wide)
        {
            if (!stands)
            {
                return default;
            }

            end -= wide;
            var box = new GraphBox(end, pitch > 0 ? CardForms.Middle(pitch, caption) : 0, wide, caption);
            end -= FamilySpace.S2;
            return box;
        }

        var year = Column(columns && yearly, HabitHistoryLayout.YearWidth);
        var best = Column(columns, HabitHistoryLayout.BestWidth);
        var run = Column(columns, HabitHistoryLayout.RunWidth);
        end -= columns ? Side - FamilySpace.S2 : 0;

        double Bar(double said) => end - said - Side - name - (2 * FamilySpace.ColumnGap);
        var shorter = Bar(count) < HabitHistoryLayout.LeastBar;
        var wide = shorter ? brief : count;
        var bar = Math.Max(HabitHistoryLayout.LeastBar, Bar(wide));
        var at = end - wide - FamilySpace.ColumnGap - bar;
        return new(false, shorter,
            new(Side, CardForms.Middle(pitch, body), Math.Max(1, at - FamilySpace.ColumnGap - Side), body),
            new(at, CardForms.Middle(pitch, FamilyShape.Track), bar, FamilyShape.Track),
            pitch > 0 ? new(end - wide, CardForms.Middle(pitch, body), wide, body) : new(at, 0, end - at, caption), run, best, year);
    }
}

/// <summary>[S-21943] A habit in the style Per habit: the top of its own line, and its weeks under it (<see cref="HabitWeeks.Weeks"/> 0: none).</summary>
public readonly record struct HabitBlock(double Line, HabitWeeks Weeks);

/// <summary>[S-21940] Where a card's parts stand, from its top left corner; an empty box is not drawn.</summary>
public sealed record HabitHistoryPlan(HabitHistoryForm Form)
{
    /// <summary>The figure where no title bar says it.</summary>
    public HabitLines? Head { get; init; }

    public HabitBarsFit Bars { get; init; }

    public HabitWeeks Weeks { get; init; }

    public GraphBox Legend { get; init; }

    /// <summary>The legend has its two words, or in a very narrow card its squares alone.</summary>
    public bool Worded { get; init; }

    /// <summary>The habit done least, by name: only while the habits themselves have no room.</summary>
    public GraphBox Least { get; init; }

    /// <summary>The habits' rows, as high as all of them or as the card has room for: the last in sight is cut by the foot, the rest a scroll away.</summary>
    public GraphBox Rows { get; init; }

    /// <summary>How many of them stand whole, and the height of one.</summary>

    public int Shown { get; init; }

    public double Pitch { get; init; }

    /// <summary>[S-21942] The columns Run, Best and Year at the rows' right, under their titles.</summary>
    public bool Columns { get; init; }

    /// <summary>Where the columns' titles stand.</summary>
    public double Titles { get; init; }

    /// <summary>[S-21943] The habits, each with its own line.</summary>
    public IReadOnlyList<HabitBlock> Blocks { get; init; } = [];

    /// <summary>[S-21943] "2 more" under them.</summary>
    public GraphBox More { get; init; }
}

/// <summary>
/// [S-21940] [S-21941] The habit history's arrangement by its box: from the top the figure, the weeks, their legend, the habits; as the box grows
/// each stands under what stood before, so nothing a smaller box says leaves. Lengths that hold text grow with the user's text size
/// (<see cref="CardForms.Of"/>). Pure.
/// </summary>
public static class HabitHistoryLayout
{
    /// <summary>The days of a week, a square each.</summary>
    public const int Days = 7;

    /// <summary>[S-21941] The squares every card has, and between two of them.</summary>
    public const double Cell = 8, Gap = 2;

    /// <summary>[S-21941] The larger squares, the largest first.</summary>
    private static readonly (double Cell, double Gap)[] Larger = [(16, 4), (12, 3), (10, 2)];

    /// <summary>[S-21942] The widths of the columns Run, Best and Year.</summary>
    public const double RunWidth = 60, BestWidth = 60, YearWidth = 48;

    /// <summary>[S-21942] The three columns with the gaps before them.</summary>
    public const double ColumnsWidth = RunWidth + BestWidth + YearWidth + (2 * FamilySpace.S2) + FamilySpace.Inset;

    /// <summary>[S-21942] A habit's row in a narrow card: its name over its bar and figure.</summary>
    public const double NarrowRow = 36;

    /// <summary>[S-21941] How far the current period's ring stands from its square; a transparent card, whose content ends on its edge, keeps that and the ring's line free.</summary>
    public const double RingPast = 2;

    /// <summary>What a grid without its months stands closer to the one line over it.</summary>
    private const double Closer = 2;

    private const double RingRoom = RingPast + FamilyShape.Hairline;

    /// <summary>[S-21943] What a habit's line keeps for its name before it says more than the run.</summary>
    public const double NameRoom = 104;

    /// <summary>[S-21943] A habit's own line.</summary>
    public const double HabitLine = 24;

    /// <summary>[S-21942] The width from which the rows under the weeks have their columns.</summary>
    public const double Wide = 560;

    /// <summary>[S-21942] The least room beside a year of weeks that the rows stand in, and what they stand from it before their own inset.</summary>
    public const double BesideWidth = 190, BesideGap = FamilySpace.Inset;

    /// <summary>[S-21942] A row's bar at least, and from which width on it stands between the name and the figure.</summary>
    public const double LeastBar = FactRows.Bar, OneLineRow = FactRows.Room;

    /// <summary>[S-21940] The size from which the title bar stands, and in the style Per habit from that height the habits.</summary>
    public const double TitledWidth = 220, TitledHeight = 170;

    /// <summary>The fewest bars that say anything.</summary>
    private const int LeastBars = 5;

    private const double Side = FamilySpace.Inset;

    /// <summary>A Caption line, and the room the months' names take over a grid.</summary>
    private static double Caption => Math.Ceiling(FamilyType.Caption.LineHeight);

    private static double Months => CardForms.Of(16);

    /// <summary>A line of the card with the room to the next.</summary>
    private static double Line => CardForms.Of(20);

    /// <summary>[S-21940] A new card under its title bar.</summary>
    public static WidgetSizing Sizing(bool perHabit) => WidgetSizing.Of(300, perHabit ? 300 : 170);

    /// <summary>[S-20439] The room under the title bar that is worth one.</summary>
    public static HeadItem Need => new(CardForms.Of(TitledWidth), CardForms.Of(TitledHeight) - HeadLayout.NaturalBand, Own: true);

    /// <summary>[S-21941] The weeks a grid in <paramref name="room"/> shows: the whole ones it holds, at most a year's and those <paramref name="held"/> has data for.</summary>
    public static int WeeksIn(double room, double step, double gap, int held)
        => Math.Clamp((int)Math.Floor((room + gap + LayoutMath.Tolerance) / step), 1, Math.Clamp(held, 1, HabitRecord.MostWeeks));

    /// <summary>
    /// [S-21941] The weeks from the first tick to now: <paramref name="since"/> periods back from the current one, which stands on
    /// <paramref name="row"/> of the last week.
    /// </summary>
    public static int WeeksHeld(int since, int row) => ((Math.Max(1, since) - 1 + (Days - 1 - row)) / Days) + 1;

    /// <summary>
    /// [S-21940] The parts of a card <paramref name="width"/> by <paramref name="height"/>, its title bar <paramref name="band"/> high (0: none, the figure is the
    /// card's own first line). <paramref name="held"/>: the weeks there is data for, <paramref name="days"/> the periods; <paramref name="dated"/>: the
    /// squares are days, so months and weekdays have names; <paramref name="bare"/>: a transparent card, which cuts what stands past the inset at its sides.
    /// </summary>
    public static HabitHistoryPlan Plan(double width, double height, double band, bool perHabit, int habits, int held, int days, bool dated, HistoryTexts texts, bool bare = false)
    {
        double U(double length) => CardForms.Of(length);
        var titled = band > 0;
        HabitLines? head = titled ? null : HabitLines.Of(width, height, texts.Head, bare);
        var over = titled ? band : HabitLines.Over(width, texts.Head);
        var small = (Days * (Cell + Gap)) - Gap;

        // Without its months a grid under one line stands a little closer to it: with them there is room.
        var close = titled || over > U(HabitLines.OneLine) ? 0 : Closer;
        if (!titled && (width < U(100) || height < over - close + small + FamilySpace.S1))
        {
            var bars = BarsOf(width, height, over, head!.Value.Says == HabitSays.Phrase ? texts.Head.Phrase : 0, days);
            return new(bars.Count > 0 ? HabitHistoryForm.Bars : HabitHistoryForm.Lines) { Head = head, Bars = bars };
        }

        var end = bare ? RingRoom : 0;
        var (from, last) = (dated ? Side + U(16) : Side + end, width - Side - end);
        HabitWeeks Grid(double y, bool months, double cell = Cell, double gap = Gap)
        {
            var fit = WeeksIn(last - from, cell + gap, gap, HabitRecord.MostWeeks);
            var weeks = Math.Clamp(held, 1, fit);

            // Weeks the card has no room for: the grid ends on its right inset. All of them, a young list's few or a whole year, begin at the letters.
            var x = held > fit && fit < HabitRecord.MostWeeks ? last - ((fit * (cell + gap)) - gap) : from;
            return new(x, y, cell, gap, weeks, months, dated ? Side : 0);
        }

        if (perHabit && height >= U(TitledHeight) && Habits(width, height, over, habits, dated, y => Grid(y, months: false)) is var blocks && (blocks.Blocks.Count >= habits || blocks.More.Width > 0))
        {
            foreach (var (cell, gap) in Larger)
            {
                // As the list's one grid: larger only where a year still stands, and every habit's.
                if (WeeksIn(last - from, cell + gap, gap, HabitRecord.MostWeeks) == HabitRecord.MostWeeks
                    && Habits(width, height, over, habits, dated, y => Grid(y, months: false, cell, gap)) is var large && large.Blocks.Count == habits && large.Blocks.All(b => b.Weeks.Weeks > 0)
                    && large.Blocks[^1].Weeks.Y + large.Blocks[^1].Weeks.Height + FamilySpace.S1 <= height)
                {
                    blocks = large;
                    break;
                }
            }

            return blocks with { Head = head };
        }

        var names = FamilySpace.S1 + (dated ? Months : 0);
        var named = height >= over + names + small + FamilySpace.S1;
        HabitWeeks Squares(double cell, double gap) => named ? Grid(over + names, dated, cell, gap) : Grid(over - close, months: false, cell, gap);

        // The habits under the weeks, or in the room a year of them leaves at its right: the one that names more of them, then the one with their columns, then the
        // larger squares. Each stands in every larger card too, so none of the three ever leaves.
        var plans = new List<HabitHistoryPlan> { Under(width, height, Squares(Cell, Gap), habits, texts, perHabit) };
        foreach (var (cell, gap) in perHabit || habits <= 0 ? [] : Larger.Append((Cell, Gap)))
        {
            var year = (HabitRecord.MostWeeks * (cell + gap)) - gap;
            if (year > last - from + LayoutMath.Tolerance)
            {
                continue;
            }

            // Larger squares only where their legend stands with them.
            var under = Under(width, height, Squares(cell, gap), habits, texts, perHabit);
            if (cell > Cell && under.Legend.Width <= 0)
            {
                continue;
            }

            plans.Add(under);
            if (Beside(width, height, over + Closer, from + year + end + BesideGap, under, habits) is { } beside)
            {
                plans.Add(beside);
            }
        }

        return plans.OrderByDescending(p => Math.Min(habits, p.Pitch > 0 ? p.Rows.Height / p.Pitch : 0)).ThenByDescending(p => p.Columns).ThenByDescending(p => p.Weeks.Cell).First() with { Head = head };
    }

    /// <summary>[S-21942] The habits at the right of a year's weeks, from <paramref name="x"/> on, their first row level with the card's first line under the figure; null: no room for one.</summary>
    private static HabitHistoryPlan? Beside(double width, double height, double top, double x, HabitHistoryPlan weeks, int habits)
    {
        double U(double length) => CardForms.Of(length);
        var room = width - x;
        var pitch = room >= U(OneLineRow) ? CardForms.Row : U(NarrowRow);
        if (room < U(BesideWidth) || Listed(height, top, pitch, habits) is not { Shown: > 0 } rows)
        {
            return null;
        }

        var plan = weeks with { Least = default, Rows = new(x, top, room, rows.Height), Shown = rows.Shown, Pitch = pitch, Columns = false };
        var under = top + Line;
        return room >= U(OneLineRow) + ColumnsWidth && Listed(height, under, pitch, habits) is var titled && titled.Shown >= habits
            ? plan with { Rows = new(x, under, room, titled.Height), Shown = titled.Shown, Columns = true, Titles = top }
            : plan;
    }

    /// <summary>The rows from <paramref name="top"/> to the card's foot: how many stand whole, and the height they are given.</summary>
    private static (int Shown, double Height) Listed(double height, double top, double pitch, int habits)
    {
        var room = Math.Max(0, height - top);
        var all = Math.Max(0, habits) * pitch;
        return all + 2 <= room + LayoutMath.Tolerance ? (habits, all) : (Math.Min(habits, (int)Math.Floor((room + LayoutMath.Tolerance) / pitch)), room);
    }

    /// <summary>[S-21942] The legend and the habits under a grid.</summary>
    private static HabitHistoryPlan Under(double width, double height, HabitWeeks weeks, int habits, HistoryTexts texts, bool perHabit)
    {
        double U(double length) => CardForms.Of(length);
        var y = weeks.Y + weeks.Height + FamilySpace.S2;
        if (perHabit || height < y + Caption + FamilySpace.S1)
        {
            return new(HabitHistoryForm.Weeks) { Weeks = weeks };
        }

        var room = width - (2 * Side);
        var worded = texts.Legend <= room;
        var legend = new GraphBox(Side, y, worded ? texts.Legend : room, Caption);
        var rest = worded ? room - texts.Legend - FamilySpace.ColumnGap : 0;
        var pitch = width >= U(OneLineRow) ? CardForms.Row : U(NarrowRow);
        var rows = y + Line;
        var (shown, tall) = Listed(height, rows, pitch, habits);
        if (shown > 0)
        {
            return new(HabitHistoryForm.Weeks)
            {
                Weeks = weeks,
                Legend = legend,
                Worded = worded,
                Rows = new(0, rows, width, tall),
                Shown = shown,
                Pitch = pitch,

                // With every habit: a card that has not all of them has the next one before it has their columns.
                Columns = shown >= habits && width >= U(Wide),
                Titles = y,
            };
        }

        var least = rest >= texts.Least ? new GraphBox(width - Side - rest, y, rest, Caption)
            : height >= y + Line + Caption + FamilySpace.S1 ? new GraphBox(Side, y + Line, room, Caption)
            : default;
        return new(HabitHistoryForm.Weeks) { Weeks = weeks, Legend = legend, Worded = worded, Least = least };
    }

    /// <summary>
    /// [S-21943] Every habit's own line, and under the first ones their weeks, as many as there is room for once every habit is named; the first always has its
    /// weeks, with the months over them. Where not every habit has a line the last says how many more there are.
    /// </summary>
    private static HabitHistoryPlan Habits(double width, double height, double over, int habits, bool dated, Func<double, HabitWeeks> grid)
    {
        var (line, months) = (CardForms.Of(HabitLine), dated ? Months : 0);
        var weeks = grid(0).Height + FamilySpace.S2;
        var top = over + 2;
        var room = height - top - 2 + LayoutMath.Tolerance;
        var open = (int)Math.Floor((room - months - (habits * line)) / weeks);
        var (named, more) = (habits, false);
        if (open < 1)
        {
            // "2 more" is a Caption line: it stands in what the last whole line leaves, or in that one's place.
            var lines = Math.Max(1, (int)Math.Floor((room - months - weeks) / line));
            var spare = room - months - weeks - (lines * line) >= Caption;
            (open, named, more) = (1, Math.Min(habits, spare || lines == 1 ? lines : lines - 1), spare || lines > 1);
        }

        var y = top;
        var blocks = new List<HabitBlock>();
        for (var i = 0; i < named; i++)
        {
            var at = y;
            y += line;
            HabitWeeks own = default;
            if (i < open)
            {
                y += i == 0 ? months : 0;
                own = grid(y) with { Months = i == 0 && dated };
                y += weeks;
            }

            blocks.Add(new HabitBlock(at, own));
        }

        return new(HabitHistoryForm.Habits) { Blocks = blocks, More = more ? new(Side, Math.Min(y + CardForms.Middle(line, Caption), height - 2 - Caption), width - (2 * Side), Caption) : default };
    }

    /// <summary>[S-21940] The last days as bars: beside the figure in words in a low card, under it in a higher one.</summary>
    private static HabitBarsFit BarsOf(double width, double height, double over, double phrase, int days)
    {
        double U(double length) => CardForms.Of(length);
        const double Step = 7;
        if (width < U(100) || height < U(30))
        {
            return default;
        }

        var right = width - Side;
        if (height < U(60))
        {
            return phrase <= 0 ? default : Bars(Side + phrase + Side, right, 6, height - 12, Step, Math.Min(days, HabitRecord.Window));
        }

        var tall = Math.Min(36, height - over - 6);
        return tall < 16 ? default : Bars(Side, right, over, tall, Step, Math.Min(days, HabitRecord.Window));
    }

    /// <summary>[S-21941] How long ago the period in week <paramref name="week"/> of <paramref name="weeks"/> on <paramref name="row"/> was, the current one on <paramref name="current"/> of the last week; negative: still to come.</summary>
    public static int Ago(int week, int weeks, int row, int current) => ((weeks - 1 - week) * Days) + current - row;

    /// <summary>[S-21941] The row the current period stands on: its weekday's from <paramref name="first"/> on, or the last where a period is no day.</summary>
    public static int CurrentRow(DateOnly? day, DayOfWeek first) => day is { } date ? ((int)date.DayOfWeek - (int)first + Days) % Days : Days - 1;

    /// <summary>
    /// [S-21941] The weeks that carry their month's name: the first whose first day is in a new month, never nearer than a name's
    /// room to the one before, never the last week, which has no room beside it.
    /// </summary>
    public static IReadOnlyList<(int Week, int Month)> MonthNames(IReadOnlyList<DateOnly> firstDays, double step, double room)
    {
        ArgumentNullException.ThrowIfNull(firstDays);
        var names = new List<(int, int)>();
        var (month, last) = (0, double.NegativeInfinity);
        for (var i = 0; i < firstDays.Count; i++)
        {
            var day = firstDays[i];
            if (day.Month != month && (month != 0 || day.Day < 15) && (i * step) - last >= room && i < firstDays.Count - 1)
            {
                names.Add((i, day.Month));
                last = i * step;
            }

            month = day.Month;
        }

        return names;
    }

    /// <summary>
    /// [S-21941] Where a month's name <paramref name="wide"/> begins over a grid <paramref name="width"/> wide, its week at <paramref name="at"/>: there, or as far
    /// before it as the name needs to end with the grid; null where that is on the name before, which ends at <paramref name="last"/>. A name is never cut.
    /// </summary>
    public static double? MonthAt(double at, double wide, double width, double last)
    {
        var x = Math.Min(at, width - wide);
        return x >= Math.Max(0, last) ? x : null;
    }

    private static HabitBarsFit Bars(double from, double right, double y, double height, double step, int most)
    {
        var fit = (int)Math.Floor((right - from + 2 + LayoutMath.Tolerance) / step);
        var count = Math.Min(most, fit);
        if (count < Math.Min(LeastBars, most) || count <= 0 || height <= 0)
        {
            return default;
        }

        // As the weeks: a few days begin at the left and grow from there.
        var wide = (count * step) - 2;
        return new(new GraphBox(count < fit ? from : right - wide, y, wide, height), step, count);
    }
}
