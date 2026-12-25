using Themia.Core.Notes;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-14773] The note's text ends on a whole line.</summary>
public sealed class NotesLayoutTests
{
    [Theory]
    // The least note's text (160 x 80 under the head): a title of 28 and a line of 20 in the 56 under the inset; the third line would show 8 of its 20.
    [InlineData(56, new[] { 28.0, 48, 68 }, 8)]
    [InlineData(56, new[] { 28.0, 48 }, 0)]
    [InlineData(56, new[] { 20.0, 40, 60, 80 }, 16)]
    [InlineData(48, new[] { 28.0, 48, 68 }, 0)]
    [InlineData(20, new[] { 28.0, 48 }, 0)]
    [InlineData(56, new double[0], 0)]
    public void S14773_the_foot_takes_the_line_it_would_cut(double room, double[] bottoms, double cut)
        => Assert.Equal(cut, NotesLayout.CutLine(room, bottoms), 6);

    [Fact]
    public void S23715_a_note_comes_back_from_full_screen_to_where_it_was_read()
    {
        var card = new NotePlace(500, 312, 520, true);
        var full = new NotePlace(480, 96, 520, true);

        // Nothing done there: as the card had it, and nothing scrolls for the caret.
        Assert.Equal(card with { CaretSeen = false }, NotePlace.Back(card, full, full, sameText: true));

        // Typed in, or the caret moved, with nothing scrolled: there too, the caret in sight.
        Assert.Equal(card with { Caret = 530 }, NotePlace.Back(card, full, full with { Caret = 530 }, sameText: false));
        Assert.Equal(card with { Caret = 700 }, NotePlace.Back(card, full, full with { Caret = 700 }, sameText: true));

        // Read on: the line read last.
        var on = new NotePlace(2000, 900, 520, false);
        Assert.Equal(on, NotePlace.Back(card, full, on, sameText: true));
    }
}
