using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>[S-21006] The small parts the controls' cards share.</summary>
public static class CardParts
{
    /// <summary>The square button of a line, 22 with a 16 glyph: the lists' own (a level's mute).</summary>
    public static Button Square(string glyph, string name, Action run)
    {
        var button = ControlsBlock.IconButton(glyph, name, run);
        button.Width = button.Height = FamilyShape.SmallButton;
        return button;
    }
}
