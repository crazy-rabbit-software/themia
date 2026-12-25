using Themia.Core.Model;

namespace Themia.Core.Motion;

/// <summary>
/// [S-1760] When everything in one intro happens, fitted into the one length the user set. The length
/// is the show's whole wall time — the hyperspace overlay, the wait for its jump, the wave across
/// every widget and the last widget's own animation — never a per-widget length that the wave and
/// the overlay then stretch.
/// <para>
/// [S-1002] The widgets start as the wave (<see cref="IntroWave"/>) reaches them. Crossing the whole screen it takes
/// <see cref="WaveShare"/> of the time the widgets have, whatever their number; every widget plays for the rest. The overlay's
/// own timeline (static hold, acceleration, cruise, jump, deceleration, fade) is played faster or slower as one
/// piece (<see cref="TimeScale"/>), so its proportions survive any length.
/// </para>
/// </summary>
public sealed class IntroSchedule
{
    /// <summary>
    /// [S-23512] The share of the widgets' time a wave over the whole screen takes. More than half: the arrivals' easing does most of
    /// its way in its first third, so a shorter wave reads as everything at once.
    /// </summary>
    public const double WaveShare = 0.6;

    private readonly double[] _delays;

    private IntroSchedule(double totalMs, double baseDelayMs, double[] delays, double widgetMs, double timeScale, bool overlay)
    {
        TotalMs = totalMs;
        BaseDelayMs = baseDelayMs;
        _delays = delays;
        WidgetMs = widgetMs;
        TimeScale = timeScale;
        Overlay = overlay;
    }

    /// <summary>The whole show, start to end: the configured length, clamped to the offered range.</summary>
    public double TotalMs { get; }

    /// <summary>How long every widget holds its start pose before the wave begins: the overlay's jump, else 0.</summary>
    public double BaseDelayMs { get; }

    /// <summary>Each widget's own animation: the same for all, so the last one ends exactly at <see cref="TotalMs"/>.</summary>
    public double WidgetMs { get; }

    /// <summary>
    /// Real milliseconds per millisecond of the overlay's natural timeline (<see cref="Hyperspace"/>'s
    /// constants, <see cref="Hyperspace.NaturalMs"/> long); 1 when there is no overlay.
    /// </summary>
    public double TimeScale { get; }

    /// <summary>How many widgets take part.</summary>
    public int Count => _delays.Length;

    /// <summary>Whether the hyperspace overlay plays ([S-1005]).</summary>
    public bool Overlay { get; }

    /// <summary>
    /// The schedule for widgets that stand at <paramref name="wave"/> (<see cref="WavePart.Start"/>, one each) playing
    /// <paramref name="style"/> at <paramref name="mode"/>, in <paramref name="totalMs"/> (clamped by <see cref="IntroMotion.ClampMs"/>).
    /// </summary>
    public static IntroSchedule For(IntroAnimation style, IntroMode mode, double totalMs, IReadOnlyList<double> wave)
    {
        ArgumentNullException.ThrowIfNull(wave);

        var total = IntroMotion.ClampMs(totalMs);
        var overlay = IntroMotion.PlaysOverlay(style, mode);
        var scale = overlay ? total / Hyperspace.NaturalMs : 1;

        // Under the overlay the widgets wait for the jump and may use everything after it; the
        // overlay's own fade runs over the end of their landing.
        var baseDelay = overlay ? Hyperspace.JumpMs * scale : 0;
        var window = total - baseDelay;

        // [S-1004] A sheet moves as one block: no wave.
        var crossing = IntroSheets.AxisFor(style) is null ? window * WaveShare : 0;
        double[] delays = [.. wave.Select(at => baseDelay + (crossing * Math.Clamp(at, 0, 1)))];
        var last = delays.Length == 0 ? baseDelay : delays.Max();
        return new IntroSchedule(total, baseDelay, delays, total - last, scale, overlay);
    }

    /// <summary>When widget <paramref name="index"/> starts its own animation.</summary>
    public double DelayMs(int index) => _delays[index];

    /// <summary>When widget <paramref name="index"/> comes to rest.</summary>
    public double EndMs(int index) => DelayMs(index) + WidgetMs;

    /// <summary>The overlay's natural <paramref name="naturalMs"/> in real milliseconds.</summary>
    public double Scaled(double naturalMs) => naturalMs * TimeScale;

    /// <summary>
    /// [S-1007] Widget <paramref name="index"/>'s hacker tile: it covers for 65% of the widget's own
    /// animation and fades over the rest, after its share of the wave — so the last tile is gone at
    /// exactly <see cref="TotalMs"/>.
    /// </summary>
    public HackerTiming Tile(int index)
    {
        var cover = Math.Round(WidgetMs * HackerIntro.CoverFraction);
        return new HackerTiming(DelayMs(index) + cover, WidgetMs - cover);
    }

    /// <summary>The moment the last thing in the show stops moving.</summary>
    public double LastEndMs => Count == 0 && !Overlay ? 0 : TotalMs;
}
