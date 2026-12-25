using Themia.Core.Notes;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-2056] The note's sample: a short real note (a heading, a checklist, one line of text) at
/// rest, unbound, so it is never saved: there is no note in the store to save it to. [S-14268] Its name is the
/// head's title, as a note's name would be.
/// </summary>
internal sealed partial class NotesView : IWidgetSample
{
    private const string SampleNote = "# Saturday\n- [x] Oat milk\n- [ ] Coffee beans\n- [ ] Flowers for Mia\n- [ ] Bread\n\nThe bakery closes at **six** today.";

    private const string SampleName = "Groceries";

    /// <summary>[S-20237] A picture's notes: what its search looks through, the sample's first.</summary>
    private static readonly NoteMeta[] PictureNotes =
    [
        new("00000000000000000000000000000001", SampleName, SampleDay.Now.AddDays(-1).ToUnixTimeSeconds()),
        new("00000000000000000000000000000002", "Ideas for the garden", SampleDay.Now.AddHours(-2).ToUnixTimeSeconds()),
        new("00000000000000000000000000000003", "Reading list", SampleDay.Now.AddDays(-4).ToUnixTimeSeconds()),
    ];

    private static string PictureText(string id) => id == PictureNotes[0].Id ? SampleNote
        : id == PictureNotes[1].Id ? "Move the roses to the sunny side.\nSow beans and peas in March."
        : "The book Mia lent me\nA history of coffee";

    public Task ShowSampleAsync()
    {
        _state = NoteState.Unbound;
        _pictureName = SampleName;
        _editor.IsReadOnly = false;
        _editor.Reset(SampleNote);
        Lay();
        return Task.CompletedTask;
    }
}
