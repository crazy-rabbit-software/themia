using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Notes;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.Notes;

/// <summary>[S-21721] A small card of a note: the texts <see cref="NoteForms"/> lays, and the warning of one that was not saved.</summary>
internal sealed partial class NoteSmallView : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly List<TextBlock> _texts = [];
    private readonly FontIcon _warning = ToolLine.Problem(string.Empty);

    private NoteForm _form = NoteForm.Tile;
    private NoteSaid _said = new(string.Empty, 0, string.Empty, []);
    private bool _bare;

    public void Show(NoteForm form, NoteSaid said, bool bare, string warning)
    {
        (_form, _said, _bare) = (form, said, bare);
        ToolTipService.SetToolTip(_warning, warning);
        Again();
    }

    protected override void Lay(double width, double height)
    {
        var plan = NoteForms.Lay(_form, _said, width, height, _bare, _ruler.Wide);
        for (var i = 0; i < plan.Texts.Count; i++)
        {
            if (i == _texts.Count)
            {
                _texts.Add(Family.Text(FamilyType.Caption));
            }

            var (text, said) = (_texts[i], plan.Texts[i]);
            Family.Step(text, said.Step);
            text.Text = said.Words;
            text.Foreground = Family.Brush(said.Role);
            text.MaxLines = said.Rows;
            text.TextWrapping = said.Rows > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.TextAlignment = said.Centred ? TextAlignment.Center : TextAlignment.Start;
            Put(text, said.Box);
        }

        Put(_warning, plan.Warning);
    }
}
