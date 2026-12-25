using Themia.Core.Notes;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-23541] The type the note's markdown is set in.</summary>
public sealed class NoteTypeTests
{
    private static NoteLetters[] Letters(string line, bool narrow = false)
        => [.. NoteMarkdown.Parse(line)[0] is var parsed ? parsed.Spans.Select(s => NoteType.Of(parsed, s, narrow)) : []];

    [Fact]
    public void S23541_a_mark_is_set_as_the_run_it_marks()
    {
        Assert.Equal([NoteLetters.Title, NoteLetters.Title], Letters("# One"));
        Assert.Equal([NoteLetters.Strong, NoteLetters.Strong], Letters("## Two"));
        Assert.Equal([NoteLetters.Strong, NoteLetters.Strong], Letters("### Three"));
        Assert.Equal([NoteLetters.Body, NoteLetters.Body, NoteLetters.Code, NoteLetters.Body], Letters("a `b`"));
        Assert.Equal([NoteLetters.Body, NoteLetters.Strong, NoteLetters.Body], Letters("**b**"));
        Assert.Equal([NoteLetters.Code], Letters("```"));
    }

    [Fact]
    public void S23541_a_heading_is_larger_only_where_a_word_of_it_has_room()
    {
        Assert.Equal([NoteLetters.Strong, NoteLetters.Strong], Letters("# One", narrow: true));
        var heading = NoteMarkdown.Parse("# One")[0];
        Assert.Equal((FamilyType.Title, FamilyType.Body), (NoteType.Step(NoteType.Of(heading, narrow: false)), NoteType.Step(NoteType.Of(heading, narrow: true))));
    }

    [Theory]
    [InlineData("- [ ] Bread", "- [ ] ")]
    [InlineData("  - Bread", "  - ")]
    [InlineData("12) Bread", "12) ")]
    [InlineData("> **Bread**", "> ")]
    [InlineData("- [Bread](https://a.b)", "- ")]
    [InlineData("**Bread**", "")]
    [InlineData("# Bread", "")]
    [InlineData("", "")]
    public void S23543_a_wrapped_line_stands_under_its_words(string line, string mark)
        => Assert.Equal(mark, line[..NoteMarkdown.Parse(line)[0].Mark]);

    [Theory]
    [InlineData(null, "Segoe UI Variable Text")]
    [InlineData("Cascadia Mono, Consolas", "Cascadia Mono")]
    [InlineData("Georgia", "Georgia")]
    public void S23545_the_text_names_one_face(string? font, string face) => Assert.Equal(face, NoteType.Face(font));
}
