using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;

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
    /// [S-20064] Whether <paramref name="widget"/> paints a card anywhere, so a card's fill, frost and border reach something:
    /// it stands on its own, or its items stand apart on theirs ([S-20054]), which wear the same.
    /// </summary>
    public static bool PaintsCard(FillChoice appWide, WidgetInstance widget)
        => Of(appWide, widget) == WidgetGround.Card || ItemsApart(appWide, widget);

    /// <summary>[S-20054] Whether <paramref name="widget"/> is a list whose items stand apart now, each on a card of its own.</summary>
    public static bool ItemsApart(FillChoice appWide, WidgetInstance widget)
        => widget.Config is IListLayout { ListKind: { } kind }
            && ItemLayout.Apart(kind, Of(appWide, widget))
            && ModuleCatalog.Of(widget.Kind).TransparentSizing is not null;

    /// <summary>
    /// [S-20066] Whether the look every card shares (its frost, border, material) reaches a widget of <paramref name="state"/>:
    /// always while the app-wide background is a card, else where some widget still paints one.
    /// </summary>
    public static bool PaintsCards(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var appWide = state.Design.Background;
        return appWide.Kind != FillKind.Transparent || state.Views.Any(v => v.Arrangement.Widgets.Any(w => PaintsCard(appWide, w)));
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

        return own is { Kind: FillKind.Transparent, Colours.IsSet: true } had
            ? FillChoice.Of(had.Colours, had.Opacity)
            : CardFill(appWide, own.Kind == FillKind.Transparent ? FillChoice.Default() : own);
    }

    /// <summary>
    /// [S-23470] The fill of a new widget shown on <paramref name="ground"/>: <paramref name="own"/> as it is where that stands so
    /// already, so the widget goes on following the app-wide look; else put there (<see cref="On"/>).
    /// </summary>
    public static FillChoice Shown(WidgetGround ground, FillChoice appWide, FillChoice own)
        => Of(appWide, own, null) == ground ? own.Clone() : On(ground, appWide, own);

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

    /// <summary>
    /// [S-23711] The fill of a widget's full screen: its card's own; a widget that stands on none has the card it would stand on,
    /// since a display cannot be left see-through.
    /// </summary>
    public static FillChoice FullScreen(FillChoice appWide, FillChoice own)
        => Of(appWide, own, null) == WidgetGround.Transparent ? On(WidgetGround.Card, appWide, own) : CardFill(appWide, own);
}
