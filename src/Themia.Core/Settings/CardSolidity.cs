using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Core.Settings;

/// <summary>
/// [S-24350] [S-24354] How solid the cards are, as one number from 0 (no card) to 1 (nothing seen through it), over the app-wide fill
/// it is stored in; the cards' colour, which stands apart from it; and for Liquid glass from clear to clouded, over its tint.
/// </summary>
public static class CardSolidity
{
    /// <summary>The slider's step.</summary>
    public const double Step = 0.02;

    // The glass's tint at the two ends, of its own at the middle: clear keeps half of what it takes over a busy picture, so text goes on reading.
    private const double ClearMost = 0.5, CloudedLeast = 0.8, CloudedMost = 0.95;

    private static readonly LookTokens OwnGlass = new();

    /// <summary>How solid the cards of <paramref name="design"/> are in the mode.</summary>
    public static double Of(DesignState design, bool dark)
    {
        ArgumentNullException.ThrowIfNull(design);
        return DesignLook.Card(design.Background, dark, design.BlurBehind).Opacity;
    }

    /// <summary>
    /// [S-24350] Make them <paramref name="solid"/>: the colour stays, whatever it is; at 0 there is no card, its colour kept for when it
    /// comes back. Without a colour of its own the default's own strength is the default again. The first step away from fully solid
    /// turns the blur on, which nobody could have seen before.
    /// </summary>
    public static void Set(DesignState design, double solid, bool dark)
    {
        ArgumentNullException.ThrowIfNull(design);
        var was = Of(design, dark);
        var to = FillChoice.ClampOpacity(solid);
        design.BlurBehind |= was >= 1 && to is > 0 and < 1;
        design.Background = to <= 0
            ? new FillChoice { Kind = FillKind.Transparent, Colours = design.Background.Colours }
            : Filled(design, Colours(design), to, dark);
    }

    /// <summary>The cards' own colour, kept while there is no card; none for the theme's.</summary>
    public static ColourPair Colours(DesignState design)
    {
        ArgumentNullException.ThrowIfNull(design);
        var fill = design.Background;
        return fill.Kind == FillKind.Default || fill.Colours.SameAs(DesignLook.NeutralCards) ? ColourPair.None : fill.Colours;
    }

    /// <summary>The cards' own colour in the mode; empty for the theme's.</summary>
    public static string Colour(DesignState design, bool dark) => Colours(design).Ground(dark);

    /// <summary>Give them <paramref name="colours"/>, as solid as they are; cards that were not there come back solid. None is the theme's colour.</summary>
    public static void SetColour(DesignState design, ColourPair colours, bool dark)
    {
        ArgumentNullException.ThrowIfNull(design);
        ArgumentNullException.ThrowIfNull(colours);
        var solid = Of(design, dark);
        design.Background = solid > 0 ? Filled(design, colours, solid, dark)
            : colours.IsSet ? FillChoice.Of(colours, 1)
            : FillChoice.Transparent();
    }

    /// <summary>[S-24354] How clouded Liquid glass is: 0 its clearest, the glass's own in the middle, 1 its most clouded.</summary>
    public static double OfGlass(LookTokens? tokens)
    {
        var most = (tokens ?? OwnGlass).GlassTintLightMax;
        var own = OwnGlass.GlassTintLightMax;
        var at = most <= own
            ? 0.5 * (most - (own * ClearMost)) / (own - (own * ClearMost))
            : 0.5 + (0.5 * (most - own) / (CloudedMost - own));
        return Math.Clamp(Math.Round(at, 4), 0, 1);
    }

    /// <summary>[S-24354] Cloud the glass: its tint's four values move together, so that light and dark, calm and busy pictures keep their order.</summary>
    public static void SetGlass(LookTokens tokens, double clouded)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var at = FillChoice.ClampOpacity(clouded);
        double Mixed(double own, double clear, double cloudy) => at <= 0.5 ? clear + ((own - clear) * at * 2) : own + ((cloudy - own) * ((at * 2) - 1));

        tokens.GlassTintLightMin = Mixed(OwnGlass.GlassTintLightMin, 0, CloudedLeast);
        tokens.GlassTintLightMax = Mixed(OwnGlass.GlassTintLightMax, OwnGlass.GlassTintLightMax * ClearMost, CloudedMost);
        tokens.GlassTintDarkMin = Mixed(OwnGlass.GlassTintDarkMin, 0, CloudedLeast);
        tokens.GlassTintDarkMax = Mixed(OwnGlass.GlassTintDarkMax, OwnGlass.GlassTintDarkMax * ClearMost, CloudedMost);
    }

    private static FillChoice Filled(DesignState design, ColourPair colours, double solid, bool dark)
        => colours.IsSet ? FillChoice.Of(colours, solid)
            : Math.Abs(solid - DesignLook.DefaultCardOpacity(dark, design.BlurBehind)) < Step / 2 ? FillChoice.Default()
            : FillChoice.Of(DesignLook.NeutralCards, solid);
}
