using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-21710] What a new note's card gets.</summary>
public sealed class NotesSizingTests
{
    [Fact]
    public void S21710_a_new_note_is_300_by_230()
    {
        var sizing = ModuleCatalog.Of(new WidgetId("notes")).SizingOf();

        Assert.Empty(sizing.Problems());
        Assert.Equal((300, 230), (sizing.Natural.Width, sizing.Natural.Height));
    }
}
