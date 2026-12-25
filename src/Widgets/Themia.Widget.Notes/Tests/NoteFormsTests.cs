using Themia.Core.Model;
using Themia.Core.Notes;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-21721] The forms of a note by its card.</summary>
public sealed class NoteFormsTests
{
    private const string Hint = "Type your notes here…";

    /// <summary>A text's width near enough for a rule: half its size a letter.</summary>
    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize / 2);

    private static NoteSaid Said(string note = "- [x] Oat milk\n- [ ] Coffee beans\n- [ ] Flowers for Mia\n- [ ] Bread", string name = "Groceries", bool unsaved = false)
        => NoteSaid.Of(name, NoteReading.Of(note, name), unsaved, Hint);

    private static NotePlan Lay(double w, double h, NoteSaid? said = null, bool bare = false, Func<string, TypeStep, double>? wide = null)
        => NoteForms.Lay(NoteForms.Fit(new HeadConfig(), w, h), said ?? Said(), w, h, bare, wide ?? Wide);

    [Theory]
    [InlineData(20, 20, NoteForm.Count)]
    [InlineData(40, 600, NoteForm.Count)]
    [InlineData(80, 20, NoteForm.Line)]
    [InlineData(150, 50, NoteForm.Line)]
    [InlineData(300, 30, NoteForm.Line)]
    [InlineData(60, 60, NoteForm.Pile)]
    [InlineData(90, 400, NoteForm.Pile)]
    [InlineData(110, 60, NoteForm.Row)]
    [InlineData(300, 60, NoteForm.Row)]
    [InlineData(100, 90, NoteForm.Text)]
    [InlineData(150, 400, NoteForm.Text)]
    [InlineData(160, 90, NoteForm.Page)]
    [InlineData(800, 800, NoteForm.Page)]
    public void S21721_the_form_is_the_cards_shape(double w, double h, NoteForm form) => Assert.Equal(form, NoteForms.Fit(new HeadConfig(), w, h));

    [Fact]
    public void S23544_a_card_with_room_for_lines_has_the_text_and_every_larger_one_too()
    {
        static bool Text(double w, double h) => NoteForms.Fit(new HeadConfig(), w, h) is NoteForm.Page or NoteForm.Text;
        for (var w = 20.0; w <= 400; w += 10)
        {
            for (var h = 20.0; h <= 400; h += 10)
            {
                Assert.Equal(w >= 100 && h >= 90, Text(w, h));
            }
        }
    }

    [Fact]
    public void S21721_a_small_card_says_the_name_what_is_left_and_the_open_tasks()
    {
        Assert.Equal(["3"], Words(Lay(20, 20)));
        Assert.Equal(["3 left"], Words(Lay(40, 20)));
        Assert.Equal(["Groceries", "3"], Words(Lay(80, 20)));
        Assert.Equal(["3 left", "Coffee beans"], Words(Lay(60, 60)));
        Assert.Equal(["Groceries", "3", "Coffee beans"], Words(Lay(80, 60)));
        Assert.Equal(["Groceries", "Coffee beans, Flowers for Mia, Bread", "3 left"], Words(Lay(300, 30)));
        Assert.Equal(["3 left", "Groceries", "Coffee beans, Flowers for Mia, Bread"], Words(Lay(300, 60)));
    }

    [Fact]
    public void S21721_a_note_without_tasks_shows_its_first_lines_and_no_count()
    {
        var said = Said("The key hangs in the shed.\nMarch");
        Assert.Equal(["G"], Words(Lay(20, 20, said)));
        Assert.Equal(["Groceries", "The key hangs in the shed., March"], Words(Lay(300, 60, said)));
    }

    [Fact]
    public void S21721_a_name_too_long_to_be_known_by_gives_its_place_to_what_is_left()
    {
        var said = Said(name: "Refurbishment");
        Assert.Equal(["3 left"], Words(Lay(60, 20, said)));
        Assert.Equal(["Refurbishment", "3"], Words(Lay(80, 20, said)));
        Assert.Equal(["Coffee beans"], Words(Lay(60, 60, Said("Coffee beans", "WWWWWWWWWWWWWWW"), wide: (t, s) => t.Contains('W', StringComparison.Ordinal) ? 200 : Wide(t, s))));
    }

    [Fact]
    public void S21721_a_task_whole_in_a_narrow_card_is_whole_in_the_next_form()
    {
        foreach (var (w, h) in new[] { (90.0, 90.0), (90, 100) })
        {
            Assert.Equal(2, Lay(w, h).Texts.Single(t => t.Words == "Flowers for Mia").Rows);
        }
    }

    [Fact]
    public void S21721_a_note_with_nothing_left_keeps_its_name_in_the_narrowest_card_with_lines()
    {
        // As wide as Segoe draws it: 46 in Caption, more than 60 less two insets of 8.
        static double Real(string text, TypeStep step) => text == "Plumber" ? 46 : Wide(text, step);
        Assert.Contains("Plumber", Words(Lay(60, 50, Said("The plumber comes", "Plumber"), wide: Real)));
        Assert.Contains("Plumber", Words(Lay(60, 60, Said("The plumber comes", "Plumber"), wide: Real)));
    }

    [Fact]
    public void S21721_a_task_is_whole_on_as_many_lines_as_it_needs_while_the_card_reaches()
    {
        var plan = Lay(90, 200, Said("- [ ] Mend the gate by the compost heap\n- [ ] Bread"));
        var mend = plan.Texts.Single(t => t.Words.StartsWith("Mend", StringComparison.Ordinal));
        Assert.Equal((3, 48), (mend.Rows, mend.Box.Height));
        Assert.Equal(mend.Box.Y + 52, plan.Texts[^1].Box.Y);
        Assert.Equal(2, Lay(90, 70, Said("- [ ] Mend the gate by the compost heap")).Texts[^1].Rows);
    }

    [Theory]
    [InlineData("Groceries", "- [x] Oat milk\n- [ ] Coffee beans\n- [ ] Flowers for Mia\n- [ ] Bread")]
    [InlineData("Things to do before we go", "- [ ] Coffee beans\n- [ ] Flowers for Mia")]
    [InlineData("Allotment", "- [ ] Mend the gate by the compost heap\n- [ ] Ask about the shared mower")]
    [InlineData("Plumber", "The plumber comes on Thursday between eight and ten.\nThe key is with the neighbours.")]
    [InlineData("Plumber", "")]
    public void S21721_a_larger_card_keeps_every_word_a_smaller_one_says(string name, string note)
    {
        foreach (var (unsaved, bare) in new[] { (false, false), (true, false), (false, true), (true, true) })
        {
            var said = Said(note, name, unsaved);
            HashSet<string> Says(double w, double h)
            {
                var plan = Lay(w, h, said, bare);
                var facts = said.Words.Where(line => plan.Texts.Any(t => t.Words.Contains(line, StringComparison.Ordinal))).Take(1).ToHashSet(StringComparer.Ordinal);
                if (plan.Texts.Any(t => t.Words == name))
                {
                    facts.Add("the name");
                }

                if (plan.Warning.Width > 0 || plan.Texts.Any(t => t.Words.Split(' ')[0] == $"{said.Left}"))
                {
                    facts.Add("what is left, or the warning");
                }

                return facts;
            }

            for (var w = 20.0; w <= 800; w += 10)
            {
                for (var h = 20.0; h <= 800; h += 10)
                {
                    var small = Says(w, h);
                    foreach (var (lw, lh) in new[] { (w + 10, h), (w, h + 10) }.Where(b => NoteForms.Fit(new HeadConfig(), b.Item1, b.Item2) is not (NoteForm.Page or NoteForm.Text)))
                    {
                        Assert.True(small.IsSubsetOf(Says(lw, lh)), $"{name} {w}x{h} [{string.Join(", ", small)}] then {lw}x{lh} [{string.Join(", ", Says(lw, lh))}]");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21721_the_hint_of_an_empty_note_is_whole_or_not_there()
    {
        foreach (var (hint, wide) in new (string, Func<string, TypeStep, double>)[] { (Hint, Wide), ("Schreibe hier deine Notizen...", (t, s) => Math.Ceiling(t.Length * s.FontSize * 0.47)) })
        {
            var said = NoteSaid.Of("Ideas", [], false, hint);
            for (var w = 20.0; w <= 400; w += 10)
            {
                for (var h = 20.0; h <= 260; h += 10)
                {
                    foreach (var text in Lay(w, h, said, wide: wide).Texts.Where(t => t.Words == hint))
                    {
                        // Broken between words into the rows it has, none of them wider than the room.
                        var (rows, line) = (1, string.Empty);
                        foreach (var word in hint.Split(' '))
                        {
                            Assert.True(wide(word, text.Step) <= text.Box.Width, $"{w}x{h}");
                            var longer = line.Length == 0 ? word : line + ' ' + word;
                            (rows, line) = wide(longer, text.Step) <= text.Box.Width ? (rows, longer) : (rows + 1, word);
                        }

                        Assert.True(rows <= text.Rows && text.Box.Height >= rows * text.Step.LineHeight, $"{w}x{h}");
                    }
                }
            }
        }

        Assert.Equal(["Ideas"], Words(Lay(60, 60, NoteSaid.Of("Ideas", [], false, Hint))));
        Assert.Contains(Hint, Words(Lay(130, 70, NoteSaid.Of("Ideas", [], false, Hint))));
    }

    [Fact]
    public void S21721_a_short_name_stands_whole_where_nothing_is_left()
    {
        var said = Said("Just words", "Ideas");
        Assert.Equal(["I"], Words(Lay(20, 20, said)));
        Assert.Equal(["Ideas"], Words(Lay(40, 20, said)));
    }

    [Theory]
    [InlineData("Groceries")]
    [InlineData("Tea")]
    [InlineData("Things for the week")]
    public void S21721_a_first_task_whole_in_a_low_card_is_whole_in_every_wider_one(string name)
    {
        var said = Said("- [ ] Coffee beans\n- [ ] Flowers for Mia\n- [ ] Bread", name);
        for (var h = 20.0; h < 90; h += 10)
        {
            var whole = false;
            for (var w = 60.0; w <= 800; w += 10)
            {
                var plan = Lay(w, h, said);
                var stands = plan.Texts.Any(t => t.Words.Contains("Coffee beans", StringComparison.Ordinal)
                    && Wide(t.Words[..(t.Words.IndexOf("Coffee beans", StringComparison.Ordinal) + 12)], t.Step) <= t.Box.Width * t.Rows);
                Assert.True(stands || !whole, $"{w}x{h}");
                whole |= stands;
            }

            Assert.True(whole);
        }
    }

    [Theory]
    [InlineData(300, false, 90, false)]
    [InlineData(300, false, 200, true)]
    [InlineData(190, false, 200, false)]
    [InlineData(200, true, 130, false)]
    public void S21723_a_name_gives_way_to_the_buttons_only_where_it_never_stood_beside_them(double width, bool bare, double name, bool cut)
    {
        Assert.Equal(cut, NoteForms.NameCut(width, bare, name));
        for (var w = NoteForms.ButtonsLeast; w <= 800; w += 10)
        {
            Assert.Equal(NoteForms.NameCut(NoteForms.ButtonsLeast, bare, name), NoteForms.NameCut(w, bare, name));
        }
    }

    [Fact]
    public void S21721_a_done_task_is_never_told_as_one_to_do_and_an_empty_note_gives_its_hint()
    {
        Assert.Equal(["Groceries"], Words(Lay(110, 60, Said("- [x] Oat milk"))));
        Assert.Equal(["Groceries", Hint], Words(Lay(150, 80, Said(""))));
    }

    [Fact]
    public void S21721_the_warning_stands_in_the_counts_place()
    {
        foreach (var (w, h) in new[] { (20.0, 20.0), (80, 20), (60, 60), (110, 60), (300, 30), (300, 60) })
        {
            var plan = Lay(w, h, Said(unsaved: true));
            Assert.Equal((16, 16), (plan.Warning.Width, plan.Warning.Height));
            Assert.DoesNotContain(plan.Texts, t => t.Words is "3" or "3 left");
            Assert.All(plan.Texts, t => Assert.False(Meet(t.Box, plan.Warning), $"{w}x{h}"));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21721_at_every_size_the_parts_stand_whole_inside_apart_and_on_the_type_steps(bool bare)
    {
        foreach (var said in new[] { Said(), Said("Just words"), Said(name: "A name far longer than any small card is wide, by a good deal"), Said("") })
        {
            for (var w = 20.0; w <= 800; w += 10)
            {
                for (var h = 20.0; h <= 800; h += 10)
                {
                    var plan = Lay(w, h, said, bare);
                    var at = $"{plan.Form} {w}x{h}";
                    if (plan.Form is NoteForm.Page or NoteForm.Text)
                    {
                        Assert.Empty(plan.Texts);
                        continue;
                    }

                    Assert.True(plan.Texts.Count > 0, at);
                    foreach (var text in plan.Texts)
                    {
                        var box = text.Box;
                        Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= w && box.Y + box.Height <= h, at);
                        Assert.True(box is { Width: > 0, Height: > 0 } && Whole(box.X) && Whole(box.Y) && Whole(box.Width), at);
                        Assert.Contains(text.Step.FontSize, new[] { 12.0, 14 });
                        Assert.All(plan.Texts.Where(o => o != text), o => Assert.False(Meet(box, o.Box), at));
                    }

                    // The same air at both sides.
                    if (plan.Form != NoteForm.Count)
                    {
                        Assert.Equal(plan.Texts.Min(t => t.Box.X), bare ? 0 : plan.Texts.Min(t => t.Box.X));
                        Assert.True(plan.Texts.Max(t => t.Box.X + t.Box.Width) <= w - plan.Texts.Min(t => t.Box.X), at);
                    }
                }
            }
        }
    }

    [Fact]
    public void S21721_within_a_form_a_larger_card_never_says_less_nor_smaller()
    {
        for (var w = 20.0; w <= 300; w += 10)
        {
            for (var h = 20.0; h <= 300; h += 10)
            {
                var plan = Lay(w, h);
                foreach (var larger in new[] { Lay(w + 10, h), Lay(w, h + 10) }.Where(p => p.Form == plan.Form && p.Form is not (NoteForm.Page or NoteForm.Text)))
                {
                    Assert.True(larger.Texts.Count >= plan.Texts.Count, $"{plan.Form} {w}x{h}");
                    // A narrow card's name and number are a line's, once both stand.
                    Assert.True(plan.Form == NoteForm.Pile || larger.Texts.Max(t => t.Step.FontSize) >= plan.Texts.Max(t => t.Step.FontSize), $"{plan.Form} {w}x{h}");
                }
            }
        }
    }

    [Fact]
    public void S21710_the_text_stands_in_the_cards_inset()
    {
        Assert.Equal((12, 4), NoteForms.PageInset(new HeadConfig(), bar: true, bare: false));
        Assert.Equal((0, 4), NoteForms.PageInset(new HeadConfig(), bar: true, bare: true));
        Assert.Equal((12, 10), NoteForms.PageInset(new HeadConfig { Place = HeadPlace.Hidden }, bar: false, bare: false));
    }

    [Fact]
    public void S21723_the_bars_words_stand_whole_or_not_at_all()
    {
        Assert.True(NoteForms.Holds(300, false, 62, 32, 3));
        Assert.False(NoteForms.Holds(180, false, 62, 32, 3));
        Assert.False(NoteForms.Holds(300, false, 200, 32, 3));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void S1362_a_note_not_saved_says_so_in_words_or_by_its_glyph_at_every_width(bool rolls, bool bare)
    {
        // The words the note gives its bar are words the bar shows: else neither they nor the glyph, which stands only without them, would.
        const string Words = "Not saved, trying again";
        var phrase = Wide(Words, FamilyType.Caption);
        LinePart[] parts = [new(LinePartKind.Button, FamilyShape.LineButton), new(LinePartKind.Button, FamilyShape.LineButton)];
        var button = FamilyShape.LineButton - HeadLayout.Overhang(bare);
        var search = button + HeadLayout.PartGap - HeadLayout.ButtonOverhang;
        var chevron = rolls ? FamilyShape.LineButton : 0;
        foreach (var name in new[] { "Hi", "Groceries", "A note with a rather long name" })
        {
            var title = Wide(name, FamilyType.BodyStrong);
            var said = 0;
            for (var width = 100; width <= 420; width++)
            {
                var words = NotePhrase.Bar(width, 3, null, DateTimeOffset.UnixEpoch, unsaved: true, _ => NoteForms.Holds(width, bare, title, phrase, rolls ? 4 : 3));
                if (words.Length == 0)
                {
                    continue;
                }

                var room = width - CardForms.Side(bare) - HeadLayout.SideInset(bare);
                var nameFirst = width >= NoteForms.ButtonsLeast;
                var folds = HeadForms.Folds(room, search, chevron, button, lead: false, nameFirst);
                var shown = LineRules.Shown(folds.Width, title, parts, [true, true], nameFirst, folds.Labels, HeadForms.PhraseGap + phrase);
                Assert.All(shown, Assert.True);
                var bar = HeadForms.Say(room, title, 0, 2 * FamilyShape.LineButton, search, chevron, [phrase], figure: false);
                Assert.True(bar.Phrase == 0 && bar.Line.Search && bar.Line.Chevron == rolls, $"{name} {width}: neither the words nor the glyph");
                said++;
            }

            Assert.True(said > 0 || name.Length > 9, name);
        }
    }

    private static IEnumerable<string> Words(NotePlan plan) => plan.Texts.Select(t => t.Words);

    private static bool Whole(double value) => Math.Abs(value - Math.Round(value)) < 0.001;

    private static bool Meet(GraphBox a, GraphBox b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    [Theory]
    [InlineData(1920, 660)]
    [InlineData(1001, 200)]
    [InlineData(600, FamilySpace.S6)]
    [InlineData(0, FamilySpace.S6)]
    public void S23715_the_note_full_screen_is_a_column_in_the_middle(double width, double side)
        => Assert.Equal(side, NoteForms.FullInset(width));
}
