namespace Themia.Core.Widgets;

/// <summary>
/// [S-24342] The one contrast rule of the look: whatever colour a style or a person gives, text reads on it. A ground is
/// moved, never its text's theme: a card in dark mode carries white text, so a pale colour is darkened there, in its own
/// hue and only as far as it takes; one that reads already is drawn exactly. What is stored stays what was picked.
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

    /// <summary><paramref name="fill"/> as a card or an item is drawn in it: moved away from the theme's text until that reads at <see cref="Text"/>.</summary>
    public static RgbColor Ground(RgbColor fill, bool dark) => Moved(fill, lighter: !dark, c => OfText(c, dark) >= Text);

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
