using Microsoft.UI.Xaml;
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
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.HabitHistory;

/// <summary>
/// [S-21942] The habits, the least done first: each its name, a bar of its days of the last window and those in words, and where the card has room its run, its best
/// and its year. A list longer than its card is cut by the foot and fades there as every list does, the rest a scroll away.
/// </summary>
internal sealed partial class HabitLinesView : Grid, IDisposable
{
    private readonly TextRuler _ruler = new();
    private readonly StackPanel _list = new() { HorizontalAlignment = HorizontalAlignment.Left };
    private readonly List<Line> _lines = [];
    private readonly ScrollFade _fade;

    public HabitLinesView()
    {
        var scroll = new ScrollViewer
        {
            Content = _list,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollMode = ScrollMode.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Disabled,
        };
        Children.Add(scroll);
        _fade = new ScrollFade(scroll, _list);
    }

    /// <summary>The columns' titles, a line of their own over the rows.</summary>
    public Line Heads { get; } = new();

    /// <summary>Write the titles over rows <paramref name="width"/> wide.</summary>
    public void Titles(HabitHistoryFacts facts, IReadOnlyList<int> order, double width)
    {
        var cadence = facts.Cadence.Period;
        var fit = Fit(facts, order);
        Heads.Write(HabitRowPlan.Of(width, 0, fit.Name, fit.Count, fit.Brief, columns: true, HabitRecord.Year(cadence) > 0),
            new(string.Empty, 0, FactValue.Plain(HabitPeriods.Units(cadence, facts.Record.Held(HabitRecord.Window))), HabitHistoryStr.HabitHistory_Run.Text(), HabitHistoryStr.HabitHistory_BestRun.Text(), HabitHistoryStr.HabitHistory_Year.Text()),
            heading: true);
    }

    /// <summary>Show the habits as rows <paramref name="width"/> wide and <paramref name="pitch"/> high.</summary>
    public void Show(HabitHistoryFacts facts, IReadOnlyList<int> order, double width, double pitch, bool columns)
    {
        var (record, locale, cadence) = (facts.Record, Strings.Current, facts.Cadence.Period);
        var window = record.Held(HabitRecord.Window);
        var fit = Fit(facts, order);
        var year = HabitRecord.Year(cadence);
        var plan = HabitRowPlan.Of(width, pitch, fit.Name, fit.Count, fit.Brief, columns, year > 0);
        _list.Width = width;
        while (_lines.Count < order.Count)
        {
            _lines.Add(new Line());
            _list.Children.Add(_lines[^1]);
        }

        for (var i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            line.Visibility = i < order.Count ? Visibility.Visible : Visibility.Collapsed;
            if (i >= order.Count)
            {
                continue;
            }

            // A habit never done has no run, no best one and no year: "0 of 30" is all there is to say.
            var (habit, run, best) = (order[i], record.Runs[order[i]], record.Bests[order[i]]);
            line.Height = pitch;
            line.Write(plan, new(
                record.Habits[habit].Name,
                record.DoneIn(habit, window) / (double)window,
                Count(locale, record.DoneIn(habit, window), window, plan.Brief),
                run > 0 ? HabitPeriods.Units(cadence, run) : string.Empty,
                best > 0 ? HabitPeriods.Units(cadence, best) : string.Empty,
                best > 0 && year > 0 ? HabitHistoryWords.Percent(locale, record.Percent(habit, year)) : string.Empty), heading: false);
        }

        _fade.Refresh();
    }

    /// <inheritdoc />
    public void Dispose() => _fade.Dispose();

    /// <summary>The widest name, and the figure's two ways at their widest: what all the rows share, so their bars begin and end on one line.</summary>
    private (double Name, double Count, double Brief) Fit(HabitHistoryFacts facts, IReadOnlyList<int> order)
    {
        double Most(bool brief) => Math.Ceiling(_ruler.Wide(Count(Strings.Current, HabitRecord.Window, HabitRecord.Window, brief).Text, FamilyType.Body)) + 1;
        return (Math.Ceiling(order.Max(h => _ruler.Wide(facts.Record.Habits[h].Name, FamilyType.Body))) + 1, Most(false), Most(true));
    }

    /// <summary>"10 of 30", or "10/30".</summary>
    private static FactValue Count(Locale locale, int done, int window, bool brief)
    {
        var (said, of) = (LocaleFormat.Integer(locale, done), LocaleFormat.Integer(locale, window));
        return FactValue.Of(brief ? $"{said}/{of}" : HabitHistoryStr.HabitHistory_Of.Format(locale, ("done", said), ("count", of)), said);
    }

    /// <summary>What a row says.</summary>
    internal sealed record Says(string Name, double Share, FactValue Count, string Run, string Best, string Year);

    /// <summary>One row, or the titles' line.</summary>
    internal sealed partial class Line : PlacedPanel
    {
        private readonly TextBlock _name = Family.Text(FamilyType.Body);
        private readonly ChartBar _bar = new();
        private readonly TextBlock _count = Figure(FamilyType.Body);
        private readonly TextBlock[] _columns = [Figure(FamilyType.Caption), Figure(FamilyType.Caption), Figure(FamilyType.Caption)];
        private (HabitRowPlan Plan, Says Says, bool Heading)? _drawn;

        public void Write(HabitRowPlan plan, Says says, bool heading)
        {
            _drawn = (plan, says, heading);
            Again();
        }

        protected override void Lay(double width, double height)
        {
            if (_drawn is not { } drawn)
            {
                return;
            }

            var (plan, says, heading) = drawn;
            var role = heading ? ColourRole.TextTertiary : ColourRole.TextSecondary;
            Family.Step(_name, plan.Two ? FamilyType.Caption : FamilyType.Body);
            _name.Text = says.Name;
            ToolTipService.SetToolTip(_name, says.Name.Length > 0 ? says.Name : null);
            _bar.Role(ColourRole.Accent);
            _bar.Show(says.Share);
            var step = plan.Two || heading ? FamilyType.Caption : FamilyType.Body;
            Family.Step(_count, step);
            _count.Inlines.Clear();
            foreach (var piece in says.Count.Pieces)
            {
                _count.Inlines.Add(Family.Run(step, heading ? role : plan.Two ? ColourRole.TextSecondary : piece.Ink(), piece.Text));
            }

            if (!heading)
            {
                Put(_name, plan.Name);
                Put(_bar, plan.Bar);
            }

            Put(_count, plan.Count);
            string[] words = [says.Run, says.Best, says.Year];
            GraphBox[] boxes = [plan.Run, plan.Best, plan.Year];
            for (var i = 0; i < words.Length; i++)
            {
                if (words[i].Length > 0)
                {
                    _columns[i].Text = words[i];
                    _columns[i].Foreground = Family.Brush(role);
                    Put(_columns[i], boxes[i]);
                }
            }
        }

        private static TextBlock Figure(TypeStep step)
        {
            var text = Family.Text(step);
            Family.Figures(text);
            text.TextAlignment = TextAlignment.Right;
            return text;
        }
    }
}
