using Themia.Core.Notes;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-21720] The note as it is read: its lines without their marks, none lost, each told by its place in the note.</summary>
public sealed class NoteReadingTests
{
    private const string Note = "# Groceries\n- [x] Oat **milk**\n- [ ] Coffee beans\n\n  - soft\n12) twelve\n> said\n---\nplain `code`\n```js\nvar x = 1;\n\n```\n#tag **oops";

    [Fact]
    public void S21720_each_line_is_read_without_its_marks()
        => Assert.Equal(
            [
                (ReadKind.Heading, 0, "Groceries"), (ReadKind.Done, 1, "Oat milk"), (ReadKind.Open, 2, "Coffee beans"), (ReadKind.Bullet, 4, "soft"),
                (ReadKind.Ordered, 5, "twelve"), (ReadKind.Quote, 6, "said"), (ReadKind.Rule, 7, ""), (ReadKind.Text, 8, "plain code"),
                (ReadKind.Code, 10, "var x = 1;"), (ReadKind.Code, 11, ""), (ReadKind.Text, 13, "#tag **oops"),
            ],
            NoteReading.Of(Note).Select(l => (l.Kind, l.Line, l.Words)));

    [Fact]
    public void S21720_a_numbered_line_keeps_its_number_and_an_indented_one_its_indent()
    {
        var lines = NoteReading.Of(Note);
        Assert.Equal("12)", lines.Single(l => l.Kind == ReadKind.Ordered).Mark);
        Assert.Equal(1, lines.Single(l => l.Kind == ReadKind.Bullet).Indent);
    }

    [Theory]
    [InlineData(Note)]
    [InlineData("")]
    [InlineData("\n\n")]
    [InlineData("- [ ] \n-  \n#\n# \n****\n__a_b__\n~~~\nopen fence")]
    [InlineData("a\n**b** *c* ~~d~~ `e` 🍞 end")]
    public void S21720_every_run_stands_where_the_note_says_and_no_word_is_lost(string note)
    {
        var source = NoteMarkdown.Parse(note);
        var lines = NoteReading.Of(note);
        Assert.All(lines.SelectMany(l => l.Runs), run => Assert.Equal(run.Text, note.Substring(run.At, run.Text.Length)));
        Assert.All(lines, l => Assert.Equal(source[l.Line].Source, note[NoteEditing.LineStart(note, l.Line)..l.End]));
        Assert.All(lines, l => Assert.InRange(l.At, 0, note.Length));

        // Every line with words but a fence's own is there, once, in order.
        var worded = source.Select((l, i) => (Line: l, i)).Where(x => x.Line.Kind != NoteLineKind.Fence && NoteSearch.Words(x.Line).Length > 0).Select(x => x.i);
        Assert.Equal(worded, lines.Where(l => l.Words.Length > 0).Select(l => l.Line));
    }

    [Theory]
    [InlineData("Groceries", false)]
    [InlineData(" groceries ", false)]
    [InlineData("Shopping", true)]
    [InlineData(null, true)]
    public void S21720_the_notes_name_is_said_once(string? named, bool heading)
        => Assert.Equal(heading, NoteReading.Of("\n## Groceries\n- [ ] Bread\n# Groceries", named).Count(l => l.Kind == ReadKind.Heading) == 2);

    [Fact]
    public void S21720_a_first_line_that_is_no_heading_stays_though_it_says_the_name()
        => Assert.Equal(["Groceries"], NoteReading.Of("Groceries", "Groceries").Select(l => l.Words));

    [Fact]
    public void S21720_a_list_keeps_one_pitch_and_a_heading_and_a_text_stand_off()
    {
        var lines = NoteReading.Of("- [ ] a\n- b\n# c\n- d\ne\nf");
        Assert.Equal(
            [(2, 2), (2, 2), (10, 2), (2, 2), (6, 2), (6, 2)],
            lines.Select((l, i) => NoteReading.Gaps(l, i > 0 ? lines[i - 1] : null)));
        Assert.Equal((2, 2), NoteReading.Gaps(NoteReading.Of("# c")[0], null));
    }

    [Fact]
    public void S21722_a_tick_changes_one_letter_of_the_note()
    {
        var open = NoteReading.Open(NoteReading.Of(Note)).Single();
        var ticked = NoteEditing.ToggleTaskLine(Note, open.Line)!;
        Assert.Equal(Note.Length, ticked.Length);
        Assert.Equal(1, Note.Zip(ticked).Count(p => p.First != p.Second));
        Assert.Equal(Note, NoteEditing.ToggleTaskLine(ticked, open.Line));
        Assert.Empty(NoteReading.Open(NoteReading.Of(ticked)));
    }

    [Fact]
    public void S21721_the_first_open_tasks_are_the_ones_that_stand_ahead()
    {
        var lines = NoteReading.Of("Words\n- [x] a\n- [ ] b\n- [ ] c\n- [ ] \n- [ ] d\n- [ ] e\n- [ ] f");
        Assert.Equal(["b", "c", "d", "e"], NoteReading.Ahead(lines).Select(l => l.Words));
        Assert.Empty(NoteReading.Ahead(NoteReading.Of("Words\n- [x] a")));
    }

    [Fact]
    public void S21721_a_tick_moves_no_line_and_any_other_edit_may()
    {
        static IReadOnlyList<ReadLine> Read(string note) => NoteReading.Of(note);
        Assert.True(NoteReading.OnlyTicked(Read("- [ ] a\n- [ ] b"), Read("- [ ] a\n- [x] b")));
        Assert.True(NoteReading.OnlyTicked(Read("- [x] a"), Read("- [ ] a")));
        Assert.False(NoteReading.OnlyTicked(Read("- [ ] a"), Read("- [ ] a\n- [ ] b")));
        Assert.False(NoteReading.OnlyTicked(Read("- [ ] a"), Read("- a")));
        Assert.False(NoteReading.OnlyTicked(Read("- [ ] a"), Read("- [ ] c")));
    }
}
