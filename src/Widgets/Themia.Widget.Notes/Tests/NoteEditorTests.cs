using System.Text.RegularExpressions;
using Themia.App.Widgets;
using Themia.Core.Notes;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>The note's text without its control, and what the control needs of the view that shows it, read from the source: it runs in no test.</summary>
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

    /// <summary>[S-21725] A note is loaded, read and ticked before anything is written in it: with no control made.</summary>
    [Fact]
    public void S21725_the_text_is_held_read_and_ticked_without_its_control()
    {
        var edited = new List<string>();
        var editor = new MarkdownEditor { FontSize = 15, IsReadOnly = false };
        editor.TextEdited += edited.Add;

        editor.Reset("- [ ] Bread\r\nMilk");
        Assert.Equal("- [ ] Bread\nMilk", editor.Text);
        Assert.False(editor.Tick(1));
        Assert.True(editor.Tick(0));
        Assert.Equal("- [x] Bread\nMilk", editor.Text);
        Assert.Equal([editor.Text], edited);

        editor.IsReadOnly = true;
        Assert.False(editor.Tick(0));
        editor.Load("Tea");
        editor.RefreshTexts();
        editor.Detach();
        Assert.Equal("Tea", editor.Text);
        Assert.Single(edited);
        Assert.False(editor.Made);
    }

    /// <summary>
    /// [S-21725] The control's constructor runs the layout the window has waiting: made with a view, it laid out the cards placed before it in the
    /// middle of building the next, and two notes at 125 % failed (E_FAIL). It is made in one place, reached only as the note is opened to write in.
    /// </summary>
    [Fact]
    public void S21725_no_control_is_made_while_a_view_is_built()
    {
        var folder = Path.GetDirectoryName(RepoFiles.Source("NotesView.cs"))!;
        var code = Directory.GetFiles(folder, "*.cs").ToDictionary(f => Path.GetFileName(f), File.ReadAllText);
        Assert.Equal(["MarkdownEditor.cs"], code.Where(f => f.Value.Contains("new RichEditBox", StringComparison.Ordinal)).Select(f => f.Key));
        Assert.Contains("new RichEditBox", Body("MarkdownEditor.cs", "public RichEditBox Make()"), StringComparison.Ordinal);

        Assert.Equal(["NotesView.cs"], code.Where(f => f.Value.Contains(".Make()", StringComparison.Ordinal)).Select(f => f.Key));
        Assert.Matches(@"UpdateLayout\(\);\s*var box = _editor\.Make\(\);", Body("NotesView.cs", "private void BuildEditor()"));

        var calls = code.SelectMany(f => Regex.Matches(f.Value, @"(?<!void )BuildEditor\(\);").Select(_ => f.Key));
        Assert.Equal(["NotesView.Forms.cs"], calls);
        Assert.Contains("BuildEditor();", Body("NotesView.Forms.cs", "private void OpenText("), StringComparison.Ordinal);
    }
}
