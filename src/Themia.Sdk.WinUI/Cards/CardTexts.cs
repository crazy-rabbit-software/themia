using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>[S-21008] A card's texts drawn from its plan (<see cref="LevelText"/>), each block used again for the text that stands at its place in the list.</summary>
public sealed class CardTexts
{
    private readonly List<TextBlock> _drawn = [];

    /// <summary>Write <paramref name="texts"/> and stand each in its box (<paramref name="put"/>: the panel's own).</summary>
    public void Draw(IReadOnlyList<LevelText> texts, Action<UIElement, GraphBox> put)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(put);
        for (var i = 0; i < texts.Count; i++)
        {
            while (_drawn.Count <= i)
            {
                var made = Family.Text(FamilyType.Body);
                Family.Figures(made);
                _drawn.Add(made);
            }

            var (text, block) = (texts[i], _drawn[i]);
            Family.Step(block, text.Step);
            block.TextAlignment = text.Across switch
            {
                TextSide.Centre => TextAlignment.Center,
                TextSide.End => TextAlignment.Right,
                _ => TextAlignment.Left,
            };
            block.TextWrapping = text.Wraps ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
            block.Inlines.Clear();
            foreach (var piece in text.Says.Pieces)
            {
                block.Inlines.Add(Family.Run(piece.Quiet ? FamilyType.Regular(text.Step) : text.Step, piece.Ink(text.Role), piece.Text));
            }

            put(block, text.Box);
        }
    }
}
