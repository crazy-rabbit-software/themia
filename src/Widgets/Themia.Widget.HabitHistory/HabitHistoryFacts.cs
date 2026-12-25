using System.Globalization;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Core.Links;
using Themia.Sdk.Readings;

namespace Themia.Widget.HabitHistory;

/// <summary>
/// [S-21170] What the habit history says and draws, for the card every system widget has: the share of the last thirty periods in the title
/// bar, the periods as one graph in the style. Pure.
/// </summary>
/// <param name="Record">The log read once, the current period first.</param>
/// <param name="FirstDay">The weekday on the squares' first row.</param>
/// <param name="Writable">A habit can be ticked in the current period.</param>
/// <param name="Pointed">The day pointed at on the view; the others step back ([S-11902]).</param>
public sealed record HabitHistoryFacts(HabitRecord Record, HabitCadence Cadence, DayOfWeek FirstDay, bool Writable, DateOnly? Pointed)
{
    /// <summary>The days of a week, a column of squares.</summary>
    public const int Days = 7;

    /// <summary>[S-21173] The periods a habit's row has.</summary>
    public const int RowPeriods = 14;

    /// <summary>[S-21174] The periods with their blocks: these in a field from <see cref="WideFrom"/> on, fewer in a narrower one.</summary>
    public const int BlockPeriods = 21, FewPeriods = 12;

    /// <summary>[S-21173] From this field's width on the habits' names stand before their rows.</summary>
    public const double WideFrom = 200;

    /// <summary>[S-21173] The least a row with a name is high, and the most a row's cells are.</summary>
    private const double NamedRow = 22, MostCell = 30;

    /// <summary>What a target is of: a day, or a habit's current period, which a click ticks.</summary>
    public const string DayKey = "day:", TickKey = "tick:", PeriodKey = "period:";

    /// <summary>The widget's name, then its short one.</summary>
    public static IReadOnlyList<string> Titles => [HabitHistoryStr.HabitHistory_Label.Text(), HabitHistoryStr.HabitHistory_Subject.Text()];

    /// <summary>[S-21171] The day a target of the graph is; null: another target.</summary>
    public static DateOnly? DayOf(string? key)
        => key?.StartsWith(DayKey, StringComparison.Ordinal) == true && DateOnly.TryParseExact(key[DayKey.Length..], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;

    /// <summary>[S-21173] The habit a target ticks; null: none.</summary>
    public static string? TickOf(string? key) => key?.StartsWith(TickKey, StringComparison.Ordinal) == true ? key[TickKey.Length..] : null;

    /// <summary>The card in <paramref name="style"/>; <paramref name="ruler"/> measures the habits' names.</summary>
    public MeterFacts Card(HabitHistoryStyle style, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(ruler);
        var locale = Strings.Current;
        var share = LocaleFormat.Percent(locale, Record.Percent());
        var held = Record.Held(HabitRecord.Window);
        return new MeterFacts(Titles[0], new MeterWord(share, Held: LocaleFormat.Percent(locale, 100)))
        {
            ShortTitles = [.. Titles.Skip(1)],
            Tooltip = held == 1
                ? HabitHistoryStr.HabitHistory_ShareNow.Format(locale, ("share", share), ("when", HabitPeriods.CurrentNoun(locale, Cadence.Period)))
                : HabitHistoryStr.HabitHistory_Share.Format(locale, ("share", share), ("units", HabitPeriods.Units(locale, Cadence.Period, held))),
            Picture = new MeterMarks((w, h) => style switch
            {
                HabitHistoryStyle.Rows => Rows(w, h, ruler),
                HabitHistoryStyle.Dots => Weeks(w, h, dots: true),
                HabitHistoryStyle.Blocks => Blocks(w, h),
                _ => Weeks(w, h, dots: false),
            }),
        };
    }

    /// <summary>The share of the habits done <paramref name="ago"/> periods ago.</summary>
    private double Share(int ago) => Record.Habits.Count == 0 ? 0 : (double)Record.DoneAt(ago) / Record.Habits.Count;

    private DateOnly? Day(int ago) => HabitPeriods.Day(Record.Periods[ago], Cadence.Period);

    /// <summary>[S-11902] How much a period's mark steps back while another day is pointed at.</summary>
    private double Lit(int ago) => Pointed is { } day && Day(ago) != day ? LinkEmphasis.Others(pointed: true, picked: false) : 1;

    /// <summary>A period under the pointer: "Mon, Oct 12: 3 of 5".</summary>
    private MeterTarget Target(GraphBox box, int ago)
    {
        var key = Day(ago) is { } day ? DayKey + day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : PeriodKey + Record.Periods[ago].Key;
        return new(box, key, HabitHistoryStr.HabitHistory_Cell.Format(("period", HabitPeriods.Describe(Record.Periods[ago], Cadence)), ("done", Record.DoneAt(ago)), ("count", Record.Habits.Count)));
    }

    /// <summary>[S-21171] The weekday's row of the current period; of a cadence without days the last one.</summary>
    public static int CurrentRow(DateOnly? day, DayOfWeek first) => day is { } date ? ((int)date.DayOfWeek - (int)first + Days) % Days : Days - 1;

    /// <summary>
    /// [S-21171] [S-21172] The weeks as columns of squares, the newest the last, over the whole field: a square's shade, or a dot's size, is the share
    /// done, the current period in the whole accent. A period with nothing done is the track. In a field too low for seven rows, the last periods beside each other, in one a single week wide under each other.
    /// </summary>
    public IReadOnlyList<MeterMark> Weeks(double width, double height, bool dots)
    {
        var rows = height >= Days * 5 ? Days : 1;
        var gap = MeterMarkLayout.Close;
        var pitch = (height + gap) / rows;
        var columns = Math.Clamp((int)Math.Round((width + gap) / pitch), 1, rows == Days ? HabitRecord.MostWeeks : HabitRecord.MostPeriods);
        var current = rows == 1 ? 0 : CurrentRow(Day(0), FirstDay);
        if (columns == 1 && rows == Days)
        {
            rows = Math.Clamp((int)Math.Round((height + gap) / (width + gap)), 1, HabitRecord.MostPeriods);
            current = rows - 1;
        }

        var marks = new List<MeterMark>();
        var targets = new List<MeterMark>();
        for (var column = 0; column < columns; column++)
        {
            for (var row = 0; row < rows; row++)
            {
                // A day still to come has no square.
                var ago = ((columns - 1 - column) * rows) + current - row;
                if (ago < 0 || ago >= Record.Periods.Count)
                {
                    continue;
                }

                var (x, y) = (MeterMarkLayout.Slot(column, columns, width, gap), MeterMarkLayout.Slot(row, rows, height, gap));
                var share = Share(ago);
                var box = new GraphBox(x.From, y.From, x.Length, y.Length);
                if (dots)
                {
                    // The least a dot is stands for nothing done, too.
                    var side = Math.Min(Math.Min(box.Width, box.Height), Math.Max(2, Math.Min(box.Width, box.Height) * (0.25 + (0.75 * share))));
                    box = new(box.X + ((box.Width - side) / 2), box.Y + ((box.Height - side) / 2), side, side);
                }

                marks.Add(new MeterFill(
                    box,
                    share > 0 ? ColourRole.Accent : ColourRole.Track,
                    (share <= 0 || ago == 0 ? 1 : dots ? MeterMarkLayout.Quiet : 0.12 + (0.65 * share)) * Lit(ago),
                    dots ? box.Width / 2 : MeterMarkLayout.Radius));
                if (ago < Math.Max(1, Record.Since))
                {
                    targets.Add(Target(new(x.From, y.From, x.Length, y.Length), ago));
                }
            }
        }

        return [.. marks, .. targets];
    }

    /// <summary>
    /// [S-21173] A row a habit, its last periods as cells over the whole width: done quiet, the current one in the whole accent, missed the track. The
    /// names stand before them where the field is wide enough, and then as many habits as have a line; on a small card all of them, without. A click on the current cell ticks it.
    /// </summary>
    public IReadOnlyList<MeterMark> Rows(double width, double height, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(ruler);
        const double Gap = 3;
        var named = width >= WideFrom && height >= NamedRow - Gap;
        var count = Math.Clamp((int)Math.Floor((height + Gap) / (named ? NamedRow : 6)), 1, Record.Habits.Count);
        var from = named ? Math.Min(Math.Round(width * 0.4), Math.Ceiling(Record.Habits.Max(h => ruler(h.Name, MeterStep.Body)))) + FamilySpace.ColumnGap : 0;
        var periods = MeterMarkLayout.Fitting(RowPeriods, width - from);
        var marks = new List<MeterMark>();
        var targets = new List<MeterMark>();
        for (var habit = 0; habit < count; habit++)
        {
            var row = MeterMarkLayout.Slot(habit, count, height, Gap);
            var tall = Math.Min(MostCell, row.Length);
            var top = Math.Round(row.From + ((row.Length - tall) / 2));
            if (named)
            {
                marks.Add(new MeterName(new(0, row.From, from - FamilySpace.ColumnGap, row.Length), Record.Habits[habit].Name, MeterStep.Body));
            }

            for (var i = 0; i < periods; i++)
            {
                var ago = periods - 1 - i;
                var cell = MeterMarkLayout.Slot(i, periods, width - from, MeterMarkLayout.Close);
                var box = new GraphBox(from + cell.From, top, cell.Length, tall);
                var done = Record.Done(habit, ago);
                marks.Add(new MeterFill(box, done ? ColourRole.Accent : ColourRole.Track, (done && ago > 0 ? MeterMarkLayout.Quiet : 1) * Lit(ago), MeterMarkLayout.Radius));
                if (ago < Math.Max(1, Record.Since))
                {
                    var tip = (done ? Str.WidgetsB_Habits_DotDone : Str.WidgetsB_Habits_DotNotDone).Format(("period", HabitPeriods.Describe(Record.Periods[ago], Cadence)));
                    targets.Add(new MeterTarget(box, ago == 0 && Writable ? TickKey + Record.Habits[habit].Id : $"{PeriodKey}{habit}:{ago}", $"{Record.Habits[habit].Name}\n{tip}"));
                }
            }
        }

        return [.. marks, .. targets];
    }

    /// <summary>[S-21174] A column a period, a block for each habit done in it; with too many habits for blocks one bar as high. A period with none keeps a foot.</summary>
    public IReadOnlyList<MeterMark> Blocks(double width, double height)
    {
        var count = MeterMarkLayout.Fitting(width >= WideFrom ? BlockPeriods : FewPeriods, width);
        var habits = Math.Max(1, Record.Habits.Count);
        var gap = MeterMarkLayout.Close;
        var marks = new List<MeterMark>();
        var targets = new List<MeterMark>();
        for (var i = 0; i < count; i++)
        {
            var ago = count - 1 - i;
            var slot = MeterMarkLayout.Slot(i, count, width, gap);
            var done = Record.DoneAt(ago);
            var strength = (ago == 0 ? 1 : MeterMarkLayout.Quiet) * Lit(ago);
            if (done == 0)
            {
                marks.Add(new MeterFill(new(slot.From, height - gap, slot.Length, gap), ColourRole.Track));
            }
            else if ((height + gap) / habits < 2 * gap)
            {
                var high = Math.Max(1, Math.Round(height * done / habits));
                marks.Add(new MeterFill(new(slot.From, height - high, slot.Length, high), ColourRole.Accent, strength, MeterMarkLayout.Radius));
            }
            else
            {
                for (var block = habits - done; block < habits; block++)
                {
                    var at = MeterMarkLayout.Slot(block, habits, height, gap);
                    marks.Add(new MeterFill(new(slot.From, at.From, slot.Length, at.Length), ColourRole.Accent, strength, MeterMarkLayout.Radius));
                }
            }

            if (ago < Math.Max(1, Record.Since))
            {
                targets.Add(Target(new(slot.From, 0, slot.Length, height), ago));
            }
        }

        return [.. marks, .. targets];
    }
}
