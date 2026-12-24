using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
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
        => BoxWalk.Contain(state, (w, h) => Says(face, item, style, shape, names, things, w, h));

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
            Assert.True(parts.Count == 1, $"{state} {style} {width}: {string.Join(" | ", parts)}");
        }

        static string Parts(ItemRowLay lay) => string.Join(", ", lay.Pieces.Select(p => $"{p.At} {p.Words.Runs.Count}")) + (lay.Bar is null ? "" : ", bar") + (lay.Lead is null ? "" : ", lead");
    }

    private static string Drawn(ItemFact words, double room, TypeStep step)
        => Measure.Of(words, step) <= room ? words.Text : words.Text[..Math.Clamp((int)(room / Letter) - 1, 0, words.Text.Length)] + "\u2026";
}
