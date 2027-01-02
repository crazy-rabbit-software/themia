using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-24917] What one card draws its widget's own colours in: the slots the user set (<see cref="WidgetColours"/>) of those the widget has now
/// (<see cref="Themia.Sdk.WidgetDescriptor.Colours"/>), each as it reads on this card. Asked by theme resource, as everything on a card is drawn
/// (<c>InkScope</c>). Pure.
/// </summary>
public sealed class CardColours
{
    /// <summary>Fluent's own weaker steps of the accent (a lit part under the pointer and pressed).</summary>
    private static readonly (string Key, double Opacity)[] AccentSteps = [("AccentFillColorSecondaryBrush", 0.9), ("AccentFillColorTertiaryBrush", 0.8)];

    private readonly Dictionary<ColourRole, (RgbColor Shape, RgbColor Text)> _drawn;

    private CardColours(Dictionary<ColourRole, (RgbColor Shape, RgbColor Text)> drawn) => _drawn = drawn;

    /// <summary>The colours of a card, or null where the widget draws in the theme's alone.</summary>
    /// <param name="slots">The widget's slots as it is set up now: a colour for another is kept and not drawn.</param>
    /// <param name="dark">The mode in force, whose colours are shown ([S-24341]: a colour that stands for itself is the same in both until each has its own).</param>
    /// <param name="ground">What they stand on; null where nothing says (the wallpaper, a picture): drawn as picked.</param>
    /// <param name="tone">[S-2133] What the design's rendering mode makes of a colour; null: nothing.</param>
    public static CardColours? Of(WidgetColours set, IReadOnlyList<ColourSlot> slots, bool dark, RgbColor? ground, Func<RgbColor, RgbColor>? tone = null)
    {
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(slots);
        if (!set.IsSet)
        {
            return null;
        }

        var drawn = new Dictionary<ColourRole, (RgbColor, RgbColor)>();
        foreach (var slot in slots)
        {
            if (!HexColor.TryParse(set.Of(slot.Role).Shared(dark), out var r, out var g, out var b))
            {
                continue;
            }

            var picked = new RgbColor(r, g, b);
            var colour = tone?.Invoke(picked) ?? picked;
            drawn[slot.Role] = ground is { } on ? (ReadableColour.Mark(colour, on), ReadableColour.On(colour, on)) : (colour, colour);
        }

        return drawn.Count == 0 ? null : new CardColours(drawn);
    }

    /// <summary>
    /// [S-25026] Words in a colour of their own on this ground, as it reads there; null where none is set. The ground and the tone as in <see cref="Of"/>.
    /// </summary>
    public static RgbColor? Words(ColourPair colours, bool dark, RgbColor? ground, Func<RgbColor, RgbColor>? tone = null)
    {
        ArgumentNullException.ThrowIfNull(colours);
        if (!HexColor.TryParse(colours.Shared(dark), out var r, out var g, out var b))
        {
            return null;
        }

        var picked = new RgbColor(r, g, b);
        var colour = tone?.Invoke(picked) ?? picked;
        return ground is { } on ? ReadableColour.On(colour, on) : colour;
    }

    /// <summary>
    /// What the theme resource <paramref name="key"/> is drawn in on this card, and how strongly; null for the theme's own. [S-24918] What stands on
    /// the accent follows it: black or white, whichever reads there.
    /// </summary>
    /// <param name="text">Words, which need more contrast than a shape ([S-24342]).</param>
    public (RgbColor Colour, double Opacity)? For(string key, bool text)
    {
        ArgumentNullException.ThrowIfNull(key);
        var plain = key.StartsWith(ColourRoles.FamilyPrefix, StringComparison.Ordinal) ? key[ColourRoles.FamilyPrefix.Length..] : key;
        if (ColourRoles.Of(plain) is { } role)
        {
            if (_drawn.TryGetValue(role, out var own))
            {
                return (text ? own.Text : own.Shape, 1);
            }

            if (role is ColourRole.TextOnAccent or ColourRole.TextOnAccentSecondary && _drawn.TryGetValue(ColourRole.Accent, out var under))
            {
                var (black, white) = (new RgbColor(0, 0, 0), new RgbColor(255, 255, 255));
                return (ReadableColour.Contrast(black, under.Shape) > ReadableColour.Contrast(white, under.Shape) ? black : white, role == ColourRole.TextOnAccent ? 1 : 0.7);
            }

            return null;
        }

        foreach (var (step, opacity) in AccentSteps)
        {
            if (string.Equals(step, plain, StringComparison.Ordinal) && _drawn.TryGetValue(ColourRole.Accent, out var accent))
            {
                return (accent.Shape, opacity);
            }
        }

        return null;
    }

    /// <summary>Whether two cards draw alike (null: the theme's alone).</summary>
    public static bool Same(CardColours? a, CardColours? b)
        => ReferenceEquals(a, b) || (a is not null && b is not null && a._drawn.Count == b._drawn.Count && a._drawn.All(d => b._drawn.TryGetValue(d.Key, out var other) && other == d.Value));
}
