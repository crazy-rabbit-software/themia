using System.Globalization;
using Themia.Core.Widgets;

namespace Themia.Core.Model;

/// <summary>
/// [S-6480] Appearance values written as text, <c>key=value,...</c>: what the debug renders'
/// <c>--design</c> takes, read by this one parser.
/// Keys: <c>preset</c> (applied where it stands, so later keys refine it), <c>border</c>
/// (none|solid|dashed|dotted), <c>borderWidth</c>, <c>borderOpacity</c> (0..1 or a percentage such as
/// 25%), <c>borderColor</c> (#RRGGBB), <c>radius</c>, <c>background</c>
/// (default|transparent|#RRGGBB[@percent], [S-6569]), <c>opacity</c> (the background colour's),
/// <c>accent</c>, <c>font</c>, <c>items</c> and
/// <c>itemOpacity</c> (the item background, on the same terms, [S-6510]), <c>itemText</c> (its text
/// colour, [S-6547]), <c>gap</c> (between neighbouring cards, DIPs, [S-04]), <c>blur</c> (on|off: blur
/// behind widgets, [S-2110]), <c>smoothGraphs</c> (on|off, [S-6334]), <c>material</c> (solid|liquidGlass, [S-2123]) and every look token by its own key
/// ([S-2142], <see cref="LookTokens"/>: <c>frostBlur=48,vibrancy=1,innerSurface=vibrant,rowDividers=inset,...</c>). A colour is #RRGGBB
/// in both modes, <c>#RRGGBB/#RRGGBB</c> a light and a dark one ([S-24340]), or empty for the design's own; anything else is refused, not passed on ([S-1075]). Pure.
/// </summary>
public static class DesignText
{
    /// <summary>
    /// Apply <paramref name="text"/>'s pairs to <paramref name="design"/> in order. Returns each pair
    /// that was not applied (an unknown key, a bad value, no <c>=</c>), as written; empty when every
    /// pair was.
    /// </summary>
    public static IReadOnlyList<string> Apply(DesignState design, string? text)
    {
        ArgumentNullException.ThrowIfNull(design);

        var refused = new List<string>();
        foreach (var pair in (text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var eq = pair.IndexOf('=');
            if (eq <= 0 || !Set(design, pair[..eq].Trim(), pair[(eq + 1)..].Trim()))
            {
                refused.Add(pair);
            }
        }

        return refused;
    }

    /// <summary>[S-1917] What each key outside the look's numbers takes, as a refusal says it.</summary>
    private static readonly (string Key, string Takes)[] Written =
    [
        ("preset", Names<DesignPresetId>()),
        ("border", Names<WidgetBorderStyle>()),
        ("borderWidth", "a number"),
        ("borderOpacity", "0 to 1 or a percentage"),
        ("borderColor", "#RRGGBB, light/dark or nothing"),
        ("radius", "a number"),
        ("background", "default, transparent or #RRGGBB[/#RRGGBB][@percent]"),
        ("opacity", "0 to 1 or a percentage"),
        ("accent", "#RRGGBB, light/dark or nothing"),
        ("font", "a font's name"),
        ("items", "default, transparent or #RRGGBB[/#RRGGBB][@percent]"),
        ("itemOpacity", "0 to 1 or a percentage"),
        ("itemText", "#RRGGBB, light/dark or nothing"),
        ("blur", "on or off"),
        ("smoothGraphs", "on or off"),
        ("material", Names<CardMaterial>()),
        ("rendering", Names<RenderingMode>()),
        ("headerWeight", Names<Sdk.Kit.TypeWeight>()),
        ("readoutWeight", Names<Sdk.Kit.TypeWeight>()),
        ("bodyWeight", Names<Sdk.Kit.TypeWeight>()),
        ("innerSurface", Names<InnerSurface>()),
        ("rowDividers", Names<Sdk.Kit.RowDivider>()),
        ("tabularNumerals", "on or off"),
    ];

    /// <summary>[S-1917] Every key a pair may have.</summary>
    public static IReadOnlyList<string> Keys { get; } = [.. Written.Select(w => w.Key), .. LookTokens.Numbers.Select(n => n.Key)];

    /// <summary>[S-1917] What <paramref name="key"/> takes, in words; null for a key there is none of.</summary>
    public static string? Takes(string key)
        => Written.FirstOrDefault(w => string.Equals(w.Key, key, StringComparison.OrdinalIgnoreCase)).Takes
            ?? (LookTokens.Number(key) is { } number
                ? string.Create(CultureInfo.InvariantCulture, $"a number from {number.Min} to {number.Max}")
                : null);

    private static string Names<T>()
        where T : struct, Enum
        => string.Join(", ", Enum.GetNames<T>());

    /// <summary>
    /// [S-6569] A fill choice written as text: <c>default</c>, <c>transparent</c> (or <c>none</c>),
    /// or <c>#RRGGBB</c> with an optional <c>@percent</c> opacity (else <paramref name="opacity"/>).
    /// Null for anything else.
    /// </summary>
    public static FillChoice? Fill(string? value, double opacity = 1)
    {
        var text = value?.Trim() ?? string.Empty;
        switch (text.ToLowerInvariant())
        {
            case "default":
                return FillChoice.Default();
            case "transparent" or "none":
                return FillChoice.Transparent();
        }

        var at = text.IndexOf('@');
        if (at > 0 && Fraction(text[(at + 1)..]) is { } own)
        {
            opacity = own;
            text = text[..at];
        }

        return Colours(text) is { IsSet: true } colours ? FillChoice.Of(colours, opacity) : null;
    }

    private static bool Set(DesignState d, string key, string value)
    {
        switch (key.ToLowerInvariant())
        {
            case "preset" when Enum.TryParse<DesignPresetId>(value, true, out var id) && Enum.IsDefined(id):
                DesignPresets.Apply(d, id);
                return true;
            case "border" when Enum.TryParse<WidgetBorderStyle>(value, true, out var style) && Enum.IsDefined(style):
                d.BorderStyle = style;
                return true;
            case "borderwidth" when Number(value) is { } w:
                d.BorderWidthPx = w;
                return true;
            case "borderopacity" when Fraction(value) is { } o:
                d.BorderOpacity = o;
                return true;
            case "bordercolor" or "bordercolour" when Colours(value) is { } border:
                d.BorderColours = border;
                return true;
            case "radius" when Number(value) is { } r:
                d.CornerRadiusPx = r;
                return true;
            case "background" when Fill(value, d.Background.Opacity) is { } fill:
                d.Background = fill;
                return true;
            case "opacity" when Fraction(value) is { } o:
                d.Background.Opacity = o;
                return true;
            case "accent" when Colours(value) is { } accent:
                d.AccentColours = accent;
                return true;
            case "font":
                d.FontFamily = value;
                return true;
            case "items" or "itemcolor" or "itemcolour" when Fill(value, d.ItemBackground.Opacity) is { } fill:
                d.ItemBackground = fill;
                return true;
            case "itemopacity" when Fraction(value) is { } o:
                d.ItemBackground.Opacity = o;
                return true;
            case "itemtext" or "itemtextcolor" or "itemtextcolour" when Colours(value) is { } text:
                d.ItemTextColours = text;
                return true;
            case "icontint" when Fill(value, d.IconTint.Kind == FillKind.Colour ? d.IconTint.Opacity : 1) is { } tint:
                d.IconTint = tint;
                return true;
            case "icontintstrength" when Fraction(value) is { } o:
                d.IconTint.Opacity = o;
                return true;
            case "blur" when OnOff(value) is { } on:
                d.BlurBehind = on;
                return true;
            case "smoothgraphs" when OnOff(value) is { } smooth:
                d.SmoothGraphs = smooth;
                return true;
            case "animations" when OnOff(value) is { } moves:
                d.Animations = moves;
                return true;
            case "fade" when OnOff(value) is { } fades:
                d.FadeUnused = fades;
                return true;
            case "fadestrength" when Fraction(value) is { } seen:
                d.FadeStrength = DesignNumbers.FadeStrength.Clamp(seen);
                return true;
            case "material" when Enum.TryParse<CardMaterial>(value, true, out var material) && Enum.IsDefined(material):
                d.Material = material;
                return true;
            default:
                return Token(d.Tokens ??= new LookTokens(), key, value);
        }
    }

    /// <summary>
    /// [S-2142] A look token by its own key (<see cref="LookTokens.Numbers"/>' keys, held to the token's range; a fraction
    /// may be a percentage), an enum token by a value's name, <c>tabularNumerals</c> on|off.
    /// </summary>
    private static bool Token(LookTokens t, string key, string value)
    {
        if (LookTokens.Number(key) is { } number)
        {
            if ((number.Max <= 2 ? Fraction(value) : Number(value)) is not { } n)
            {
                return false;
            }

            number.Set(t, number.Clamp(n));
            return true;
        }

        static bool Pick<T>(string value, Action<T> set)
            where T : struct, Enum
        {
            if (!Enum.TryParse<T>(value, true, out var parsed) || !Enum.IsDefined(parsed) || int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            {
                return false;
            }

            set(parsed);
            return true;
        }

        return key.ToLowerInvariant() switch
        {
            "rendering" => Pick<RenderingMode>(value, v => t.Rendering = v),
            "headerweight" => Pick<Sdk.Kit.TypeWeight>(value, v => t.HeaderWeight = v),
            "readoutweight" => Pick<Sdk.Kit.TypeWeight>(value, v => t.ReadoutWeight = v),
            "bodyweight" => Pick<Sdk.Kit.TypeWeight>(value, v => t.BodyWeight = v),
            "innersurface" => Pick<InnerSurface>(value, v => t.InnerSurface = v),
            "rowdividers" => Pick<Sdk.Kit.RowDivider>(value, v => t.RowDividers = v),
            "tabularnumerals" when OnOff(value) is { } on => Set(() => t.TabularNumerals = on),
            _ => false,
        };

        static bool Set(Action set)
        {
            set();
            return true;
        }
    }

    /// <summary>[S-24340] A colour setting: one colour, or a light and a dark one parted by a slash; none for the design's own, null for anything else.</summary>
    public static ColourPair? Colours(string? value)
    {
        var sides = (value ?? string.Empty).Split('/', StringSplitOptions.TrimEntries);
        return sides is [""] ? ColourPair.None
            : sides.Length > 2 || !Array.TrueForAll(sides, side => HexColor.TryParse(side, out _, out _, out _)) ? null
            : new ColourPair(HexColor.Normalise(sides[0]), HexColor.Normalise(sides[^1]));
    }

    private static bool? OnOff(string value) => value.ToLowerInvariant() switch
    {
        "on" or "true" => true,
        "off" or "false" => false,
        _ => null,
    };

    private static double? Number(string value)
        => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n) ? n : null;

    private static double? Fraction(string value)
        => value.EndsWith('%') ? Number(value[..^1]) / 100 : Number(value);
}
