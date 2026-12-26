using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Lists;

/// <summary>
/// [S-22110] [S-22111] The one table of every list's small forms: which form a box takes, and what of a <see cref="ListFace"/> stands where in it.
/// A box that contains another says all it says, across the forms and into the list: each part has a box it comes at and stays from there.
/// Whether a part stands is the box's to say; the length of a text only decides how it is worded and where a name is cut. Pure.
/// </summary>
public static class ListFaces
{
    private const double WordTall = 54, StampFrom = 60, StripFrom = 110, LineFrom = 200, TileTall = 100;

    /// <summary>What a part in the middle of a card keeps to each edge at least.</summary>
    private const double Least = FamilySpace.LeastInset;

    /// <summary>The width from which a name alone may be cut in the least forms.</summary>
    private const double CutFrom = 80;

    /// <summary>The figures an answer keeps room for, so that it does not change its form from 9 to 10.</summary>
    private const string TwoDigits = "88";

    /// <summary>[S-22110] The form of a card <paramref name="width"/> by <paramref name="height"/>.</summary>
    /// <param name="across">The list runs across (<see cref="ListFace.Across"/>).</param>
    public static ListFaceForm Form(double width, double height, bool across = false)
    {
        if (HeadForms.IsList(width, height, across))
        {
            return ListFaceForm.List;
        }

        if (width < StampFrom || (height < WordTall && width < LineFrom))
        {
            return ListFaceForm.Word;
        }

        return height < WordTall ? ListFaceForm.Line
            : width < StripFrom ? ListFaceForm.Stamp
            : height < TileTall ? ListFaceForm.Strip
            : ListFaceForm.Tile;
    }

    /// <summary>
    /// [S-22111] What <paramref name="face"/> says in a card <paramref name="width"/> by <paramref name="height"/>, and where; none where the list
    /// stands. <paramref name="status"/>: the room the mark at the end of the first line takes (a failed refresh), where it stands (<see cref="Mark"/>).
    /// <paramref name="bare"/>: a transparent card, whose view stands over its edges by the inset ([S-20611]): what stands in the middle keeps
    /// all of it, or it would run out of the card.
    /// </summary>
    public static IReadOnlyList<ListFacePiece> Lay(ListFace face, double width, double height, ItemMeasure measure, double status = 0, bool bare = false)
        => Marked(face, width, height, measure, status, bare)?.Pieces ?? Laid(face, width, height, measure, 0, bare);

    /// <summary>
    /// [S-22111] Where the mark of a failed refresh stands: at the end of the first line, for which a name or a text ends sooner; in a small card in its corner,
    /// over nothing. Null: it is left out, where the card says nothing in words or would lose a fact to it.
    /// </summary>
    public static GraphBox? Mark(ListFace face, double width, double height, ItemMeasure measure, double status, bool bare = false)
        => Marked(face, width, height, measure, status, bare)?.Mark;

    /// <summary>What a mark in a small card keeps to the words beside it.</summary>
    private const double MarkGap = 2;

    /// <summary>The parts with the mark, and where it stands: beside the first line, else in the corner where nothing stands, else beside words that move over for it; null: left out.</summary>
    private static (IReadOnlyList<ListFacePiece> Pieces, GraphBox Mark)? Marked(ListFace face, double width, double height, ItemMeasure measure, double status, bool bare)
    {
        const double icon = FamilyShape.Icon;
        var whole = status > 0 ? Laid(face, width, height, measure, 0, bare) : [];
        if (!whole.Any(p => p.Words is not null) || height < icon + (2 * MarkGap))
        {
            return null;
        }

        if (width >= 8 * FamilySpace.Inset && Laid(face, width, height, measure, status, bare) is var beside && Keeps(beside))
        {
            return (beside, new GraphBox(width - FamilySpace.Inset - icon, Level(beside), icon, icon));
        }

        double Edge(double length) => bare ? Math.Max(FamilySpace.S1, Math.Ceiling(FamilySpace.InsetAt(length))) : FamilySpace.S1;
        var x = width - Edge(width) - icon;

        // A card as narrow as the mark has it in its middle.
        var corner = new GraphBox(x < FamilySpace.S1 ? Middle(width, icon) : x, Math.Min(Edge(height), Middle(height, icon)), icon, icon);
        if (corner.X + icon + MarkGap <= width && whole.All(p => Apart(p, corner)))
        {
            return (whole, corner);
        }

        // The room of the mark and the gap alone: what stands in the middle does so in the rest.
        var close = Laid(face, width, height, measure, icon + MarkGap - (FamilySpace.Inset - Edge(width)), bare);
        return x >= FamilySpace.S1 && Keeps(close) && new GraphBox(x, Level(close), icon, icon) is var at && close.All(p => Apart(p, at)) ? (close, at) : null;

        // In the middle of the first line; a picture over the words is the first line.
        double Level(IReadOnlyList<ListFacePiece> pieces)
        {
            var first = pieces.Where(p => p.Words is not null).MinBy(p => p.Box.Y)!;
            var (y, tall) = pieces.FirstOrDefault(p => p.At == ListFaceAt.Lead && p.Box.Y + p.Box.Height <= first.Box.Y) is { } lead
                ? (lead.Box.Y, lead.Box.Height)
                : (first.Box.Y, Tall(first.Step));
            return y + Math.Round((tall - icon) / 2);
        }

        bool Keeps(IReadOnlyList<ListFacePiece> pieces)
        {
            // Nor is a name cut to a stub for it.
            if (!pieces.Any(p => p.Words is not null)
                || pieces.Any(p => p is { At: ListFaceAt.Name, Lines: 1 } && p.Box.Width < RowNarrow.NameLeast && measure.Of(p.Words, p.Step) > p.Box.Width))
            {
                return false;
            }

            var (with, alone) = (Facts(pieces, face.Reading is not null), Facts(whole, face.Reading is not null));

            // A count without its word over an item is still the count; nothing else is given up for the mark.
            if (pieces.Any(p => p.At == ListFaceAt.Figure) && pieces.Any(p => p.At == ListFaceAt.Name) && Form(width, height, face.Across) is ListFaceForm.Strip or ListFaceForm.Tile)
            {
                alone.Remove((ListFaceAt.Word, 0, null));
                with.Remove((ListFaceAt.Word, 0, null));
            }

            return with.SetEquals(alone);
        }

        // By what is drawn of a text, not by its box.
        bool Apart(ListFacePiece piece, GraphBox mark)
        {
            var box = piece.Box;
            var wide = piece.Words is { } words && piece.Lines == 1 ? Math.Min(box.Width, measure.Of(words, piece.Step)) : box.Width;
            var left = box.X + (piece.Align switch { InkAlign.Center => (box.Width - wide) / 2, InkAlign.End => box.Width - wide, _ => 0 });
            return left + wide + MarkGap <= mark.X || mark.X + mark.Width + MarkGap <= left || box.Y + box.Height <= mark.Y || mark.Y + mark.Height <= box.Y;
        }
    }

    /// <summary>
    /// What the parts say that never gives way to the mark. A name may be worded shorter or cut, a text cut, a picture may leave; an answer on one line and
    /// its figure over its word are the same, a reading with its unit and without it are not.
    /// </summary>
    private static HashSet<(ListFaceAt, int, string?)> Facts(IReadOnlyList<ListFacePiece> pieces, bool read)
        => [.. pieces.SelectMany(p => p.At switch
        {
            ListFaceAt.Answer => [(ListFaceAt.Figure, 0, null), (ListFaceAt.Word, 0, null)],
            ListFaceAt.Lead => [],
            ListFaceAt.Figure => [(p.At, 0, read ? p.Words!.Text : null)],
            _ => new (ListFaceAt, int, string?)[] { (p.At, p.Index, null) },
        })];

    private static IReadOnlyList<ListFacePiece> Laid(ListFace face, double width, double height, ItemMeasure measure, double status, bool bare)
    {
        ArgumentNullException.ThrowIfNull(face);
        if (!(width > 0) || !(height > 0))
        {
            return [];
        }

        var edge = bare ? Math.Max(Least, Math.Ceiling(FamilySpace.InsetAt(width))) : Least;
        var form = Form(width, height, face.Across);
        var over = 0.0;

        // A list of files or programs alone: its first one's picture over its name, up to where the list stands.
        var pictured = face is { Answer: null, Reading: null, First.Lead: ItemLeadKind.Picture } && width < ItemRows.Slim
            && form is not (ListFaceForm.Word or ListFaceForm.Line or ListFaceForm.List);
        if (bare && (pictured || form is not (ListFaceForm.Tile or ListFaceForm.List)))
        {
            // The low forms have the card's own height to stand in.
            over = Math.Max(0, Math.Ceiling(FamilySpace.InsetAt(height)) - Least);
            height -= 2 * over;
            form = Form(width, height, face.Across);
        }

        // What stands in the middle stands beside the mark.
        var centred = status > 0 ? width - status - FamilySpace.Inset + edge : width;
        var top = FamilySpace.Inset - over;
        List<ListFacePiece> pieces;
        if (face.Reading is { } reading)
        {
            pieces = form switch
            {
                ListFaceForm.Word => ReadingWord(reading, centred, height, measure, edge),
                ListFaceForm.Stamp => ReadingStamp(reading, centred, height, measure, edge),
                ListFaceForm.List => [],
                _ => ReadingBlock(face, reading, width, height, measure, status, form, top),
            };
        }
        else if (face is { Answer: null, First.Sentence: true } && width is >= StampFrom and < HeadForms.RowWide && height >= HeadForms.RowTall)
        {
            pieces = Rows(face, face.First!, width - status, height, edge);
        }
        else if (pictured)
        {
            pieces = Pictured(face, face.First!, width, centred, height, measure, edge);
        }
        else if (face.Answer is null && face.First is null)
        {
            // Nothing to say in words: the kind's glyph alone, in the middle.
            pieces = form == ListFaceForm.List ? [] : Word(face, width, height, measure, edge);
        }
        else
        {
            pieces = form switch
            {
                ListFaceForm.Word => Word(face, centred, height, measure, edge),
                ListFaceForm.Line => Line(face, width, height, measure, status),
                ListFaceForm.Stamp => Stamp(face, width, centred, height, measure, edge),
                ListFaceForm.List => [],
                _ => Block(face, width, height, measure, status, form == ListFaceForm.Tile, top),
            };
        }

        return over > 0 ? [.. pieces.Select(p => p with { Box = p.Box with { Y = p.Box.Y + over } })] : pieces;
    }

    private static double Tall(TypeStep step) => Math.Ceiling(step.LineHeight);

    /// <summary>
    /// [S-22111] What the middle of a <see cref="ListFaceForm.Stamp"/> keeps free at each side: <paramref name="edge"/> in a small one, and from 100 wide the
    /// inset, as every card. On the way there the words' room stands still at what 100 leaves, so a wider card never cuts a letter more.
    /// </summary>
    private static double Side(double width, double edge)
        => Math.Max(edge, Math.Clamp(Math.Floor((width - StampWords) / 2), 0, FamilySpace.Inset));

    /// <summary>The room of a stamp's words at 100 wide.</summary>
    private const double StampWords = 100 - (2 * FamilySpace.Inset);

    /// <summary>The room <see cref="Side"/> leaves, by which a part stands or a word is whole: it only grows with the card.</summary>
    private static double Room(double width, double edge) => Math.Min(width - (2 * edge), Math.Max(StampWords, width - (2 * FamilySpace.Inset)));

    private static double Middle(double room, double size) => Math.Max(0, Math.Round((room - size) / 2));

    private static TypeStep Strong(TypeStep step) => step with { SemiBold = true };

    private static ItemFact Fact(string text, ColourRole role = ColourRole.TextPrimary, bool strong = false) => new(text, role, strong);

    /// <summary>How wide an answer may become with a figure of two digits.</summary>
    private static double Reserved(ListAnswer answer, TypeStep step, ItemMeasure measure)
        => Math.Max(measure.Wide(answer.Said, step), answer.Figure.Length == 1 ? measure.Wide(answer.Said.Replace(answer.Figure, TwoDigits, StringComparison.Ordinal), step) : 0);

    /// <summary>One text in the middle of the box; its box is the card's whole width, so nothing rounds it out of the middle.</summary>
    private static ListFacePiece Centred(ListFaceAt at, ItemFact words, TypeStep step, double width, double y, int lines = 1, double side = 0)
        => new(at, new GraphBox(side, y, Math.Max(0, width - (2 * side)), Tall(step) * lines), words, step, lines, InkAlign.Center);

    /// <summary>One text in the middle of a stamp, its box the room it is judged by (<see cref="Room"/>), so a wider card's is never a pixel less.</summary>
    private static ListFacePiece Inside(ListFaceAt at, ItemFact words, TypeStep step, double width, double y, double edge, int lines = 1)
        => new(at, new GraphBox(Side(width, edge), y, Math.Max(0, Room(width, edge)), Tall(step) * lines), words, step, lines, InkAlign.Center);

    /// <summary>The longest wording of a name that stands whole in <paramref name="room"/>; null where none does.</summary>
    private static string? Whole(ListFaceItem item, double room, TypeStep step, ItemMeasure measure) => Whole(item.Name, item.Short, room, step, measure);

    private static string? Whole(string name, IReadOnlyList<string> shorter, double room, TypeStep step, ItemMeasure measure)
        => new[] { name }.Concat(shorter).FirstOrDefault(n => n.Length > 0 && measure.Wide(n, step) <= room);

    private static List<ListFacePiece> Word(ListFace face, double width, double height, ItemMeasure measure, double edge)
    {
        var step = Strong(FamilyType.Caption);
        var y = Middle(height, Tall(step));
        var room = width - (2 * edge);
        if (face.Answer is { } answer)
        {
            return Reserved(answer, step, measure) <= room
                ? [Centred(ListFaceAt.Answer, Fact(answer.Said, answer.Role, true), step, width, y, side: edge)]
                : [Figure(answer.Figure, answer.Role, step, width, y, measure, edge)];
        }

        if (face.First is { } first && (Whole(first, room, step, measure) ?? (width >= CutFrom ? first.Name : null)) is { } name)
        {
            return [Centred(ListFaceAt.Name, Fact(name, strong: true), step, width, y, side: edge)];
        }

        if (Whole(string.Empty, face.Counts, room, step, measure) is { } count)
        {
            return [Centred(ListFaceAt.Answer, Fact(count, strong: true), step, width, y, side: edge)];
        }

        var side = Math.Min(FamilyShape.Icon, Math.Min(width - (2 * edge), height - (2 * Least)));
        return face.Glyph is null ? [] : [new ListFacePiece(ListFaceAt.Glyph, new GraphBox(Middle(width, side), Middle(height, side), side, side))];
    }

    /// <summary>A figure alone in the middle; one as wide as the card takes the inset too rather than being cut.</summary>
    private static ListFacePiece Figure(string figure, ColourRole role, TypeStep step, double width, double y, ItemMeasure measure, double edge)
        => Centred(ListFaceAt.Figure, Fact(figure, role, true), step, width, y, side: measure.Wide(figure, step) <= width - (2 * edge) ? edge : 0);

    /// <summary>How wide a reading's figure can become.</summary>
    private static double Held(ListReading reading, TypeStep step, ItemMeasure measure)
        => Math.Max(measure.Wide(reading.Figure, step), reading.Hold is { } hold ? measure.Wide(hold, step) : 0);

    /// <summary>A figure whole in <paramref name="room"/>, by the widest it can become: with its unit on the largest step that holds it, else bare.</summary>
    private static IEnumerable<(string Figure, TypeStep Step)> Figures(ListReading reading, double room, ItemMeasure measure, params TypeStep[] steps)
        => steps.Where(s => Held(reading, s, measure) <= room).Select(s => (reading.Figure, s))
            .Concat(steps.Where(s => measure.Wide(reading.Bare, s) <= room).Select(s => (reading.Bare, s)))
            .DefaultIfEmpty((reading.Bare, steps[^1]));

    /// <summary>[S-22113] The name at the start and the figure at the end where some of the name shows; else the figure.</summary>
    private static List<ListFacePiece> ReadingWord(ListReading reading, double width, double height, ItemMeasure measure, double edge)
    {
        var step = Strong(FamilyType.Caption);
        var y = Middle(height, Tall(step));
        var side = Math.Max(edge, Math.Round(FamilySpace.CentredInsetAt(width)));
        var figure = Held(reading, step, measure);
        double Room() => width - (2 * side) - figure - FamilySpace.S2;
        if (Whole(reading.Name, reading.Short, Room(), FamilyType.Caption, measure) is null)
        {
            // A word that wants a few pixels more has them from the sides.
            side = edge;
        }

        var room = Room();
        var name = Whole(reading.Name, reading.Short, room, FamilyType.Caption, measure) ?? (room >= RowNarrow.NameLeast ? reading.Name : null);
        if (width >= StampFrom && name is not null)
        {
            return
            [
                new ListFacePiece(ListFaceAt.Name, new GraphBox(side, y, room, Tall(step)), Fact(name, ColourRole.TextSecondary), FamilyType.Caption),
                new ListFacePiece(ListFaceAt.Figure, new GraphBox(width - side - figure, y, figure, Tall(step)), Fact(reading.Figure, reading.Role, true), step, Align: InkAlign.End),
            ];
        }

        return [Figure(figure <= width - (2 * edge) ? reading.Figure : reading.Bare, reading.Role, step, width, y, measure, edge)];
    }

    /// <summary>[S-22113] The name, the figure and, as far as the height holds them, its word and its bar, in the middle.</summary>
    private static List<ListFacePiece> ReadingStamp(ListReading reading, double width, double height, ItemMeasure measure, double edge)
    {
        var (small, room) = (FamilyType.Caption, height - (2 * Least));
        var wide = Room(width, edge);
        var noted = reading.Note is { Length: > 0 } note && measure.Wide(note, small) <= wide;
        foreach (var (word, bar) in new[] { (noted, reading.Level is not null), (noted, false), (false, false) })
        {
            foreach (var (figure, step) in Figures(reading, wide, measure, FamilyType.Title, FamilyType.BodyStrong, Strong(small)))
            {
                var tall = Tall(small) + Tall(step) + (word ? Tall(small) : 0) + (bar ? BarBand : 0);
                if (tall > room)
                {
                    continue;
                }

                var y = Middle(height, tall);
                var pieces = new List<ListFacePiece>
                {
                    Inside(ListFaceAt.Name, Fact(Whole(reading.Name, reading.Short, wide, small, measure) ?? reading.Name, ColourRole.TextSecondary), small, width, y, edge),
                    Inside(ListFaceAt.Figure, Fact(figure, reading.Role, true), step, width, y + Tall(small), edge),
                };
                y += Tall(small) + Tall(step);
                if (bar)
                {
                    var side = Math.Max(edge, Math.Min(FamilySpace.Inset, Math.Round(width / 5)));
                    pieces.Add(new ListFacePiece(ListFaceAt.Level, new GraphBox(side, y + FamilySpace.S1, width - (2 * side), FamilyShape.Track)));
                    y += BarBand;
                }

                if (word)
                {
                    pieces.Add(Inside(ListFaceAt.Note, Fact(reading.Note!, NoteRole(reading)), small, width, y, edge));
                }

                return pieces;
            }
        }

        return ReadingWord(reading, width, height, measure, edge);
    }

    /// <summary>The bar and 4 over and under it.</summary>
    private const double BarBand = (2 * FamilySpace.S1) + FamilyShape.Track;

    /// <summary>A word in the figure's colour where that means something, else quiet.</summary>
    private static ColourRole NoteRole(ListReading reading) => reading.Role == ColourRole.TextPrimary ? ColourRole.TextSecondary : reading.Role;

    /// <summary>
    /// [S-22113] A line: the name, the figure at the end. A strip: the bar and the word under it. A tile: the name, the figure large under it, the bar, the
    /// word, then the items after it.
    /// </summary>
    private static List<ListFacePiece> ReadingBlock(ListFace face, ListReading reading, double width, double height, ItemMeasure measure, double status, ListFaceForm form, double from)
    {
        var tile = form == ListFaceForm.Tile;
        var (body, small) = (height < FamilyShape.Row1 ? FamilyType.Caption : FamilyType.Body, FamilyType.Caption);
        const double inset = FamilySpace.Inset;
        var inner = width - (2 * inset);
        var pieces = new List<ListFacePiece>();
        var y = 0.0;

        // How much taller the figure may still become as the card widens: counted, or an item after it would go.
        var spare = 0.0;
        var figure = Held(reading, Strong(body), measure);
        var beside = inner - status - figure - FamilySpace.ColumnGap;
        var stacked = !tile && beside < RowNarrow.NameLeast;
        if (tile)
        {
            var (said, step) = Figures(reading, inner, measure, FamilyType.Title, FamilyType.BodyStrong, Strong(small)).First();
            pieces.Add(new ListFacePiece(ListFaceAt.Name, new GraphBox(inset, y, inner - status, Tall(body)), Fact(reading.Name), body));
            y += Tall(body);
            pieces.Add(new ListFacePiece(ListFaceAt.Figure, new GraphBox(inset, y, inner, Tall(step)), Fact(said, reading.Role, true), step));
            y += Tall(step);
            spare = Tall(FamilyType.Title) - Tall(step);
        }
        else if (stacked)
        {
            // No room for the name beside the figure: over it, as in a stamp.
            if (form == ListFaceForm.Strip)
            {
                pieces.Add(new ListFacePiece(ListFaceAt.Name, new GraphBox(inset, y, inner - status, Tall(small)), Fact(Whole(reading.Name, reading.Short, inner - status, small, measure) ?? reading.Name, ColourRole.TextSecondary), small));
                y += Tall(small);
            }

            var (said, step) = Figures(reading, inner - (form == ListFaceForm.Line ? status : 0), measure, Strong(body), Strong(small)).First();
            pieces.Add(new ListFacePiece(ListFaceAt.Figure, new GraphBox(inset, y, inner - (form == ListFaceForm.Line ? status : 0), Tall(step)), Fact(said, reading.Role, true), step));
            y += Tall(body);
        }
        else
        {
            pieces.Add(new ListFacePiece(ListFaceAt.Name, new GraphBox(inset, y, beside, Tall(body)), Fact(reading.Name), body));
            pieces.Add(new ListFacePiece(ListFaceAt.Figure, new GraphBox(width - inset - status - figure, y, figure, Tall(body)), Fact(reading.Figure, reading.Role, true), Strong(body), Align: InkAlign.End));
            y += Tall(body);
        }

        if (form != ListFaceForm.Line)
        {
            var noted = reading.Note is { Length: > 0 } && measure.Wide(reading.Note, small) <= inner && y + Tall(small) <= height - (2 * Least);
            if (reading.Level is not null && y + BarBand + (noted ? Tall(small) : 0) <= height - (2 * Least))
            {
                pieces.Add(new ListFacePiece(ListFaceAt.Level, new GraphBox(inset, y + FamilySpace.S1, inner, FamilyShape.Track)));
                y += BarBand;
            }

            if (noted)
            {
                pieces.Add(new ListFacePiece(ListFaceAt.Note, new GraphBox(inset, y, inner, Tall(small)), Fact(reading.Note!, NoteRole(reading)), small));
                y += Tall(small);
            }
        }

        for (int i = 0, others = tile ? Others(face, height, y + spare, height - (2 * inset), small) : 0; i < others; i++)
        {
            pieces.Add(new ListFacePiece(ListFaceAt.Other, new GraphBox(inset, y, inner, Tall(small)), Fact(face.Others[i], ColourRole.TextSecondary), small, Index: i));
            y += Tall(small);
        }

        var top = Math.Min(form == ListFaceForm.Line ? double.MaxValue : from, Middle(height, y));
        return [.. pieces.Select(p => p with { Box = p.Box with { Y = p.Box.Y + top } })];
    }

    /// <summary>[S-24220] A list of texts alone in a card a little too narrow for its rows: the same rows, a step smaller and nearer to the sides, those whose line stands whole.
    /// A line is no longer than it is in the narrowest card of the rows themselves, so a wider card never cuts a letter more.</summary>
    private static List<ListFacePiece> Rows(ListFace face, ListFaceItem first, double width, double height, double edge)
    {
        var small = FamilyType.Caption;
        var over = Middle(HeadForms.RowTall, Tall(small));
        var line = Math.Floor(Math.Min(width - (2 * Math.Max(edge, FamilySpace.S1)), (HeadForms.RowWide - (2 * FamilySpace.Inset)) * small.FontSize / FamilyType.Body.FontSize));
        var side = Math.Min(FamilySpace.Inset, Math.Floor((width - line) / 2));
        var count = Math.Min(1 + face.Others.Count, (int)Math.Floor((height - over - Tall(small)) / HeadForms.RowTall) + 1);
        return [.. Enumerable.Range(0, count).Select(i => new ListFacePiece(
            i == 0 ? ListFaceAt.Name : ListFaceAt.Other,
            new GraphBox(side, over + (i * HeadForms.RowTall), line, Tall(small)),
            Fact(i == 0 ? first.Name : face.Others[i - 1]),
            small,
            Index: Math.Max(0, i - 1)))];
    }

    private static List<ListFacePiece> Stamp(ListFace face, double card, double width, double height, ItemMeasure measure, double edge)
    {
        var (small, room, keeps) = (FamilyType.Caption, Room(width, edge), Side(width, edge));
        if (face.Answer is { } answer)
        {
            // The largest step its figure stands whole on; two digits keep one step.
            var figure = answer.Figure.Length == 1 ? TwoDigits : answer.Figure;
            var step = new[] { FamilyType.Title, FamilyType.BodyStrong }.Where(s => measure.Wide(figure, s) <= room).DefaultIfEmpty(Strong(small)).First();

            // No wider than a strip holds it on a line of its own, or the word would go as the card grows.
            var worded = answer.Word.Length > 0 && measure.Wide(answer.Word, Strong(small)) <= Math.Min(room, StripFrom - (2 * FamilySpace.Inset));
            var (over, under) = (Tall(step), worded ? Tall(small) : 0);

            // Who or what it counts.
            var named = Under(face, card, height, Tall(FamilyType.Title) + (answer.Word.Length > 0 ? Tall(small) : 0), 0, measure);
            var line = Math.Min(width - (2 * Math.Max(edge, FamilySpace.S1)), Math.Max(ToldRoom, width - (2 * FamilySpace.S2)));
            var told = card < CutFrom ? Told(face, line, height - (2 * Least) - over - under - FamilySpace.S1, height, measure) : 0;
            var y = Middle(height, over + under + NamesTall(Math.Max(named, told)));
            var pieces = new List<ListFacePiece> { Figure(answer.Figure, answer.Role, step, width, y, measure, keeps) };
            if (worded)
            {
                var role = answer.Role == ColourRole.TextPrimary ? ColourRole.TextSecondary : answer.Role;
                pieces.Add(Inside(ListFaceAt.Word, Fact(answer.Word, role), small, width, y + over, edge));
            }

            if (told > 0)
            {
                pieces.Add(Inside(ListFaceAt.Name, Fact(face.First!.Name, ColourRole.TextSecondary), small, width, y + over + under + FamilySpace.S1, 0, told) with { Box = new GraphBox(Math.Floor((width - line) / 2), y + over + under + FamilySpace.S1, line, told * Tall(small)) });
                return pieces;
            }

            pieces.AddRange(Names(face, named, 0, width, y + over + under, edge));
            return pieces;
        }

        if (face.First is not { } first)
        {
            return Word(face, width, height, measure, edge);
        }

        if (first.Lead == ItemLeadKind.Person)
        {
            const double Picture = FamilyShape.IconLarge;
            var name = Whole(first, room, small, measure) ?? first.Name;
            var tall = Picture + FamilySpace.S1 + Tall(small);
            var more = Under(face, card, height, tall, 1, measure);
            var y = Middle(height, tall + NamesTall(more));
            return
            [
                new ListFacePiece(ListFaceAt.Lead, new GraphBox(Middle(width, Picture), y, Picture, Picture)),
                Inside(ListFaceAt.Name, Fact(name), small, width, y + Picture + FamilySpace.S1, edge),
                .. Names(face, more, 1, width, y + tall, edge),
            ];
        }

        var sides = Math.Max(edge, FamilySpace.S2);
        var said = Room(width, sides);
        var lines = measure.Wide(first.Name, Strong(small)) > said && !measure.Breaks(first.Name, Strong(small), said) ? 2 : 1;
        var others = Under(face, card, height, 2 * Tall(small), 1, measure);
        var top = Middle(height, (lines * Tall(small)) + NamesTall(others));
        return [Inside(ListFaceAt.Name, Fact(first.Name, strong: true), Strong(small), width, top, sides, lines), .. Names(face, others, 1, width, top + (lines * Tall(small)), edge)];
    }

    /// <summary>
    /// [S-22110] The first item's picture over its name, in the middle both ways, then its second line and the items after it as far as the height holds them. A
    /// name too long for one line has two, broken between its words: in a low card the picture gives way to them, small and then not drawn. What stands under
    /// the name is counted with both lines, so it does not follow the name's length.
    /// </summary>
    private static List<ListFacePiece> Pictured(ListFace face, ListFaceItem first, double card, double width, double height, ItemMeasure measure, double edge)
    {
        var small = FamilyType.Caption;
        var (room, high) = (Room(width, edge), height - (2 * Least));
        var name = Whole(first, room, small, measure) ?? first.Name;
        var lines = measure.Wide(name, small) <= room || measure.Breaks(name, small, room) ? 1 : 2;
        var picture = new[] { FamilyShape.IconLarge, FamilyShape.Icon }.FirstOrDefault(p => p + FamilySpace.S1 + (lines * Tall(small)) <= high);
        lines = picture > 0 || lines * Tall(small) <= high ? lines : 1;

        var most = FamilyShape.IconLarge + FamilySpace.S1 + (2 * Tall(small));
        var second = first.Second is { } fact && card >= CutFrom && most + Tall(small) <= high && (!fact.Uncut || measure.Of(fact, small) <= room) ? fact : null;
        var rows = card < CutFrom || height < TileTall ? 0 : Math.Floor((height - HeadRoom - face.Foot) / Math.Max(1, face.Row)) - 1;
        var free = Math.Floor((high - most - (first.Second is null ? 0 : Tall(small)) - FamilySpace.S1) / Tall(small));
        var others = (int)Math.Clamp(Math.Min(rows, free), 0, face.Others.Count);

        var y = Middle(height, (picture > 0 ? picture + FamilySpace.S1 : 0) + (lines * Tall(small)) + (second is null ? 0 : Tall(small)) + NamesTall(others));
        var pieces = new List<ListFacePiece>();
        if (picture > 0)
        {
            pieces.Add(new ListFacePiece(ListFaceAt.Lead, new GraphBox(Middle(width, picture), y, picture, picture)));
            y += picture + FamilySpace.S1;
        }

        pieces.Add(Inside(ListFaceAt.Name, Fact(name), small, width, y, edge, lines));
        y += lines * Tall(small);
        if (second is not null)
        {
            pieces.Add(Inside(ListFaceAt.Second, second, small, width, y, edge));
            y += Tall(small);
        }

        return [.. pieces, .. Names(face, others, 1, width, y, edge)];
    }

    /// <summary>
    /// How many items a narrow tall card names under what leads it, from item <paramref name="from"/> on: as many as there is room for, and no more than the
    /// tile and the list of that height name. <paramref name="above"/> is how tall what leads it may become, so a wider card names no fewer.
    /// </summary>
    private static int Under(ListFace face, double card, double height, double above, int from, ItemMeasure measure)
    {
        if (face.First is null || card < CutFrom || height < TileTall)
        {
            return 0;
        }

        var free = (int)Math.Floor((height - (2 * Least) - above - FamilySpace.S1) / Tall(FamilyType.Caption));
        return Math.Clamp(Math.Min(free, Math.Min(Named(face, height, measure), 1 + face.Others.Count) - from), 0, 1 + face.Others.Count);
    }

    /// <summary>On how many lines a card too narrow for a list of names says its first item under the count, a sentence broken between its words; one, cut,
    /// where a word of it is wider than the card.</summary>
    private static int Told(ListFace face, double room, double free, double height, ItemMeasure measure)
    {
        var small = FamilyType.Caption;
        if (face.First is not { Sentence: true } first || height < TileTall)
        {
            return 0;
        }

        var holds = Math.Min(ToldMost, (int)Math.Floor(free / Tall(small)));
        return Math.Clamp(measure.Breaks(first.Name, small, room) ? 1 : Wraps(first.Name, room, small, measure), 0, Math.Max(0, holds));
    }

    private const int ToldMost = 5;

    /// <summary>The room a name has under a count from <see cref="CutFrom"/> on.</summary>
    private const double ToldRoom = CutFrom - (2 * FamilySpace.S2);

    private static double NamesTall(int count) => count == 0 ? 0 : FamilySpace.S1 + (count * Tall(FamilyType.Caption));

    private static IEnumerable<ListFacePiece> Names(ListFace face, int count, int from, double width, double y, double edge)
        => Enumerable.Range(from, count).Select(i => Inside(i == 0 ? ListFaceAt.Name : ListFaceAt.Other, Fact(i == 0 ? face.First!.Name : face.Others[i - 1], ColourRole.TextSecondary),
            FamilyType.Caption, width, y + FamilySpace.S1 + ((i - from) * Tall(FamilyType.Caption)), Math.Max(edge, FamilySpace.S2)) with { Index = Math.Max(0, i - 1) });

    /// <summary>
    /// The width from which the list says the first item's end (<see cref="ListFaceItem.EndFrom"/>, <see cref="ListFaceItem.EndWaits"/>).
    /// </summary>
    private static double EndFrom(ListFaceItem first, double end)
        => first is { EndWaits: true, Second: not null } ? Math.Max(first.EndFrom, ItemRows.EndFrom(end)) : first.EndFrom;

    /// <summary>
    /// The second line's words on the first line, 8 behind the name, where the card is too low for a line of their own: from where a name's 120 and 96 of the
    /// words stand, whatever the name's length, a longer name cut. The room of the end is left free at every width, so nothing leaves as the card widens. A
    /// sentence (a headline, a copied text) has the line for itself. Returns how wide the name is beside them; null: they do not stand.
    /// </summary>
    private static double? Beside(ListFaceItem first, double named, double room, ItemMeasure measure)
    {
        if (first.Second is not { } second || first.Sentence)
        {
            return null;
        }

        var needs = measure.Of(second, FamilyType.Caption);
        var words = FamilySpace.S2 + (second.Uncut ? needs : Math.Min(needs, ItemRows.TextLeast));
        return room >= ItemTable.NameLeast + words ? Math.Min(named, room - words) : null;
    }

    /// <summary>The second line's words from <paramref name="x"/> to <paramref name="right"/> at most (<see cref="Beside"/>).</summary>
    private static ListFacePiece Behind(ItemFact second, double x, double right, double y, ItemMeasure measure)
        => new(ListFaceAt.Second, new GraphBox(x + FamilySpace.S2, y, Math.Min(measure.Of(second, FamilyType.Caption), right - x - FamilySpace.S2), Tall(FamilyType.Caption)), second, FamilyType.Caption);

    private static List<ListFacePiece> Line(ListFace face, double width, double height, ItemMeasure measure, double status)
    {
        var low = height < FamilyShape.Row1;
        var (body, small) = (low ? FamilyType.Caption : FamilyType.Body, FamilyType.Caption);
        const double inset = FamilySpace.Inset;
        var (left, right) = (inset, width - inset - status);
        var y = Middle(height, Tall(body));
        var drop = Math.Round(measure.Baseline(body) - measure.Baseline(small));
        var pieces = new List<ListFacePiece>();
        if (face.Answer is { } answer)
        {
            // The room is counted in Body at any height, so a taller line never has less.
            var wide = Reserved(answer, FamilyType.BodyStrong, measure);
            var (says, at) = (body, y);
            if (status > 0 && wide > right - left && Reserved(answer, Strong(small), measure) is var less && less <= right - left)
            {
                // Beside the mark a step smaller, as in a strip.
                (wide, says, at) = (less, small, y + drop);
            }

            var stands = wide <= right - left;
            pieces.Add(new ListFacePiece(stands ? ListFaceAt.Answer : ListFaceAt.Figure, new GraphBox(left, at, Math.Min(wide, right - left), Tall(says)), Fact(stands ? answer.Said : answer.Figure, answer.Role, true), Strong(says)));
            left += wide + FamilySpace.ColumnGap;
        }

        if (face.First is not { } first)
        {
            return pieces;
        }

        var lead = first.Lead is ItemLeadKind.Mark or ItemLeadKind.Picture ? FamilyShape.Icon : 0;
        var text = left + (lead > 0 ? lead + FamilySpace.GlyphGap : 0);
        if (right - text < RowNarrow.NameLeast)
        {
            return pieces;
        }

        if (lead > 0)
        {
            pieces.Add(new ListFacePiece(ListFaceAt.Lead, new GraphBox(left, Middle(height, lead), lead, lead)));
        }

        var end = measure.Of(first.End, small);
        var ending = end > 0 ? right - end - FamilySpace.ColumnGap : right;
        if (end > 0 && width >= EndFrom(first, end) && right - end - FamilySpace.ColumnGap - text >= RowNarrow.NameLeast)
        {
            pieces.Add(new ListFacePiece(ListFaceAt.End, new GraphBox(right - end, y + drop, end, Tall(small)), first.End, small, Align: InkAlign.End));
            right -= end + FamilySpace.ColumnGap;
        }

        var strong = first.Strong && face.Answer is null;
        var step = body with { SemiBold = strong };
        var named = Math.Ceiling(measure.Wide(first.Name, step));
        var beside = Beside(first, named, ending - text, measure);
        pieces.Add(new ListFacePiece(ListFaceAt.Name, new GraphBox(text, y, beside ?? right - text, Tall(body)), Fact(first.Name, strong: strong), step));
        if (beside is { } name)
        {
            pieces.Add(Behind(first.Second!, text + name, ending, y + drop, measure));
        }

        return pieces;
    }

    /// <summary>
    /// A strip and a tile, one stack from the top inset (in the middle of a card too low for it): the answer, the first item, its second line and,
    /// in a tile, the items after it.
    /// </summary>
    private static List<ListFacePiece> Block(ListFace face, double width, double height, ItemMeasure measure, double status, bool tile, double from)
    {
        var (strong, small) = (FamilyType.BodyStrong, FamilyType.Caption);
        const double inset = FamilySpace.Inset;
        var (left, right) = (inset, width - inset);
        var ends = right - status;
        var pieces = new List<ListFacePiece>();
        var first = face.First;

        // A sentence is small where it has little width; from a line's 200 it is as large as the line says it, so a taller card never sets it smaller.
        var type = first?.Sentence == true && width < LineFrom ? small : FamilyType.Body;

        // The foot keeps the inset the first line has over it: a line that does not stand whole over it is not drawn. The answer and the item under it stand
        // in the lowest strip too, in its middle.
        var room = height - (2 * (tile ? inset : from));
        var lowest = Math.Max(room, 2 * Tall(FamilyType.Body));

        // The end stands on its item's line: beside a count it would read as the count's age.
        var end = first?.End is { } said && width >= EndFrom(first, measure.Of(said, small)) ? measure.Of(said, small) : 0;
        var drop = Math.Round(measure.Baseline(type) - measure.Baseline(small));
        var y = 0.0;
        void End(double edge)
            => pieces.Add(new ListFacePiece(ListFaceAt.End, new GraphBox(edge - end, y + drop, end, Tall(small)), first!.End, small, Align: InkAlign.End));

        if (face.Answer is { } answer)
        {
            // Beside the mark it is a step smaller where that keeps it on one line: the mark never gives way to a type size.
            var beside = status > 0 && Reserved(answer, strong, measure) <= right - left;
            var step = beside && Reserved(answer, strong, measure) > ends - left ? Strong(small) : strong;
            var wide = Reserved(answer, step, measure);
            var stands = wide <= ends - left;
            pieces.Add(new ListFacePiece(stands ? ListFaceAt.Answer : ListFaceAt.Figure, new GraphBox(left, y, Math.Min(wide, ends - left), Tall(step)), Fact(stands ? answer.Said : answer.Figure, answer.Role, true), step));
            y += Tall(step);

            // With the mark away its word stands beside it: then it takes a line of its own only where no item would.
            if (!stands && (!beside || first is null || y + Tall(type) > room) && answer.Word.Length > 0 && measure.Wide(answer.Word, Strong(small)) <= right - left)
            {
                pieces.Add(new ListFacePiece(ListFaceAt.Word, new GraphBox(left, y, right - left, Tall(small)), Fact(answer.Word, answer.Role == ColourRole.TextPrimary ? ColourRole.TextSecondary : answer.Role), small));
                y += Tall(small);
            }

            y += tile ? FamilySpace.S1 : 0;
        }

        // An answer over two lines leaves the lowest strip no line for the item.
        if (first is not null && y + Tall(type) <= lowest)
        {
            // A picture leaves where a mark over the corner would take the name's room, or it the room of a second line that is never cut.
            const double pictured = FamilyShape.IconLarge + FamilySpace.GlyphGap;
            bool Holds(double wide) => first.Second is { } fact && (!fact.Uncut || measure.Of(fact, small) <= wide);
            var person = first.Lead == ItemLeadKind.Person && face.Answer is null && !tile && ends - left - pictured >= RowNarrow.NameLeast
                && Holds(right - left) == Holds(right - left - pictured);
            var lead = person ? FamilyShape.IconLarge : first.Lead is ItemLeadKind.Mark or ItemLeadKind.Picture ? FamilyShape.Icon : 0;
            var text = left + (lead > 0 ? lead + FamilySpace.GlyphGap : 0);
            var bold = first.Strong && face.Answer is null;
            var step = type with { SemiBold = bold };
            var nameRight = face.Answer is null ? ends : right;

            // Under 240 wide it stands at the end of the second line, as in the list there: beside the name it would cut a name that a smaller card says whole.
            var under = end > 0 && width < ItemRows.Narrow && first is { EndWaits: false, Second.Uncut: false } && y + Tall(step) + Tall(small) <= room
                && right - text - end - FamilySpace.S2 >= RowNarrow.NameLeast;
            if (!under && end > 0 && nameRight - end - FamilySpace.ColumnGap - text >= RowNarrow.NameLeast)
            {
                End(nameRight);
                nameRight -= end + FamilySpace.ColumnGap;
            }

            // The second line keeps its place, also where a figure or a number in it does not fit and is not said, so that a wider tile names no
            // item less; the name takes the lines that are left, as many as it needs.
            var kept = first.Second is not null && y + Tall(step) + Tall(small) <= room ? Tall(small) : 0;
            var second = Holds(right - text) ? kept : 0;
            var needs = measure.Breaks(first.Name, step, nameRight - text) ? 1 : Wraps(first.Name, nameRight - text, step, measure);
            var others = tile ? Others(face, height, y + Tall(step) + kept, room, step) : After(face, first, y, kept, room, step);
            var free = Math.Floor((room - y - kept - (others * Tall(step))) / Tall(step));
            var lines = (int)Math.Clamp(needs, 1, Math.Clamp(free, 1, first.Sentence ? 3 : 2));
            var tall = lines * Tall(step);
            if (lead > 0)
            {
                pieces.Add(new ListFacePiece(ListFaceAt.Lead, new GraphBox(left, person ? y + Middle(tall + second, lead) : y + Math.Round((Tall(step) - lead) / 2), lead, lead)));
            }

            var named = Math.Ceiling(measure.Wide(first.Name, step));
            var beside = kept == 0 ? Beside(first, named, nameRight - text, measure) : null;
            pieces.Add(new ListFacePiece(ListFaceAt.Name, new GraphBox(text, y, beside ?? nameRight - text, tall), Fact(first.Name, strong: bold), step, lines));
            if (beside is { } name)
            {
                pieces.Add(Behind(first.Second!, text + name, nameRight, y + Math.Round(measure.Baseline(step) - measure.Baseline(small)), measure));
            }

            y += tall;
            if (second > 0)
            {
                pieces.Add(new ListFacePiece(ListFaceAt.Second, new GraphBox(text, y, right - text - (under ? end + FamilySpace.S2 : 0), second), first.Second, small));
                if (under)
                {
                    pieces.Add(new ListFacePiece(ListFaceAt.End, new GraphBox(right - end, y, end, Tall(small)), first.End, small, Align: InkAlign.End));
                }

                y += second;
            }

            // The names after it stand as far apart as rows of one line where the tile has the room, so its foot is not left empty.
            var apart = others == 0 ? 0 : Math.Clamp(Math.Floor((room - y - (others * Tall(step))) / others), 0, Math.Max(0, HeadRoom - Tall(step)));
            for (var i = 0; i < others; i++)
            {
                y += apart;
                pieces.Add(new ListFacePiece(ListFaceAt.Other, new GraphBox(text, y, right - text, Tall(step)), Fact(face.Others[i]), step with { SemiBold = false }, Index: i));
                y += Tall(step);
            }
        }

        // A person's picture may be taller than the words beside it.
        var (head, foot) = pieces.Count == 0 ? (0, 0) : (pieces.Min(p => p.Box.Y), pieces.Max(p => p.Box.Y + p.Box.Height));

        // A strip that says its items alone (files, people, a copied text) stands in its middle, as the narrower card's picture and name do.
        var middle = Middle(height, foot - head);
        var top = (!tile && face.Answer is null ? middle : Math.Min(from, middle)) - head;
        return [.. pieces.Select(p => p with { Box = p.Box with { Y = p.Box.Y + top } })];
    }

    /// <summary>
    /// How many lines <paramref name="text"/> takes in <paramref name="room"/>, so that what stands under it follows its last line; none of its words is wider
    /// than a line (<see cref="ItemMeasure.Breaks"/>).
    /// </summary>
    private static int Wraps(string text, double room, TypeStep step, ItemMeasure measure)
    {
        var (lines, from, fits) = (1, 0, 0);
        for (var i = 1; i <= text.Length; i++)
        {
            if (i < text.Length && !Ends(text[i - 1]))
            {
                continue;
            }

            if (fits > from && measure.Wide(text[from..i].Trim(), step) > room)
            {
                (lines, from) = (lines + 1, fits);
            }

            fits = i;
        }

        return lines;
    }

    /// <summary>Whether a line may end after <paramref name="letter"/>, by the one rule there is for it: two of them are then two words of one letter.</summary>
    private static bool Ends(char letter) => !Letters.Breaks(new string(letter, 2), default, 1);

    private static readonly ItemMeasure Letters = new((text, _) => text.Length, _ => 0);

    /// <summary>How many items after the first a tile names, as the equals of the first: those the list of the same height would show whole, as many as there is room for.</summary>
    private static int Others(ListFace face, double height, double used, double room, TypeStep step)
    {
        var rows = (int)Math.Floor((height - HeadRoom - face.Foot) / Math.Max(1, face.Row));
        var free = (int)Math.Floor((room - used) / Tall(step));
        return Math.Clamp(Math.Min(rows - 1, free), 0, face.Others.Count);
    }

    /// <summary>
    /// How many items after the first a strip names, so that a low card's foot is not left empty: one at most, where the lowest tile and the lowest list name it
    /// too, and only under the lines a long name has without it. A picture as tall as two lines stands beside its own item alone.
    /// </summary>
    private static int After(ListFace face, ListFaceItem first, double used, double kept, double room, TypeStep step)
    {
        var lines = step.LineHeight < FamilyType.Body.LineHeight ? 3 : 2;
        var tile = used + (face.Answer is null ? 0 : FamilySpace.S1) + Tall(step) + kept;
        return first.Lead == ItemLeadKind.Person || used + (lines * Tall(step)) + kept + Tall(step) > room
            ? 0
            : Others(face, TileTall, tile, TileTall - (2 * FamilySpace.Inset), step);
    }

    /// <summary>How many items the next wider form of that height names: the narrowest tile, or the list.</summary>
    private static int Named(ListFace face, double height, ItemMeasure measure)
        => HeadForms.IsList(StripFrom, height, face.Across) ? Math.Max(0, (int)Math.Floor((height - HeadRoom - face.Foot) / Math.Max(1, face.Row)))
            : Laid(face, StripFrom, height, measure, 0, false).Count(p => p.At is ListFaceAt.Name or ListFaceAt.Other);

    /// <summary>The title bar over the list, and a row of one line.</summary>
    private const double HeadRoom = 30;
}
