namespace Themia.Core.Widgets;

/// <summary>
/// [S-22691] The colours apps are told apart by in a graph: each its icon's own, as far as the card's theme and the other apps in the graph let
/// it. Worked out in OKLab, where equal steps look equal. Pure.
/// </summary>
public static class AppColours
{
    /// <summary>What an app without an icon starts from: the grey of the glyph that stands for it.</summary>
    public const string Plain = "#8E8E8E";

    /// <summary>Two colours this far apart are told apart beside each other.</summary>
    public const double Apart = 0.1;

    /// <summary>A pixel with less colour than this is grey, white or black.</summary>
    private const double Grey = 0.04;

    /// <summary>An icon with a smaller part of it coloured is a grey one.</summary>
    private const double Coloured = 0.06;

    private const int Hues = 24;

    /// <summary>What another app's likeness is moved by, the least first: how light it is, then its hue in degrees, then both.</summary>
    private static readonly (double Light, double Hue)[] Moves =
    [
        (0, 0), (0.12, 0), (-0.12, 0), (0, 25), (0, -25), (0.12, 25), (-0.12, 25), (0.12, -25), (-0.12, -25),
        (0, 50), (0, -50), (0.12, 50), (-0.12, 50), (0.12, -50), (-0.12, -50),
    ];

    /// <summary>A colour in OKLab.</summary>
    private readonly record struct Lab(double L, double A, double B)
    {
        public double Chroma => Math.Sqrt((A * A) + (B * B));

        public double Far(Lab other) => Math.Sqrt(((L - other.L) * (L - other.L)) + ((A - other.A) * (A - other.A)) + ((B - other.B) * (B - other.B)));

        public Lab Turned(double degrees)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            return new(L, (A * cos) - (B * sin), (A * sin) + (B * cos));
        }
    }

    /// <summary>
    /// The colour an icon is known by (<c>#RRGGBB</c>), from its pixels (premultiplied BGRA): the hue most of its coloured part has. White, black
    /// and grey count only in an icon that has nothing else. <see cref="Plain"/> for an empty picture.
    /// </summary>
    public static string OfIcon(ReadOnlySpan<byte> bgra)
    {
        Span<double> weight = stackalloc double[Hues];
        Span<double> light = stackalloc double[Hues], a = stackalloc double[Hues], b = stackalloc double[Hues];
        weight.Clear();
        light.Clear();
        a.Clear();
        b.Clear();
        var (all, coloured, grey) = (0.0, 0.0, 0.0);
        for (var i = 0; i + 3 < bgra.Length; i += 4)
        {
            var alpha = bgra[i + 3];
            if (alpha < 64)
            {
                continue;
            }

            byte Whole(byte channel) => (byte)Math.Min(255, channel * 255 / alpha);
            var lab = Of(new RgbColor(Whole(bgra[i + 2]), Whole(bgra[i + 1]), Whole(bgra[i])));
            all += alpha;
            grey += alpha * lab.L;
            if (lab.Chroma < Grey)
            {
                continue;
            }

            var at = (int)((Math.Atan2(lab.B, lab.A) + Math.PI) / (2 * Math.PI) * Hues) % Hues;
            var counts = alpha * lab.Chroma;
            coloured += alpha;
            weight[at] += counts;
            light[at] += counts * lab.L;
            a[at] += counts * lab.A;
            b[at] += counts * lab.B;
        }

        if (all <= 0)
        {
            return Plain;
        }

        if (coloured < all * Coloured)
        {
            return Hex(new Lab(grey / all, 0, 0));
        }

        // A hue on the line between two parts of the circle counts with both of its neighbours.
        var (best, most) = (0, 0.0);
        for (var i = 0; i < Hues; i++)
        {
            var sum = weight[(i + Hues - 1) % Hues] + weight[i] + weight[(i + 1) % Hues];
            if (sum > most)
            {
                (best, most) = (i, sum);
            }
        }

        var (l, x, y) = (0.0, 0.0, 0.0);
        for (var i = best + Hues - 1; i <= best + Hues + 1; i++)
        {
            l += light[i % Hues];
            x += a[i % Hues];
            y += b[i % Hues];
        }

        return Hex(new Lab(l / most, x / most, y / most));
    }

    /// <summary>
    /// What the apps are drawn in on one graph, the first the closest to its icon: each light or dark enough for the card, and one that looks like
    /// an earlier app's a shade lighter or darker, else in the next hue. The same colours in the same order come out the same.
    /// </summary>
    /// <param name="colours">Each app's icon colour (<see cref="OfIcon"/>).</param>
    /// <param name="onLight">The card is a light one.</param>
    public static IReadOnlyList<string> Of(IReadOnlyList<string> colours, bool onLight)
    {
        ArgumentNullException.ThrowIfNull(colours);
        var (least, most) = onLight ? (0.42, 0.79) : (0.56, 0.86);
        var taken = new List<Lab>(colours.Count);
        var drawn = new List<string>(colours.Count);
        foreach (var hex in colours)
        {
            var own = HexColor.TryParse(hex, out var r, out var g, out var b) ? Of(new RgbColor(r, g, b)) : new Lab(0.65, 0, 0);
            own = own with { L = Math.Clamp(own.L, least, most) };
            var (chosen, far) = (own, -1.0);
            foreach (var asked in Candidates(own))
            {
                // Judged as the screen shows it, not as it was asked for.
                var candidate = Shown(asked with { L = Math.Clamp(asked.L, least, most) });
                var near = taken.Count == 0 ? double.MaxValue : taken.Min(candidate.Far);
                if (near > far)
                {
                    (chosen, far) = (candidate, near);
                }

                if (near >= Apart)
                {
                    break;
                }
            }

            taken.Add(chosen);
            drawn.Add(Hex(chosen));
        }

        return drawn;
    }

    /// <summary>The colour itself, what is close to it, then any hue: an app always gets one of its own.</summary>
    private static IEnumerable<Lab> Candidates(Lab own)
    {
        foreach (var (light, hue) in Moves)
        {
            yield return (own with { L = own.L + light }).Turned(hue);
        }

        for (var i = 0; i < Hues / 2; i++)
        {
            yield return new Lab(own.L, 0.12, 0).Turned(30 + (i * 150));
        }
    }

    private static Lab Shown(Lab lab)
    {
        _ = HexColor.TryParse(Hex(lab), out var r, out var g, out var b);
        return Of(new RgbColor(r, g, b));
    }

    private static Lab Of(RgbColor colour)
    {
        var (r, g, b) = (Linear(colour.R), Linear(colour.G), Linear(colour.B));
        var l = Math.Cbrt((0.4122214708 * r) + (0.5363325363 * g) + (0.0514459929 * b));
        var m = Math.Cbrt((0.2119034982 * r) + (0.6806995451 * g) + (0.1073969566 * b));
        var s = Math.Cbrt((0.0883024619 * r) + (0.2817188376 * g) + (0.6299787005 * b));
        return new(
            (0.2104542553 * l) + (0.7936177850 * m) - (0.0040720468 * s),
            (1.9779984951 * l) - (2.4285922050 * m) + (0.4505937099 * s),
            (0.0259040371 * l) + (0.7827717662 * m) - (0.8086757660 * s));
    }

    /// <summary>As a screen's colour; one it cannot show loses colour, never its lightness.</summary>
    private static string Hex(Lab lab)
    {
        for (var keep = 1.0; ; keep -= 0.05)
        {
            var (a, b) = (lab.A * Math.Max(0, keep), lab.B * Math.Max(0, keep));
            var l = Cube(lab.L + (0.3963377774 * a) + (0.2158037573 * b));
            var m = Cube(lab.L - (0.1055613458 * a) - (0.0638541728 * b));
            var s = Cube(lab.L - (0.0894841775 * a) - (1.2914855480 * b));
            var red = (4.0767416621 * l) - (3.3077115913 * m) + (0.2309699292 * s);
            var green = (-1.2684380046 * l) + (2.6097574011 * m) - (0.3413193965 * s);
            var blue = (-0.0041960863 * l) - (0.7034186147 * m) + (1.7076147010 * s);
            if (keep <= 0 || (Inside(red) && Inside(green) && Inside(blue)))
            {
                return HexColor.From(Channel(red), Channel(green), Channel(blue));
            }
        }
    }

    private static double Cube(double value) => value * value * value;

    private static bool Inside(double value) => value is >= -0.002 and <= 1.002;

    private static double Linear(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private static byte Channel(double linear)
    {
        var value = Math.Clamp(linear, 0, 1);
        return (byte)Math.Round(255 * (value <= 0.0031308 ? value * 12.92 : (1.055 * Math.Pow(value, 1 / 2.4)) - 0.055));
    }
}
