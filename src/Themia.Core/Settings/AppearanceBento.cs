using Themia.Sdk;

namespace Themia.Core.Settings;

/// <summary>
/// [S-2311] One tile of the Appearance preview's bento: a widget kind standing on <see cref="Columns"/> ×
/// <see cref="Rows"/> of the bento's cells from (<see cref="Column"/>, <see cref="Row"/>).
/// </summary>
public sealed record BentoTile(string Kind, int Column, int Row, int Columns, int Rows)
{
    /// <summary>The kind as an id.</summary>
    public WidgetId Id => new(Kind);

    /// <summary>The style it stands in, by its name; null for the kind's own first.</summary>
    public string? Style { get; init; }
}

/// <summary>[S-2311] A tile's box in the display's grid cells ([S-06]): whole cells, from the bento's top-left corner.</summary>
public readonly record struct BentoBox(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;

    public int Bottom => Y + Height;
}

/// <summary>
/// [S-2311] [S-24353] The Appearance preview's bento: a small desktop of real cards of mixed kinds, flat enough to stay over the
/// page while its settings scroll, with every part a setting changes on it: a large number, a graph, a list's rows, a bar and its
/// empty part, a month. Pure: the tiles pack the <see cref="Columns"/> × <see cref="Rows"/> rectangle with no hole and no
/// overlap, and <see cref="Boxes"/> lays them on the display's grid, a bento cell <see cref="UnitCells"/> grid cells square and
/// the tiles <see cref="GapCells"/> apart; the preview (<c>AppearancePreview</c>) draws a card on each box.
/// </summary>
public static class AppearanceBento
{
    /// <summary>The bento's columns.</summary>
    public const int Columns = 6;

    /// <summary>The bento's rows.</summary>
    public const int Rows = 2;

    /// <summary>A bento cell's side in grid cells: 140 DIPs on a 10-DIP grid, room for each tile's content at its kind's least size (a tile's on one cell, the clock's 256 on two).</summary>
    public const int UnitCells = 14;

    /// <summary>The space between two tiles in grid cells.</summary>
    public const int GapCells = 2;

    /// <summary>[S-2311] The tiles, in reading order: the clock over the download graph, the tasks over a drive's bar, the month.</summary>
    public static IReadOnlyList<BentoTile> Tiles { get; } =
    [
        new("clock", 0, 0, 2, 1),
        new("tasks", 2, 0, 2, 1),
        new("calendar", 4, 0, 2, 2),
        new("networkDownload", 0, 1, 2, 1),
        new("drive", 2, 1, 2, 1) { Style = "Bar" },
    ];

    /// <summary>The whole bento's width in grid cells.</summary>
    public static int Width => Span(Columns);

    /// <summary>The whole bento's height in grid cells.</summary>
    public static int Height => Span(Rows);

    /// <summary>How many grid cells <paramref name="count"/> bento cells and the gaps between them take.</summary>
    public static int Span(int count) => count <= 0 ? 0 : (count * UnitCells) + ((count - 1) * GapCells);

    /// <summary>[S-2311] Each tile's box in grid cells: its bento cells and the gaps between them, the gap round it left free.</summary>
    public static IReadOnlyList<BentoBox> Boxes(IReadOnlyList<BentoTile> tiles)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        return [.. tiles.Select(t => new BentoBox(t.Column * (UnitCells + GapCells), t.Row * (UnitCells + GapCells), Span(t.Columns), Span(t.Rows)))];
    }
}
