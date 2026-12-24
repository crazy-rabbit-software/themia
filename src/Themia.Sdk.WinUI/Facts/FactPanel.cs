using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Facts;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Gauge;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Facts;

/// <summary>
/// [S-21960] The one-fact card drawn: each part of its plan (<see cref="FactCardPlan"/>) where the plan stands it. It chooses nothing. The
/// parts are kept and only what changed is written again, so a reading a second costs its text and nothing else.
/// </summary>
public sealed partial class FactPanel : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly Pool<Written> _texts = new(static () => new Written());
    private readonly Pool<Border> _shapes = new(static () => new Border { IsHitTestVisible = false });
    private readonly Pool<Line> _dashes = new(static () => new Line { Stroke = Family.Brush(ColourRole.TextSecondary), StrokeThickness = FamilyShape.Hairline, StrokeDashArray = [4, 4], IsHitTestVisible = false });
    private readonly Pool<FontIcon> _glyphs = new(static () => Family.Glyph(Themia.App.Shell.Glyphs.Info));
    private readonly Pool<SkyMoonDisc> _moons = new(static () => new SkyMoonDisc());
    private readonly Pool<Rows> _rows = new(static () => new Rows());
    private readonly Pool<MeterPlotView> _plots = new(static () => new MeterPlotView());
    private readonly Pool<Path> _sparks = new(static () => new Path { Stroke = Family.Brush(ColourRole.Accent), StrokeThickness = FamilyShape.Stroke, StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false });
    private readonly Pool<GaugeArc> _arcs = new(static () => new GaugeArc());
    private readonly Pool<Line> _marks = new(static () => new Line { Stroke = Family.Brush(ColourRole.TextSecondary), StrokeThickness = FamilyShape.Hairline, IsHitTestVisible = false });
    private readonly Grid _curveHolder = new() { IsHitTestVisible = false };
    private FactCurve? _curve;
    private object? _type;
    private FactCard? _card;
    private bool _bare;
    private bool _gauge;

    /// <summary>Draw <paramref name="card"/>, as the gauge where <paramref name="gauge"/>; bare on a transparent card.</summary>
    public void Show(FactCard card, bool bare, bool gauge)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (ReferenceEquals(card, _card) && bare == _bare && gauge == _gauge)
        {
            return;
        }

        (_card, _bare, _gauge) = (card, bare, gauge);
        Again();
    }

    /// <summary>[S-21960] The plan drawn last: what a render checks and a test reads.</summary>
    internal FactPlan? Drawn { get; private set; }

    protected override void Lay(double width, double height)
    {
        _texts.Rest();
        _shapes.Rest();
        _dashes.Rest();
        _glyphs.Rest();
        _moons.Rest();
        _rows.Rest();
        _plots.Rest();
        _sparks.Rest();
        _arcs.Rest();
        _marks.Rest();
        if (_card is not { } card)
        {
            return;
        }

        Drawn = FactCardPlan.Of(card, width, height, _ruler.Wide, _bare, _gauge);
        foreach (var part in Drawn.Parts)
        {
            Put(part);
        }
    }

    private void Put(FactPart part)
    {
        var box = part.Box;
        switch (part)
        {
            case FactText text:
                var written = _texts.Next();
                written.Show(text.Runs);

                // Measured whole, a line is never cut by the rounding of its box.
                Put(written.Block, box with { Width = box.Width + 1 });
                break;
            case FactShape shape:
                var bar = _shapes.Next();
                bar.Background = Family.Brush(shape.Role);
                bar.CornerRadius = new CornerRadius(shape.Radius);
                Put(bar, box);
                break;
            case FactDash:
                var dash = _dashes.Next();
                (dash.X2, dash.Y1, dash.Y2) = (box.Width, 0.5, 0.5);
                Canvas.SetZIndex(dash, 1);
                Put(dash, box);
                break;
            case FactGlyph glyph:
                var icon = _glyphs.Next();
                icon.Glyph = glyph.Glyph;
                icon.FontSize = box.Width;
                icon.Foreground = Family.Brush(glyph.Role);
                Put(icon, box);
                break;
            case FactMoon moon:
                var disc = _moons.Next();
                disc.Resize(box.Width);
                disc.Update(moon.Phase, moon.Southern, up: true);
                Canvas.SetZIndex(disc.Root, 1);
                Put(disc.Root, box);
                break;
            case FactRowsPart rows:
                var view = _rows.Next();
                view.Show(rows.Lines, _bare);
                Put(view.View, box);
                break;
            case FactPlot plot:
                var graph = _plots.Next();
                graph.Show(plot.Plot, plot.Marked);
                Put(graph, box);
                break;
            case FactSpark spark:
                var line = _sparks.Next();
                if (!spark.Equals(line.Tag))
                {
                    // Written in every pass it would ask for the next one.
                    (line.Tag, line.Data) = (spark, Spark(spark));
                }

                Put(line, box);
                break;
            case FactCurve curve:
                if (curve != _curve || !ReferenceEquals(_type, FamilyLook.Type))
                {
                    (_curve, _type) = (curve, FamilyLook.Type);
                    _curveHolder.Children.Clear();
                    _curveHolder.Children.Add(FactCurveDrawing.Of(curve, _ruler));
                }

                Put(_curveHolder, box);
                break;
            case FactArc arc:
                Arc(arc);
                break;
        }
    }

    private static readonly GaugeSegment[] Whole = [new(0, 1)];

    private void Arc(FactArc arc)
    {
        var view = _arcs.Next();
        if (!arc.Equals(view.Tag))
        {
            view.Tag = arc;
            view.Show(arc.Share ?? 0, Whole, arc.Role);
        }

        Put(view, arc.Box);
        var radius = arc.Box.Width / 2;
        foreach (var level in arc.Marks)
        {
            // Inside the arc, pointing at its middle.
            var angle = GaugeLayout.Angle(level) * Math.PI / 180;
            var (far, near) = (radius - FamilyShape.Track - 2, radius - FamilyShape.Track - 8);
            var mark = _marks.Next();
            (mark.X1, mark.Y1) = (radius + (far * Math.Cos(angle)), radius + (far * Math.Sin(angle)));
            (mark.X2, mark.Y2) = (radius + (near * Math.Cos(angle)), radius + (near * Math.Sin(angle)));
            Put(mark, arc.Box);
        }
    }

    private static PathGeometry Spark(FactSpark spark)
    {
        var geometry = new PathGeometry();
        var (width, height) = (spark.Box.Width, spark.Box.Height);
        PolyLineSegment? run = null;
        for (var i = 0; i < spark.Values.Count; i++)
        {
            if (!double.IsFinite(spark.Values[i]))
            {
                run = null;
                continue;
            }

            var share = spark.Top > 0 ? Math.Clamp(spark.Values[i] / spark.Top, 0, 1) : 0;
            var point = new Point(width * i / Math.Max(1, spark.Values.Count - 1), 1 + ((height - 2) * (1 - share)));
            if (run is null)
            {
                run = new PolyLineSegment();
                geometry.Figures.Add(new PathFigure { StartPoint = point, Segments = { run }, IsClosed = false, IsFilled = false });
            }
            else
            {
                run.Points.Add(point);
            }
        }

        return geometry;
    }

    /// <summary>Parts of one sort, made as the plan needs them and used again in its order.</summary>
    private sealed class Pool<T>(Func<T> make)
    {
        private readonly List<T> _made = [];
        private int _used;

        public void Rest() => _used = 0;

        public T Next()
        {
            if (_used == _made.Count)
            {
                _made.Add(make());
            }

            return _made[_used++];
        }
    }

    /// <summary>One line of text, written again only when it says something else.</summary>
    private sealed class Written
    {
        private IReadOnlyList<FactRun> _runs = [];

        public TextBlock Block { get; } = Make();

        public void Show(IReadOnlyList<FactRun> runs)
        {
            if (runs.SequenceEqual(_runs))
            {
                return;
            }

            _runs = runs;

            // The line is its tallest run's; every run on its own step stands on the one baseline.
            Family.Step(Block, runs.MaxBy(r => r.Step.LineHeight).Step);
            Block.Inlines.Clear();
            foreach (var run in runs)
            {
                Block.Inlines.Add(Family.Run(run.Step, run.Role, run.Text));
            }
        }

        private static TextBlock Make()
        {
            var block = Family.Text(FamilyType.Caption);
            block.TextTrimming = TextTrimming.None;
            block.IsHitTestVisible = false;
            Family.Figures(block);
            return block;
        }
    }

    /// <summary>A run of rows with their 16 marks, each kept for its place.</summary>
    private sealed class Rows
    {
        private readonly List<Lead> _leads = [];

        public FactRowsView View { get; } = new();

        public void Show(IReadOnlyList<FactLine> lines, bool bare)
        {
            View.Bare = bare;
            View.Show([.. lines.Select(l => l.Row)], i => Of(i, lines[i].Lead));
        }

        private Grid? Of(int row, FactLead? lead)
        {
            if (lead is null)
            {
                return null;
            }

            while (_leads.Count <= row)
            {
                _leads.Add(new Lead());
            }

            _leads[row].Show(lead);
            return _leads[row].Root;
        }
    }

    private sealed class Lead
    {
        private readonly FontIcon _glyph = Family.Glyph(Themia.App.Shell.Glyphs.Program);
        private SkyMoonDisc? _moon;
        private AppIconLead? _app;

        public Lead()
        {
            Root.Children.Add(_glyph);
            Root.ActualThemeChanged += (_, _) => _app?.ThemeChanged();
        }

        public Grid Root { get; } = new();

        public void Show(FactLead lead)
        {
            if (lead is FactMoonLead moon)
            {
                if (_moon is null)
                {
                    _moon = new SkyMoonDisc();
                    Root.Children.Add(_moon.Root);
                }

                _moon.Update(moon.Phase, moon.Southern, up: true);
            }

            if (_moon is not null)
            {
                _moon.Root.Visibility = lead is FactMoonLead ? Visibility.Visible : Visibility.Collapsed;
            }

            _glyph.Visibility = lead is FactMoonLead ? Visibility.Collapsed : Visibility.Visible;
            _glyph.Glyph = lead is FactGlyphLead glyph ? glyph.Glyph : Themia.App.Shell.Glyphs.Program;
            if (lead is FactAppLead app)
            {
                if (_app is null)
                {
                    _app = new AppIconLead(_glyph, () => Root, () => (int)Math.Ceiling(FamilyShape.Icon * Math.Max(1, Root.XamlRoot?.RasterizationScale ?? 2)));
                    Root.Children.Add(_app.Image);
                }

                _app.Show(app.File is { Length: > 0 } file ? file : null);
            }
            else
            {
                _app?.Show(null);
                if (lead is FactMoonLead)
                {
                    _glyph.Visibility = Visibility.Collapsed;
                }
            }
        }
    }
}
