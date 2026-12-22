using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-20050]..[S-20052] The one reading of a widget's <see cref="WidgetGround"/> from its fill, and the one write of it
/// (WR-126). Transparent is <see cref="FillKind.Transparent"/>; Card is a fill that paints: the user's own colour where the
/// widget had one, else the app-wide card, else (an app-wide look that is Transparent) Themia's own. Pure.
/// </summary>
public static class WidgetGrounds
{
    /// <summary>
    /// [S-20060] The app-wide fill in force, which a widget's sizing reads (<see cref="Geometry.SizeFit.Of(WidgetInstance)"/>):
    /// put in force (<see cref="Apply"/>) before any sizing is read, as the desktop's icon size is.
    /// </summary>
    public static FillChoice AppWide => _appWide;

    private static volatile FillChoice _appWide = new();

    /// <summary>[S-20060] Put <paramref name="appWide"/> in force; the sizings read after it follow it.</summary>
    public static void Apply(FillChoice appWide)
    {
        ArgumentNullException.ThrowIfNull(appWide);
        _appWide = appWide.Clone();
    }

    /// <summary>
    /// [S-20050] What a widget with the fill <paramref name="own"/> stands on under the app-wide fill <paramref name="appWide"/>:
    /// Transparent where it says so itself, whatever picture it keeps; else its card where it has a picture
    /// (<paramref name="image"/>) or a fill that is not Transparent.
    /// </summary>
    public static WidgetGround Of(FillChoice appWide, FillChoice own, string? image)
    {
        ArgumentNullException.ThrowIfNull(own);
        return own.Kind == FillKind.Transparent
            || (string.IsNullOrEmpty(image) && FillChoice.Effective(appWide, own).Kind == FillKind.Transparent)
            ? WidgetGround.Transparent
            : WidgetGround.Card;
    }

    /// <summary>[S-20050] What <paramref name="widget"/> stands on.</summary>
    public static WidgetGround Of(FillChoice appWide, WidgetInstance widget)
    {
        ArgumentNullException.ThrowIfNull(widget);
        return Of(appWide, widget.Background, widget.BackgroundImage);
    }

    /// <summary>
    /// [S-20051] The fill that puts a widget filled with <paramref name="own"/> on <paramref name="ground"/>. Transparent keeps
    /// the colour and opacity the widget had, so Card finds them again; Card without one is the app-wide card.
    /// </summary>
    public static FillChoice On(WidgetGround ground, FillChoice appWide, FillChoice own)
    {
        ArgumentNullException.ThrowIfNull(own);
        if (ground == WidgetGround.Transparent)
        {
            // A colour the fill only remembers from before it was Default is not one the widget had: Card gives Default back.
            var kept = own.Kind == FillKind.Colour ? own.Clone() : new FillChoice();
            kept.Kind = FillKind.Transparent;
            return kept;
        }

        return own is { Kind: FillKind.Transparent, Colour.Length: > 0 } had
            ? FillChoice.Of(had.Colour, had.Opacity)
            : CardFill(appWide, own.Kind == FillKind.Transparent ? FillChoice.Default() : own);
    }

    /// <summary>
    /// [S-20052] A fill picked for a widget's card: Default is the app-wide card, and Themia's own
    /// (<see cref="FillKind.Card"/>) where the app-wide look is Transparent, so picking it never takes the card away.
    /// </summary>
    public static FillChoice CardFill(FillChoice appWide, FillChoice picked)
    {
        ArgumentNullException.ThrowIfNull(appWide);
        ArgumentNullException.ThrowIfNull(picked);
        return picked.Kind == FillKind.Default && appWide.Kind == FillKind.Transparent
            ? new FillChoice { Kind = FillKind.Card }
            : picked.Clone();
    }
}
