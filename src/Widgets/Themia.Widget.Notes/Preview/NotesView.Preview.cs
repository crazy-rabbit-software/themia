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
/// and <c>context</c>, the text's menu opened there by a right-click ([S-14772]); <c>picker</c> (<c>pickerMany</c> over thirty notes) and <c>more</c>, the head's
/// two menus open over sample notes; <c>notsaved</c>, the head with the problem glyph ([S-1362]);
/// <c>long</c>, <c>empty</c> and <c>gone</c>, a note of many lines, of none, and one deleted; <c>code</c>, a note with code in a sentence and lines of code; <c>marks</c>, one with every mark there is ([S-23541]); <c>writing</c>,
/// the sample with the keys in it, to lay over <c>sample</c> ([S-23540]). Nothing is saved, deleted or renamed: there is no pool behind them.
/// </summary>
internal sealed partial class NotesView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "search", "searching", "searchClosed", "title", "selection", "context", "picker", "pickerMany", "more", "notsaved", "long", "text", "empty", "gone", "code", "marks", "writing"];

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

    private const string MarksNote = "# Heading one\n## Heading two\n### Heading three\n"
        + "Some **bold**, *italic*, ~~struck~~ and `code`, and **bold with *italic* in it**.\n"
        + "- [ ] A task that is long enough to go on to a second line, whatever the card\n- [x] A task that is **done**\n- A bullet\n  - One under it, also long enough to go on to a second line\n1. A number\n"
        + "> A quote with a [link](https://example.com/a_page) in it\n\n---\nwww.example.com, an **unclosed mark and snake_case_words 🍞\n```\nlines   of code\n```";

    public async Task ShowPreviewStateAsync(string state)
    {
        await ShowSampleAsync().ConfigureAwait(true);
        if (state == "sample")
        {
            return;
        }

        // [S-21720] A long note, one of text only, one with nothing in it, and one that was deleted.
        if (state is "long" or "text" or "empty" or "gone" or "code" or "marks")
        {
            _state = state == "gone" ? NoteState.Deleted : NoteState.Unbound;
            _pictureName = state == "gone" ? null : state switch { "long" => "Allotment", "text" => "Plumber", "code" => "Home lab", "marks" => "Every mark", _ => "Ideas" };
            _editor.Reset(state switch { "long" => LongNote, "text" => TextNote, "code" => CodeNote, "marks" => MarksNote, _ => string.Empty });
            Lay();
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

            case "writing":
                if (await TextMadeAsync().ConfigureAwait(true))
                {
                    _editor.Box.Focus(FocusState.Programmatic);
                    // On a line that stands in the smallest card too: a click never is on one that does not.
                    var milk = SampleNote.IndexOf("milk", StringComparison.Ordinal);
                    _editor.Box.Document.Selection.SetRange(milk, milk);
                }

                break;

            case "selection" or "context":
                if (!await TextMadeAsync().ConfigureAwait(true))
                {
                    break;
                }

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
                _picker.Show(PickerLines(PictureNotes, PictureNotes[0].Id));
                break;

            // [S-24561] Many notes: the search box in the menu's bar.
            case "pickerMany":
                _picker.Show(PickerLines([.. Enumerable.Range(1, 30).Select(i => new NoteMeta(i.ToString("x32", System.Globalization.CultureInfo.InvariantCulture), "Note " + i, 0))], null), "2");
                break;

            case "more":
                OpenMore(PictureNotes[0].Id);
                break;

            case "notsaved":
                ShowUnsaved(true);
                break;
        }

        // A menu opens with an animation; the render draws it once it has settled.
        await Task.Delay(900).ConfigureAwait(true);
    }

    /// <summary>The text's control is there and laid out; false in a card that has no room for the text.</summary>
    private async Task<bool> TextMadeAsync()
    {
        for (var i = 0; i < 40 && ShowsText && !(_editor.Made && _editor.Box.ActualHeight > 0); i++)
        {
            await Task.Delay(25).ConfigureAwait(true);
        }

        return ShowsText && _editor.Made;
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
