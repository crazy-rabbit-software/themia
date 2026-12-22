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
    private readonly LookTokens _tokens;

    public AppearanceReach(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _design = state.Design;
        _tokens = _design.Tokens ?? new LookTokens();
        var appWide = _design.Background;
        var widgets = state.Views.SelectMany(v => v.FirstLayout.Widgets).ToList();

        Cards = WidgetGrounds.PaintsCards(state);
        Glass = _design.Material == CardMaterial.LiquidGlass;

        // The same for either theme: neither a default card's opacity nor its kind hangs on it past "painted, translucent".
        var painted = new List<(CardFill Fill, bool Image)>();
        if (appWide.Kind != FillKind.Transparent)
        {
            painted.Add((DesignLook.Card(appWide, dark: true, frosted: true), false));
        }

        foreach (var widget in widgets.Where(w => WidgetGrounds.PaintsCard(appWide, w)))
        {
            var own = WidgetGrounds.Of(appWide, widget) == WidgetGround.Card;
            var image = own && !string.IsNullOrEmpty(widget.BackgroundImage);
            var fill = own ? WidgetGrounds.CardFill(appWide, widget.Background) : WidgetGrounds.On(WidgetGround.Card, appWide, widget.Background);
            painted.Add((BackgroundImage.Over(DesignLook.Card(FillChoice.Effective(appWide, fill), dark: true, frosted: true), image), image));
        }

        Painted = painted.Exists(p => p.Fill.Painted);
        ThemeCard = painted.Exists(p => p.Fill is { Kind: FillKind.Default, Painted: true });
        Frosts = painted.Exists(p => DesignLook.Frosts(p.Fill, blurOn: true, picture: true, p.Image));

        List<FillChoice> items = [ItemLook.Effective(_design, null), .. widgets.Where(ItemKinds.Draws).Select(w => ItemLook.Effective(_design, w))];
        ThemeItems = items.Exists(f => f.Kind == FillKind.Default);
        LitItems = items.Exists(f => f.Kind != FillKind.Colour);
        Rows = appWide.Kind != FillKind.Transparent || widgets.Exists(w => RowDividers.Lists(w.Config, WidgetGrounds.ItemsApart(appWide, w)));
    }

    /// <summary>[S-20496] Some list draws rows that touch: the next one added does on a card, or one already does (<see cref="RowDividers"/>).</summary>
    public bool Rows { get; }

    /// <summary>[S-20066] Some widget paints a card, or the next one will.</summary>
    public bool Cards { get; }

    /// <summary>The cards are Liquid glass.</summary>
    public bool Glass { get; }

    /// <summary>Some card paints a fill at all: the grain lies on it.</summary>
    public bool Painted { get; }

    /// <summary>Some card is the theme's own, which takes the accent and the glass's tint; a colour of the user's stays theirs.</summary>
    public bool ThemeCard { get; }

    /// <summary>Some card can be seen through, so the blurred wallpaper shows under it.</summary>
    public bool Frosts { get; }

    /// <summary>Some widget's items are on the theme's fill, the only ones a vibrant fill at rest reaches.</summary>
    public bool ThemeItems { get; }

    /// <summary>Some widget's items light up by the theme's fills: those on a colour of the user's shade that colour instead.</summary>
    public bool LitItems { get; }

    // ---- why a line reaches nothing (null: it does) ----

    /// <summary>What every card wears.</summary>
    public string? OfCards => Cards ? null : Str.Shell_Ground_NoCards.Text();

    /// <summary>[S-2110] The blur: a card to see it through, or the glass, whose lift stands on it.</summary>
    public string? Blur => OfCards ?? (Frosts || Glass ? null : Str.SettingsPages_Look_WhyOpacity.Text());

    /// <summary>[S-2131] The frost itself.</summary>
    public string? Frost => OfCards ?? (Frosts ? null : Str.SettingsPages_Look_WhyOpacity.Text());

    /// <summary>[S-2133] The accent in the card.</summary>
    public string? ThemeFill => OfCards ?? (ThemeCard ? null : NeedsThemeColour(Str.Settings_Style_BgLabel));

    /// <summary>[S-2140] The grain.</summary>
    public string? Grain => OfCards ?? (Painted ? null : IsZero(Str.Shell_Fill_Opacity));

    /// <summary>[S-2132] The glass's tint in one theme; <paramref name="clearest"/> is only reached over a blurred wallpaper.</summary>
    public string? Tint(bool dark, bool clearest)
        => ThemeFill
            ?? (_design.Theme == (dark ? AppTheme.Light : AppTheme.Dark) ? (dark ? Str.SettingsPages_Look_WhyDark : Str.SettingsPages_Look_WhyLight).Text() : null)
            ?? (clearest ? NeedsBlur : null);

    /// <summary>[S-2123] The glass's lift, drawn while the wallpaper is blurred; <paramref name="shape"/> its reach and drop, nothing at no darkness.</summary>
    public string? Lift(bool shape)
        => OfCards ?? NeedsBlur ?? (shape && _tokens.ShadowStrength <= 0 ? IsZero(Str.SettingsPages_Look_ShadowStrength) : null);

    /// <summary>[S-2132] The rim's light.</summary>
    public string? Rim => OfCards ?? (_tokens.RimWidth <= 0 ? IsZero(Str.SettingsPages_Look_RimWidth) : null);

    /// <summary>[S-824] The border's colour and opacity.</summary>
    public string? BorderInk => OfCards ?? (_design.BorderWidthPx <= 0 ? IsZero(Str.Settings_Style_BorderWidth_Label) : null);

    /// <summary>[S-2134] Each text level's opacity.</summary>
    public string? TextLevels => _tokens.Vibrancy <= 0 ? IsZero(Str.SettingsPages_Look_Vibrancy) : null;

    /// <summary>[S-2138] A vibrant item's fill at rest.</summary>
    public string? ItemFill => ThemeItems ? null : NeedsThemeColour(Str.Shell_Items_Background);

    /// <summary>[S-2138] A vibrant item's fill under the pointer or selected.</summary>
    public string? ItemLit => LitItems ? null : NeedsThemeColour(Str.Shell_Items_Background);

    /// <summary>[S-2139] The rows' dividers.</summary>
    public string? RowLines => Rows ? null : Str.SettingsPages_Look_WhyRows.Text();

    private string? NeedsBlur => _design.BlurBehind ? null : Str.SettingsPages_Look_WhyBlurOff.Text();

    /// <summary>A line whose setting another decides: greyed, saying <paramref name="why"/>; as it is for null ([S-20064]).</summary>
    public static SettingsLine Greyed(SettingsLine line, string? why) => why is null ? line : line with { Disabled = true, Why = why };

    private static string NeedsThemeColour(Str setting) => Str.SettingsPages_Look_WhyThemeColour.Format(("setting", setting.Text()));

    private static string IsZero(Str setting) => Str.SettingsPages_Look_WhyZero.Format(("setting", setting.Text()));
}
