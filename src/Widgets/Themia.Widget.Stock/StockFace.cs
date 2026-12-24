using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21120] The card's body: the facts drawn where <see cref="StockForms"/> says for its size, in the family's types and
/// colours. It decides nothing itself.
/// </summary>
internal sealed partial class StockFace : PlacedPanel
{
    /// <summary>[S-21107] An old change in its own hue: about what the family's second text level is to its first.</summary>
    private const double Older = 0.7;

    private readonly TextRuler _ruler = new();
    private readonly List<TextBlock> _lines = [];
    private readonly List<FactRowsView> _rows = [];
    private readonly List<Border> _plates = [];
    private readonly TrendFace _trend = new() { FlowDirection = FlowDirection.LeftToRight };
    private readonly FontIcon _stale = Family.Glyph(Glyphs.Warning, FamilyShape.Icon, ColourRole.Caution);

    private StockFacts? _facts;
    private bool _named;
    private bool _bare;
    private bool _hidden;

    /// <summary>Where the graph stands now, in the body; null without one: a moment is pointed at on it.</summary>
    public GraphBox? Graph { get; private set; }

    /// <summary>Whether the title bar says the name, or the user hid it.</summary>
    public bool Named
    {
        set
        {
            if (value != _named)
            {
                _named = value;
                Again();
            }
        }
    }

    /// <summary>[S-21107] Whether the user hid the title bar: an old answer has its glyph in the body then.</summary>
    public bool Hidden
    {
        set
        {
            if (value != _hidden)
            {
                _hidden = value;
                Again();
            }
        }
    }

    /// <summary>On no card: what is written reaches the edges.</summary>
    public bool Bare
    {
        set
        {
            if (value != _bare)
            {
                _bare = value;
                Again();
            }
        }
    }

    /// <summary>Show <paramref name="facts"/>; <paramref name="problems"/>: why an old answer is still shown, on its glyph.</summary>
    public void Show(StockFacts facts, IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(problems);
        _facts = facts;
        ToolTipService.SetToolTip(_stale, problems.Count > 0 ? string.Join('\n', problems) : null);
        Again();
    }

    protected override void Lay(double width, double height)
    {
        Graph = null;
        if (_facts is not { } facts)
        {
            return;
        }

        var plan = StockForms.Plan(facts, new StockBox(width, height, _named, _bare, _hidden), _ruler.Wide);
        for (var i = 0; i < plan.Lines.Count; i++)
        {
            while (_lines.Count <= i)
            {
                _lines.Add(NewLine());
            }

            Write(_lines[i], plan.Lines[i]);
            Put(_lines[i], plan.Lines[i].Box);
        }

        for (var i = 0; i < plan.Plates.Count; i++)
        {
            while (_plates.Count <= i)
            {
                // Behind the words, whichever came first.
                var plate = new Border { CornerRadius = new CornerRadius(FamilyShape.Radius), IsHitTestVisible = false };
                Canvas.SetZIndex(plate, -1);
                _plates.Add(plate);
            }

            _plates[i].Background = Family.Brush(plan.Plates[i].Ground);
            Put(_plates[i], plan.Plates[i].Box);
        }

        if (plan.Stale is { } glyph)
        {
            Put(_stale, glyph);
        }

        for (var i = 0; i < plan.Rows.Count; i++)
        {
            while (_rows.Count <= i)
            {
                _rows.Add(new FactRowsView());
            }

            _rows[i].Bare = _bare;
            _rows[i].Show([.. plan.Rows[i].Facts.Select(Row)]);
            Put(_rows[i], plan.Rows[i].Box);
        }

        if (plan.Trend is { } trend)
        {
            Graph = trend.Box;
            _trend.Show(trend);
            Put(_trend, trend.Box);
        }
    }

    /// <summary>A fact as a shared row with its shorter ways to be said, a gain's or a loss's value in its colour; [S-21128] on no card its sign alone says which.</summary>
    private FactRow Row(StockFact fact)
    {
        FactValue Value(string text) => _bare || fact.Role == ColourRole.TextPrimary ? FactValue.Plain(text) : FactValue.Plain(text).In(fact.Role);
        FactValue[] values = fact.BriefValue.Length > 0 ? [Value(fact.Value), Value(fact.BriefValue)] : [Value(fact.Value)];
        return new FactRow(fact.Name, values) { Shorter = fact.Brief.Length > 0 ? [fact.Brief] : [] };
    }

    private static TextBlock NewLine()
    {
        var line = Family.Text(FamilyType.Body);
        line.TextTrimming = TextTrimming.CharacterEllipsis;
        Family.Figures(line);
        return line;
    }

    /// <summary>A line's pieces, each in its type and its colour.</summary>
    private static void Write(TextBlock text, StockLine line)
    {
        text.Opacity = line.Old ? Older : 1;
        Family.Step(text, line.Words.MaxBy(w => w.Step.FontSize).Step);
        text.Inlines.Clear();
        foreach (var piece in line.Words)
        {
            text.Inlines.Add(Family.Run(piece.Step, piece.Role, piece.Text));
        }
    }

    /// <summary>[S-21121] The graph's box: the shared chart, and over it the dashed line, the two dots and the words. Time runs left to right in every language.</summary>
    private sealed partial class TrendFace : PlacedPanel
    {
        private readonly Chart _chart = new();
        private readonly Line _base = new() { StrokeThickness = FamilyShape.Hairline, StrokeDashArray = [FamilyShape.Track, FamilyShape.Track], IsHitTestVisible = false };
        private readonly List<Ellipse> _dots = [];
        private readonly List<TextBlock> _labels = [];
        private StockTrend? _plan;

        public void Show(StockTrend trend)
        {
            _plan = trend;
            Again();
        }

        protected override void Lay(double width, double height)
        {
            if (_plan is not { } plan)
            {
                return;
            }

            _chart.Role(plan.Role);
            _chart.Show(plan.Model);
            Put(_chart, new GraphBox(0, 0, width, height));
            if (plan.Base is { } level)
            {
                _base.Stroke = Family.Brush(ColourRole.TextTertiary);
                (_base.X1, _base.X2, _base.Y1, _base.Y2) = (0, width, 1, 1);
                Put(_base, new GraphBox(0, Math.Round(level) - 1, width, 2));
            }

            for (var i = 0; i < plan.Dots.Count; i++)
            {
                while (_dots.Count <= i)
                {
                    _dots.Add(new Ellipse { IsHitTestVisible = false });
                }

                _dots[i].Fill = Family.Brush(plan.Role);
                Put(_dots[i], plan.Dots[i]);
            }

            for (var i = 0; i < plan.Labels.Count; i++)
            {
                while (_labels.Count <= i)
                {
                    _labels.Add(NewLine());
                }

                Write(_labels[i], plan.Labels[i]);
                Put(_labels[i], plan.Labels[i].Box);
            }
        }
    }
}
