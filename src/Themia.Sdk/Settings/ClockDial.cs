namespace Themia.Core.Settings;

/// <summary>[S-23310] Which hand of the clock dial is being set.</summary>
public enum DialPart
{
    Hour,
    Minute,
}

/// <summary>
/// [S-23310] The clock dial's geometry, as Android's: twelve at the top, the hours on one ring (on a 24-hour clock 1 to 12 outside, 13 to 00 inside), the
/// minutes on the outer ring. Everything follows from the dial's <c>size</c>, its square's side; points are from that square's top left.
/// </summary>
public static class ClockDial
{
    private const int Marks = 12;

    /// <summary>What a handle keeps from the dial's edge.</summary>
    private const double Edge = 4;

    /// <summary>The round handle at the hand's end, which the number held stands on.</summary>
    public static double Handle(double size) => Math.Round(size * 0.15);

    /// <summary>How far from the middle a ring's numbers stand.</summary>
    public static double Ring(double size, bool inner) => (size / 2) - (Handle(size) / 2) - Edge - (inner ? Handle(size) : 0);

    /// <summary>Whether an hour stands on the inner ring: the afternoon and midnight of a 24-hour clock.</summary>
    public static bool IsInner(int hour, bool use24) => use24 && (hour is 0 or > 12);

    /// <summary>The numbers written on the dial: its hours, or every fifth minute (every <paramref name="step"/> where that is more, [S-24011]).</summary>
    public static IReadOnlyList<int> Numbers(DialPart part, bool use24, bool pm, int step = 1) => part == DialPart.Minute
        ? [.. Enumerable.Range(0, 60 / Far(step)).Select(i => i * Far(step))]
        : [.. Enumerable.Range(use24 || !pm ? 0 : Marks, use24 ? 2 * Marks : Marks)];

    /// <summary>The minutes from one number to the next, and those a far key moves.</summary>
    private static int Far(int step) => Math.Max(60 / Marks, step);

    /// <summary>Where a value's middle stands.</summary>
    public static (double X, double Y) At(DialPart part, int value, bool use24, double size)
    {
        var turn = part == DialPart.Hour ? value % Marks / (double)Marks : value / 60.0;
        var ring = Ring(size, part == DialPart.Hour && IsInner(value, use24));
        var (sin, cos) = Math.SinCos(turn * Math.Tau);
        return ((size / 2) + (sin * ring), (size / 2) - (cos * ring));
    }

    /// <summary>
    /// The value under a point. <paramref name="fives"/>: a minute pressed is the number nearest it; dragged, any minute that is a
    /// <paramref name="step"/>. Null in the dial's middle, where a point says no direction.
    /// </summary>
    public static int? Read(DialPart part, double x, double y, double size, bool use24, bool pm, bool fives, int step = 1)
    {
        var (dx, dy) = (x - (size / 2), (size / 2) - y);
        var away = Math.Sqrt((dx * dx) + (dy * dy));
        if (away < Handle(size) / 2)
        {
            return null;
        }

        var turn = (Math.Atan2(dx, dy) / Math.Tau) + 1;
        if (part == DialPart.Minute)
        {
            var every = fives ? Far(step) : step;
            return (int)Math.Round(turn * 60 / every) % (60 / every) * every;
        }

        var hour = (int)Math.Round(turn * Marks) % Marks;
        if (!use24)
        {
            return hour + (pm ? Marks : 0);
        }

        var inner = away < (Ring(size, inner: false) + Ring(size, inner: true)) / 2;
        return (hour, inner) switch
        {
            (0, true) => 0,
            (0, false) => Marks,
            (_, true) => hour + Marks,
            _ => hour,
        };
    }

    /// <summary>The time a key moves to: one hour or minute on or back, or (<paramref name="far"/>) half a day or five minutes, a minute's moves never under <paramref name="step"/>. Hours and minutes go round, each alone.</summary>
    public static TimeOnly Step(TimeOnly held, DialPart part, int way, bool far, int step = 1) => part == DialPart.Hour
        ? new TimeOnly((held.Hour + (way * (far ? Marks : 1)) + 24) % 24, held.Minute)
        : new TimeOnly(held.Hour, (held.Minute + (way * (far ? Far(step) : step)) + 60) % 60);
}
