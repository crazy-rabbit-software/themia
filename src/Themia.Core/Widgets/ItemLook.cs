using Themia.Core.Model;
using Themia.Sdk.Items;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-20214] [S-20215] What a fence's items are drawn in beside the desktop icon's own look: the colour of their boxes
/// (<paramref name="Fill"/>, <c>#RRGGBB</c>, at <paramref name="Opacity"/>; empty: none) and of their names
/// (<paramref name="Text"/>; empty: the desktop's). <paramref name="Covers"/>: the fill hides most of what is under it, so it is
/// the ground the highlight is seen on.
/// </summary>
/// <param name="Radius">[S-20219] The corners of the card each item stands on, on a Transparent fence: its fill and its highlight take them. Null on the fence's card: the desktop icon's own.</param>
/// <param name="Tint">[S-25016] The tone its icons are drawn in, the fence's own or the app's; null for none.</param>
public readonly record struct FenceItemInk(string Fill, double Opacity, string Text, double? Radius = null, IconTint? Tint = null)
{
    public bool Covers => Fill.Length > 0 && Opacity >= SelectionLook.CoversFrom;
}

/// <summary>
/// [S-6513] What one item fill is drawn in: a colour of the user's own (<see cref="Colour"/>), or a
/// Fluent theme brush by key; either way at <see cref="Opacity"/>, which a theme brush multiplies
/// with its own.
/// </summary>
public readonly record struct ItemInk(RgbColor? Colour, string? ThemeKey, double Opacity);

/// <summary>
/// [S-6510]..[S-6514] The item layer's rules: which layer a widget's items take, and what each item
/// fill is in every state. The App half (<c>Widgets/ItemPalette</c>) only turns these answers into
/// brushes, one set per card.
/// </summary>
public static class ItemLook
{
    /// <summary>How far a state moves a colour of the user's own toward the theme's contrast (white in dark, black in light).</summary>
    public const double HoverShift = 0.08;

    public const double PressedShift = 0.04;

    public const double SelectedShift = 0.14;

    public const double SelectedHoverShift = 0.20;

    /// <summary>A track stands off the item it is drawn on, or a bar inside a filled row would vanish.</summary>
    public const double TrackShift = 0.20;

    /// <summary>A disabled item is the rest fill at half its opacity.</summary>
    public const double DisabledFade = 0.5;

    /// <summary>
    /// [S-6512] The item background a widget's items are drawn with: the widget's own unless it is
    /// Default, else the app-wide one ([S-6562]). Null widget: the app-wide one. [S-20214] A fence's items are desktop icons:
    /// its Default is theirs, no fill, never the app-wide one. <paramref name="previewed"/>: a background shown before it is kept
    /// ([S-3731]), in place of the widget's own.
    /// </summary>
    public static FillChoice Effective(DesignState design, WidgetInstance? widget, FillChoice? previewed = null)
    {
        ArgumentNullException.ThrowIfNull(design);
        var own = previewed ?? widget?.ItemBackground;
        return widget?.Config is IHoldsDesktopItems
            ? own is { Kind: FillKind.Colour } ? own : FillChoice.Transparent()
            : FillChoice.Effective(design.ItemBackground ?? new FillChoice(), own);
    }

    /// <summary>
    /// [S-6514] The Fluent fill each role takes in each state — the fills the widgets used before the
    /// layer existed, so the default layer looks exactly as they did.
    /// </summary>
    public static string ThemeKey(ItemRole role, ItemState state) => role switch
    {
        ItemRole.Row => state switch
        {
            ItemState.Hover or ItemState.Selected => "SubtleFillColorSecondaryBrush",
            ItemState.Pressed or ItemState.SelectedHover => "SubtleFillColorTertiaryBrush",
            ItemState.Disabled => "SubtleFillColorDisabledBrush",
            _ => "SubtleFillColorTransparentBrush",
        },
        ItemRole.Tile => state switch
        {
            ItemState.Hover or ItemState.Selected => "ControlFillColorSecondaryBrush",
            ItemState.Pressed or ItemState.SelectedHover => "ControlFillColorTertiaryBrush",
            ItemState.Disabled => "ControlFillColorDisabledBrush",
            _ => "ControlFillColorDefaultBrush",
        },
        ItemRole.Chip => state switch
        {
            ItemState.Hover or ItemState.Pressed or ItemState.Selected or ItemState.SelectedHover => "SubtleFillColorTertiaryBrush",
            ItemState.Disabled => "SubtleFillColorDisabledBrush",
            _ => "SubtleFillColorSecondaryBrush",
        },
        _ => state == ItemState.Disabled ? "ControlStrongFillColorDisabledBrush" : "ControlStrongFillColorDefaultBrush",
    };

    /// <summary>
    /// [S-6513] [S-6564] The fill of <paramref name="role"/> in <paramref name="state"/> for an item
    /// background, in the effective theme. Default keeps the item's Fluent fill
    /// (<see cref="ThemeKey"/>) as it is. Transparent draws no item at rest, disabled or as a track;
    /// a lit item (under the pointer, pressed, selected) still takes the Row's subtle Fluent fill,
    /// so a list keeps answering the pointer and showing its selection. A colour: every role rests
    /// on it at its opacity, and a state moves it toward the theme's contrast by a fixed step
    /// (<see cref="HoverShift"/> and its siblings) — so hover, press and selection are derived from
    /// the item colour, never from the card's. A track stands <see cref="TrackShift"/> off it.
    /// Disabled is the rest fill at <see cref="DisabledFade"/> of the opacity. [S-24885] The colour is drawn as picked,
    /// and what stands on it is the theme's that reads there (<see cref="On"/>); items with a text colour of their own (<paramref name="ownText"/>)
    /// are never moved, their text is ([S-24343]). A state that would lift a fill past where text reads takes it
    /// the other way.
    /// </summary>
    /// <remarks>
    /// [S-2138] With the design's items on vibrant surfaces (<see cref="InnerSurface.Vibrant"/>), what was Windows'
    /// fill is the theme's ink at <see cref="LookRules.Inner"/>'s opacity instead: a Default layer's every item, and a
    /// transparent layer's lit rows. A colour of the user's own stays theirs.
    /// </remarks>
    /// <param name="card">[S-24885] The card the items lie on; none: Themia's own of the mode. A theme key of the answer is <see cref="On"/>'s theme's.</param>
    public static ItemInk Ink(ItemRole role, ItemState state, FillChoice fill, bool dark, LookTokens? tokens = null, bool ownText = false, CardFill? card = null)
    {
        ArgumentNullException.ThrowIfNull(fill);
        var ground = On(fill, dark, card);
        var vibrant = tokens is { InnerSurface: InnerSurface.Vibrant };

        if (fill.Kind == FillKind.Transparent)
        {
            var lit = role != ItemRole.Track
                && state is ItemState.Hover or ItemState.Pressed or ItemState.Selected or ItemState.SelectedHover;
            if (lit && vibrant)
            {
                return new ItemInk(LookRules.Ink(ground.Dark), null, LookRules.Inner(ItemRole.Row, state, tokens!));
            }

            return lit ? new ItemInk(null, ThemeKey(ItemRole.Row, state), 1) : new ItemInk(null, ThemeKey(role, state), 0);
        }

        if (fill.Kind != FillKind.Colour || !HexColor.TryParse(fill.Colours.Ground(dark), out var r, out var g, out var b))
        {
            return vibrant
                ? new ItemInk(LookRules.Ink(ground.Dark), null, LookRules.Inner(role, state, tokens!))
                : new ItemInk(null, ThemeKey(role, state), 1);
        }

        var opacity = FillChoice.ClampOpacity(fill.Opacity) * (state == ItemState.Disabled ? DisabledFade : 1);

        var shift = role == ItemRole.Track ? TrackShift : state switch
        {
            ItemState.Hover => HoverShift,
            ItemState.Pressed => PressedShift,
            ItemState.Selected => SelectedShift,
            ItemState.SelectedHover => SelectedHoverShift,
            _ => 0,
        };

        var own = new RgbColor(r, g, b);
        var alpha = FillChoice.Alpha(fill.Opacity);
        var colour = ownText ? own : ReadableColour.Ground(own, alpha, ground.Under, card?.Dark ?? dark).Fill;
        var shown = shift > 0 ? DesignLook.Over(FillChoice.Alpha(shift), LookRules.Ink(ground.Dark), colour) : colour;
        if (shift > 0 && role != ItemRole.Track && !ownText && ReadableColour.OfText(DesignLook.Over(alpha, shown, ground.Under), ground.Dark) < ReadableColour.Text)
        {
            shown = DesignLook.Over(FillChoice.Alpha(shift), LookRules.Ink(!ground.Dark), colour);
        }

        return new ItemInk(shown, null, opacity);
    }

    /// <summary>
    /// [S-24885] What stands on the items: whether it is the dark theme's, and the ground their fill lies over. A colour of their own asks for the ink
    /// that reads on it over the card; items without one are on the card and take its.
    /// </summary>
    public static (bool Dark, RgbColor Under) On(FillChoice fill, bool dark, CardFill? card = null)
    {
        ArgumentNullException.ThrowIfNull(fill);
        var under = DesignLook.Ground(card, dark);
        var on = card?.Dark ?? dark;
        return fill.Kind == FillKind.Colour && HexColor.TryParse(fill.Colours.Ground(dark), out var r, out var g, out var b)
            ? (ReadableColour.Ground(new RgbColor(r, g, b), FillChoice.Alpha(fill.Opacity), under, on).Dark, under)
            : (on, under);
    }

    /// <summary>
    /// [S-6541] The colour the text on a widget's items is drawn in: the widget's own when it has one,
    /// else the app-wide one, else empty (the theme's text colours). Apart from the item background:
    /// a widget with a background of its own and no text colour of its own takes the app-wide text
    /// colour. Null widget: the app-wide one. Always a normalised <c>#RRGGBB</c> or empty. [S-24343] The mode's, moved until it
    /// reads on the items' ground (<see cref="Ground"/>). [S-20215] A fence's Default is the
    /// desktop icon's name, never the app-wide colour; on an item background of its own that covers its ground, black or white,
    /// whichever reads on it.
    /// </summary>
    public static string TextColour(DesignState design, WidgetInstance? widget, bool dark, FillChoice? previewed = null)
    {
        ArgumentNullException.ThrowIfNull(design);
        var own = HexColor.Normalise(widget?.ItemTextColours.In(dark));
        if (own.Length == 0 && widget?.Config is IHoldsDesktopItems)
        {
            return ReadsOn(Effective(design, widget, previewed), dark);
        }

        var text = own.Length > 0 ? own : HexColor.Normalise(design.ItemTextColours.In(dark));
        if (!HexColor.TryParse(text, out var r, out var g, out var b) || Ground(design, widget, dark, previewed) is not { } ground)
        {
            return text;
        }

        var shown = ReadableColour.On(new RgbColor(r, g, b), ground);
        return HexColor.From(shown.R, shown.G, shown.B);
    }

    /// <summary>[S-24343] What lies under an item's text as far as the design says: its fill of a colour over the card's; null where neither paints (the wallpaper does).</summary>
    private static RgbColor? Ground(DesignState design, WidgetInstance? widget, bool dark, FillChoice? previewed)
    {
        var card = DesignLook.Card(FillChoice.Effective(design.Background, widget?.Background), dark, frosted: false).Colour;
        var fill = Effective(design, widget, previewed);
        return fill.Kind == FillKind.Colour && HexColor.TryParse(fill.Colours.Ground(dark), out var r, out var g, out var b)
            ? card is { } under
                ? DesignLook.Over(FillChoice.Alpha(fill.Opacity), new RgbColor(r, g, b), under)
                : FillChoice.ClampOpacity(fill.Opacity) >= SelectionLook.CoversFrom ? new RgbColor(r, g, b) : null
            : card;
    }

    /// <summary>[S-20215] Black or white, whichever reads on <paramref name="fill"/> where it covers its ground; empty where it does not.</summary>
    private static string ReadsOn(FillChoice fill, bool dark)
        => fill.Kind == FillKind.Colour && FillChoice.ClampOpacity(fill.Opacity) >= SelectionLook.CoversFrom && HexColor.TryParse(fill.Colours.Ground(dark), out var r, out var g, out var b)
            ? SelectionLook.LightGround(new RgbColor(r, g, b)) ? "#FFFFFF" : "#000000"
            : string.Empty;

    /// <summary>
    /// [S-20214] [S-20215] What the icons <paramref name="fence"/> holds are drawn in, by the same two rules its card's item
    /// palette is: the fill at rest (their hover and selection are the desktop icon's wash over it) and the name.
    /// </summary>
    public static FenceItemInk OnFence(DesignState design, WidgetInstance fence, bool dark, FillChoice? previewed = null)
    {
        var fill = Effective(design, fence, previewed);
        var colour = fill.Kind == FillKind.Colour ? HexColor.Normalise(fill.Colours.Ground(dark)) : string.Empty;
        var apart = fence.Config is IHoldsDesktopItems held && ItemLayout.Apart(held.Style, WidgetGrounds.Of(design.Background, fence));
        return new(colour, colour.Length > 0 ? FillChoice.ClampOpacity(fill.Opacity) : 0, TextColour(design, fence, dark, previewed), apart ? DesignLook.CornerRadius(design.CornerRadiusPx) : null,
            IconTint.Of(design.IconTint, fence.IconTint, dark));
    }

    /// <summary>[S-6542] The Fluent text colour each tier is without an item text colour.</summary>
    public static string TextThemeKey(ItemTextTier tier) => tier switch
    {
        ItemTextTier.Secondary => "TextFillColorSecondaryBrush",
        ItemTextTier.Tertiary => "TextFillColorTertiaryBrush",
        ItemTextTier.Disabled => "TextFillColorDisabledBrush",
        _ => "TextFillColorPrimaryBrush",
    };

    /// <summary>
    /// [S-6542] How opaque a tier is next to the primary text, in the theme: Fluent's own text alphas
    /// (WinUI <c>TextFillColor*</c>: dark #FF, #C5, #87, #5D white; light #E4, #9E, #72, #5C black)
    /// divided by its primary's, so a colour of the user's keeps the hierarchy Fluent draws.
    /// </summary>
    public static double TextOpacity(ItemTextTier tier, bool dark)
    {
        var (primary, alpha) = dark
            ? (0xFF, tier switch { ItemTextTier.Secondary => 0xC5, ItemTextTier.Tertiary => 0x87, ItemTextTier.Disabled => 0x5D, _ => 0xFF })
            : (0xE4, tier switch { ItemTextTier.Secondary => 0x9E, ItemTextTier.Tertiary => 0x72, ItemTextTier.Disabled => 0x5C, _ => 0xE4 });
        return alpha / (double)primary;
    }

    /// <summary>
    /// [S-6542] What text of <paramref name="tier"/> on an item is drawn in: without a colour
    /// (<paramref name="textColour"/> empty or not a colour) the theme's text colour for the tier,
    /// as it is; with one, that colour, the primary at full strength and the others at
    /// <see cref="TextOpacity"/>. Never faded by the item layer's opacity: that is the fill's.
    /// </summary>
    public static ItemInk TextInk(ItemTextTier tier, string? textColour, bool dark)
        => HexColor.TryParse(textColour, out var r, out var g, out var b)
            ? new ItemInk(new RgbColor(r, g, b), null, TextOpacity(tier, dark))
            : new ItemInk(null, TextThemeKey(tier), 1);
}
