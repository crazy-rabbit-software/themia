using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22111] What a list whose answer is a reading says of its first item, read off the texts drawn: its small forms, its rows, its columns.</summary>
internal static class ListWalk
{
    private const double Letter = 6;

    public static ItemMeasure Measure { get; } = new((text, _) => text.Length * Letter, step => step.LineHeight * 0.75);

    /// <summary>A thing said of the item, by any of <paramref name="Words"/>.</summary>
    internal sealed record Said(string Name, params string[] Words);

    /// <summary>
    /// A card that contains another says all of <paramref name="things"/> it says, and which item it is by <paramref name="names"/> or a name cut with an
    /// ellipsis; no text but a name is cut to a part of a figure.
    /// </summary>
    /// <param name="item">The first item at an item's width.</param>
    public static void Contain(string state, ListFace face, Func<double, Item> item, ItemStyle style, ItemShape shape, string[] names, params Said[] things)
        => Contain(state, (_, _) => face, item, style, shape, names, things);

    /// <summary>The same for a kind whose small forms are worded by the card's box.</summary>
    /// <param name="face">The small form of a card this wide and high.</param>
    public static void Contain(string state, Func<double, double, ListFace> face, Func<double, Item> item, ItemStyle style, ItemShape shape, string[] names, params Said[] things)
        => BoxWalk.Contain(state, (w, h) => Says(face(w, h), item, style, shape, names, things, w, h));

    private static IEnumerable<string> Says(ListFace face, Func<double, Item> item, ItemStyle style, ItemShape shape, string[] names, Said[] things, double width, double height)
    {
        var texts = Texts(face, item, style, shape, width, height);
        if (texts.Any(t => names.Contains(t) || t.EndsWith('\u2026')))
        {
            yield return "which one";
        }

        foreach (var thing in things.Where(t => t.Words.Any(word => texts.Any(text => text.Contains(word, StringComparison.Ordinal)))))
        {
            yield return thing.Name;
        }
    }

    /// <summary>
    /// [S-22523] What <paramref name="state"/> says in place of the items: words from <paramref name="least"/> on (a small list row), and a card that
    /// contains another never says it shorter nor loses its action, but where its button first fits: for that the sentence shortens ([S-22522], [S-22526]).
    /// </summary>
    public static void Message(ItemListState state, double least = 60)
    {
        static MessageText Text(string text, double size) => new(Math.Ceiling(text.Length * size * 0.44), [.. text.Split(' ').Select(w => Math.Ceiling(w.Length * size * 0.44))], size * 0.3);
        var said = new MessageMeasure(
            [.. state.Wordings.Select(w => new MessageWords(Text(w, FamilyType.BodySize), Text(w, FamilyType.CaptionSize)))],
            Labels: state.Action is { } action ? [new MessageLabel(Text(action.Label, FamilyType.BodySize).Width + 24, Text(action.Label, FamilyType.CaptionSize).Width + 16)] : [],
            ActionGlyph: state.Action?.Glyph is not null);
        BoxWalk.Contain(state.Sentence, (w, h) => Says(MessageLayout.Lay(w, h, said), said.Wordings.Count, acts: state.Action is not null));

        // Of two cards without the button the message has, the larger never says it shorter either.
        if (state.Action is not null)
        {
            var sides = BoxSides.Of(state.Sentence);
            var laid = sides.Select(w => sides.Select(h => MessageLayout.Lay(w, h, said)).ToArray()).ToArray();
            for (var x = 0; x < sides.Length; x++)
            {
                for (var y = 0; y < sides.Length; y++)
                {
                    var lay = laid[x][y];
                    foreach (var (nx, ny) in new[] { (x + 1, y), (x, y + 1) }.Where(n => n.Item1 < sides.Length && n.Item2 < sides.Length && lay is { Wording: >= 0, Action.Width: <= 0 }))
                    {
                        var next = laid[nx][ny];
                        Check.True(next.Action.Width > 0 || (next.Wording >= 0 && next.Wording <= lay.Wording), $"{state.Sentence} {sides[x]}x{sides[y]}: {lay} then {next}");
                    }
                }
            }
        }

        Check.True(MessageLayout.Lay(least, 30, said).Wording >= 0, $"{state.Sentence}: no words at {least} x 30");

        static IEnumerable<string> Says(MessageLay lay, int wordings, bool acts)
        {
            // Without its button the longer wordings are not counted: they give way to it.
            for (var n = lay.Wording >= 0 && acts && lay.Action.Width <= 0 ? wordings - 1 : lay.Wording; n >= 0 && n < wordings; n++)
            {
                yield return $"wording {n}";
            }

            if (lay.Action.Width > 0)
            {
                yield return "the action";
            }
        }
    }

    /// <summary>The texts drawn, one with less room than it needs cut.</summary>
    public static IReadOnlyList<string> Texts(ListFace face, Func<double, Item> item, ItemStyle style, ItemShape shape, double width, double height)
    {
        if (!HeadForms.IsList(width, height))
        {
            return [.. ListFaces.Lay(face, width, height, Measure).Where(p => p.Words is not null && p.At != ListFaceAt.Other).Select(p => Drawn(p.Words!, p.Box.Width, p.Step))];
        }

        var column = Math.Floor(width / ItemLayout.Columns(width, shape.Flow, shape.ColumnLeast));
        return [.. Lay(item(column), style, column).Pieces.Select(p => Drawn(p.Words, p.Box.Width, p.Step))];
    }

    /// <summary>The item in a row of <paramref name="style"/> <paramref name="width"/> wide.</summary>
    public static ItemRowLay Lay(Item item, ItemStyle style, double width)
        => ItemRows.Lay(item, item.Lines!, ItemDensities.Of(style), width, ItemLayout.RowNatural(ItemDensities.Of(style)), Measure);

    /// <summary>The parts a row shows from 110 to 800 wide are the same whatever the item's values are now: their place follows the width alone.</summary>
    public static void Same(string state, ItemStyle style, params Func<double, Item>[] values)
    {
        for (var width = 110; width <= 800; width += 10)
        {
            var parts = values.Select(v => Parts(Lay(v(width), style, width))).Distinct().ToList();
            Check.True(parts.Count == 1, $"{state} {style} {width}: {string.Join(" | ", parts)}");
        }

        static string Parts(ItemRowLay lay) => string.Join(", ", lay.Pieces.Select(p => $"{p.At} {p.Words.Runs.Count}")) + (lay.Bar is null ? "" : ", bar") + (lay.Lead is null ? "" : ", lead");
    }

    private static string Drawn(ItemFact words, double room, TypeStep step)
        => Measure.Of(words, step) <= room ? words.Text : words.Text[..Math.Clamp((int)(room / Letter) - 1, 0, words.Text.Length)] + "\u2026";
}
