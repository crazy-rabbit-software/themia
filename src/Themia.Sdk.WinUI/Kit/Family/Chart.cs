using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell.Motion;
using Themia.Sdk.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-6717] [S-6750] [S-6751] [S-6753] [S-6754] The one chart every graph widget draws through (owner, 2026-11-19: "they
/// should reuse more of the same components"): the histories, the weather graphs, a price's period, a rate's days, the
/// rain's next two hours. Its box is the plot, the card's edge to edge (owner, 2026-11-19: "Plot edge to edge"): behind,
/// the shaded spans, the days' hairlines and (Detailed) the value grid; then the series as its type says (the line at 2
/// with its 16 % wash down to the foot, the line alone, round columns, or candles rising in the model's role (the accent, a price's Gain) and falling
/// Critical), each piece in its role, the second series tertiary or, one of a pair, in the accent's other step ([S-20954]); over it the moment now, the figures, and what it writes
/// inside the plot at the family's inset (<see cref="ChartPlot.Frame"/>): the values on the grid, the times (Detailed) or
/// the window's ends (Simple) along the foot, the low and the high with their dots and the latest value's hairline and
/// pill, and a caption. Its owner's parts over the plot (a reading, a top line, the wind's arrows) stand in the room the
/// model names, the line kept clear of them. A series with nothing to draw is drawn at its baseline, the frame and all,
/// with its caption: never no chart ([S-6753]). Geometry is <see cref="ChartPlot"/>'s and <see cref="ChartRules"/>'; the
/// chart redraws when its box or its model changes. Time runs left to right in every language: its owner says so.
/// <para>
/// [S-6334] Smooth graphs (WR-72): with the mode on, a live history's line (<see cref="ChartModel.Live"/>) that moved a
/// slot on is drawn where it stood and glides to where it stands (<see cref="ChartGlide"/>): the series is a layer of its
/// own, clipped to the plot, moved by the compositor alone, so nothing of ours runs between two readings ([S-6330]). What
/// is written (a Detailed chart), columns and candles step as ever, and so does everything while the mode or Windows'
/// animation effects are off.
/// </para>
/// </summary>
public sealed partial class Chart : Grid
{
    /// <summary>[S-1310] A marked point's dot: the line's stroke either side of the track, so it reads on the 2 px line.</summary>
    public const double MarkerDot = FamilyShape.Track + FamilyShape.Stroke;

    // Three layers in the drawing's order: what lies behind the series, the series (in a host that clips it to the plot
    // while it glides, [S-6334]) and what stands over it.
    private readonly Canvas _back = new();
    private readonly Grid _plot = new();
    private readonly Canvas _series = new();
    private readonly Canvas _canvas = new();
    private Canvas _into;

    // [S-6334] The last draw's live history and its series as the owner gave them, when its window last moved on
    // (Environment.TickCount64; 0: not yet), and the glide under way: its slot, the box it was laid for, when it ends and
    // the samples it draws before the series' first.
    private ChartLive? _live;
    private IReadOnlyList<ChartSample> _shown = [];
    private IReadOnlyList<ChartSample> _shownSecond = [];
    private long _movedAt;
    private (long Slot, double Width, long Until, IReadOnlyList<ChartSample> Lead, IReadOnlyList<ChartSample> LeadSecond)? _glide;
    private bool _glides;

    /// <summary>[S-6334] Whether the last draw left its line gliding (what a check reads; the motion is the compositor's).</summary>
    public bool Gliding => _glide is not null;

    /// <summary>[S-6334] How many samples the glide under way draws before the line's first (0: none, or no glide).</summary>
    public int GlideLead => _glide?.Lead.Count ?? 0;

    // What is drawn in the chart's role (a sample with no role of its own): recoloured in place when the role changes.
    private readonly List<(Shape? Shape, Border? Bar, bool Fill)> _roled = [];
    // [S-6754] What it writes this draw, each with its box and its rank (the lower first): kept where it touches none kept before.
    private readonly List<(UIElement Element, Rect Box, int Rank)> _written = [];
    private ChartModel _model = ChartModel.Empty;
    private Func<Size, ChartModel>? _layout;
    private ColourRole _role = ColourRole.Accent;

    public Chart()
    {
        IsHitTestVisible = false;
        _into = _canvas;
        _plot.Children.Add(_series);
        Children.Add(_back);
        Children.Add(_plot);
        Children.Add(_canvas);
        SizeChanged += (_, _) => Draw();
    }

    /// <summary>What it draws now.</summary>
    public ChartModel Model => _model;

    /// <summary>[S-6754] Where it laid its parts the last time it drew (null before it had a box).</summary>
    public ChartFrame? Frame { get; private set; }

    /// <summary>[S-6754] It drew in a new frame: an owner's parts over the plot (the wind's arrows, a marker) follow it.</summary>
    public event Action<ChartFrame>? Drawn;

    /// <summary>Draw <paramref name="model"/>; it is drawn again whenever the chart's box changes.</summary>
    public void Show(ChartModel model)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _layout = null;
        Draw();
    }

    /// <summary>Draw the model <paramref name="layout"/> lays out for the chart's box, laid out again whenever the box changes.</summary>
    public void Show(Func<Size, ChartModel> layout)
    {
        _layout = layout ?? throw new ArgumentNullException(nameof(layout));
        Draw();
    }

    /// <summary>[S-6717] The role of the samples with none of their own: the accent, or Caution/Critical over a threshold; recoloured in place.</summary>
    public void Role(ColourRole role)
    {
        if (role == _role)
        {
            return;
        }

        _role = role;
        if (_model.Pair)
        {
            // Its second series has a colour that goes with the first's.
            Draw();
            return;
        }

        var brush = Family.Brush(role);
        foreach (var (shape, bar, fill) in _roled)
        {
            if (bar is not null)
            {
                bar.Background = brush;
            }
            else if (fill)
            {
                shape!.Fill = brush;
            }
            else
            {
                shape!.Stroke = brush;
            }
        }
    }

    /// <summary>[S-6754] Which written label gives way to which where two would touch: the lower rank stays.</summary>
    private const int CaptionRank = 0, LatestRank = 1, FigureRank = 2, ExtremeRank = 3, TimeRank = 4, ValueRank = 5;

    private void Draw()
    {
        _back.Children.Clear();
        _series.Children.Clear();
        _canvas.Children.Clear();
        _into = _back;
        _roled.Clear();
        _written.Clear();
        var (w, h) = (ActualWidth, ActualHeight);
        if (!(w > 0) || !(h > 0))
        {
            return;
        }

        if (_layout is { } layout)
        {
            _model = layout(new Size(w, h));
        }

        var model = _model;
        var (cell, candles) = model.Type == ChartType.Candles && !model.Laid ? ChartPlot.Periods(model, w) : (0, []);
        if (candles.Count > 0)
        {
            model = model with { Low = Math.Min(model.Low, candles.Min(c => c.Candle.Low)), High = Math.Max(model.High, candles.Max(c => c.Candle.High)) };
        }

        // [S-6754] The plot is the whole box; what is written stands inside it, the line clear of it.
        var frame = ChartPlot.Frame(model, w, h);
        var plot = new Plot(model, frame);

        // [S-6753] A chart with nothing to draw stands at its baseline; a curve its owner laid out is drawn as given.
        var samples = model.Laid ? model.Series : ChartPlot.Drawn(model, w);
        var empty = !ChartPlot.HasLine(model.Series) && candles.Count == 0;

        // [S-6334] A live line that moved a slot on: drawn with the slots that left before its first, then glided in.
        var glide = Glide(ref model, ref samples, plot.Detailed || candles.Count > 0, w, h);

        foreach (var shade in model.Shades)
        {
            var from = Math.Clamp(shade.From, 0, w);
            var to = Math.Clamp(shade.To, 0, w);
            if (to - from > 0)
            {
                Add(new Rectangle { Width = to - from, Height = h, Fill = Family.Brush(ColourRole.Subtle), RadiusX = FamilyShape.Radius, RadiusY = FamilyShape.Radius }, from, 0);
            }
        }

        foreach (var x in model.Rules)
        {
            Down(x, frame, ColourRole.Track);
        }

        if (plot.Detailed)
        {
            Grid(model, plot, frame, labels: false);
        }

        _into = _series;
        if (model.Type == ChartType.Bars && !model.Laid)
        {
            Bars(model, samples, plot, w);
            if (!model.Pair)
            {
                Second(model, plot);
            }
        }
        else if (candles.Count > 0)
        {
            Candles(model, candles, plot, cell);
        }
        else
        {
            Lines(model, samples, plot, h);
        }

        _into = _canvas;
        if (model.Now is { } now && now >= 0 && now <= w)
        {
            Now(model, samples, plot, frame, now);
        }

        if (plot.Detailed)
        {
            Grid(model, plot, frame, labels: true);
        }

        Marks(model, plot, frame, w);
        if (plot.Detailed && !empty && !model.Laid)
        {
            Extremes(model, samples, candles, plot, frame, w);
        }

        if (plot.Detailed)
        {
            Times(model.Times, frame);
        }
        else if (model.Ends is { } ends)
        {
            Ends(ends, frame);
        }

        if (model.Caption.Length > 0)
        {
            var caption = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, model.Caption);
            caption.MaxWidth = frame.Text.Width;
            caption.TextTrimming = TextTrimming.CharacterEllipsis;
            caption.TextWrapping = TextWrapping.NoWrap;
            Written(caption, frame.Text.Left, frame.CaptionTop, CaptionRank);
        }

        Settle();
        if (glide is { } start)
        {
            Slide(start.From, start.Over);
        }

        Frame = frame;
        Drawn?.Invoke(frame);
    }

    /// <summary>
    /// [S-6334] What this draw glides: where Smooth graphs is on and the model is a live line that moved one or two slots
    /// on since the last draw, at a steady pace, the series gets the samples that left the window before its first
    /// (<see cref="ChartGlide.Lead"/>) and the layer starts that far to the right, gliding home over the time the last
    /// move took. The same slot drawn again while its glide runs (a new box height, a slot still filling) keeps those
    /// samples and the glide; anything else (the mode off, a written chart, another history, an unsteady pace) is drawn
    /// settled, the layer at rest.
    /// </summary>
    private (double From, TimeSpan Over)? Glide(ref ChartModel model, ref IReadOnlyList<ChartSample> samples, bool written, double w, double h)
    {
        var (was, before, beforeSecond) = (_live, _shown, _shownSecond);
        var live = model.Live;
        (_live, _shown, _shownSecond) = (live, model.Series, model.Second);

        var smooth = live is not null && FamilyMotion.SmoothGraphs && !written && !model.Laid
            && model.Type is ChartType.Area or ChartType.Line && ChartPlot.HasLine(model.Series) && SystemMotion.AnimationsEnabled;
        if (!smooth || live is not { } at)
        {
            _plot.Clip = null;
            _movedAt = 0;
            Rest();
            return null;
        }

        // The glide's samples stand outside the plot: the series' layer is cut at its box.
        _plot.Clip = new RectangleGeometry { Rect = new Rect(0, 0, w, h) };
        var now = Environment.TickCount64;
        var moved = ChartGlide.Moved(was, live);
        if (moved > 0)
        {
            var over = _movedAt > 0 ? ChartGlide.Over(now - _movedAt) : null;
            _movedAt = now;
            if (over is not { } time)
            {
                // The first move of a history, or an unsteady one: there is no pace to glide at yet.
                Rest();
                return null;
            }

            var lead = ChartGlide.Lead(before, model.Series, moved, at.Step);
            var leadSecond = ChartGlide.Lead(beforeSecond, model.Second, moved, at.Step);
            _glide = (at.Slot, w, now + (long)time.TotalMilliseconds, lead, leadSecond);
            Leading(ref model, ref samples, lead, leadSecond);
            return (moved * at.Step, time);
        }

        if (was is { } last && last.Slot == at.Slot && _glide is { } running && running.Slot == at.Slot && Math.Abs(running.Width - w) < 0.5 && now < running.Until)
        {
            Leading(ref model, ref samples, running.Lead, running.LeadSecond);
            return null;
        }

        if (was is not { } same || same.Slot != at.Slot)
        {
            // Another history, or one that jumped: its pace starts again.
            _movedAt = 0;
        }

        Rest();
        return null;
    }

    /// <summary>[S-6334] The series and the second series with a glide's samples before their first.</summary>
    private static void Leading(ref ChartModel model, ref IReadOnlyList<ChartSample> samples, IReadOnlyList<ChartSample> lead, IReadOnlyList<ChartSample> leadSecond)
    {
        if (lead.Count > 0)
        {
            samples = [.. lead, .. samples];
        }

        if (leadSecond.Count > 0)
        {
            model = model with { Second = [.. leadSecond, .. model.Second] };
        }
    }

    /// <summary>[S-6334] Start the series' layer <paramref name="from"/> DIPs to the right and glide it home, evenly, on the compositor.</summary>
    private void Slide(double from, TimeSpan over)
    {
        if (!_glides)
        {
            ElementCompositionPreview.SetIsTranslationEnabled(_series, true);
            _glides = true;
        }

        var visual = ElementCompositionPreview.GetElementVisual(_series);
        var compositor = visual.Compositor;
        var home = compositor.CreateScalarKeyFrameAnimation();
        home.InsertKeyFrame(0f, (float)from);
        home.InsertKeyFrame(1f, 0f, compositor.CreateLinearEasingFunction());
        home.Duration = over;
        visual.StartAnimation("Translation.X", home);
    }

    /// <summary>[S-6334] The series' layer where it is drawn, no glide under way (nothing to do for a chart that never glided).</summary>
    private void Rest()
    {
        _glide = null;
        if (!_glides)
        {
            return;
        }

        var visual = ElementCompositionPreview.GetElementVisual(_series);
        visual.StopAnimation("Translation.X");
        visual.Properties.InsertVector3("Translation", System.Numerics.Vector3.Zero);
    }

    /// <summary>The value scale in the frame's band: where a value stands on the line and as a column's top.</summary>
    private readonly struct Plot
    {
        private readonly ChartModel _model;

        public Plot(ChartModel model, ChartFrame frame)
        {
            _model = model;
            Detailed = model.Detail == ChartDetail.Detailed;
            Top = frame.LineTop;
            Band = frame.Band;
            Width = frame.Plot.Width;

            // Columns stand on the band's foot (over what is written at the plot's foot) and rise to its top.
            Foot = Math.Max(frame.LineTop, frame.LineBottom);
            Room = Math.Max(0, Foot - Top);
        }

        public bool Detailed { get; }

        public double Width { get; }

        public double Top { get; }

        public double Band { get; }

        public double Foot { get; }

        public double Room { get; }

        /// <summary>A value's height on the line.</summary>
        public double Y(double value) => _model.Laid ? value : Top + ChartRules.Y(_model.Fraction(value), Band);

        /// <summary>A value's height as a column's top.</summary>
        public double Column(double value) => Foot - (_model.Fraction(value) * Room);

        /// <summary>Where a value is drawn for this type.</summary>
        public double At(double value) => _model.Type == ChartType.Bars ? Column(value) : Y(value);
    }

    /// <summary>
    /// [S-6751] [S-6754] The value grid: a Track hairline at each nice step across the whole plot behind the series, and
    /// (<paramref name="labels"/>, drawn over the series so a column never hides it) its value over it at the text's inset,
    /// on the Solid pill: the series runs under the values at the plot's left side, and a line or a column through a value
    /// would be read as part of it.
    /// </summary>
    private void Grid(ChartModel model, Plot plot, ChartFrame frame, bool labels)
    {
        if (model.Laid)
        {
            return;
        }

        var w = frame.Plot.Width;
        var line = FamilyType.CaptionLine;
        foreach (var tick in ChartPlot.Ticks(model.Low, model.High, ChartPlot.ValueRoom(model.Type == ChartType.Bars ? plot.Room : plot.Band), model.TickUnit))
        {
            var y = plot.At(tick);
            if (!labels)
            {
                Add(new Rectangle { Width = w, Height = FamilyShape.Hairline, Fill = Family.Brush(ColourRole.Track) }, 0, y - (FamilyShape.Hairline / 2));
                continue;
            }

            // The foot's own value is not written: it is where the line rests, and its words would lie on it. A chart
            // with a caption (nothing to draw) writes no values: they would say a scale of nothing, under its words.
            if (model.Format is { } format && tick > model.Low && model.Caption.Length == 0)
            {
                Write(format(tick), ColourRole.TextTertiary, frame.Text.Left, ChartPlot.Within(frame, y - line, line), scrim: true, ValueRank);
            }
        }
    }

    /// <summary>The line and its wash: each run of samples as stretches of one role; washes, then the second series, then the lines.</summary>
    private void Lines(ChartModel model, IReadOnlyList<ChartSample> samples, Plot plot, double h)
    {
        // [S-6754] The wash runs down to the plot's foot, the card's: the fill reaches the edge under what is written there.
        var type = model.Type == ChartType.Line ? ChartType.Line : ChartType.Area;
        samples = model.Laid ? samples : ChartPlot.ToEdges(samples, plot.Width);
        var washes = new List<(Path, ColourRole?)>();
        var lines = new List<(Path, ColourRole?)>();
        var dots = new List<(Point, ColourRole?)>();
        foreach (var (first, last) in ChartPlot.Runs(samples))
        {
            if (first == last)
            {
                if (model.LoneDots)
                {
                    dots.Add((new Point(samples[first].X, plot.Y(samples[first].Value)), samples[first].Role));
                }

                continue;
            }

            var start = first;
            while (start < last)
            {
                var role = Piece(samples[start], samples[start + 1]);
                var end = start + 1;
                while (end < last && Piece(samples[end], samples[end + 1]) == role)
                {
                    end++;
                }

                var points = new List<ChartPoint>(end - start + 1);
                for (var i = start; i <= end; i++)
                {
                    points.Add(new ChartPoint(samples[i].X, plot.Y(samples[i].Value)));
                }

                var outline = ChartPlot.Outline(points, type, h);
                if (outline.Area.Count > 0)
                {
                    washes.Add((new Path { Data = Figure(outline.Area, closed: true), Opacity = FamilyShape.Wash }, role));
                }

                var stroke = new Path { Data = Figure(outline.Line, closed: false), StrokeThickness = FamilyShape.Stroke, StrokeLineJoin = PenLineJoin.Round };
                if (model.RoundCaps)
                {
                    stroke.StrokeStartLineCap = PenLineCap.Round;
                    stroke.StrokeEndLineCap = PenLineCap.Round;
                }

                lines.Add((stroke, role));
                start = end;
            }
        }

        if (model.Pair && type == ChartType.Area)
        {
            // [S-20103] Both together washed first: under the first reading the two washes add up, over it the second's stands alone.
            foreach (var run in SecondRuns(model, plot))
            {
                Paint(new Path { Data = Figure(ChartPlot.Outline(run, type, h).Area, closed: true), Opacity = FamilyShape.Wash }, ColourRoles.Second(_role).Role, fill: true);
            }
        }

        foreach (var (wash, role) in washes)
        {
            Paint(wash, role, fill: true);
        }

        if (model.Pair)
        {
            var (second, strength) = ColourRoles.Second(_role);
            foreach (var run in SecondRuns(model, plot))
            {
                Paint(new Path { Data = Figure(run, closed: false), StrokeThickness = FamilyShape.Stroke, StrokeLineJoin = PenLineJoin.Round, Opacity = strength }, second, fill: false);
            }
        }
        else
        {
            Second(model, plot);
        }

        foreach (var (stroke, role) in lines)
        {
            Paint(stroke, role, fill: false);
        }

        foreach (var (at, role) in dots)
        {
            Dot(at, role, FamilyShape.Track * 2);
        }
    }

    /// <summary>The role a piece between two samples is drawn in: the chart's own (null) when neither has one, else the worse of the two.</summary>
    private ColourRole? Piece(ChartSample a, ChartSample b)
        => a.Role is null && b.Role is null ? null : ChartPlot.Worse(a.Role ?? _role, b.Role ?? _role);

    /// <summary>The second series: tertiary, each run on the same scale.</summary>
    private void Second(ChartModel model, Plot plot)
    {
        foreach (var points in SecondRuns(model, plot))
        {
            Add(new Path { Data = Figure(points, closed: false), Stroke = Family.Brush(ColourRole.TextTertiary), StrokeThickness = FamilyShape.Stroke, StrokeLineJoin = PenLineJoin.Round }, 0, 0);
        }
    }

    /// <summary>The second series' unbroken runs of two samples or more, as points in the plot.</summary>
    private static IEnumerable<IReadOnlyList<ChartPoint>> SecondRuns(ChartModel model, Plot plot)
    {
        var second = model.Laid ? model.Second : ChartPlot.ToEdges(model.Second, plot.Width);
        foreach (var (first, last) in ChartPlot.Runs(second))
        {
            if (last == first)
            {
                continue;
            }

            var points = new List<ChartPoint>(last - first + 1);
            for (var i = first; i <= last; i++)
            {
                points.Add(new ChartPoint(second[i].X, plot.Y(second[i].Value)));
            }

            yield return points;
        }
    }

    /// <summary>
    /// [S-6750] [S-6753] A round column per sample over nothing, filled from the band's foot in its role; with no column to
    /// draw (nothing yet, or every value nothing: a dry day), the foot's hairline across the plot, so the chart still stands.
    /// [S-19110] A chart of slots (<see cref="ChartModel.Rests"/>) draws a slot at nothing as its rest instead: the least
    /// column in the Track role, so every day or quarter stands in the same look. [S-20103] A pair's column is the two readings
    /// together in the second's shade, the first's share of it from the foot in full over it: stacked, its top their sum.
    /// </summary>
    private void Bars(ChartModel model, IReadOnlyList<ChartSample> samples, Plot plot, double w)
    {
        var pair = model.Pair && model.Second.Count == samples.Count;
        var rests = model.Rests && samples.Count > 0;
        if (!rests && !samples.Any(sample => model.Fraction(sample.Value) > 0) && !(pair && model.Second.Any(sample => model.Fraction(sample.Value) > 0)))
        {
            Add(new Rectangle { Width = w, Height = FamilyShape.Hairline, Fill = Family.Brush(ColourRole.Track) }, 0, plot.Foot - FamilyShape.Hairline);
            return;
        }

        var width = ChartPlot.ColumnWidth(model, w);
        var least = Math.Min(width, FamilyShape.Track);
        for (var i = 0; i < samples.Count; i++)
        {
            var sample = samples[i];
            var first = model.Fraction(sample.Value);
            var share = pair ? model.Fraction(model.Second[i].Value) : first;
            if (!(share > 0))
            {
                if (rests)
                {
                    Add(new Border { Width = width, Height = least, CornerRadius = Family.Round(width, least), Background = Family.Brush(ColourRole.Track) }, Inside(sample.X), plot.Foot - least);
                }

                continue;
            }

            // A wet hour never under the track, so a drizzle is a low pill, not a dot as tall as a downpour.
            var height = Math.Max(least, share * plot.Room);
            if (pair)
            {
                Column(sample, height, second: true);
                height *= first / share;
            }

            if (height > 0)
            {
                Column(sample, height, second: false);
            }
        }

        void Column(ChartSample sample, double height, bool second)
        {
            ColourRole? role = sample.Role;
            var strength = 1d;
            if (second)
            {
                (role, strength) = ColourRoles.Second(sample.Role ?? _role);
            }

            var bar = new Border { Width = width, Height = height, CornerRadius = Family.Round(width, height), Opacity = strength };
            Paint(bar, role);
            Add(bar, Inside(sample.X), plot.Foot - height);
        }

        // A column is never cut by the plot's edge: one centred nearer it than half its width stands against it.
        double Inside(double x) => Math.Clamp(x - (width / 2), 0, Math.Max(0, w - width));
    }

    /// <summary>[S-6750] Each candle: its wick a hairline from the low to the high, its body from the open to the close, up in the model's role (<see cref="ChartModel.Rise"/>), down Critical.</summary>
    private void Candles(ChartModel model, IReadOnlyList<(double X, Candle Candle)> candles, Plot plot, double cell)
    {
        foreach (var (x, candle) in candles)
        {
            var shape = ChartPlot.Shape(candle, x, cell, plot.Y);
            var brush = Family.Brush(model.CandleRole(shape.Rises));
            Add(new Rectangle { Width = FamilyShape.Hairline, Height = Math.Max(FamilyShape.Hairline, shape.WickBottom - shape.WickTop), Fill = brush }, shape.WickX - (FamilyShape.Hairline / 2), shape.WickTop);
            Add(new Rectangle { Width = shape.BodyWidth, Height = shape.BodyHeight, Fill = brush, RadiusX = FamilyShape.Hairline, RadiusY = FamilyShape.Hairline }, shape.BodyLeft, shape.BodyTop);
        }
    }

    /// <summary>The moment now: a secondary hairline down the plot and, on a line, a dot where the line is between its two samples.</summary>
    private void Now(ChartModel model, IReadOnlyList<ChartSample> samples, Plot plot, ChartFrame frame, double x)
    {
        Down(x, frame, ColourRole.TextSecondary);
        if (model.Type is ChartType.Bars or ChartType.Candles || samples.Count == 0)
        {
            return;
        }

        var i = 0;
        while (i < samples.Count - 1 && samples[i + 1].X <= x)
        {
            i++;
        }

        var j = Math.Min(i + 1, samples.Count - 1);
        if (!double.IsFinite(samples[i].Value))
        {
            return;
        }

        var a = samples[i].Value;
        var b = double.IsFinite(samples[j].Value) ? samples[j].Value : a;
        var span = samples[j].X - samples[i].X;
        var t = span > 0 ? Math.Clamp((x - samples[i].X) / span, 0, 1) : 0;
        Dot(new Point(x, plot.Y(a + ((b - a) * t))), samples[i].Role, FamilyShape.Track * 2);
    }

    /// <summary>The figures at their points: over or under the point (over a column), kept inside the text box; a dot where asked.</summary>
    private void Marks(ChartModel model, Plot plot, ChartFrame frame, double w)
    {
        var bars = model.Type == ChartType.Bars && !model.Laid;
        var width = ChartPlot.ColumnWidth(model, w);
        foreach (var mark in model.Marks)
        {
            if (!double.IsFinite(mark.Value))
            {
                continue;
            }

            if (mark.Dot)
            {
                Dot(new Point(mark.X, plot.Y(mark.Value)), null, MarkerDot);
            }

            var y = bars ? plot.Foot - Math.Max(Math.Min(width, FamilyShape.Track), model.Fraction(mark.Value) * plot.Room) : plot.Y(mark.Value);
            Figure(mark.Text, mark.TextRole, mark.X, y, mark.Under, frame, bars);
        }
    }

    /// <summary>A figure centred on <paramref name="x"/>, over <paramref name="y"/> or under it, kept inside the text box.</summary>
    private void Figure(string text, ColourRole role, double x, double y, bool under, ChartFrame frame, bool onColumn)
    {
        var line = FamilyType.CaptionLine;
        var block = Family.Text(FamilyType.Caption, role, text);
        block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var left = ChartPlot.Across(frame, x, block.DesiredSize.Width);
        var top = ChartPlot.Within(frame, onColumn ? y - line : y + (under ? FamilyShape.Stroke : -FamilyShape.Stroke - line), line);
        Written(block, left, top, FigureRank);
    }

    /// <summary>
    /// [S-6751] Detailed: the latest value's hairline across the plot and its pill at the text's right edge, then the high
    /// over its point and the low under its point, each with its dot (their figures where they leave the pill clear).
    /// </summary>
    private void Extremes(ChartModel model, IReadOnlyList<ChartSample> samples, IReadOnlyList<(double X, Candle Candle)> candles, Plot plot, ChartFrame frame, double w)
    {
        var format = model.Format ?? (v => Themia.Core.Localization.LocaleFormat.Number(Themia.Core.Localization.Strings.Current, v, 2));
        // The newest value: the last candle's close, or the last sample of the series, or of the second where it runs on
        // past the series (a price's after-hours bars).
        var finite = samples.Where(s => double.IsFinite(s.Value)).ToList();
        var after = model.Second.Where(s => double.IsFinite(s.Value)).ToList();
        double? latest = candles.Count > 0 ? candles[^1].Candle.Close
            : after.Count > 0 && (finite.Count == 0 || after[^1].X > finite[^1].X) ? after[^1].Value
            : finite.Count > 0 ? finite[^1].Value : null;
        var line = FamilyType.CaptionLine;
        if (latest is { } now)
        {
            var y = plot.At(now);
            Add(new Rectangle { Width = w, Height = FamilyShape.Hairline, Fill = Family.Brush(ColourRole.TextTertiary) }, 0, y - (FamilyShape.Hairline / 2));
            var box = Pill(Family.Text(FamilyType.Caption, ColourRole.TextPrimary, format(now)));
            box.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Written(box, Math.Max(frame.Text.Left, frame.Text.Right - box.DesiredSize.Width), ChartPlot.Within(frame, y - (line / 2), line), LatestRank);
        }

        if (model.Marks.Count > 0)
        {
            // The owner writes its own figures (a weather graph's high and low): never twice.
            return;
        }

        (double X, double Value)? high = null, low = null;
        if (candles.Count > 0)
        {
            foreach (var (x, candle) in candles)
            {
                if (high is null || candle.High > high.Value.Value)
                {
                    high = (x, candle.High);
                }

                if (low is null || candle.Low < low.Value.Value)
                {
                    low = (x, candle.Low);
                }
            }
        }
        else
        {
            foreach (var s in samples.Where(s => double.IsFinite(s.Value)))
            {
                high = high is null || s.Value > high.Value.Value ? (s.X, s.Value) : high;
                low = low is null || s.Value < low.Value.Value ? (s.X, s.Value) : low;
            }
        }

        if (high is not { } top || low is not { } foot)
        {
            return;
        }

        Extreme(top, under: false);
        if (foot.Value < top.Value)
        {
            Extreme(foot, under: true);
        }

        void Extreme((double X, double Value) at, bool under)
        {
            var y = plot.At(at.Value);
            if (candles.Count == 0)
            {
                Dot(new Point(at.X, y), null, MarkerDot);
            }

            var block = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, format(at.Value));
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var left = ChartPlot.Across(frame, at.X, block.DesiredSize.Width);
            Written(block, left, ChartPlot.Within(frame, y + (under ? FamilyShape.Stroke : -FamilyShape.Stroke - line), line), ExtremeRank);
        }
    }

    /// <summary>[S-6751] The times along the foot, each centred on its place and kept inside the text box; one that would touch the last is left out.</summary>
    private void Times(IReadOnlyList<ChartTick> times, ChartFrame frame)
    {
        var right = double.NegativeInfinity;
        foreach (var tick in times)
        {
            var block = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, tick.Text);
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var width = block.DesiredSize.Width;
            var left = ChartPlot.Across(frame, tick.At, width);
            if (left < right + FamilySpace.S2)
            {
                continue;
            }

            right = left + width;
            Written(block, left, frame.FootLine, TimeRank);
        }
    }

    /// <summary>
    /// [S-6754] Simple: the window's two ends along the foot, at the text's left and right edges; the end left out where it
    /// would touch the start.
    /// </summary>
    private void Ends(ChartEnds ends, ChartFrame frame)
    {
        var start = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, ends.Start);
        start.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var end = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, ends.End);
        end.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        if (ends.Start.Length > 0)
        {
            Written(start, frame.Text.Left, frame.FootLine, TimeRank);
        }

        var endLeft = frame.Text.Right - end.DesiredSize.Width;
        if (ends.End.Length > 0 && (ends.Start.Length == 0 || endLeft >= frame.Text.Left + start.DesiredSize.Width + FamilySpace.S2))
        {
            Written(end, endLeft, frame.FootLine, TimeRank);
        }
    }

    /// <summary>A Caption pill: the text on the Solid scrim, 4 either side, the family's radius.</summary>
    private static Border Pill(TextBlock text)
        => new()
        {
            Child = text,
            Padding = new Thickness(FamilySpace.S1, 0, FamilySpace.S1, 0),
            CornerRadius = Family.Radius,
            Background = Family.Brush(ColourRole.Solid),
        };

    /// <summary>[S-6754] Text written over the plot at (<paramref name="left"/>, <paramref name="top"/>); on a scrim (its pill round it, the text where it would be) when asked.</summary>
    private void Write(string text, ColourRole role, double left, double top, bool scrim, int rank)
    {
        var block = Family.Text(FamilyType.Caption, role, text);
        if (scrim)
        {
            Written(Pill(block), left - FamilySpace.S1, top, rank);
        }
        else
        {
            Written(block, left, top, rank);
        }
    }

    /// <summary>[S-6754] A label to write at (<paramref name="left"/>, <paramref name="top"/>), settled with the others at the end of the draw.</summary>
    private void Written(FrameworkElement element, double left, double top, int rank)
    {
        element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        _written.Add((element, new Rect(left, top, element.DesiredSize.Width, element.DesiredSize.Height), rank));
    }

    /// <summary>
    /// [S-6754] Write the labels: by rank (the caption, the latest value's pill, the owner's figures, the high and the low,
    /// the times, the values on the grid), each where it touches none written before it; one that would is left out, so
    /// no two labels ever stand on each other.
    /// </summary>
    private void Settle()
    {
        var kept = new List<Rect>(_written.Count);
        foreach (var (element, box, _) in _written.OrderBy(w => w.Rank))
        {
            if (kept.Any(k => Overlaps(k, box)))
            {
                continue;
            }

            kept.Add(box);
            Add(element, box.X, box.Y);
        }
    }

    /// <summary>Whether two labels' boxes share more than a hairline.</summary>
    private static bool Overlaps(Rect a, Rect b)
        => Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X) > FamilyShape.Hairline
            && Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y) > FamilyShape.Hairline;

    /// <summary>A hairline down the plot in <paramref name="role"/>, between the owner's parts at its top and what is written at its foot.</summary>
    private void Down(double x, ChartFrame frame, ColourRole role)
        => Add(new Rectangle { Width = FamilyShape.Hairline, Height = Math.Max(0, frame.RulesBottom - frame.RulesTop), Fill = Family.Brush(role) }, x - (FamilyShape.Hairline / 2), frame.RulesTop);

    private void Dot(Point at, ColourRole? role, double size)
    {
        var dot = new Ellipse { Width = size, Height = size };
        Paint(dot, role, fill: true);
        Canvas.SetLeft(dot, at.X - (size / 2));
        Canvas.SetTop(dot, at.Y - (size / 2));
    }

    private void Paint(Shape shape, ColourRole? role, bool fill)
    {
        var brush = Family.Brush(role ?? _role);
        if (fill)
        {
            shape.Fill = brush;
        }
        else
        {
            shape.Stroke = brush;
        }

        if (role is null)
        {
            _roled.Add((shape, null, fill));
        }

        _into.Children.Add(shape);
    }

    private void Paint(Border bar, ColourRole? role)
    {
        bar.Background = Family.Brush(role ?? _role);
        if (role is null)
        {
            _roled.Add((null, bar, true));
        }
    }

    private void Add(UIElement element, double left, double top)
    {
        Canvas.SetLeft(element, left);
        Canvas.SetTop(element, top);
        _into.Children.Add(element);
    }

    private static PathGeometry? Figure(IReadOnlyList<ChartPoint> points, bool closed)
    {
        if (points.Count < 2)
        {
            return null;
        }

        var figure = new PathFigure { StartPoint = new Point(points[0].X, points[0].Y), IsClosed = closed, IsFilled = closed };
        var segment = new PolyLineSegment();
        for (var i = 1; i < points.Count; i++)
        {
            segment.Points.Add(new Point(points[i].X, points[i].Y));
        }

        figure.Segments.Add(segment);
        return new PathGeometry { Figures = { figure } };
    }
}
