using Themia.Core.Notes;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-1361] A whole note as one rich text.</summary>
public sealed class NoteRtfTests
{
    private static readonly NoteRunLook Plain = new(0, 21, false, 0, false, false, false, 0);

    private static string Body(params NoteParagraph[] lines)
    {
        var rtf = NoteRtf.Of(["Segoe UI"], [(1, 2, 3)], lines);
        return rtf[(rtf.IndexOf(@"\blue3;}", StringComparison.Ordinal) + 8)..^1];
    }

    private static NoteParagraph Line(string text) => new(300, 30, 0, [(text, Plain)], Plain);

    [Theory]
    [InlineData("a{b}\\c", @"a\{b\}\\c")]
    [InlineData("a\tb", @"a\tab b")]
    [InlineData("é", @"\u233?")]
    [InlineData("€", @"\u8364?")]
    [InlineData("\uD83C\uDF5E", @"\u-10180?\u-8354?")]
    [InlineData("\uFF01", @"\u-255?")]
    public void S1361_every_character_is_written_as_itself(string text, string written)
        => Assert.Contains(" " + written + @"\plain", Body(Line(text)), StringComparison.Ordinal);

    [Fact]
    public void S1361_the_last_line_has_no_end_of_its_own()
    {
        Assert.DoesNotContain(@"\par ", Body(Line("a")), StringComparison.Ordinal);
        Assert.Equal(2, Body(Line("a"), Line(string.Empty), Line("b")).Split(@"\par ").Length - 1);
    }

    [Fact]
    public void S1361_a_run_and_its_line_carry_their_look()
    {
        var bold = new NoteRunLook(0, 30, true, -2, true, true, true, 0);
        var body = Body(new NoteParagraph(420, 30, 180, [("x", bold)], Plain));
        Assert.StartsWith(@"\pard\fi-180\li180\sb30\sa30\sl-420\slmult0\plain\f0\fs30\cf1\expndtw-2\b\i\strike\ul x\plain\f0\fs21", body, StringComparison.Ordinal);
    }
}
