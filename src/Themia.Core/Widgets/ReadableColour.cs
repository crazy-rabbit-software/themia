namespace Themia.Core.Widgets;

/// <summary>
/// [S-24342] The one contrast rule of the look: whatever colour a style or a person gives, text reads on it. [S-24885] The
/// ground is drawn as it was picked and what stands on it follows: the mode's own text where that reads, else the other mode's (a black
/// card in light mode carries white text). Only in the narrow band of greys where neither reads is the ground itself moved, in its
/// own hue and as little as it takes. What is stored stays what was picked.
/// </summary>
public static class ReadableColour
{
    /// <summary>What primary text needs on its ground (WCAG AA).</summary>
    public const double Text = LiquidGlass.TextContrast;

    /// <summary>What a shape that says something (a bar, a ring, a mark) needs on its ground (WCAG's non-text contrast).</summary>
    public const double Shape = 3;

    /// <summary>How opaque the theme's primary text is (WinUI's <c>TextFillColorPrimary</c>): white, or black at 89 %.</summary>
    private const byte LightTextAlpha = 0xE4;

    /// <summary>The steps lightness is walked in: finer than a channel's.</summary>
    private const int Steps = 512;

    /// <summary>The contrast of two opaque colours.</summary>
    public static double Contrast(RgbColor a, RgbColor b) => LiquidGlass.Contrast(LiquidGlass.Luminance(a), LiquidGlass.Luminance(b));

    /// <summary>The contrast the theme's primary text has on <paramref name="ground"/>.</summary>
    public static double OfText(RgbColor ground, bool dark)
        => Contrast(dark ? LookRules.Ink(dark: true) : DesignLook.Over(LightTextAlpha, LookRules.Ink(dark: false), ground), ground);

    /// <summary>[S-24885] Whether what stands on <paramref name="ground"/> is the dark theme's (white text): the mode's own wherever it reads, else whichever reads better.</summary>
    public static bool InkDark(RgbColor ground, bool dark)
    {
        var own = OfText(ground, dark);
        return own >= Text || own >= OfText(ground, !dark) ? dark : !dark;
    }

    /// <summary>
    /// [S-24885] <paramref name="fill"/> at <paramref name="alpha"/> over <paramref name="under"/> as it is drawn, and whether the dark theme's
    /// ink stands on it: exactly as picked, unless neither ink reads there.
    /// </summary>
    /// <param name="dark">The mode of what the fill lies on, kept where it can be.</param>
    public static (RgbColor Fill, bool Dark) Ground(RgbColor fill, byte alpha, RgbColor under, bool dark)
    {
        var ink = InkDark(DesignLook.Over(alpha, fill, under), dark);
        return (Moved(fill, lighter: !ink, c => OfText(DesignLook.Over(alpha, c, under), ink) >= Text), ink);
    }

    /// <summary>[S-24343] A text colour of the person's own on <paramref name="ground"/>: moved to the side that reaches <see cref="Text"/> there, its own where both do.</summary>
    public static RgbColor On(RgbColor text, RgbColor ground)
    {
        if (Contrast(text, ground) >= Text)
        {
            return text;
        }

        var lighter = LiquidGlass.Luminance(text) >= LiquidGlass.Luminance(ground);
        var end = lighter ? new RgbColor(255, 255, 255) : new RgbColor(0, 0, 0);
        return Moved(text, Contrast(end, ground) >= Text ? lighter : !lighter, c => Contrast(c, ground) >= Text);
    }

    /// <summary>[S-24344] An accent on <paramref name="ground"/>: moved until the shade the theme draws bars and marks in stands out from it at <see cref="Shape"/>.</summary>
    public static RgbColor Accent(RgbColor accent, RgbColor ground, bool dark)
        => Moved(accent, lighter: dark, c => Contrast(DesignLook.AccentFill(c, dark), ground) >= Shape);

    /// <summary>[S-24917] A shape of a colour of the person's own (a bar, a line) on <paramref name="ground"/>: as picked where it stands out at <see cref="Shape"/>, else moved to the side that reaches it.</summary>
    public static RgbColor Mark(RgbColor colour, RgbColor ground)
    {
        var lighter = LiquidGlass.Luminance(colour) >= LiquidGlass.Luminance(ground);
        var end = lighter ? new RgbColor(255, 255, 255) : new RgbColor(0, 0, 0);
        return Moved(colour, Contrast(end, ground) >= Shape ? lighter : !lighter, c => Contrast(c, ground) >= Shape);
    }

    /// <summary><paramref name="colour"/> in its own hue, lighter or darker by the least that makes <paramref name="reads"/> true; the end of the way where nothing does.</summary>
    private static RgbColor Moved(RgbColor colour, bool lighter, Func<RgbColor, bool> reads)
    {
        if (reads(colour))
        {
            return colour;
        }

        var was = ColorFormats.ToHsl(colour);
        for (var step = 1; step <= Steps; step++)
        {
            var l = lighter ? was.L + ((1 - was.L) * step / Steps) : was.L * (Steps - step) / Steps;
            var moved = ColorFormats.FromHsl(was with { L = l });
            if (reads(moved))
            {
                return moved;
            }
        }

        return lighter ? new RgbColor(255, 255, 255) : new RgbColor(0, 0, 0);
    }
}
