using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.HabitHistory;

/// <summary>What the history's body draws: the log read once, its periods, its style, and what it may do.</summary>
/// <param name="Mark">A square is its day on the view's links, at the strength it is drawn; a habit's own square is not.</param>
/// <param name="Toggle">Ticks a habit in the current period; null where the list cannot be written.</param>
internal sealed record HabitHistoryFacts(
    HabitRecord Record,
    HabitCadence Cadence,
    HabitHistoryStyle Style,
    DayOfWeek FirstDay,
    Action<UIElement, HabitBucket, double> Mark,
    Action<UIElement> Forget,
    Action<string>? Toggle);

/// <summary>
/// [S-21940] The habit history's body, its parts where <see cref="HabitHistoryLayout"/> says: the share, the weeks, the legend and the habits,
/// or each habit over weeks of its own. The squares are made again only when their number changes; a tick or a new day recolours them.
/// </summary>
internal sealed partial class HabitHistoryCard : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly TextBlock _figure = HabitWriting.Block(FamilyType.Body);
    private readonly FontIcon _glyph = Family.Glyph(HabitHistoryModule.Glyph);
    private readonly TextBlock _subject = Words();
    private readonly TextBlock _span = Words();
    private readonly TextBlock _least = Words();
    private readonly TextBlock _order = Words(ColourRole.TextTertiary);
    private readonly TextBlock _more = Words(ColourRole.TextTertiary);
    private readonly TextBlock _none = Words();
    private readonly TextBlock _all = Words();
    private readonly List<Border> _shades = [];
    private readonly HabitSquares _weeks = new();
    private readonly HabitBars _bars = new();
    private readonly FactRowsView _rows = new();
    private readonly List<(TextBlock Name, ChartBar Bar, TextBlock Count)> _narrow = [];
    private readonly List<TextBlock> _columns = [];
    private readonly List<(TextBlock Name, TextBlock Run, HabitSquares Weeks)> _blocks = [];
    private readonly List<TextBlock> _letters = [];
    private readonly List<TextBlock> _months = [];

    private HabitHistoryFacts? _facts;

    public HabitHistoryCard()
    {
        for (var i = 0; i < HabitShades.Strengths.Count; i++)
        {
            var shade = new Border { CornerRadius = new CornerRadius(HabitSquares.Radius) };
            HabitSquares.Shade(shade, i);
            _shades.Add(shade);
        }
    }

    /// <summary>[S-21940] The title bar's height over the body now; 0 while it is hidden or gave way.</summary>
    public Func<double> Band { get; init; } = static () => 0;

    /// <summary>[S-21940] The card is transparent: its content ends on its edges, so it cuts what stands past the inset.</summary>
    public bool Bare
    {
        set
        {
            if (_bare != value)
            {
                _bare = value;
                Again();
            }
        }
    }

    private bool _bare;

    /// <summary>What it draws; null draws nothing.</summary>
    public HabitHistoryFacts? Facts
    {
        get => _facts;
        set
        {
            _facts = value;
            Refit();
        }
    }

    /// <summary>The card's size or its title bar changed.</summary>
    public void Refit()
    {
        Again();
    }

    /// <summary>Let go of every square.</summary>
    public void Clear()
    {
        _weeks.Clear();
        foreach (var block in _blocks)
        {
            block.Weeks.Clear();
        }
    }

    // ---- the layout ------------------------------------------------------------------------------------

    protected override void Lay(double width, double height)
    {
        if (_facts is not { } facts || facts.Record.Habits.Count == 0)
        {
            return;
        }

        var (record, locale, band) = (facts.Record, Strings.Current, Band());

        // The rule counts from the card's top, the body begins under its title bar.
        GraphBox Up(GraphBox box) => box.Width > 0 ? box with { Y = box.Y - band } : default;
        HabitWeeks Weeks(HabitWeeks weeks) => weeks with { Y = weeks.Y - band };

        var none = HabitHistoryStr.HabitHistory_None.Text();
        var all = HabitHistoryStr.HabitHistory_All.Text();
        var words = (None: _ruler.Wide(none, FamilyType.Caption), All: _ruler.Wide(all, FamilyType.Caption));
        var subject = HabitHistoryStr.HabitHistory_Subject.Text();
        var first = HabitHistoryStr.HabitHistory_LeastFirst.Text();
        double Widest(HabitSays says) => HabitWriting.Wide(_ruler, HabitHistoryWords.Most(says, locale, facts.Cadence), FamilyType.Body);
        var texts = new HistoryTexts(
            new HabitTexts(Widest(HabitSays.Named), Widest(HabitSays.Phrase), _ruler.Wide(subject, FamilyType.Caption),
                _ruler.Wide(HabitPeriods.Units(facts.Cadence.Period, HabitRecord.Window), FamilyType.Caption)),
            words.None + words.All + (2 * FamilySpace.S1) + (HabitShades.Strengths.Count * LegendStep) + LegendStep - LegendCell,
            Math.Ceiling(_ruler.Wide(first, FamilyType.Caption)) + 1,
            _ruler.Wide(HabitHistoryStr.HabitHistory_LeastBefore.Text(), FamilyType.Caption) + CardForms.Of(LeastNameRoom));

        var today = HabitPeriods.Day(record.Periods[0], facts.Cadence.Period);
        var row = HabitHistoryLayout.CurrentRow(today, facts.FirstDay);
        var perHabit = facts.Style == HabitHistoryStyle.PerHabit;
        var plan = HabitHistoryLayout.Plan(width, height + band, band, perHabit, record.Habits.Count, HabitHistoryLayout.WeeksHeld(record.Since, row), record.Held(HabitRecord.Window),
            today is not null, texts, _bare);

        if (plan.Head is { } head)
        {
            Head(facts, head, subject, width, height, bars: plan.Bars.Count > 0);
        }

        if (plan.Bars.Count > 0)
        {
            _bars.Show(plan.Bars, facts);
            Put(_bars, Up(plan.Bars.Box));
        }

        var letters = 0;
        if (plan.Weeks.Weeks > 0)
        {
            Squares(_weeks, Weeks(plan.Weeks), row, facts, habit: -1, ref letters);
        }

        if (plan.Legend.Width > 0)
        {
            Legend(Up(plan.Legend), none, all, words, plan.Worded);
        }

        // Habits all done as often as each other have no least one, and no order.
        var order = record.LeastFirst;
        if (record.DoneIn(order[0], HabitRecord.Window) < record.DoneIn(order[^1], HabitRecord.Window))
        {
            Say(_least, HabitHistoryStr.HabitHistory_Least.Format(("name", record.Habits[order[0]].Name)), Up(plan.Least), plan.Least.Y > plan.Legend.Y ? TextAlignment.Left : TextAlignment.Right);
            Say(_order, first, Up(plan.Order), plan.Order.Y > plan.Legend.Y ? TextAlignment.Left : TextAlignment.Right);
        }

        if (plan.Shown > 0)
        {
            Rows(facts, plan, Up(plan.Rows), Up(plan.Legend), order, width);
        }

        Blocks(facts, plan.Blocks, width, band, row, ref letters);
        Say(_more, HabitHistoryStr.HabitHistory_More.Format(("count", record.Habits.Count - plan.Blocks.Count)), Up(plan.More), TextAlignment.Left);
    }

    /// <summary>[S-21942] What "Least:" keeps for the name after it.</summary>
    private const double LeastNameRoom = 96;

    private const double LegendCell = 10, LegendStep = 14;

    private static TextBlock Words(ColourRole role = ColourRole.TextSecondary)
    {
        var text = Family.Text(FamilyType.Caption, role);
        Family.Figures(text);
        return text;
    }

    /// <summary>[S-21933] The share where no title bar says it; in a card as large as one with a title bar, beside what it was before as far as that stands whole.</summary>
    private void Head(HabitHistoryFacts facts, HabitLines head, string subject, double width, double height, bool bars)
    {
        var locale = Strings.Current;
        var said = HabitHistoryWords.Say(head.Says, locale, facts.Record, facts.Cadence);
        if (!bars && head.Says == HabitSays.Phrase && width >= CardForms.Of(HabitHistoryLayout.TitledWidth) && height >= CardForms.Of(HabitHistoryLayout.TitledHeight))
        {
            var room = width - (2 * FamilySpace.Inset);
            var compared = HabitHistoryWords.Named(locale, HabitHistoryWords.Compared(locale, facts.Record, facts.Cadence));
            var slack = HabitWriting.Slack(_ruler, HabitHistoryWords.Percent(locale, facts.Record.Percent()), HabitHistoryWords.Percent(locale, 100), FamilyType.Body);
            if (HabitWriting.Wide(_ruler, compared, FamilyType.Body) + slack <= room)
            {
                (said, head) = (compared, head with { Figure = head.Figure with { Width = room } });
            }
        }

        var widest = head.Says == HabitSays.Phrase ? said : HabitHistoryWords.Most(head.Says, locale, facts.Cadence);
        if (HabitWriting.Write(_ruler, _figure, head, said, widest))
        {
            Put(_figure, head.Figure);
        }
        else
        {
            // [S-21930] Where "100%" has no room at the least type: the kind's glyph, the whole line in its tooltip.
            ToolTipService.SetToolTip(_glyph, HabitHistoryWords.Say(HabitSays.Phrase, locale, facts.Record, facts.Cadence).Text);
            Put(_glyph, new GraphBox(CardForms.Middle(width, FamilyShape.Icon), CardForms.Middle(height, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon));
        }

        var align = head.Centred ? TextAlignment.Center : TextAlignment.Left;
        Say(_subject, subject, head.Subject, align);
        Say(_span, HabitHistoryWords.Span(locale, facts.Record, facts.Cadence), head.Span, align);
    }

    private void Say(TextBlock block, string text, GraphBox box, TextAlignment align)
    {
        if (box.Width > 0 && box.Height > 0)
        {
            block.Text = text;
            block.TextAlignment = align;
            Put(block, box);
        }
    }

    private void Squares(HabitSquares squares, HabitWeeks weeks, int row, HabitHistoryFacts facts, int habit, ref int letters)
    {
        squares.Show(weeks, row, facts, habit);
        Put(squares, new GraphBox(weeks.X, weeks.Y, weeks.Width, weeks.Height));
        Names(weeks, facts, row, ref letters);
    }

    /// <summary>[S-21941] The months over the weeks and the weekdays before them, where a square is a day; <paramref name="letters"/>: how many weekdays stand already.</summary>
    private void Names(HabitWeeks weeks, HabitHistoryFacts facts, int row, ref int letters)
    {
        var locale = Strings.Current;
        var line = Math.Ceiling(FamilyType.Caption.LineHeight);
        if (weeks.Letters > 0)
        {
            DayOfWeek[] named = [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday];
            for (var i = 0; i < named.Length; i++)
            {
                var text = At(_letters, letters++);
                text.Text = LocaleFormat.WeekdayName(locale, named[i], NameWidth.Narrow);
                var at = ((int)named[i] - (int)facts.FirstDay + HabitHistoryLayout.Days) % HabitHistoryLayout.Days;
                Put(text, new GraphBox(weeks.Letters, weeks.Y + (at * weeks.Step) + CardForms.Middle(weeks.Cell, line), Math.Max(1, weeks.X - weeks.Letters - 1), line));
            }
        }

        if (!weeks.Months)
        {
            return;
        }

        var firstDays = Enumerable.Range(0, weeks.Weeks)
            .Select(w => Math.Clamp(HabitHistoryLayout.Ago(w, weeks.Weeks, 0, row), 0, facts.Record.Periods.Count - 1))
            .Select(ago => HabitPeriods.Day(facts.Record.Periods[ago], facts.Cadence.Period)!.Value)
            .ToList();
        var months = HabitHistoryLayout.MonthNames(firstDays, weeks.Step, CardForms.Of(30));
        var end = 0.0;
        for (var i = 0; i < months.Count; i++)
        {
            var name = LocaleFormat.MonthName(locale, months[i].Month, NameWidth.Short);
            var wide = Math.Ceiling(_ruler.Wide(name, FamilyType.Caption)) + 1;
            if (HabitHistoryLayout.MonthAt(months[i].Week * weeks.Step, wide, weeks.Width, end) is { } x)
            {
                var text = At(_months, i);
                text.Text = name;
                Put(text, new GraphBox(weeks.X + x, weeks.Y - 2 - line, wide, line));
                end = x + wide + FamilySpace.S1;
            }
        }
    }

    /// <summary>[S-21932] The five squares from none to all, between the two words where they have room.</summary>
    private void Legend(GraphBox box, string none, string all, (double None, double All) words, bool worded)
    {
        var x = box.X;
        if (worded)
        {
            _none.Text = none;
            Put(_none, box with { Width = words.None });
            x += words.None + FamilySpace.S1;
        }

        foreach (var shade in _shades)
        {
            Put(shade, new GraphBox(x, box.Y + CardForms.Middle(box.Height, LegendCell), LegendCell, LegendCell));
            x += LegendStep;
        }

        if (worded)
        {
            _all.Text = all;
            Put(_all, new GraphBox(x + (2 * FamilySpace.S1) - (LegendStep - LegendCell), box.Y, words.All, box.Height));
        }
    }

    /// <summary>[S-21942] The habits, the least done first: their days of the last window as a bar and in words, from a wide card on with their run, their best and their year.</summary>
    private void Rows(HabitHistoryFacts facts, HabitHistoryPlan plan, GraphBox box, GraphBox heading, IReadOnlyList<int> order, double width)
    {
        var (record, locale) = (facts.Record, Strings.Current);
        var window = record.Held(HabitRecord.Window);
        var line = Math.Ceiling(FamilyType.Caption.LineHeight);
        if (width < CardForms.Of(FactRows.Room))
        {
            var (at, room) = (FamilySpace.Inset, box.Width - (2 * FamilySpace.Inset));
            var most = LocaleFormat.Integer(locale, HabitRecord.Window);
            var wide = Math.Ceiling(_ruler.Wide($"{most}/{most}", FamilyType.Caption)) + 1;
            for (var i = 0; i < plan.Shown; i++)
            {
                if (_narrow.Count <= i)
                {
                    _narrow.Add((Words(ColourRole.TextPrimary), new ChartBar(), Words()));
                }

                var (name, bar, count) = _narrow[i];
                var y = box.Y + (i * plan.Pitch) + 2;
                Say(name, record.Habits[order[i]].Name, new GraphBox(at, y, room, line), TextAlignment.Left);
                bar.Role(ColourRole.Accent);
                bar.Show(record.DoneIn(order[i], window) / (double)window);
                Put(bar, new GraphBox(at, y + line + CardForms.Middle(line, FamilyShape.Track), room - wide - FamilySpace.S2, FamilyShape.Track));
                Say(count, $"{LocaleFormat.Integer(locale, record.DoneIn(order[i], window))}/{LocaleFormat.Integer(locale, window)}", new GraphBox(at + room - wide, y + line, wide, line), TextAlignment.Right);
            }

            return;
        }

        _rows.Show([.. order.Take(plan.Shown).Select(h =>
        {
            var done = LocaleFormat.Integer(locale, record.DoneIn(h, window));
            var count = LocaleFormat.Integer(locale, window);
            return new FactRow(
                record.Habits[h].Name,
                FactValue.Of(HabitHistoryStr.HabitHistory_Of.Format(("done", done), ("count", count)), done),
                FactValue.Of($"{done}/{count}", done))
            {
                Share = record.DoneIn(h, window) / (double)window,
                Main = true,
            };
        })]);
        Put(_rows, box);
        if (!plan.Columns)
        {
            return;
        }

        var year = HabitRecord.Year(facts.Cadence.Period);
        var x = width - FamilySpace.Inset - HabitHistoryLayout.YearWidth;
        var columns = new List<(double X, double Width, string Title, Func<int, string> Value)>();
        if (year > 0)
        {
            columns.Add((x, HabitHistoryLayout.YearWidth, HabitHistoryStr.HabitHistory_Year.Text(), h => HabitHistoryWords.Percent(Strings.Current, record.Percent(h, year))));
            x -= HabitHistoryLayout.BestWidth + FamilySpace.S2;
        }
        else
        {
            x += HabitHistoryLayout.YearWidth - HabitHistoryLayout.BestWidth;
        }

        columns.Add((x, HabitHistoryLayout.BestWidth, HabitHistoryStr.HabitHistory_BestRun.Text(), h => HabitPeriods.Units(facts.Cadence.Period, record.Bests[h])));
        x -= HabitHistoryLayout.RunWidth + FamilySpace.S2;
        columns.Add((x, HabitHistoryLayout.RunWidth, HabitHistoryStr.HabitHistory_Run.Text(), h => HabitPeriods.Units(facts.Cadence.Period, record.Runs[h])));

        var next = 0;
        foreach (var (left, wide, title, value) in columns)
        {
            var head = At(_columns, next++);
            head.Foreground = Family.Brush(ColourRole.TextTertiary);
            Say(head, title, new GraphBox(left, heading.Y, wide, heading.Height), TextAlignment.Right);
            for (var i = 0; i < plan.Shown; i++)
            {
                var text = At(_columns, next++);
                text.Foreground = Family.Brush(ColourRole.TextSecondary);
                Say(text, value(order[i]), new GraphBox(left, box.Y + (i * CardForms.Row) + CardForms.Middle(CardForms.Row, heading.Height), wide, heading.Height), TextAlignment.Right);
            }
        }
    }

    /// <summary>[S-21943] Each habit's name and run, the first ones over their own weeks.</summary>
    private void Blocks(HabitHistoryFacts facts, IReadOnlyList<HabitBlock> blocks, double width, double band, int row, ref int letters)
    {
        var (record, locale) = (facts.Record, Strings.Current);
        var window = record.Held(HabitRecord.Window);
        var room = width - (2 * FamilySpace.Inset);

        // By the card's width alone, one way for all of them: the longest that leaves a name its room beside a run of three figures.
        FactValue[] Ways(int run, int most, int done)
        {
            var units = HabitPeriods.Units(facts.Cadence.Period, run);
            var best = HabitHistoryStr.HabitHistory_Best.Format(("count", LocaleFormat.Integer(most)));
            var count = HabitWords.Count(locale, done, window);
            return [FactValue.Of($"{units} · {best} · {count}", units), FactValue.Of($"{units} · {best}", units), FactValue.Plain(units), FactValue.Plain(string.Empty)];
        }

        const int Long = 888;
        var beside = room - CardForms.Of(HabitHistoryLayout.NameRoom) - FamilySpace.ColumnGap;
        var way = Array.FindIndex(Ways(Long, Long, window), w => HabitWriting.Wide(_ruler, w, FamilyType.Caption) <= beside) is >= 0 and var fits ? fits : 3;

        for (var i = 0; i < blocks.Count; i++)
        {
            if (_blocks.Count <= i)
            {
                _blocks.Add((Family.Text(FamilyType.Body), HabitWriting.Block(FamilyType.Caption), new HabitSquares()));
            }

            var (name, run, squares) = _blocks[i];
            var top = blocks[i].Line - band;

            // A habit never done has no run and no best one: the days it was not are all there is.
            var said = record.Bests[i] == 0 && way < 3 ? FactValue.Plain(HabitWords.Count(locale, 0, window)) : Ways(record.Runs[i], record.Bests[i], record.DoneIn(i, window))[way];
            name.Text = record.Habits[i].Name;
            var wide = Math.Ceiling(HabitWriting.Wide(_ruler, said, FamilyType.Caption));
            ToolTipService.SetToolTip(name, name.Text);
            Put(name, new GraphBox(FamilySpace.Inset, top + 2, wide > 0 ? Math.Max(1, room - wide - FamilySpace.ColumnGap) : room, Math.Ceiling(FamilyType.Body.LineHeight)));
            if (wide > 0)
            {
                HabitWriting.Write(run, said, FamilyType.Caption);
                run.TextAlignment = TextAlignment.Right;
                Put(run, new GraphBox(width - FamilySpace.Inset - wide, top + 5, wide, Math.Ceiling(FamilyType.Caption.LineHeight)));
            }

            if (blocks[i].Weeks.Weeks > 0)
            {
                Squares(squares, blocks[i].Weeks with { Y = blocks[i].Weeks.Y - band }, row, facts, habit: i, ref letters);
            }
        }
    }

    private static TextBlock At(List<TextBlock> texts, int index)
    {
        while (texts.Count <= index)
        {
            texts.Add(Words(ColourRole.TextTertiary));
        }

        return texts[index];
    }
}
