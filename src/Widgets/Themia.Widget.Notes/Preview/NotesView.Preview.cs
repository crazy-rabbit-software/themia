using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Themia.App.Shell.Gallery;
using Themia.Core.Notes;
using Themia.Widget.Notes;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only: the note's sample (<see cref="ShowSampleAsync"/>) at rest (<c>sample</c>); [S-20237] the head's
/// <c>search</c> open, <c>searching</c> with a word typed, <c>searchClosed</c> typed in and closed again, <c>title</c> the
/// note's name being renamed; <c>selection</c>, "Coffee beans" selected and the selection's bar open where the pointer let go,
/// and <c>context</c>, the text's menu opened there by a right-click ([S-14772]); <c>picker</c> and <c>more</c>, the head's
/// two menus open over sample notes; <c>notsaved</c>, the head with the problem glyph ([S-1362]);
/// <c>confirm</c>, the delete question open ([S-1500]); <c>long</c>, <c>empty</c> and <c>gone</c>, a note of many lines, of none, and one deleted. Nothing is saved, deleted or renamed: there is no pool behind them.
/// </summary>
internal sealed partial class NotesView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "search", "searching", "searchClosed", "title", "selection", "context", "picker", "more", "notsaved", "confirm", "long", "empty", "gone"];

    private const string LongNote = "# Notes from the allotment meeting on Saturday morning\n"
        + "The water is turned on again in the second week of March, and everyone checks their own tap before then.\n"
        + "- [x] Order seed potatoes\n- [ ] Mend the gate by the compost heap\n- [ ] Ask about the shared mower\n\n"
        + "## Beds\nBeans and peas go where the potatoes were. The roses move to the sunny side, and the herbs stay by the door.\n\n"
        + "1. Dig over the north bed\n2. Bring two barrows of compost\n3. Put the netting up\n\n"
        + "> Next meeting: the first Saturday in April, at ten.\n\nThe key hangs in the shed behind the watering cans.";

    public async Task ShowPreviewStateAsync(string state)
    {
        await ShowSampleAsync().ConfigureAwait(true);
        if (state == "sample")
        {
            return;
        }

        // [S-20847] A long note, one with nothing in it, and one that was deleted.
        if (state is "long" or "empty" or "gone")
        {
            _state = state == "gone" ? NoteState.Deleted : NoteState.Unbound;
            _editor.Reset(state == "long" ? LongNote : string.Empty);
            Lay();
            return;
        }

        // The card is laid out before anything opens against it.
        for (var i = 0; i < 20 && (_editor.Box.XamlRoot is null || _editor.Box.ActualWidth <= 0); i++)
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

            case "selection" or "context":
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
                _status.Show([NotesStr.WidgetsC_Notes_NotSaved.Text()], busy: false, false);
                break;

            case "confirm":
                // Never answered: the render closes with the question open.
                _ = AskToDeleteAsync(SampleName);
                break;
        }

        // A menu opens with an animation; the render draws it once it has settled.
        await Task.Delay(900).ConfigureAwait(true);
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
