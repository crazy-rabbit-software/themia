using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Widget.Character;

namespace Themia.Core.Model;

/// <summary>
/// [S-10201] Which character the widget shows: each a style of the one widget (the Style picker lists them, [S-6000]). The first
/// is the default; an unknown stored name is repaired to it ([S-6004]). A new character is a value here, its words in
/// <c>Localization/Locales/en.json</c> and its design in <see cref="CharacterDesigns"/> ([S-10206]).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<CharacterStyle>))]
public enum CharacterStyle
{
    /// <summary>A soft round rice-cake creature with a leaf on top.</summary>
    Mochi = 0,

    /// <summary>A small boxy robot with a screen for a face and a light on its antenna.</summary>
    Bolt = 1,
}

/// <summary>[S-10200] [S-10201] What one character widget remembers: the character it shows.</summary>
public sealed class CharacterConfig : WidgetConfig, IStyled
{
    public CharacterStyle Style { get; set; } = CharacterStyle.Mochi;

    private static readonly StyleOption[] Characters =
    [
        StyleOption.Of(CharacterStyle.Mochi, CharacterStr.Styles_Character_Mochi.Local(), 0xE76E),
        StyleOption.Of(CharacterStyle.Bolt, CharacterStr.Styles_Character_Bolt.Local(), 0xE99A),
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => Characters;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (CharacterStyle)value;
    }

    public override WidgetConfig Clone() => new CharacterConfig { Style = Style };
}
