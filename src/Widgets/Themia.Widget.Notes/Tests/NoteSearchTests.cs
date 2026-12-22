using Themia.Core.Notes;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-20237] The head's search over the notes' names and texts.</summary>
public sealed class NoteSearchTests
{
    private static readonly (NoteMeta Note, string? Text)[] Kept =
    [
        (new("00000000000000000000000000000001", "Groceries", 5), "# Groceries\n- [x] Oat milk\n- [ ] Coffee beans\n\nThe bakery closes at **six** today."),
        (new("00000000000000000000000000000002", "Ideas for the garden", 9), "Move the roses.\n\n1. Buy beans to sow"),
        (new("00000000000000000000000000000003", " ", 1), "Coffee with Mia on Friday"),
        (new("00000000000000000000000000000004", "Coffee log", 1), null),
        (new("00000000000000000000000000000005", "Empty", 1), string.Empty),
    ];

    private static IReadOnlyList<NoteFound> Find(string? query)
        => NoteSearch.Find([.. Kept.Select(k => k.Note)], id => Kept.First(k => k.Note.Id == id).Text, query, "Note title");

    [Fact]
    public void S20237_a_note_is_found_by_its_name_or_its_text_in_the_lists_order()
    {
        Assert.Equal(
            [("Groceries", "Coffee beans"), ("Note title", "Coffee with Mia on Friday"), ("Coffee log", string.Empty)],
            Find("coffee").Select(f => (f.Name, f.Line)));
        Assert.Equal(["Empty"], Find("empty").Select(f => f.Name));
        Assert.Empty(Find("piano"));
        Assert.Empty(Find("  "));
        Assert.Empty(Find(null));
    }

    [Fact]
    public void S20237_every_word_is_in_the_name_or_the_text_and_not_all_in_one_of_them()
    {
        Assert.Equal(["Ideas for the garden"], Find("garden beans").Select(f => f.Name));
        Assert.Empty(Find("garden milk"));
    }

    [Fact]
    public void S20237_the_line_is_the_first_that_holds_a_word_without_its_marks()
    {
        Assert.Equal("Oat milk", Find("MILK")[0].Line);
        Assert.Equal("Buy beans to sow", Find("sow")[0].Line);

        // Only the name holds it: the text's first line.
        Assert.Equal("Move the roses.", Find("ideas")[0].Line);
    }

    [Fact]
    public void S20237_a_find_far_along_its_line_starts_the_line_at_a_word_near_it()
    {
        Assert.Equal("…closes at six today.", Find("six")[0].Line);
        Assert.Equal("…needle", NoteSearch.Line(new string('x', 40) + "needle", ["needle"]));
    }
}
