using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-11206] [S-20235] The note is its text under the head in a free range: nothing else appears with its size.</summary>
public sealed class NotesSizingTests
{
    [Fact]
    public void S20235_a_note_keeps_its_texts_free_range_under_the_heads_band()
    {
        var sizing = ModuleCatalog.Of(new WidgetId("notes")).SizingOf();

        // The text's own 160 × 80 and 300 × 200 ([S-11206]), the head's 30 over them.
        Assert.Equal((new SizeDip(160, 110), new SizeDip(300, 230), new SizeDip(Themia.Sdk.SizeStretch.Ceiling, Themia.Sdk.SizeStretch.Ceiling)), (sizing.Min, sizing.Natural, sizing.Max)); // relaxed, [S-12411]: no practical Max
        Assert.Empty(sizing.Problems());
    }
}
