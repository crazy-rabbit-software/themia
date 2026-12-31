using System.Text.Json.Serialization;
using Themia.Core.Widgets;

namespace Themia.Core.Model;

/// <summary>
/// [S-24340] One colour setting as a light and a dark value (<c>#RRGGBB</c>), the mode in force choosing. Only a side
/// somebody set is held; empty is "not set": the other side's colour then stands for it, turned to that mode
/// (<see cref="In"/>), and with neither set the setting follows the theme. Stored as
/// <c>{ "light": "#FFFFFF", "dark": "#383A40" }</c>. Immutable.
/// </summary>
public sealed record ColourPair
{
    /// <summary>Neither side set: the theme's own colour.</summary>
    public static ColourPair None { get; } = new();

    [JsonConstructor]
    public ColourPair(string? light = null, string? dark = null)
    {
        Light = light?.Trim() ?? string.Empty;
        Dark = dark?.Trim() ?? string.Empty;
    }

    /// <summary>The colour set for light mode, or empty.</summary>
    public string Light { get; }

    /// <summary>The colour set for dark mode, or empty.</summary>
    public string Dark { get; }

    /// <summary>Whether a side is set; else the setting follows the theme.</summary>
    [JsonIgnore]
    public bool IsSet => Light.Length > 0 || Dark.Length > 0;

    /// <summary>One colour in both modes, as a flag or a scene writes it; none for something that is no colour.</summary>
    public static ColourPair Of(string? hex)
    {
        var colour = HexColor.Normalise(hex);
        return colour.Length == 0 ? None : new ColourPair(colour, colour);
    }

    /// <summary>
    /// [S-24341] This pair with the colour picked while <paramref name="dark"/> was in sight: that mode's alone. The other
    /// side stays what the person set, or goes on following this one.
    /// </summary>
    public ColourPair With(bool dark, string? hex)
    {
        var colour = HexColor.Normalise(hex);
        return dark ? new ColourPair(Light, colour) : new ColourPair(colour, Dark);
    }

    /// <summary>The side set for the mode, or empty.</summary>
    public string Own(bool dark) => dark ? Dark : Light;

    /// <summary>
    /// [S-24341] The colour for the mode: its own side, or the other's in the same hue at the mirrored lightness (a cream
    /// card is a deep brown one in dark mode, black text white). Empty where neither is set.
    /// </summary>
    public string In(bool dark) => Own(dark) is { Length: > 0 } own ? own : Mirrored(Own(!dark));

    /// <summary>
    /// [S-24885] The colour a ground (a card, an item) has in the mode: its own side, or the other's, mirrored as <see cref="In"/> has it only where
    /// it went with the mode it was picked in (a cream card in light mode). One picked against its mode, a black card in light mode, was
    /// wanted black: it stays as it is, never a white one in dark mode.
    /// </summary>
    public string Ground(bool dark)
        => Own(dark).Length > 0 || !HexColor.TryParse(Own(!dark), out var r, out var g, out var b) || Pale(r, g, b) == dark ? In(dark) : Own(!dark);

    /// <summary>Whether a colour is a light ground: black reads on it better than white (WCAG's relative luminance).</summary>
    private static bool Pale(byte r, byte g, byte b)
    {
        static double Linear(byte channel) => channel / 255.0 is var c && c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        return (0.2126 * Linear(r)) + (0.7152 * Linear(g)) + (0.0722 * Linear(b)) > 0.179;
    }

    /// <summary>[S-24341] The colour for the mode where a colour stands for itself in both (an accent): its own side, or the other's as it is.</summary>
    public string Shared(bool dark) => Own(dark) is { Length: > 0 } own ? own : Own(!dark);

    /// <summary>The same as far as anything drawn can tell.</summary>
    public bool SameAs(ColourPair? other)
        => other is not null
            && string.Equals(Light, other.Light, StringComparison.OrdinalIgnoreCase)
            && string.Equals(Dark, other.Dark, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// [S-24340] The pair inside its invariant, each side a normalised colour or empty, and what was wrong with it for the
    /// load log (<paramref name="what"/> names the setting); null where nothing was. A missing pair is none, silently.
    /// </summary>
    public static (ColourPair Colours, string? Repair) Repaired(ColourPair? stored, string what)
    {
        if (stored is null)
        {
            return (None, null);
        }

        var held = new ColourPair(HexColor.Normalise(stored.Light), HexColor.Normalise(stored.Dark));
        var bad = new[] { stored.Light, stored.Dark }.Where(side => side.Length > 0 && HexColor.Normalise(side).Length == 0).ToList();
        return (held, bad.Count == 0 ? null : $"{what} '{string.Join("', '", bad)}' is not a colour; using {(held.IsSet ? "the other mode's" : "the default")}");
    }

    private static string Mirrored(string hex)
    {
        if (!HexColor.TryParse(hex, out var r, out var g, out var b))
        {
            return string.Empty;
        }

        var hsl = ColorFormats.ToHsl(new RgbColor(r, g, b));
        var turned = ColorFormats.FromHsl(hsl with { L = 1 - hsl.L });
        return HexColor.From(turned.R, turned.G, turned.B);
    }
}
