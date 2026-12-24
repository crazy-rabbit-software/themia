namespace Themia.Widget.Calendar;

/// <summary>
/// [S-17797] A small month's day square and the gap after it on whole device pixels (owner, 2026-12-09: "the year calendar also does not look
/// pixel perfect, i mean the individual day cells"): every square the same pixels wide and every gap the same at any scale, together never
/// more than the design's, so a month stands in its block. Pure.
/// </summary>
/// <param name="Side">The square's, in DIPs.</param>
/// <param name="Gap">From it to the next, in DIPs.</param>
public readonly record struct DaySquare(double Side, double Gap)
{
    public double Pitch => Side + Gap;

    public static DaySquare On(double side, double gap, double scale)
    {
        var s = double.IsFinite(scale) && scale > 0 ? scale : 1;
        var pitch = Math.Max(2, Math.Floor(((side + gap) * s) + 1e-6));
        var between = Math.Clamp(Math.Floor((gap * s) + 1e-6), 1, pitch - 1);
        return new DaySquare((pitch - between) / s, between / s);
    }

    /// <summary>A place on the nearest whole device pixel.</summary>
    public static double At(double place, double scale)
    {
        var s = double.IsFinite(scale) && scale > 0 ? scale : 1;
        return Math.Round(place * s, MidpointRounding.AwayFromZero) / s;
    }
}
