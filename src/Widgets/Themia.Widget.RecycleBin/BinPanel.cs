using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.RecycleBin;

namespace Themia.App.Widgets;

/// <summary>[S-21694] The Recycle Bin's texts where <see cref="BinCard.Lay"/> puts them; it decides nothing of its own.</summary>
internal sealed partial class BinPanel : PlacedPanel
{
    private readonly Dictionary<BinPart, TextBlock> _texts = [];
    private readonly Dictionary<BinPart, (string Text, string Unit, TypeStep Step, BinSide Side, ColourRole Role)> _said = [];
    private readonly TextRuler _ruler = new();

    /// <summary>What the card says; null before it is first told.</summary>
    private BinWords? _words;

    private bool _bare;

    /// <summary>The whole card's height, its title bar included: what the forms are chosen by.</summary>
    private double _card;

    public void Show(BinWords words)
    {
        if (_words != words)
        {
            _words = words;
            Again();
        }
    }

    /// <summary>The card's height and whether it stands on no card.</summary>
    public void In(double card, bool bare)
    {
        if (_card != card || _bare != bare)
        {
            (_card, _bare) = (card, bare);
            Again();
        }
    }

    protected override void Lay(double width, double height)
    {
        if (_words is not { } words)
        {
            return;
        }

        foreach (var place in BinCard.Lay(width, Math.Max(height, _card), height, words, _ruler.Wide, _bare))
        {
            // The lists are the shared list item's ([S-21695]).
            if (place.Part is not (BinPart.Largest or BinPart.Last))
            {
                Put(Text(place, words), place.Box);
            }
        }
    }

    /// <summary>The part's text, written only where it says or looks other than it did: a write in every pass would measure without end.</summary>
    private TextBlock Text(BinPlace place, BinWords words)
    {
        if (!_texts.TryGetValue(place.Part, out var text))
        {
            _texts[place.Part] = text = Family.Text(place.Step);
            Family.Figures(text);
        }

        var said = (Words(place), place.Unit, place.Step, place.Side, Role(place, words));
        if (_said.TryGetValue(place.Part, out var before) && before == said)
        {
            return text;
        }

        _said[place.Part] = said;
        Family.Step(text, place.Step);
        text.TextAlignment = place.Side switch
        {
            BinSide.Middle => TextAlignment.Center,
            BinSide.Right => TextAlignment.Right,
            _ => TextAlignment.Left,
        };
        text.Foreground = Family.Brush(Role(place, words));
        text.Inlines.Clear();
        text.Inlines.Add(Family.Run(place.Step, Role(place, words), Words(place)));
        if (place.Unit.Length > 0)
        {
            text.Inlines.Add(Family.Run(BinCard.Unit(place.Step), ColourRole.TextSecondary, place.Unit));
        }

        return text;
    }

    private static string Words(BinPlace place) => place.Part switch
    {
        BinPart.Message => RecycleBinStr.RecycleBin_EmptySentence.Text(),
        BinPart.LargestHead => RecycleBinStr.RecycleBin_Largest.Text(),
        BinPart.LastHead => RecycleBinStr.RecycleBin_DeletedLast.Text(),
        _ => place.Text,
    };

    /// <summary>The size is the answer and leads; a word in its place, the count and the context follow it.</summary>
    private ColourRole Role(BinPlace place, BinWords words) => place.Part switch
    {
        BinPart.Figure => words.Quiet ? ColourRole.TextSecondary : ColourRole.TextPrimary,
        BinPart.Number => words.Least.Length > 0 ? ColourRole.TextPrimary : ColourRole.TextSecondary,

        // Over the size the name is its label; beside it, the line's first word.
        BinPart.Name => place.Step == FamilyType.Caption && _card >= CardForms.Head ? ColourRole.TextSecondary : ColourRole.TextPrimary,
        BinPart.Message => ColourRole.TextTertiary,
        _ => ColourRole.TextSecondary,
    };
}
