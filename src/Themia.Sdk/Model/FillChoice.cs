using System.Text.Json.Serialization;
using Themia.Core.Widgets;

namespace Themia.Core.Model;

/// <summary>[S-6560] What a fill is: the default, nothing, or a colour of the user's own.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FillKind>))]
public enum FillKind
{
    /// <summary>
    /// The default. App-wide: the Fluent fill (the Windows card for a background, each item's own
    /// fill for items). On a widget: whatever the app-wide choice is.
    /// </summary>
    Default = 0,

    /// <summary>No fill at all: what is behind shows through.</summary>
    Transparent = 1,

    /// <summary><see cref="FillChoice.Colours"/> at <see cref="FillChoice.Opacity"/>.</summary>
    Colour = 2,

    /// <summary>
    /// [S-20052] On a widget: a card even where the app-wide choice is Transparent (then Themia's own, <see cref="Default"/>
    /// app-wide); anywhere else the app-wide one, as <see cref="Default"/>.
    /// </summary>
    Card = 3,
}

/// <summary>
/// [S-6560] One fill choice, the same for a widget's background and for its items' background:
/// Default, Transparent, or a colour (<c>#RRGGBB</c>) with an opacity 0..1, picked in one colour
/// control. [S-24340] The colour is a light and a dark one (<see cref="ColourPair"/>), the opacity one for both. Stored as
/// <c>{ "kind": "Colour", "colours": { "light": "#E4E8F1", "dark": "#1B2030" }, "opacity": 0.55 }</c>.
/// <para>
/// The colour and opacity are kept when the kind is not <see cref="FillKind.Colour"/>, so going
/// back to a colour finds the one last picked; they mean nothing until then.
/// </para>
/// </summary>
public sealed class FillChoice
{
    /// <summary>An opacity setting as an alpha byte. Not finite is opaque; the rest clamps to 0..1.</summary>
    public static byte Alpha(double opacity)
        => (byte)Math.Round(Math.Clamp(double.IsFinite(opacity) ? opacity : 1, 0, 1) * 255);

    public FillKind Kind { get; set; } = FillKind.Default;

    /// <summary>[S-24340] The colour of each mode; read only when <see cref="Kind"/> is <see cref="FillKind.Colour"/>.</summary>
    public ColourPair Colours { get; set; } = ColourPair.None;

    /// <summary>How opaque the colour is, 0 to 1; read only when <see cref="Kind"/> is <see cref="FillKind.Colour"/>.</summary>
    public double Opacity { get; set; } = 1.0;

    /// <summary>A fresh default choice.</summary>
    public static FillChoice Default() => new();

    /// <summary>A fresh transparent choice.</summary>
    public static FillChoice Transparent() => new() { Kind = FillKind.Transparent };

    /// <summary>One colour in both modes at an opacity, normalised and clamped as load validation would leave it.</summary>
    public static FillChoice Of(string hex, double opacity) => Of(ColourPair.Of(hex), opacity);

    /// <summary>[S-24340] A light and a dark colour at an opacity.</summary>
    public static FillChoice Of(ColourPair colours, double opacity) => new()
    {
        Kind = FillKind.Colour,
        Colours = colours,
        Opacity = ClampOpacity(opacity),
    };

    /// <summary>
    /// [S-24341] The colour picked while <paramref name="dark"/> was in sight, over this choice: that mode's colour. Where this
    /// is a colour already its other mode's stays, else the picked one stands for both.
    /// </summary>
    public FillChoice With(bool dark, string hex, double opacity)
        => Of((Kind == FillKind.Colour ? Colours : ColourPair.None).With(dark, hex), opacity);

    public FillChoice Clone() => new() { Kind = Kind, Colours = Colours, Opacity = Opacity };

    /// <summary>
    /// [S-6560] The same choice as far as anything drawn can tell: the same kind, and for a colour the
    /// same colours (case-insensitively) and opacity within a slider's rounding. What a Default or
    /// Transparent choice remembers of an earlier colour does not count.
    /// </summary>
    public bool SameAs(FillChoice? other)
        => other is not null && Kind == other.Kind
            && (Kind != FillKind.Colour
                || (Colours.SameAs(other.Colours)
                    && Math.Abs(Opacity - other.Opacity) < 0.001));

    /// <summary>
    /// [S-6561] Bring a loaded choice inside its invariants, loudly: an unknown kind is Default; a
    /// colour choice whose colour is not one is Default; a colour that is kept is normalised; an
    /// opacity that is not a number is 1 and the rest is clamped to 0..1. Returns what changed, each
    /// line naming <paramref name="what"/>, for the load log.
    /// </summary>
    public IReadOnlyList<string> Repair(string what)
    {
        var repairs = new List<string>();

        if (!Enum.IsDefined(Kind))
        {
            repairs.Add($"{what} had an unknown kind {(int)Kind}; using the default");
            Kind = FillKind.Default;
        }

        var (colours, repair) = ColourPair.Repaired(Colours, $"{what} colour");
        if (repair is not null)
        {
            repairs.Add(repair);
        }
        else if (Kind == FillKind.Colour && !colours.IsSet)
        {
            repairs.Add($"{what} is a colour but names none; using the default");
        }

        Kind = Kind == FillKind.Colour && !colours.IsSet ? FillKind.Default : Kind;
        Colours = colours;

        var opacity = ClampOpacity(Opacity);
        if (!opacity.Equals(Opacity))
        {
            repairs.Add($"{what} opacity {Opacity} out of range; using {opacity}");
            Opacity = opacity;
        }

        return repairs;
    }

    /// <summary>
    /// [S-6562] The choice that is drawn: a widget's own unless it is Default, which follows the
    /// app-wide one, or [S-20052] Card, which follows it to any card and is Themia's own where it is none. Null own: the
    /// app-wide one.
    /// </summary>
    public static FillChoice Effective(FillChoice appWide, FillChoice? own)
    {
        ArgumentNullException.ThrowIfNull(appWide);
        return own?.Kind switch
        {
            null or FillKind.Default => appWide,
            FillKind.Card => appWide.Kind == FillKind.Transparent ? Default() : appWide,
            _ => own,
        };
    }

    /// <summary>A fill opacity: not finite is 1, the rest clamped to 0..1.</summary>
    public static double ClampOpacity(double value) => double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 1;
}
