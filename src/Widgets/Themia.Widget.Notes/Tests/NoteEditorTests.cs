using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>What the text control needs of the view that shows it, read from the source: the control itself runs in no test.</summary>
public sealed partial class NoteEditorTests
{
    /// <summary>The body of a method that says <c>{</c> and <c>}</c> alone at a member's depth.</summary>
    private static string Body(string file, string signature)
    {
        var text = File.ReadAllText(RepoFiles.Source(file)).ReplaceLineEndings("\n");
        var from = text.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(from >= 0, $"{file} has no '{signature}'");
        return text[from..text.IndexOf("\n    }\n", from, StringComparison.Ordinal)];
    }

    [GeneratedRegex(@"Box\.UpdateLayout\(\);\s*Restyle\(\);")]
    private static partial Regex LaidOutThenDrawn();

    /// <summary>
    /// [S-21722] The control puts its own face on the whole text the first time it is laid out, so code lost its face when a note was
    /// opened to write in: the lines are drawn again once the text is on show and laid out, before the caret is placed in them.
    /// </summary>
    [Fact]
    public void S21722_the_lines_are_drawn_again_once_the_text_is_on_show()
    {
        var open = Body("NotesView.Forms.cs", "private void OpenText(");
        var (seen, drawn, caret) = (open.IndexOf("UpdateBody();", StringComparison.Ordinal), open.IndexOf("_editor.Shown();", StringComparison.Ordinal), open.IndexOf("_editor.PlaceCaret(", StringComparison.Ordinal));

        Assert.True(seen >= 0 && seen < drawn && drawn < caret, open);
        Assert.Matches(LaidOutThenDrawn(), Body("MarkdownEditor.cs", "public void Shown()"));
    }
}
