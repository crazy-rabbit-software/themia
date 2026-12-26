using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22110] [S-22111] The small forms every list shares: which form a box takes, what stands in it, and that a larger one never says less.</summary>
public sealed class ListFaceTests
{
    /// <summary>Half a letter's size each, a strong one a little more: what matters is the rule, not the font.</summary>
    private static readonly ItemMeasure Measure = new(
        (text, step) => Math.Ceiling(text.Length * step.FontSize * (step.SemiBold ? 0.54 : 0.5)),
        step => step.LineHeight * 0.75);

    private static readonly string[] Names = ["Sam Porter", "Bea", "Contoso Travel", "Noor Haddad", "Jo", "Kim", "Lee", "Max"];

    private static ItemFact Fact(string text) => new(text);

    /// <summary>One of each kind of list, by what it hands over.</summary>
    private static IEnumerable<(string Kind, ListFace Face)> Kinds()
    {
        yield return ("tasks", new() { Answer = new("1 late", "1", "late", ColourRole.Critical), First = new("Send the invoice to the accountant before noon") { End = Fact("1 day late"), Lead = ItemLeadKind.Mark }, Others = Names, Foot = 30 });
        yield return ("news", new() { Answer = new("5 today", "5", "today"), First = new("Harbour reopens after the storm as ferries resume their winter timetable") { End = Fact("6m"), EndFrom = 160, Second = Fact("World News"), Sentence = true }, Others = Names, Row = 60 });
        yield return ("mail", new() { Answer = new("128 unread", "128", "unread"), First = new("Ada Lovelace") { End = Fact("Dec 14"), EndFrom = 160, EndWaits = true, Second = Fact("The engine is ready") }, Others = Names, Row = 40 });
        yield return ("clipboard", new() { First = new("Meet at the north gate at ten, bring the tickets") { End = Fact("2m"), Second = Fact("Ready to paste"), Sentence = true, Strong = true }, Others = Names, Glyph = "x" });
        yield return ("people", new() { First = new("Katherine Johnson-Whitfield") { Short = ["Katherine", "KJ"], End = Fact("+1 555 010 9988"), EndFrom = 240, Second = Fact("Northwind"), Lead = ItemLeadKind.Person }, Others = Names });
        yield return ("phones", new() { First = new("Ada Lovelace") { Short = ["Ada", "AL"], End = Fact("now"), Second = Fact("+1 555 010 9988") with { Uncut = true }, Lead = ItemLeadKind.Person }, Others = Names });
        yield return ("callers", new() { First = new("Ada Lovelace") { Short = ["Ada", "AL"], Second = Fact("555 0109") with { Uncut = true }, Lead = ItemLeadKind.Person }, Others = Names });
        yield return ("batteries", new() { Reading = new("Surface Slim Pen", "18 %", "18", ColourRole.Caution) { Short = ["Pen"], Level = 0.18, Note = "Low" }, Others = Names, Row = 60 });
        yield return ("no battery", new() { Answer = new("2 connected", "2", "connected"), Row = 60 });
        yield return ("drives", new() { Reading = new("D:", "95 %", "95") { Level = 0.95 }, Others = Names, Row = 40 });
        yield return ("adapters", new() { Reading = new("Wi-Fi", "3.4 MB/s", "3.4") { Note = "Down" }, Others = Names });
        yield return ("a long reading", new() { Reading = new("Ethernet 2", "1,024.5 MB/s", "1k") { Level = 0.5, Note = "Down" }, Others = Names });
        yield return ("another language", new() { Answer = new("12 überfällig", "12", "überfällig", ColourRole.Critical), First = new("Rechnung") { End = Fact("1 Tag zu spät"), EndFrom = 160, Second = Fact("Arbeit") }, Others = Names, Row = 40, Foot = 30 });
        yield return ("programs", new() { Answer = new("10 new", "10", "new"), First = new("Outlook") { End = Fact("4m"), Second = Fact("Two messages"), Lead = ItemLeadKind.Picture }, Others = Names, Row = 60 });
        yield return ("files", new() { First = new("Onboarding flow v3") { End = Fact("18m"), EndFrom = 160, Second = Fact("Documents"), Lead = ItemLeadKind.Picture, Strong = true }, Others = Names, Row = 40, Glyph = "x" });
        yield return ("empty", new() { Answer = new("0 today", "0", "today") });
        yield return ("nothing", new() { Glyph = "x" });
    }

    [Theory]
    [InlineData(20, 20, ListFaceForm.Word)]
    [InlineData(50, 400, ListFaceForm.Word)]
    [InlineData(190, 50, ListFaceForm.Word)]
    [InlineData(200, 50, ListFaceForm.Line)]
    [InlineData(60, 60, ListFaceForm.Stamp)]
    [InlineData(100, 800, ListFaceForm.Stamp)]
    [InlineData(110, 60, ListFaceForm.Strip)]
    [InlineData(800, 90, ListFaceForm.Strip)]
    [InlineData(110, 100, ListFaceForm.Tile)]
    [InlineData(150, 190, ListFaceForm.Tile)]
    [InlineData(160, 100, ListFaceForm.List)]
    [InlineData(110, 200, ListFaceForm.List)]
    public void S22110_the_box_alone_picks_the_form(double width, double height, ListFaceForm form)
        => Assert.Equal(form, ListFaces.Form(width, height));

    [Fact]
    public void S22110_a_small_card_never_breaks_a_word_inside()
    {
        foreach (var name in new[] { "Northwind", "Onboarding flow v3", "Alex Morgan" })
        {
            foreach (var lead in new[] { ItemLeadKind.None, ItemLeadKind.Mark, ItemLeadKind.Picture })
            {
                var face = new ListFace { First = new ListFaceItem(name) { Lead = lead } };
                foreach (var width in Enumerable.Range(2, 20).Select(w => w * 10.0))
                {
                    foreach (var height in Enumerable.Range(2, 18).Select(h => h * 10.0))
                    {
                        Assert.All(ListFaces.Lay(face, width, height, Measure).Where(p => p.Lines > 1), p => Assert.False(Measure.Breaks(p.Words!.Text, p.Step, p.Box.Width), $"{name} {lead} at {width}x{height}"));
                    }
                }
            }
        }
    }

    /// <summary>The letters of a name that are drawn: its lines filled word by word, the last cut.</summary>
    private static int Letters(ListFacePiece piece)
    {
        var (text, letter) = (piece.Words!.Text, Measure.Wide("nnnnnnnnnn", piece.Step) / 10);
        var most = (int)(piece.Box.Width / letter);
        var from = 0;
        for (var line = 1; line < piece.Lines && text.Length - from > most; line++)
        {
            var space = text.LastIndexOf(' ', Math.Min(text.Length - 1, from + most), most);
            Assert.True(space > from, $"{text} is broken inside a word at {piece.Box}");
            from = space + 1;
        }

        return text.Length - from <= most ? text.Length : from + most - 1;
    }

    [Theory]
    [InlineData("Northwind")]
    [InlineData("Onboarding flow v3")]
    [InlineData("Quarterly budget numbers")]
    public void S22110_a_larger_card_of_files_never_says_less_of_the_first_ones_name(string name)
    {
        foreach (var second in new[] { null, Fact("Documents") })
        {
            var face = new ListFace { First = new ListFaceItem(name) { Lead = ItemLeadKind.Picture, Second = second }, Others = Names, Row = second is null ? 30 : 40, Glyph = "x" };
            var said = new Dictionary<(int W, int H), int>();
            for (var width = 60; width < 160; width += 5)
            {
                for (var height = 30; height <= 160; height += 10)
                {
                    var pieces = ListFaces.Lay(face, width, height, Measure);
                    var at = said[(width, height)] = pieces.Where(p => p.At == ListFaceAt.Name).Select(Letters).DefaultIfEmpty(0).Single();
                    Assert.True(at >= said.GetValueOrDefault((width - 5, height)) && at >= said.GetValueOrDefault((width, height - 10)), $"{width}x{height}: {at} letters of {name}");

                    // In the middle both ways.
                    var (top, foot) = (pieces.Min(p => p.Box.Y), pieces.Max(p => p.Box.Y + p.Box.Height));
                    Assert.True(Math.Abs(top - (height - foot)) <= 1, $"{width}x{height}: {top} over it, {height - foot} under it");
                    Assert.All(pieces, p => Assert.Equal(width / 2.0, p.Box.X + (p.Box.Width / 2), 0.5));
                }
            }

            Assert.Equal(name.Length, said[(110, 100)]);
        }
    }

    [Fact]
    public void S22111_in_a_narrow_strip_the_first_ones_end_costs_its_name_nothing()
    {
        var face = new ListFace { First = new("Onboarding flow v3") { End = Fact("18m"), EndFrom = 160, Second = Fact("Documents"), Lead = ItemLeadKind.Picture, Strong = true }, Others = Names, Row = 40 };
        for (var width = 160; width < 240; width += 5)
        {
            foreach (var height in new[] { 60, 70, 80, 90 })
            {
                var pieces = ListFaces.Lay(face, width, height, Measure);
                GraphBox At(ListFaceAt at) => pieces.Single(p => p.At == at).Box;
                Assert.Equal(width - 12, At(ListFaceAt.Name).X + At(ListFaceAt.Name).Width);
                Assert.Equal(At(ListFaceAt.Second).Y, At(ListFaceAt.End).Y);
                Assert.True(At(ListFaceAt.Second).X + At(ListFaceAt.Second).Width < At(ListFaceAt.End).X);

                var (top, foot) = (pieces.Min(p => p.Box.Y), pieces.Max(p => p.Box.Y + p.Box.Height));
                Assert.True(Math.Abs(top - (height - foot)) <= 1, $"{width}x{height}: {top} over it, {height - foot} under it");
            }
        }
    }

    [Fact]
    public void S22111_a_strip_without_an_answer_stands_in_the_middle_of_its_card()
    {
        foreach (var (kind, face) in Kinds().Where(k => k.Face is { Answer: null, Reading: null, First: not null }))
        {
            foreach (var (width, height) in from w in new[] { 160, 200, 300, 400 } from h in new[] { 60, 70, 80, 90 } select (w, h))
            {
                var pieces = ListFaces.Lay(face, width, height, Measure);
                var (top, foot) = (pieces.Min(p => p.Box.Y), pieces.Max(p => p.Box.Y + p.Box.Height));
                Assert.True(Math.Abs(top - (height - foot)) <= 1, $"{kind} {width}x{height}: {top} over it, {height - foot} under it");
            }
        }
    }

    [Fact]
    public void S22111_from_100_wide_a_stamps_words_keep_the_cards_inset_and_its_room_never_shrinks()
    {
        foreach (var (kind, face) in Kinds())
        {
            var room = 0.0;
            for (var width = 60; width < 110; width++)
            {
                var pieces = ListFaces.Lay(face, width, 150, Measure).Where(p => p.At is not (ListFaceAt.Lead or ListFaceAt.Glyph)).ToList();
                if (width >= 100)
                {
                    Assert.All(pieces, p => Assert.True(p.Box.X == 12 && p.Box.X + p.Box.Width == width - 12, $"{kind} {width}: {p.At} {p.Box}"));
                }

                var wide = pieces.Where(p => p.At == ListFaceAt.Name).Select(p => p.Box.Width).DefaultIfEmpty(0).First();
                Assert.True(wide >= room, $"{kind} {width}: {wide} after {room}");
                room = Math.Max(room, wide);
            }
        }
    }

    [Fact]
    public void S22111_the_mark_of_a_failed_refresh_stands_beside_the_answer_at_every_size_that_has_room_for_one()
    {
        foreach (var (kind, face) in Kinds().Where(k => k.Face is { Answer: not null, First: not null }))
        {
            for (var width = 110; width < 160; width += 5)
            {
                for (var height = 60; height <= 160; height += 10)
                {
                    Assert.True(ListFaces.Mark(face, width, height, Measure, 24) is not null, $"{kind} {width}x{height}");

                    // What it takes is a step of type or the answer's word, never the figure, the item or the items after it.
                    var (with, without) = (ListFaces.Lay(face, width, height, Measure, 24), ListFaces.Lay(face, width, height, Measure));
                    Assert.Contains(with, p => p.At is ListFaceAt.Answer or ListFaceAt.Figure);
                    Assert.Equal(without.Count(p => p.At is ListFaceAt.Name or ListFaceAt.Other), with.Count(p => p.At is ListFaceAt.Name or ListFaceAt.Other));
                }
            }
        }

        // 62 wide beside the mark: "10 unread" is 69 in Body and 59 in Caption.
        var mail = new ListFace { Answer = new("10 unread", "10", "unread"), First = new("Ada Lovelace"), Others = Names };
        var answer = ListFaces.Lay(mail, 110, 60, Measure, 24).Single(p => p.At == ListFaceAt.Answer);
        Assert.Equal(FamilyType.Caption.FontSize, answer.Step.FontSize);
        Assert.Equal(FamilyType.BodyStrong.FontSize, ListFaces.Lay(mail, 110, 60, Measure).Single(p => p.At == ListFaceAt.Answer).Step.FontSize);
    }

    /// <summary>WR-194: a narrow card of copied texts is the list's rows, 30 apart from the top.</summary>
    [Fact]
    public void S24060_a_narrow_card_of_texts_is_the_same_rows()
    {
        var face = new ListFace { First = new("Room 4.12") { Sentence = true, End = Fact("2m") }, Others = ["lumen.example", "bea@example.com"], Glyph = "x" };
        var rows = ListFaces.Lay(face, 60, 160, Measure);
        Assert.Equal(["Room 4.12", "lumen.example", "bea@example.com"], rows.Select(r => r.Words!.Text));
        Assert.Equal([7.0, 37, 67], rows.Select(r => r.Box.Y));
        Assert.All(rows, r => Assert.Equal((4.0, InkAlign.Start), (r.Box.X, r.Align)));
        Assert.Equal(2, ListFaces.Lay(face, 60, 60, Measure).Count);
        Assert.Single(ListFaces.Lay(face, 60, 30, Measure));

        // Where not one word stands, how many there are; the glyph for none.
        var counted = face with { Counts = ["3 items", "3"] };
        Assert.Equal(["3", "3 items"], new[] { 20.0, 50 }.Select(w => Assert.Single(ListFaces.Lay(counted, w, 20, Measure)).Words!.Text));
        Assert.Equal(ListFaceAt.Glyph, Assert.Single(ListFaces.Lay(face, 20, 20, Measure)).At);

        // At 100 the rows themselves stand, on Body: no letter fewer than at 99.
        Assert.True(ListFaces.Lay(face, 99, 60, Measure)[0].Box.Width / FamilyType.Caption.FontSize <= (100 - (2 * FamilySpace.Inset)) / FamilyType.Body.FontSize);
    }

    /// <summary>WR-158: a narrow tall card says the headline, not its count alone.</summary>
    [Fact]
    public void S22110_a_narrow_tall_card_says_the_first_headline_under_the_count()
    {
        ListFacePiece? Told(string headline, double height)
            => ListFaces.Lay(new ListFace { Answer = new("5 today", "5", "today"), First = new(headline) { Sentence = true }, Others = Names }, 60, height, Measure).SingleOrDefault(p => p.At == ListFaceAt.Name);
        Assert.Equal(4, Told("Ferry to run all day in May", 160)?.Lines);
        Assert.True(Told("Ferry to run all day in May", 100)?.Lines is 2 or 3);
        Assert.Equal(1, Told("Underground lines reopen", 160)?.Lines);
        Assert.Null(Told("Ferry to run all day in May", 90));
    }

    [Fact]
    public void S22110_a_list_that_runs_across_is_a_tile_until_two_of_its_items_stand_beside_one_another()
    {
        Assert.Equal((ListFaceForm.Tile, ListFaceForm.List), (ListFaces.Form(120, 240, across: true), ListFaces.Form(120, 240)));
        Assert.Equal(ListFaceForm.List, ListFaces.Form(160, 100, across: true));
        var face = new ListFace { First = new ListFaceItem("Alex Morgan"), Others = ["Ana Silva", "Bea Lindqvist", "Dana Ruiz", "Fatima Haddad"], Across = true };

        // A higher tile names no fewer.
        int Named(double height) => ListFaces.Lay(face, 120, height, Measure).Count(p => p.At is ListFaceAt.Name or ListFaceAt.Other);
        Assert.True(Named(240) >= Named(160) && Named(160) > 1);
    }

    /// <summary>What a card says by the names of its facts; in the list, all of the first item and the items its height shows whole.</summary>
    private static IEnumerable<string> Says(ListFace face, double width, double height, double status = 0)
    {
        if (ListFaces.Form(width, height) == ListFaceForm.List)
        {
            // The title bar that joins the copied texts' rows takes the room of one ([S-22720], [S-24060]): that one is counted as said.
            var bar = face is { Answer: null, First.Sentence: true } ? 1 : 0;
            return ["the answer", "its word", "the first", "its level", "its note", "its end", "its second line", .. Enumerable.Range(0, Math.Max(0, (int)((height - 30 - face.Foot) / face.Row) - 1 + bar)).Select(i => $"item {i}")];
        }

        // The copied texts are their rows there ([S-24060]).
        if (face is { Answer: null, First.Sentence: true } && HeadForms.HoldsRow(width, height))
        {
            return ["the first", .. width >= 160 ? new[] { "its end" } : [], .. Enumerable.Range(0, (int)(height / 30) - 1).Select(i => $"item {i}")];
        }

        return ListFaces.Lay(face, width, height, Measure, status).SelectMany(p => p.At switch
        {
            ListFaceAt.Answer => ["the answer", "its word"],
            ListFaceAt.Figure => ["the answer"],
            ListFaceAt.Word => ["its word"],
            ListFaceAt.Name => ["the first"],
            ListFaceAt.End => ["its end"],
            ListFaceAt.Level => ["its level"],
            ListFaceAt.Note => ["its note"],
            ListFaceAt.Second => ["its second line"],
            ListFaceAt.Other => [$"item {p.Index}"],
            _ => (string[])[],
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(24)]
    public void S22111_a_box_that_contains_another_says_all_of_it_across_the_forms_and_into_the_list(double status)
    {
        foreach (var (kind, face) in Kinds())
        {
            // The mark may take the count's word where an item stands under it, never the count.
            BoxWalk.Contain(kind, (w, h) => Says(face, w, h, status).Where(s => status == 0 || s != "its word"));
        }
    }

    private static IEnumerable<(string At, ListFace Face, double Width, double Height, IReadOnlyList<ListFacePiece> Pieces)> Every(double status)
        => from kind in Kinds()
           from width in Enumerable.Range(2, 79).Select(i => i * 10.0).Concat([59, 109, 159, 199])
           from height in Enumerable.Range(2, 19).Select(i => i * 10.0).Concat([53, 54, 99])
           let pieces = ListFaces.Lay(kind.Face, width, height, Measure, status)
           select ($"{kind.Kind} {width}x{height} a mark {status}", kind.Face, width, height, pieces);

    [Theory]
    [InlineData(0)]
    [InlineData(24)]
    public void S22111_every_part_stands_whole_inside_its_card_over_nothing_else_and_only_a_name_is_cut(double status)
    {
        foreach (var (at, face, width, height, pieces) in Every(status))
        {
            Assert.True(pieces.Count > 0 || ListFaces.Form(width, height) == ListFaceForm.List, $"{at}: nothing");
            for (var i = 0; i < pieces.Count; i++)
            {
                var (part, box) = (pieces[i], pieces[i].Box);
                Assert.True(box == new GraphBox(Math.Round(box.X), Math.Round(box.Y), Math.Round(box.Width), Math.Round(box.Height)), $"{at}: {part.At} {box}");
                Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= height, $"{at}: {part.At} {box} outside");
                if (part.At is ListFaceAt.Answer or ListFaceAt.Figure or ListFaceAt.Word or ListFaceAt.End or ListFaceAt.Note || part.Words is { Uncut: true })
                {
                    Assert.True(Measure.Of(part.Words, part.Step) <= box.Width, $"{at}: {part.At} cut");
                }

                if (part.At == ListFaceAt.Name && Measure.Of(part.Words, part.Step) > box.Width)
                {
                    Assert.True(box.Width >= RowNarrow.NameLeast, $"{at}: a stub of {box.Width}");
                }

                foreach (var other in pieces.Skip(i + 1).Where(p => p.Align == part.Align || part.Align != InkAlign.Center))
                {
                    var b = other.Box;
                    Assert.False(box.X < b.X + b.Width && b.X < box.X + box.Width && box.Y < b.Y + b.Height && b.Y < box.Y + box.Height, $"{at}: {part.At} {box} over {other.At} {b}");
                }
            }
        }
    }

    [Fact]
    public void S22111_words_start_at_the_inset_and_end_as_far_from_the_other_edge()
    {
        foreach (var (at, _, width, height, pieces) in Every(0).Where(e => (e.Width >= ItemRows.Slim || !e.At.StartsWith("files", StringComparison.Ordinal)) && ListFaces.Form(e.Width, e.Height) is ListFaceForm.Line or ListFaceForm.Strip or ListFaceForm.Tile && e.Pieces.All(p => p.At != ListFaceAt.Glyph)))
        {
            Assert.True(pieces.Min(p => p.Box.X) == 12, $"{at}: starts at {pieces.Min(p => p.Box.X)}");
            Assert.All(pieces.Where(p => p.Align == InkAlign.End), p => Assert.True(p.Box.X + p.Box.Width == width - 12, at));
            if (ListFaces.Form(width, height) == ListFaceForm.Tile)
            {
                Assert.True(pieces.Min(p => p.Box.Y) == 12, $"{at}: top at {pieces.Min(p => p.Box.Y)}");
            }
        }
    }

    /// <summary>What a piece draws: a text in the middle is narrower than its box.</summary>
    private static GraphBox Ink(ListFacePiece piece)
    {
        var wide = piece.Words is null || piece.Lines > 1 ? piece.Box.Width : Math.Min(piece.Box.Width, Measure.Of(piece.Words, piece.Step));
        return piece.Align == InkAlign.Center ? piece.Box with { X = piece.Box.X + ((piece.Box.Width - wide) / 2), Width = wide } : piece.Box;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S22111_the_mark_of_a_failed_refresh_meets_nothing_that_is_said(bool bare)
    {
        foreach (var (kind, face) in Kinds())
        {
            foreach (var width in Enumerable.Range(2, 79).Select(i => i * 10.0).Concat([96, 109, 159, 199]))
            {
                foreach (var height in Enumerable.Range(2, 19).Select(i => i * 10.0).Concat([53, 54, 99]))
                {
                    var pieces = ListFaces.Lay(face, width, height, Measure, 24, bare);
                    if (ListFaces.Mark(face, width, height, Measure, 24, bare) is not { } mark)
                    {
                        continue;
                    }

                    Assert.True(mark.Y >= 0 && mark.Y + mark.Height <= height && (width - mark.X - mark.Width is >= 4 and <= 12 || (width < 24 && width - mark.X - mark.Width == mark.X)), $"{kind} {width}x{height}: the mark at {mark}");
                    foreach (var piece in pieces)
                    {
                        var b = Ink(piece);
                        Assert.False(b.X < mark.X + mark.Width && mark.X < b.X + b.Width && b.Y < mark.Y + mark.Height && mark.Y < b.Y + b.Height, $"{kind} {width}x{height}: {piece.At} {b} under the mark at {mark}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S22111_a_transparent_card_cuts_nothing_at_its_edges()
    {
        foreach (var (kind, face) in Kinds())
        {
            foreach (var width in Enumerable.Range(2, 30).Select(i => i * 10.0))
            {
                foreach (var height in Enumerable.Range(2, 18).Select(i => i * 10.0))
                {
                    var (across, down) = (FamilySpace.TakenAt(width), FamilySpace.TakenAt(height));
                    foreach (var piece in ListFaces.Lay(face, width + (2 * across), height + (2 * down), Measure, bare: true))
                    {
                        var b = Ink(piece);
                        Assert.True(b.X >= across - 1 && b.X + b.Width <= width + across + 1 && b.Y >= down - 1 && b.Y + b.Height <= height + down + 1, $"{kind} {width}x{height}: {piece.At} {b} out of the card");
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S22111_no_figure_no_time_and_no_text_goes_for_the_mark(bool bare)
    {
        foreach (var (kind, face) in Kinds())
        {
            foreach (var (width, height) in from w in Enumerable.Range(2, 79) from h in Enumerable.Range(2, 19) select (w * 10.0, h * 10.0))
            {
                var (without, with) = (ListFaces.Lay(face, width, height, Measure, 0, bare), ListFaces.Lay(face, width, height, Measure, 24, bare));

                // The count's word alone goes, where the card names the item under it.
                var gone = Told(without).Except(Told(with)).ToList();
                Assert.True(Told(with).IsSubsetOf(Told(without)) && (gone.Count == 0 || (gone is ["Word0"] && Told(with).Contains("Name0"))), $"{kind} {width}x{height}: {string.Join(",", Told(without))} became {string.Join(",", Told(with))}");
                Assert.All(with.Where(p => p.Words is not null && p.At is not (ListFaceAt.Name or ListFaceAt.Second or ListFaceAt.Other)), p => Assert.True(Measure.Of(p.Words, p.Step) <= p.Box.Width, $"{kind} {width}x{height}: {p.At} cut"));
            }
        }

        static HashSet<string> Told(IEnumerable<ListFacePiece> pieces)
            => [.. pieces.Where(p => p.At != ListFaceAt.Lead)
                .SelectMany(p => p.At == ListFaceAt.Answer ? new[] { "Figure0", "Word0" } : [$"{p.At}{p.Index}"])];
    }

    [Fact]
    public void S22111_the_mark_stands_wherever_a_name_can_give_it_room()
    {
        var kinds = Kinds().ToDictionary(k => k.Kind, k => k.Face);
        bool Stands(string kind, double width, double height) => ListFaces.Mark(kinds[kind], width, height, Measure, 24) is not null;
        Assert.True(Stands("news", 110, 60));
        Assert.True(Stands("mail", 300, 60));
        Assert.True(Stands("mail", 300, 30));
        Assert.True(Stands("people", 110, 60));
        Assert.True(Stands("clipboard", 110, 100));
        Assert.True(Stands("tasks", 100, 60));

        // A small card has it too, in its corner over nothing (WR-54).
        foreach (var (width, height) in new[] { (600.0, 20.0), (200, 20), (60, 60), (60, 160), (100, 30), (20, 80) })
        {
            Assert.True(Stands("news", width, height), $"{width}x{height}");
        }

        // With nothing in words, and with none to show.
        Assert.False(Stands("nothing", 300, 60));
        Assert.Null(ListFaces.Mark(kinds["mail"], 300, 60, Measure, 0));
    }

    [Fact]
    public void S22111_a_card_of_one_line_says_the_second_line_behind_the_name()
    {
        var mail = Kinds().First(k => k.Kind == "mail").Face;
        foreach (var (width, height) in new[] { (400.0, 30.0), (600, 20) })
        {
            var pieces = ListFaces.Lay(mail, width, height, Measure);
            var (name, second, end) = (pieces.Single(p => p.At == ListFaceAt.Name), pieces.Single(p => p.At == ListFaceAt.Second), pieces.Single(p => p.At == ListFaceAt.End));
            Assert.Equal("The engine is ready", second.Words!.Text);
            Assert.Equal(8, second.Box.X - name.Box.X - name.Box.Width);
            Assert.True(second.Box.X + second.Box.Width + 12 <= end.Box.X);
        }
    }

    [Fact]
    public void S22111_a_second_line_that_is_never_cut_stands_whole_or_not_at_all()
    {
        ListFace Of(bool uncut) => new() { First = new("Ada Lovelace") { Second = Fact("+1 555 010 9988") with { Uncut = uncut } } };
        bool Said(bool uncut, double width) => ListFaces.Lay(Of(uncut), width, 60, Measure).Any(p => p.At == ListFaceAt.Second);
        var whole = Measure.Of(Fact("+1 555 010 9988"), FamilyType.Caption) + 24;
        Assert.True(whole > 110);
        Assert.False(Said(true, whole - 1));
        Assert.True(Said(false, whole - 1));
        Assert.True(Said(true, whole));
    }

    [Fact]
    public void S22111_whether_a_part_stands_does_not_follow_the_length_of_a_name_or_a_count_of_one_or_two_digits()
    {
        ListFace Of(string name, string count) => new() { Answer = new($"{count} late", count, "late"), First = new(name) { End = Fact("2d"), Second = Fact("Work") }, Others = Names };
        foreach (var width in Enumerable.Range(2, 79).Select(i => i * 10.0))
        {
            foreach (var height in Enumerable.Range(2, 18).Select(i => i * 10.0))
            {
                string Parts(ListFace face) => string.Join(",", ListFaces.Lay(face, width, height, Measure).Select(p => (p.At, p.Index)));
                var one = Parts(Of("Water the plants", "1"));
                Assert.True(one == Parts(Of("Water the plants on the balcony and in the hall before the holidays", "1")), $"{width}x{height}: the name");
                Assert.True(one == Parts(Of("Water the plants", "28")), $"{width}x{height}: the count");
            }
        }
    }

    [Fact]
    public void S22110_an_end_stands_on_its_items_line_never_beside_the_count()
    {
        foreach (var (kind, face) in Kinds().Where(k => k.Face is { Answer: not null, First.End: not null }))
        {
            var pieces = ListFaces.Lay(face, 400, 90, Measure);
            var (answer, name, end) = (pieces.First(p => p.At == ListFaceAt.Answer).Box, pieces.First(p => p.At == ListFaceAt.Name).Box, pieces.First(p => p.At == ListFaceAt.End).Box);
            Assert.True(end.Y >= answer.Y + answer.Height && end.Y >= name.Y && end.Y < name.Y + name.Height && end.X >= name.X + name.Width, kind);
        }
    }

    [Fact]
    public void S22110_no_line_stands_closer_to_the_foot_than_the_inset()
    {
        foreach (var (kind, face) in Kinds().Where(k => k.Face is { Reading: null, First: not null }))
        {
            for (var width = 110; width <= 400; width += 10)
            {
                for (var height = 60; height <= 160; height += 10)
                {
                    if (ListFaces.Form(width, height) is not (ListFaceForm.Strip or ListFaceForm.Tile) || (kind == "files" && width < ItemRows.Slim))
                    {
                        continue;
                    }

                    var words = ListFaces.Lay(face, width, height, Measure).Where(p => p.Words is not null).ToList();
                    var foot = height - words.Max(p => p.Box.Y + p.Box.Height);

                    // An answer and its item are 40: in the middle of a card of 60 they have 10.
                    Assert.True(foot >= (height == 60 ? 10 : 12), $"{kind} {width}x{height}: {foot}");
                }
            }
        }

        var news = Kinds().First(k => k.Kind == "news").Face;
        bool Source(double width, double height) => ListFaces.Lay(news, width, height, Measure).Any(p => p.At == ListFaceAt.Second);
        Assert.All([110, 150, 190, 200, 300, 400], width => Assert.Equal([false, false, true, true], new[] { 60, 70, 80, 90 }.Select(height => Source(width, height))));
    }

    [Fact]
    public void S22110_a_taller_card_never_sets_a_text_smaller()
    {
        foreach (var (kind, face) in Kinds().Where(k => k.Face.First is { Sentence: true }))
        {
            foreach (var width in new[] { 200, 280, 400, 800 })
            {
                double Size(double height) => ListFaces.Lay(face, width, height, Measure).First(p => p.At == ListFaceAt.Name).Step.FontSize;
                Assert.All([54, 60, 90, 99], height => Assert.True(Size(height) >= Size(50), $"{kind} {width}x{height}"));
            }
        }
    }

    [Fact]
    public void S22110_a_low_card_names_the_item_after_the_first_where_it_has_the_room()
    {
        int[] Others(string kind, double width, double height)
            => [.. ListFaces.Lay(Kinds().First(k => k.Kind == kind).Face, width, height, Measure).Where(p => p.At == ListFaceAt.Other).Select(p => p.Index)];

        // Compact, as a new list is: its text and its age alone. With a line under the text the foot has no room for another over the inset.
        var clip = Kinds().First(k => k.Kind == "clipboard").Face;
        var compact = clip with { First = clip.First! with { Second = null } };
        Assert.All([(150, 90), (280, 90), (600, 90)], b => Assert.Single(ListFaces.Lay(compact, b.Item1, b.Item2, Measure), p => p.At == ListFaceAt.Other));
        Assert.Empty(Others("clipboard", 280, 90));
        Assert.Empty(Others("clipboard", 280, 60)); // the text's own second line has the room
        Assert.Empty(Others("news", 280, 90)); // its list shows one item in a card of 100
        Assert.Empty(Others("people", 280, 90)); // a picture two lines tall beside one person
    }

    [Fact]
    public void S22111_the_second_line_stands_right_under_the_last_line_of_the_name()
    {
        // A strong letter is 6.48 wide in Caption, a plain one 6: 21 to a line of 126.
        var face = new ListFace { First = new("aaaaaaaaaa bbbbbbbb cccccccccc dddddddd") { Second = Fact("World News"), Sentence = true } };
        var pieces = ListFaces.Lay(face, 150, 90, Measure);
        var (name, second) = (pieces.First(p => p.At == ListFaceAt.Name), pieces.First(p => p.At == ListFaceAt.Second));
        Assert.Equal((2, name.Box.Y + (2 * 16)), (name.Lines, second.Box.Y));
        Assert.Equal(1, ListFaces.Lay(face, 400, 90, Measure).First(p => p.At == ListFaceAt.Name).Lines);

        // A line may end after a slash, and between the letters of a script without spaces.
        int Lines(string name) => ListFaces.Lay(face with { First = face.First! with { Name = name } }, 150, 90, Measure).First(p => p.At == ListFaceAt.Name).Lines;
        Assert.Equal((2, 2, 1), (Lines("lumen.example/onboarding/flow"), Lines(new string('\u6587', 30)), Lines(new string('a', 30))));
    }

    [Fact]
    public void S22110_a_narrow_tall_card_names_what_it_counts()
    {
        var mail = Kinds().First(k => k.Kind == "mail").Face;
        IReadOnlyList<ListFacePiece> At(double width, double height) => ListFaces.Lay(mail, width, height, Measure);

        Assert.Equal(["Ada Lovelace", "Sam Porter", "Bea", "Contoso Travel"], At(90, 200).Where(p => p.At is ListFaceAt.Name or ListFaceAt.Other).Select(p => p.Words!.Text));
        Assert.DoesNotContain(At(70, 200), p => p.At == ListFaceAt.Name);

        // A list with no count names its items the same way, a person under their picture or not.
        var people = ListFaces.Lay(Kinds().First(k => k.Kind == "people").Face, 90, 200, Measure);
        Assert.Single(people, p => p.At == ListFaceAt.Name);
        Assert.Equal([0, 1, 2, 3], people.Where(p => p.At == ListFaceAt.Other).Select(p => p.Index));
        Assert.DoesNotContain(At(90, 90), p => p.At == ListFaceAt.Name);
    }

    [Fact]
    public void S22113_a_reading_has_its_bar_in_a_stamp_a_strip_and_a_tile()
    {
        var kinds = Kinds().ToDictionary(k => k.Kind, k => k.Face);
        foreach (var (width, height) in new[] { (60, 60), (160, 60), (300, 60), (110, 100) })
        {
            Assert.Contains(ListFaces.Lay(kinds["drives"], width, height, Measure), p => p.At == ListFaceAt.Level && p.Box.Height == 4);
        }

        // The device lists' tile: the name, the figure at Title, the bar, the word.
        var tile = ListFaces.Lay(kinds["batteries"], 110, 100, Measure);
        Assert.Equal([(ListFaceAt.Name, 12.0), (ListFaceAt.Figure, 32), (ListFaceAt.Level, 64), (ListFaceAt.Note, 72)], tile.Select(p => (p.At, p.Box.Y)));
        Assert.Equal(FamilyType.Title, tile[1].Step);
    }

    [Fact]
    public void S22113_the_least_line_says_a_word_of_three_letters_whole_beside_its_figure_or_the_figure_alone()
    {
        // As wide as the system's font draws them: a word of three wide letters 27, "88.8%" 34.
        var real = new ItemMeasure((text, step) => text switch { "dwm" => 27, "88.8%" => 34, "6.1%" => 26, _ => text.Length * 7 }, Measure.Baseline);
        string[] Said(string name) => [.. ListFaces.Lay(new() { Reading = new(name, "6.1%", "6.1") { Hold = "88.8%" } }, 80, 20, real).Select(p => p.Words!.Text)];
        Assert.Equal(["dwm", "6.1%"], Said("dwm"));
        Assert.Equal(["6.1%"], Said("explorer"));
    }

    [Fact]
    public void S22113_no_part_comes_or_goes_as_a_reading_runs()
    {
        ListFace Of(string figure, string bare) => new() { Reading = new("Processor", figure, bare) { Hold = "100 %", Level = 0.5, Note = "Busy" }, Others = Names };
        foreach (var width in Enumerable.Range(2, 79).Select(i => i * 10.0))
        {
            foreach (var height in Enumerable.Range(2, 18).Select(i => i * 10.0))
            {
                string Parts(ListFace face) => string.Join(",", ListFaces.Lay(face, width, height, Measure).Select(p => (p.At, p.Index, p.Step)));
                Assert.True(Parts(Of("6 %", "6")) == Parts(Of("100 %", "100")), $"{width}x{height}");
            }
        }
    }

    [Fact]
    public void S22110_the_least_boxes_say_the_longest_wording_that_stands_whole()
    {
        var kinds = Kinds().ToDictionary(k => k.Kind, k => k.Face);
        string? Said(string kind, double width, double height) => string.Join("/", ListFaces.Lay(kinds[kind], width, height, Measure).Where(p => p.Words is not null).Select(p => p.Words!.Text));
        Assert.Equal("1", Said("tasks", 20, 20));
        Assert.Equal("1 late", Said("tasks", 80, 20));
        Assert.Equal("1/late", Said("tasks", 60, 60));
        Assert.Equal("18", Said("batteries", 20, 20));
        Assert.Equal("18 %", Said("batteries", 40, 20));
        Assert.Equal("Pen/18 %", Said("batteries", 80, 20));
        Assert.Equal("Pen/18 %/Low", Said("batteries", 60, 60));
        Assert.Equal("Surface Slim Pen/18 %/Low", Said("batteries", 110, 100)![..25]);
        Assert.Equal("2/connected", Said("no battery", 80, 60));
        Assert.Equal("2/connected", Said("no battery", 110, 60));
        Assert.Equal("2 connected", Said("no battery", 130, 60));
        Assert.Equal("D:/95 %", Said("drives", 80, 20));
        Assert.Equal("KJ", Said("people", 20, 20));
        Assert.Equal("Katherine", Said("people", 60, 60));
        Assert.Equal("0 today", Said("empty", 300, 60));

        // A text that does not stand whole leaves its place to the kind's glyph, never to a stub.
        Assert.Equal(ListFaceAt.Glyph, Assert.Single(ListFaces.Lay(kinds["clipboard"], 20, 20, Measure)).At);
        Assert.Equal(ListFaceAt.Name, Assert.Single(ListFaces.Lay(kinds["clipboard"], 80, 20, Measure)).At);
    }
}
