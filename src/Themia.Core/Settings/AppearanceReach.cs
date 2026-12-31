using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;

namespace Themia.Core.Settings;

/// <summary>
/// [S-20350] What of the app-wide look anything reads now, worked out once a page from the rules the cards draw by
/// (<see cref="DesignLook"/>, <see cref="LiquidGlass"/>, <see cref="ItemLook"/>), and the words a greyed line says it in. The
/// app-wide fill always counts (the next widget added wears it), and so does every widget with a fill of its own. Pure.
/// </summary>
internal sealed class AppearanceReach
{
    private readonly DesignState _design;

    public AppearanceReach(AppState state, bool dark)
    {
        ArgumentNullException.ThrowIfNull(state);
        _design = state.Design;
        var appWide = _design.Background;
        var widgets = state.Views.SelectMany(v => v.Arrangement.Widgets).ToList();

        Cards = WidgetGrounds.PaintsCards(state);
        Glass = _design.Material == CardMaterial.LiquidGlass;

        // [S-24843] In the mode in sight: the default card is solid in light and translucent in dark.
        var painted = new List<(CardFill Fill, bool Image)>();
        if (appWide.Kind != FillKind.Transparent)
        {
            painted.Add((DesignLook.Card(appWide, dark, frosted: true), false));
        }

        foreach (var widget in widgets.Where(w => WidgetGrounds.PaintsCard(appWide, w)))
        {
            var own = WidgetGrounds.Of(appWide, widget) == WidgetGround.Card;
            var image = own && !string.IsNullOrEmpty(widget.BackgroundImage);
            var fill = own ? WidgetGrounds.CardFill(appWide, widget.Background) : WidgetGrounds.On(WidgetGround.Card, appWide, widget.Background);
            painted.Add((BackgroundImage.Over(DesignLook.Card(FillChoice.Effective(appWide, fill), dark, frosted: true), widget.Background, image), image));
        }

        ThemeCard = painted.Exists(p => p.Fill is { Kind: FillKind.Default, Painted: true });
        Frosts = painted.Exists(p => DesignLook.Frosts(p.Fill, blurOn: true, picture: true, p.Image, Glass));

        Rows = appWide.Kind != FillKind.Transparent || widgets.Exists(w => RowDividers.Lists(w.Config, WidgetGrounds.ItemsApart(appWide, w)));
    }

    /// <summary>[S-20496] Some list draws rows that touch: the next one added does on a card, or one already does (<see cref="RowDividers"/>).</summary>
    public bool Rows { get; }

    /// <summary>[S-20066] Some widget paints a card, or the next one will.</summary>
    public bool Cards { get; }

    /// <summary>The cards are Liquid glass.</summary>
    public bool Glass { get; }

    /// <summary>Some card is the theme's own, which takes the accent and the glass's tint; a colour of the user's stays theirs.</summary>
    public bool ThemeCard { get; }

    /// <summary>Some card can be seen through, so the blurred wallpaper shows under it.</summary>
    public bool Frosts { get; }

    // ---- why a line reaches nothing (null: it does) ----

    /// <summary>What every card wears.</summary>
    public string? OfCards => Cards ? null : Str.Shell_Ground_NoCards.Text();

    /// <summary>[S-2110] The blur: a card to see it through, or the glass, whose lift stands on it.</summary>
    public string? Blur => OfCards ?? (Frosts || (Glass && _design.Tokens is not { ShadowStrength: <= 0 }) ? null : Str.SettingsPages_Look_WhyOpacity.Text());

    /// <summary>[S-2133] The accent in the card.</summary>
    public string? ThemeFill => OfCards ?? (ThemeCard ? null : NeedsThemeColour(Str.SettingsPages_Appearance_CardColour));

    /// <summary>[S-824] The border's colour and opacity.</summary>
    public string? BorderInk => OfCards ?? (_design.BorderWidthPx <= 0 ? IsZero(Str.Settings_Style_BorderWidth_Label) : null);

    /// <summary>[S-2139] The rows' dividers.</summary>
    public string? RowLines => Rows ? null : Str.SettingsPages_Look_WhyRows.Text();

    /// <summary>A line whose setting another decides: greyed, saying <paramref name="why"/>; as it is for null ([S-20064]).</summary>
    public static SettingsLine Greyed(SettingsLine line, string? why) => why is null ? line : line with { Disabled = true, Why = why };

    private static string NeedsThemeColour(Str setting) => Str.SettingsPages_Look_WhyThemeColour.Format(("setting", setting.Text()));

    private static string IsZero(Str setting) => Str.SettingsPages_Look_WhyZero.Format(("setting", setting.Text()));
}
