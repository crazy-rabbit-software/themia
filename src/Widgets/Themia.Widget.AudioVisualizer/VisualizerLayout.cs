using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// What the audio visualizer draws at one size. [S-3205] Edge to edge: the box is the whole content
/// area, and the card's rounded corners clip what reaches them.
/// </summary>
/// <param name="Style">The design.</param>
/// <param name="Bars">How many bands are drawn (bars, columns, curve points; spokes per side for
/// <see cref="AudioVisualizerStyle.Radial"/>): a divisor of <see cref="Spectrum.Bands"/>.</param>
/// <param name="Thickness">One bar's (column's, spoke's) thickness, DIPs.</param>
/// <param name="Gap">The space between two bars (and two cells), DIPs.</param>
/// <param name="Length">The room a level has to grow in, DIPs: the short axis of the box, a spoke's length.</param>
/// <param name="Floor">The idle baseline as a fraction of <see cref="Length"/>: a quiet band is a stub, never nothing.</param>
/// <param name="Cells">LED cells per column (<see cref="AudioVisualizerStyle.Led"/>), else 0.</param>
/// <param name="Cell">One cell's length along the column, DIPs.</param>
/// <param name="Radius">The inner ring the spokes stand on (<see cref="AudioVisualizerStyle.Radial"/>), DIPs.</param>
/// <param name="CenterX">The ring's centre, DIPs from the box's left.</param>
/// <param name="CenterY">The ring's centre, DIPs from the box's top.</param>
/// <param name="Flat">[S-20888] The radial's ring opened to a line, the bass in its middle: a card far longer than wide has no room for a ring.</param>
/// <param name="Upright">[S-20888] That line runs down the card.</param>
/// <param name="Share">[S-20871] How much of the trace the waveform shows (its start): all of it, or less in a box too narrow for its swings.</param>
/// <param name="Run">[S-3213] The waveform's run along the long side (<see cref="AudioVisualizerStyle.Waveform"/>), DIPs; <see cref="Bars"/> is its point count there.</param>
public readonly record struct VisualizerPlan(
    AudioVisualizerStyle Style,
    int Bars,
    double Thickness,
    double Gap,
    double Length,
    double Floor,
    int Cells = 0,
    double Cell = 0,
    double Radius = 0,
    double CenterX = 0,
    double CenterY = 0,
    double Run = 0,
    double Share = 1,
    bool Flat = false,
    bool Upright = false);

/// <summary>
/// [S-3205] [S-3216] [S-20870] The audio visualizer's layout. The tile is the spectrum and nothing else, so
/// it has one form and no scale: the size decides its grain. The bands run along the width, as many as fit at
/// <see cref="MinThickness"/> from <see cref="Counts"/>, three in the least widget; a card wide enough for more bars
/// than the analyser's <see cref="Spectrum.Bands"/> draws bars between them (<see cref="Between"/>, <see cref="Group"/>). Every design is one plan here and one
/// drawing in the App's <c>SpectrumCanvas</c>; the rules with a number in them are tested.
/// </summary>
public static class VisualizerLayout
{
    /// <summary>The bar counts, most first. Every one divides <see cref="Spectrum.Bands"/>.</summary>
    public static IReadOnlyList<int> Counts { get; } = [24, 12, 8, 6, 4, 3];

    /// <summary>[S-20870] The bars of a card wider than the bands fill at <see cref="MinBetween"/>, most first: the bands and the bars between them.</summary>
    public static IReadOnlyList<int> Between { get; } = [96, 48];

    /// <summary>The most bars any card draws.</summary>
    public static int MostBars => Between[0];

    /// <summary>[S-20870] The least thickness of the most bars there are: over a wide card, never a fence. Half as many stand as thin as any bar.</summary>
    public const double MinBetween = 10;

    /// <summary>[S-20870] The least gap two points of the wave stand apart: a curve has no thickness, and few points are a falling line.</summary>
    public const double MinWaveStep = 4;

    /// <summary>The least gap between two bars or cells.</summary>
    public const double LeastGap = 2;

    /// <summary>A bar thinner than this reads as a hairline, not a bar.</summary>
    public const double MinThickness = 6;

    /// <summary>An LED cell smaller than this reads as noise, not as a light: the columns are fewer instead.</summary>
    public const double MinLed = 6;

    /// <summary>A spoke thinner than this is lost around the ring.</summary>
    public const double MinSpoke = 3;

    /// <summary>The idle baseline's height, DIPs: a flat line of stubs while nothing plays, as thick as the family's track.</summary>
    public const double Baseline = FamilyShape.Track;

    /// <summary>The most LED cells in one column: past it the cells only grow.</summary>
    public const int MaxCells = 40;

    /// <summary>[S-20889] A cell and its gap down a column, whatever the card's width: a taller card has more rows, never fewer; about square on a new one.</summary>
    public const double LedStep = 13;

    /// <summary>[S-20870] A column's cells in a flat card, where square ones would be too few to show a level: this many, each at least <see cref="MinCell"/> long.</summary>
    public const int FlatCells = 5;

    /// <summary>[S-20870] The least length of a cell in a flat card.</summary>
    public const double MinCell = 5;

    /// <summary>The ring the spokes stand on, as a share of the room from the centre to the nearer edge.</summary>
    public const double RingShare = 0.42;

    /// <summary>A spoke's share of its slot of the ring's circumference; the rest is the gap.</summary>
    public const double SpokeShare = 0.6;

    /// <summary>Plan the design for the widget's content area, edge to edge.</summary>
    public static VisualizerPlan Plan(WidgetArea area, AudioVisualizerStyle style = AudioVisualizerStyle.Bars)
    {
        if (!area.IsMeasured)
        {
            return new VisualizerPlan(style, Counts[^1], MinThickness, 2, 0, 1);
        }

        return style switch
        {
            AudioVisualizerStyle.Radial => PlanRadial(area),
            AudioVisualizerStyle.Waveform => PlanScope(area),
            _ => PlanLinear(area, style),
        };
    }

    /// <summary>[S-3213] The waveform's points are this far apart along the run: close enough to read as a curve.</summary>
    public const double ScopeStep = FamilySpace.S1;

    /// <summary>[S-3213] Fewer points than this and a waveform is a zigzag.</summary>
    public const int MinScopePoints = 12;

    /// <summary>[S-20871] The width that shows the whole trace; a narrower card shows its start, never the whole of it squeezed to a scribble.</summary>
    public const double ScopeRun = 80;

    /// <summary>[S-20871] The least of the trace any card shows: under it its swings are one stroke.</summary>
    public const double LeastShare = 0.5;

    /// <summary>[S-3213] From this shorter side the waveform's line is the family's track (4) instead of its stroke (2).</summary>
    public const double ThickLineFrom = 200;

    /// <summary>
    /// [S-3216] A bar's, spoke's or cell's corners ([S-6704]): round while it is thinner than twice the
    /// family's radius, the radius (4) once it is thicker, never a size of its own.
    /// </summary>
    public static double CornerRadius(double thickness)
        => thickness <= 0 ? 0 : Math.Min(FamilyShape.Round(thickness, thickness), FamilyShape.Radius);

    /// <summary>
    /// [S-3213] The waveform: along the width like the linear designs, a point
    /// every <see cref="ScopeStep"/> DIPs up to the trace's <see cref="Oscilloscope.Points"/>, the line the
    /// family's stroke (2), its track (4) from a short side of <see cref="ThickLineFrom"/>, swinging about
    /// the centre line across the short side.
    /// </summary>
    private static VisualizerPlan PlanScope(WidgetArea area)
    {
        var along = area.Width;
        var across = area.Height;
        // A tall card's swings are long: up to twice the points keep them round, closing in as it grows taller than two to one.
        var step = across > 0 ? Math.Clamp(2 * ScopeStep * along / across, ScopeStep / 2, ScopeStep) : ScopeStep;
        var points = Math.Clamp((int)Math.Floor(along / step) + 1, MinScopePoints, Oscilloscope.Points);
        var line = Math.Min(along, across) >= ThickLineFrom ? FamilyShape.Track : FamilyShape.Stroke;
        return new VisualizerPlan(AudioVisualizerStyle.Waveform, points, line, 0, across, 0, Run: along, Share: Math.Clamp(along / ScopeRun, LeastShare, 1));
    }

    private static VisualizerPlan PlanLinear(WidgetArea area, AudioVisualizerStyle style)
    {
        var along = area.Width;
        var across = area.Height;

        // The gap grows with the run, so a large tile does not read as a fence of thin slits.
        var gap = Math.Clamp(Math.Round(along / 100), LeastGap, 6);
        if (style == AudioVisualizerStyle.Led)
        {
            // Its cells are as far apart down as across, so a flat card keeps the room for more than one.
            gap = Math.Min(gap, Math.Clamp(Math.Round(across / 20), LeastGap, 6));
        }

        // Counted at the least gap, which a run too short for its own keeps: a wider card never loses a bar to a wider gap.
        var bars = LinearCount(along, gap, style);
        if (Thickness(along, bars, gap) < (style == AudioVisualizerStyle.Led ? MinLed : MinThickness))
        {
            gap = LeastGap;
        }

        var thickness = Math.Max(0, Thickness(along, bars, gap));

        if (style == AudioVisualizerStyle.Led)
        {
            // [S-20889] The rows are the height's alone, stretched a little so the column ends at the edge exactly.
            var cells = across > 0 ? Math.Clamp(Math.Max(Along(across, LedStep - LeastGap, LeastGap), Math.Min(FlatCells, Along(across, MinCell, LeastGap))), 1, MaxCells) : 1;
            var cell = Math.Max(0, (across - (gap * (cells - 1))) / cells);
            return new VisualizerPlan(style, bars, thickness, gap, across, 1.0 / cells, cells, cell);
        }

        var floor = across > 0 ? Math.Min(1, Baseline / across) : 1;
        return new VisualizerPlan(style, bars, thickness, gap, across, floor);
    }

    /// <summary>[S-20870] How many bars, columns or curve points stand along the width.</summary>
    private static int LinearCount(double along, double gap, AudioVisualizerStyle style)
    {
        if (style == AudioVisualizerStyle.Wave)
        {
            // A curve has no thickness: its points are as far apart as a bar is thick.
            return Counts.FirstOrDefault(n => along / (n - 1) >= MinWaveStep, Counts[^1]);
        }

        if (style == AudioVisualizerStyle.Led)
        {
            return Thickness(along, Between[^1], LeastGap) >= MinBetween ? Between[^1]
                : Counts.FirstOrDefault(n => Thickness(along, n, LeastGap) >= MinLed, Counts[^1]);
        }

        var between = Between.FirstOrDefault(n => Thickness(along, n, LeastGap) >= (n == MostBars ? MinBetween : MinThickness));
        return between > 0 ? between : Counts.FirstOrDefault(n => Thickness(along, n, LeastGap) >= MinThickness, Counts[^1]);
    }

    /// <summary>How many parts of <paramref name="size"/>, <paramref name="gap"/> apart, stand in <paramref name="length"/>.</summary>
    private static int Along(double length, double size, double gap) => (int)Math.Floor((length + gap + LayoutMath.Tolerance) / (size + gap));

    private static VisualizerPlan PlanRadial(WidgetArea area)
    {
        if (Math.Max(area.Width, area.Height) > FlatFrom * Math.Min(area.Width, area.Height))
        {
            return PlanOpened(area);
        }

        var outer = Math.Min(area.Width, area.Height) / 2;
        var ring = outer * RingShare;
        var length = outer - ring;
        var bars = Counts[^1];

        foreach (var count in Counts)
        {
            if (Spoke(ring, count) >= MinSpoke)
            {
                bars = count;
                break;
            }
        }

        var floor = length > 0 ? Math.Min(1, Baseline / length) : 1;
        return new VisualizerPlan(AudioVisualizerStyle.Radial, bars, Spoke(ring, bars), 0, length, floor,
            Radius: ring, CenterX: area.Width / 2, CenterY: area.Height / 2);
    }

    /// <summary>[S-20888] How much longer than wide a card is where the ring is opened: a new card's (two to one) keeps its ring.</summary>
    public const double FlatFrom = 2.2;

    /// <summary>
    /// [S-20888] The ring cut at its foot and laid along the card: the bass in the middle, the treble at both ends, every bar
    /// swinging about the middle line to both edges.
    /// </summary>
    private static VisualizerPlan PlanOpened(WidgetArea area)
    {
        var upright = area.Height > area.Width;
        var (along, across) = upright ? (area.Height, area.Width) : (area.Width, area.Height);
        var side = Counts.FirstOrDefault(n => Thickness(along, 2 * n, LeastGap) >= MinThickness, Counts[^1]);
        var gap = Math.Clamp(Math.Round(along / 100), LeastGap, 6);
        gap = Thickness(along, 2 * side, gap) < MinThickness ? LeastGap : gap;
        return new VisualizerPlan(AudioVisualizerStyle.Radial, side, Math.Max(0, Thickness(along, 2 * side, gap)), gap, across, across > 0 ? Math.Min(1, Baseline / across) : 1,
            CenterX: area.Width / 2, CenterY: area.Height / 2, Flat: true, Upright: upright);
    }

    private static double Thickness(double along, int count, double gap) => (along - (gap * (count - 1))) / count;

    /// <summary>A spoke's thickness when <paramref name="perSide"/> spokes share each half of the ring.</summary>
    private static double Spoke(double ring, int perSide) => Math.Max(0, Math.PI * ring / perSide * SpokeShare);

    /// <summary>
    /// [S-3216] The angle of spoke <paramref name="index"/> of <paramref name="perSide"/>, degrees
    /// clockwise from the top: the bass at the top, the treble at the bottom, the right side positive
    /// and the left its mirror (negative).
    /// </summary>
    public static double SpokeAngle(int index, int perSide, bool left)
    {
        var angle = (index + 0.5) * 180.0 / Math.Max(1, perSide);
        return left ? -angle : angle;
    }

    /// <summary>[S-20888] How far from the opened ring's middle the bar of band <paramref name="index"/> stands, to its own middle.</summary>
    public static double OpenedOffset(VisualizerPlan plan, int index) => (index + 0.5) * (plan.Thickness + plan.Gap);

    /// <summary>[S-3216] How many of a column's <paramref name="cells"/> a level lights: at least one (the idle stub), at most all.</summary>
    public static int LitCells(float level, int cells)
    {
        if (cells <= 0)
        {
            return 0;
        }

        // [S-20889] Of a few cells the nearest count: rounded up, three were always all lit.
        var share = float.IsFinite(level) ? Math.Clamp(level, 0, 1) * cells : 0;
        var lit = cells <= FlatCells ? (int)Math.Round(share) : (int)Math.Ceiling(share - 1e-6);
        return Math.Clamp(lit, 1, cells);
    }

    /// <summary>
    /// [S-3216] The wave's curve: a Catmull-Rom spline through <paramref name="points"/> (y values at
    /// even steps across <paramref name="width"/>), as cubic Bézier controls, three points per segment
    /// written to <paramref name="controls"/> (c1, c2, end). Controls are clamped into 0..<paramref name="bottom"/>,
    /// so the curve (inside its controls' hull) never leaves the box however sharp a peak is.
    /// </summary>
    public static void Wave(ReadOnlySpan<double> points, double width, double bottom, Span<(double X, double Y)> controls)
    {
        var n = points.Length;

        if (n < 2 || controls.Length < 3 * (n - 1))
        {
            return;
        }

        var step = width / (n - 1);

        for (var i = 0; i < n - 1; i++)
        {
            var before = points[Math.Max(0, i - 1)];
            var from = points[i];
            var to = points[i + 1];
            var after = points[Math.Min(n - 1, i + 2)];
            var x0 = i * step;
            var x1 = (i + 1) * step;
            var c1y = Math.Clamp(from + ((to - before) / 6), 0, bottom);
            var c2y = Math.Clamp(to - ((after - from) / 6), 0, bottom);
            controls[3 * i] = (x0 + (step / 3), c1y);
            controls[(3 * i) + 1] = (x1 - (step / 3), c2y);
            controls[(3 * i) + 2] = (x1, to);
        }
    }

    /// <summary>
    /// Fold the analyser's bands into <paramref name="bars"/>: each bar is the loudest band of its
    /// group, so a kick that lights one band is not averaged away by its quiet neighbours. A level
    /// outside 0..1 (or not a number) is clamped, never drawn past the tile. [S-20870] More bars than bands: the
    /// first and the last are the first and last band, the others stand on the line between their two neighbours.
    /// </summary>
    public static void Group(ReadOnlySpan<float> bands, Span<float> bars)
    {
        if (bars.Length == 0)
        {
            return;
        }

        if (bands.Length == 0)
        {
            bars.Clear();
            return;
        }

        if (bars.Length > bands.Length)
        {
            for (var i = 0; i < bars.Length; i++)
            {
                var at = (float)i * (bands.Length - 1) / (bars.Length - 1);
                var from = Math.Min((int)at, bands.Length - 1);
                var to = Math.Min(from + 1, bands.Length - 1);
                bars[i] = float.Lerp(Level(bands[from]), Level(bands[to]), at - from);
            }

            return;
        }

        for (var i = 0; i < bars.Length; i++)
        {
            var low = i * bands.Length / bars.Length;
            var high = Math.Max(low + 1, (i + 1) * bands.Length / bars.Length);
            var peak = 0f;

            for (var b = low; b < high && b < bands.Length; b++)
            {
                var level = float.IsFinite(bands[b]) ? bands[b] : 0;
                peak = Math.Max(peak, level);
            }

            bars[i] = Math.Clamp(peak, 0, 1);
        }
    }

    private static float Level(float level) => float.IsFinite(level) ? Math.Clamp(level, 0, 1) : 0;
}
