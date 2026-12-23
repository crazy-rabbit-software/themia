using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-16706] A quick setting's Switch style as one item of the thin row base (WR-22, WR-25): its glyph the lead (the accent while
/// on, as the bases light an item that is on), its name the title, no state line ([S-17151]: the switch says on or off, the
/// tooltip in words), its switch the one control at the end (the alarm's, <see cref="ItemControls"/>). The Tile and Round styles
/// are the button ([S-18657]: the Tile block, <see cref="TileRules"/>). Pure.
/// </summary>
public static class QuickToggleFace
{
    /// <summary>[S-16706] The parts its item draws: the lead, the title and the switch.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: false, End: false, Bar: false, Note: false, Controls: 1);

    /// <summary>
    /// [S-16706] [S-12806] Its card: the Tile and Round looks the Tile block's free box; the Switch style the thin row's sizing
    /// (WR-19: every target one size, planned on the widest name of the language), its name giving way down to the glyph and the
    /// switch ([S-17150], [S-18656]).
    /// </summary>
    public static WidgetSizing Sizing(QuickToggleConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Look is { } look)
        {
            return TileRules.Sizing(look, stateLine: false);
        }

        var names = ItemLayout.WidestLine([.. QuickToggleRules.All.Select(t => QuickToggleRules.Name(locale, t))]);
        return ItemBases.Face(ItemBase.Thin, Shape, names, BaseStyles.Beside(ItemControls.Place(ItemBase.Thin, 1), 1, aSwitch: true));
    }

    /// <summary>
    /// [S-16706] The toggle's one item in <paramref name="look"/>: the glyph (struck through while muted, [S-3902]) in the accent
    /// while on, disabled where it cannot be switched, secondary else; the name, muted where it cannot be switched; the switch, on
    /// as the toggle is and acting only while it can be switched, running <paramref name="press"/>.
    /// </summary>
    public static Item Item(Locale locale, QuickToggle toggle, ToggleReading reading, ToggleLook look, bool refused, Action press)
    {
        ArgumentNullException.ThrowIfNull(press);
        var tooltip = QuickToggleRules.Tooltip(locale, toggle, reading, look, refused);
        var lead = look switch
        {
            ToggleLook.On => ColourRole.Accent,
            ToggleLook.Unavailable => ColourRole.TextDisabled,
            _ => ColourRole.TextSecondary,
        };
        var live = look is ToggleLook.On or ToggleLook.Off;
        return new Item(
            QuickToggleRules.Key(toggle),
            QuickToggleRules.Name(locale, toggle),
            new ItemLead(QuickToggleRules.Glyph(toggle, on: look != ToggleLook.Off), lead),
            string.Empty,
            Tooltip: tooltip,
            Muted: !live)
        {
            Controls = [new ItemControl(QuickToggleRules.Glyph(toggle), tooltip, press, Enabled: live, On: look == ToggleLook.On)],
        };
    }
}

/// <summary>
/// [S-17403] A power button's Thin row style as one item of the thin row base (WR-22, WR-25): its action's glyph the lead, its
/// name the title, the why line ([S-1913]..[S-1915]: what the next click does while armed, why it failed, why it cannot; empty at
/// rest) after it, in the critical role while armed or failed; no control, the whole row is the button. The Tile and Round styles
/// are the button ([S-18657]). Pure.
/// </summary>
public static class PowerButtonFace
{
    /// <summary>[S-17403] The parts its item draws: the lead, the title and the why line; no end, no bar, no control.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: true, End: false, Bar: false, Note: false);

    /// <summary>
    /// [S-17403] Its card: the Tile and Round looks the Tile block's free box; the Thin row the thin row's sizing (WR-19: every
    /// action one size, planned on the widest name of the language), its words giving way down to the glyph ([S-18656]).
    /// </summary>
    public static WidgetSizing Sizing(PowerButtonConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Look is { } look)
        {
            return TileRules.Sizing(look, stateLine: false);
        }

        return ItemBases.Face(ItemBase.Thin, Shape, ItemLayout.WidestLine([.. PowerActionRules.All.Select(a => PowerActionRules.Label(locale, a))]), 0);
    }

    /// <summary>
    /// [S-17403] The button's one item: <paramref name="glyph"/> secondary at rest, critical while armed or failed, disabled where
    /// the machine cannot ([S-1914]); the action's name, muted where it cannot; <paramref name="why"/> after it.
    /// </summary>
    public static Item Item(Locale locale, PowerAction action, string glyph, bool available, bool armed, bool failed, string why, string tooltip)
    {
        var grave = available && (armed || failed);
        var role = !available ? ColourRole.TextDisabled : grave ? ColourRole.Critical : ColourRole.TextSecondary;
        return new Item(
            WidgetStyles.WireName(action),
            PowerActionRules.Label(locale, action),
            new ItemLead(glyph, role),
            why,
            Tooltip: tooltip,
            Muted: !available,
            SubtitleRole: grave ? ColourRole.Critical : ColourRole.TextSecondary);
    }
}
