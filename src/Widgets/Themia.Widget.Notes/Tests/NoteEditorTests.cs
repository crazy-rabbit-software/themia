using Themia.App.Widgets;
using Themia.Core.Notes;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>The note's text without its control, and what the control needs of the view that shows it, read from the source: it runs in no test.</summary>
public sealed class NoteEditorTests
{
    /// <summary>The body of a method that says <c>{</c> and <c>}</c> alone at a member's depth.</summary>
    private static string Body(string file, string signature)
    {
        var text = File.ReadAllText(RepoFiles.Source(file)).ReplaceLineEndings("\n");
        var from = text.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(from >= 0, $"{file} has no '{signature}'");
        return text[from..text.IndexOf("\n    }\n", from, StringComparison.Ordinal)];
    }

    /// <summary>[S-21725] A note is loaded before its text is on show: with no control made.</summary>
    [Fact]
    public void S21725_the_text_is_held_without_its_control()
    {
        var edited = new List<string>();
        var editor = new MarkdownEditor { IsReadOnly = false };
        editor.TextEdited += edited.Add;

        editor.Reset("- [ ] Bread\r\nMilk");
        Assert.Equal("- [ ] Bread\nMilk", editor.Text);
        editor.Load("Tea");
        editor.Narrow = true;
        editor.RefreshTexts();
        editor.Detach();
        Assert.Equal("Tea", editor.Text);
        Assert.Empty(edited);
        Assert.False(editor.Made);
    }

    /// <summary>
    /// [S-21725] The control's constructor runs the layout the window has waiting: made with a view, it laid out the cards placed before it in the
    /// middle of building the next, and two notes at 125 % failed (E_FAIL). It is made in one place, and only once the view is loaded.
    /// </summary>
    [Fact]
    public void S21725_no_control_is_made_while_a_view_is_built()
    {
        var folder = Path.GetDirectoryName(RepoFiles.Source("NotesView.cs"))!;
        var code = Directory.GetFiles(folder, "*.cs").ToDictionary(f => Path.GetFileName(f), File.ReadAllText);
        Assert.Equal(["MarkdownEditor.cs"], code.Where(f => f.Value.Contains("new RichEditBox", StringComparison.Ordinal)).Select(f => f.Key));
        Assert.Contains("new RichEditBox", Body("MarkdownEditor.cs", "public RichEditBox Make()"), StringComparison.Ordinal);

        Assert.Equal(["NotesView.cs"], code.Where(f => f.Value.Contains(".Make()", StringComparison.Ordinal)).Select(f => f.Key));
        Assert.Matches(@"!IsLoaded[^}]*return;\s*}\s*(//[^\n]*\s*)?UpdateLayout\(\);\s*var box = _editor\.Make\(\);", Body("NotesView.cs", "private void BuildEditor()"));
    }

    /// <summary>
    /// [S-23540] (owner, 2026-12-25: "the notes widget changes its style based on editing or viewing. i dont like that") One text for reading and
    /// writing: nothing of the view asks whether the text has the keys but the keyboard's lease. That no character moves is <c>--check still-text</c>'s.
    /// </summary>
    [Fact]
    public void S23540_the_keys_in_the_text_change_nothing_but_the_keyboards_lease()
    {
        var folder = Path.GetDirectoryName(RepoFiles.Source("NotesView.cs"))!;
        var asks = Directory.GetFiles(folder, "*.cs").SelectMany(File.ReadAllLines).Where(l => l.Contains("_editorFocused", StringComparison.Ordinal)).Select(l => l.Trim());
        Assert.Equal(
            ["private bool _editorFocused;", "_editorFocused = true;", "_editorFocused = false;", "_surface?.RequestTextInput(!_detached && (_editorFocused || _headFocused));"],
            asks.Distinct());
    }

    /// <summary>
    /// [S-23910] The text control outlives its card, and one handler left on it kept the whole card: every switch away from a view with a note
    /// left one behind. What is hooked to it is unhooked. That no card stays is <c>--check switch</c>'s.
    /// </summary>
    [Fact]
    public void S23910_everything_hooked_to_the_text_control_is_unhooked()
    {
        var folder = Path.GetDirectoryName(RepoFiles.Source("NotesView.cs"))!;
        var code = File.ReadAllText(Path.Combine(folder, "NotesView.cs")) + File.ReadAllText(Path.Combine(folder, "MarkdownEditor.cs"));
        var hooked = System.Text.RegularExpressions.Regex.Matches(code, @"\bbox\.(\w+) \+= ([^;]+);").Select(m => (Event: m.Groups[1].Value, Handler: m.Groups[2].Value)).ToList();
        Assert.NotEmpty(hooked);
        Assert.All(hooked, h => Assert.Matches($@"(?i)\bbox\.{h.Event} -= {System.Text.RegularExpressions.Regex.Escape(h.Handler)};", code));
    }
}
