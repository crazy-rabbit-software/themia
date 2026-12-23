using Themia.Core.Model;
using Themia.Core.Notes;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-20847] What a note shows at every size.</summary>
public sealed class NoteFormsTests
{
    [Theory]
    [InlineData(20, 20, NoteForm.Alone)]
    [InlineData(600, 20, NoteForm.Alone)]
    [InlineData(60, 160, NoteForm.Alone)]
    [InlineData(160, 60, NoteForm.Text)]
    [InlineData(110, 60, NoteForm.Alone)]
    [InlineData(110, 100, NoteForm.Text)]
    [InlineData(120, 240, NoteForm.Titled)]
    [InlineData(160, 80, NoteForm.Titled)]
    [InlineData(300, 230, NoteForm.Titled)]
    public void S20847_the_bar_goes_before_the_text_and_the_first_line_stays(double w, double h, NoteForm form)
        => Assert.Equal(form, NoteForms.Fit(new HeadConfig(), w, h));

    [Fact]
    public void S20847_the_text_starts_where_a_list_does_under_a_bar_and_in_the_inset_without_one()
    {
        Assert.Equal(5, NoteForms.TopOf(new HeadConfig(), bar: true));
        Assert.Equal(12, NoteForms.TopOf(new HeadConfig(), bar: false));
        Assert.Equal(12, NoteForms.TopOf(new HeadConfig { Place = HeadPlace.Bottom }, bar: true));
    }

    [Theory]
    [InlineData("\n\n# **Groceries**\n- [ ] Bread", "Groceries")]
    [InlineData("- [x] Oat milk", "Oat milk")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void S20847_the_headline_is_the_first_line_with_words_without_its_marks(string? text, string line)
        => Assert.Equal(line, NoteSearch.FirstLine(text));
}
