namespace Themia.Core.Motion;

/// <summary>
/// [S-23624] One piece of confetti, fixed at its throw: where it is at any moment follows in closed form (<see cref="Confetti.At"/>).
/// </summary>
/// <param name="X">Where it is thrown from, DIPs across the panel.</param>
/// <param name="Y">Where it is thrown from, DIPs down the panel.</param>
/// <param name="Reach">How far across it drifts in all (to the left below 0).</param>
/// <param name="Rise">How high the throw carries it, before it falls.</param>
/// <param name="Fall">How fast it sinks once the throw is spent, DIPs a second.</param>
/// <param name="DelayMs">When it is thrown.</param>
/// <param name="Width">Its longer side.</param>
/// <param name="Height">Its shorter side.</param>
/// <param name="Hue">Which of the colours it has, from 0.</param>
/// <param name="Turn">Its turn at the throw, degrees.</param>
/// <param name="Spin">How it turns, degrees a second.</param>
/// <param name="Flutter">How often it turns over, times a second.</param>
/// <param name="Phase">Where in its turning over it starts, radians.</param>
public readonly record struct ConfettiPiece(
    double X, double Y, double Reach, double Rise, double Fall, double DelayMs,
    double Width, double Height, int Hue, double Turn, double Spin, double Flutter, double Phase);

/// <summary>[S-23624] A piece at one moment: its middle on the panel, its turn, how much of its height is seen, how strong it is.</summary>
public readonly record struct ConfettiPose(double X, double Y, double Degrees, double Seen, double Opacity);

/// <summary>
/// [S-23624] The confetti of a copy with Pro: one short burst thrown up from the panel's two lower corners, each piece
/// slowing in the air, then sinking as it turns over, and gone at the end. Pure: a seed gives the same burst every time.
/// </summary>
public static class Confetti
{
    /// <summary>How many pieces a burst has, half of them from each corner.</summary>
    public const int Count = 84;

    /// <summary>How long a burst takes in all, its last throw included.</summary>
    public const double DurationMs = 2200;

    /// <summary>The last piece is thrown by then.</summary>
    public const double ThrowMs = 160;

    /// <summary>How fast the air takes the throw, a second.</summary>
    public const double Drag = 3.4;

    /// <summary>From this share of its time in the air a piece fades.</summary>
    public const double FadeFrom = 0.68;

    /// <summary>How finely a piece's way is sampled for the compositor, which draws straight between.</summary>
    public const int Steps = 28;

    /// <summary>The burst over a panel <paramref name="width"/> by <paramref name="height"/>, in <paramref name="hues"/> colours; none over no panel.</summary>
    public static IReadOnlyList<ConfettiPiece> Burst(int seed, double width, double height, int hues)
    {
        if (!double.IsFinite(width) || !double.IsFinite(height) || width < 1 || height < 1 || hues < 1)
        {
            return [];
        }

        var random = new Random(seed);
        double Between(double from, double to) => from + ((to - from) * random.NextDouble());
        var pieces = new ConfettiPiece[Count];
        for (var i = 0; i < Count; i++)
        {
            var left = i % 2 == 0;
            var (longer, shorter) = (Between(6, 10), Between(4, 6));

            // Below the edge, so a piece comes into sight in its throw. The square root spreads them out: few stay by their corner.
            var (x, y) = (left ? 0 : width, height + longer);
            var reach = width * (0.04 + (0.86 * Math.Sqrt(random.NextDouble())));
            pieces[i] = new ConfettiPiece(
                x, y, left ? reach : -reach, y * Between(0.45, 0.97), Between(60, 130), Between(0, ThrowMs),
                longer, shorter, i / 2 % hues, Between(0, 360), Between(-220, 220), Between(0.8, 1.9), Between(0, 2 * Math.PI));
        }

        return pieces;
    }

    /// <summary>Where <paramref name="piece"/> is <paramref name="ms"/> into the burst; unseen before its throw and from the burst's end.</summary>
    public static ConfettiPose At(ConfettiPiece piece, double ms)
    {
        var air = DurationMs - piece.DelayMs;
        var t = Math.Clamp(ms - piece.DelayMs, 0, air) / 1000;
        var spent = 1 - Math.Exp(-Drag * t);
        var share = t * 1000 / air;
        return new ConfettiPose(
            piece.X + (piece.Reach * spent),
            piece.Y - (piece.Rise * spent) + (piece.Fall * (t - (spent / Drag))),
            piece.Turn + (piece.Spin * t),
            Math.Max(0.12, Math.Abs(Math.Cos(piece.Phase + (2 * Math.PI * piece.Flutter * t)))),
            ms < piece.DelayMs ? 0 : Math.Clamp((1 - share) / (1 - FadeFrom), 0, 1));
    }
}

/// <summary>
/// [S-23623] When confetti falls: as a copy with Pro comes into sight on the page (its tab chosen, a way in that lands there, Pro
/// turned on while the page shows Free), once; again only after it was out of sight. A page drawn again throws none.
/// </summary>
public sealed class ConfettiCue
{
    private bool _seen;

    /// <summary>A drawing of the page that shows Pro or not: whether confetti falls for it.</summary>
    public bool Falls(bool showsPro)
    {
        var falls = showsPro && !_seen;
        _seen = showsPro;
        return falls;
    }
}
