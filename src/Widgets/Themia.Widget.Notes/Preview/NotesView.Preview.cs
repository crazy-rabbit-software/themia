using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Themia.App.Shell.Gallery;
using Themia.Core.Notes;
using Themia.Sdk.Kit;
using Themia.Widget.Notes;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only: the note's sample (<see cref="ShowSampleAsync"/>) at rest (<c>sample</c>); [S-20237] the head's
/// <c>search</c> open, <c>searching</c> with a word typed, <c>searchClosed</c> typed in and closed again, <c>title</c> the
/// note's name being renamed; <c>selection</c>, "Coffee beans" selected and the selection's bar open where the pointer let go,
/// and <c>context</c>, the text's menu opened there by a right-click ([S-14772]); <c>picker</c> and <c>more</c>, the head's
/// two menus open over sample notes; <c>notsaved</c>, the head with the problem glyph ([S-1362]);
/// <c>confirm</c>, the delete question open ([S-1500]); <c>long</c>, <c>empty</c> and <c>gone</c>, a note of many lines, of none, and one deleted; <c>code</c>, a note with code in a sentence and lines of code, and <c>codeWriting</c>, the same opened to write in; <c>writing</c>, the sample as a click on its third task leaves it, <c>clicked</c>, the same with the word after the caret marked ([S-21722]). Nothing is saved, deleted or renamed: there is no pool behind them.
/// </summary>
internal sealed partial class NotesView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "search", "searching", "searchClosed", "title", "selection", "context", "picker", "more", "notsaved", "confirm", "long", "text", "empty", "gone", "code", "codeWriting", "writing", "clicked"];

    private const string LongNote = "# Notes from the allotment meeting on Saturday morning\n"
        + "The water is turned on again in the second week of March, and everyone checks their own tap before then.\n"
        + "- [x] Order seed potatoes\n- [ ] Mend the gate by the compost heap\n- [ ] Ask about the shared mower\n\n"
        + "## Beds\nBeans and peas go where the potatoes were. The roses move to the sunny side, and the herbs stay by the door.\n\n"
        + "1. Dig over the north bed\n2. Bring two barrows of compost\n3. Put the netting up\n\n"
        + "> Next meeting: the first Saturday in April, at ten.\n\nThe key hangs in the shed behind the watering cans.";

    private const string TextNote = "The plumber comes on Thursday between eight and ten. The key is with the neighbours on the second floor.\n\n"
        + "Ask him about the tap in the kitchen too.";

    private const string CodeNote = "Start it with `serve --port 8080` and leave the window open.\n\n"
        + "```\nplug     room      watts\nlamp     hall          9\nheater   kitchen    1500\n```\n\n"
        + "- [ ] Write down what `heater` costs a month";

    public async Task ShowPreviewStateAsync(string state)
    {
        await ShowSampleAsync().ConfigureAwait(true);
        if (state == "sample")
        {
            return;
        }

        // [S-21720] A long note, one of text only, one with nothing in it, and one that was deleted.
        if (state is "long" or "text" or "empty" or "gone" or "code" or "codeWriting")
        {
            _state = state == "gone" ? NoteState.Deleted : NoteState.Unbound;
            _pictureName = state == "gone" ? null : state switch { "long" => "Allotment", "text" => "Plumber", "code" or "codeWriting" => "Home lab", _ => "Ideas" };
            _editor.Reset(state switch { "long" => LongNote, "text" => TextNote, "code" or "codeWriting" => CodeNote, _ => string.Empty });
            Lay();
            if (state == "codeWriting" && !Small)
            {
                KeepWriting();
                OpenText(0, null);
                await Task.Delay(300).ConfigureAwait(true);
            }

            return;
        }

        // The card is laid out before anything opens against it.
        for (var i = 0; i < 20 && (XamlRoot is null || ActualWidth <= 0); i++)
        {
            await Task.Delay(50).ConfigureAwait(true);
        }

        switch (state)
        {
            case "search" or "searching" or "searchClosed":
                // Held open without the keys: a render's cards each show their box.
                Head.OpenSearch(state == "search" ? string.Empty : "bea", takeKeys: false);
                if (state == "searchClosed")
                {
                    Head.CloseSearch();
                }

                break;

            case "title":
                Rename();
                break;

            case "writing" or "clicked":
                if (Small)
                {
                    break;
                }

                // On the "f" of the third task's "for", as the pointer would.
                KeepWriting();
                _reader.Pick(new Windows.Foundation.Point(TextInset.Side + FamilySpace.TextEdge - FamilySpace.Inset + _ruler.Wide("Flowers f", FamilyType.Body) - _ruler.Wide("f", FamilyType.Body) + 1, _area?.Height < 130 ? 34 : 64));
                if (state == "clicked")
                {
                    await Task.Delay(300).ConfigureAwait(true);
                    _editor.Box.SelectionHighlightColorWhenNotFocused = _editor.Box.SelectionHighlightColor;
                    var word = _editor.Box.Document.Selection;
                    word.SetRange(word.StartPosition, word.StartPosition + "for".Length);
                }

                break;

            case "selection" or "context":
                if (Small)
                {
                    break;
                }

                KeepWriting();
                OpenText(0, null);
                _editor.Box.UpdateLayout();
                var at = SelectForPicture("Coffee beans");
                if (state == "selection")
                {
                    _editor.OpenBar(at);
                }
                else
                {
                    _editor.Box.ContextFlyout?.ShowAt(_editor.Box, new FlyoutShowOptions
                    {
                        Position = at,
                        ShowMode = FlyoutShowMode.Standard,
                        Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft,
                    });
                }

                break;

            case "picker":
                OpenPicker(PictureNotes, PictureNotes[0].Id);
                break;

            case "more":
                OpenMore(PictureNotes[0].Id);
                break;

            case "notsaved":
                ShowUnsaved(true);
                break;

            case "confirm":
                // Never answered: the render closes with the question open.
                _ = AskToDeleteAsync(SampleName);
                break;
        }

        // A menu opens with an animation; the render draws it once it has settled.
        await Task.Delay(900).ConfigureAwait(true);
    }

    /// <summary>A render's cards take the keys from each other: this one's text stands all the same.</summary>
    private void KeepWriting()
    {
        if (!_editor.Made)
        {
            BuildEditor();
        }

        _editor.Box.LostFocus -= OnEditorLostFocus;
    }

    /// <summary>Select <paramref name="words"/> of the sample as the pointer would and say where it let go (the selection's end).</summary>
    private Windows.Foundation.Point SelectForPicture(string words)
    {
        var start = SampleNote.IndexOf(words, StringComparison.Ordinal);
        _editor.Box.Focus(FocusState.Programmatic);

        // A render's window is never the active one, so the text never has the keyboard there: its selection is drawn as
        // the focused text draws it (the selection's bar takes no focus, [S-14772]).
        _editor.Box.SelectionHighlightColorWhenNotFocused = _editor.Box.SelectionHighlightColor;
        var range = _editor.Box.Document.Selection;
        range.SetRange(start, start + words.Length);

        range.GetRect(PointOptions.ClientCoordinates, out var rect, out _);
        return rect.Width > 0 && rect.Height > 0
            ? new Windows.Foundation.Point(rect.Right, rect.Bottom)
            : new Windows.Foundation.Point(_editor.Box.ActualWidth / 2, _editor.Box.ActualHeight / 3);
    }
}
