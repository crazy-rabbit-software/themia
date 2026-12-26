using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-2311] The Appearance preview's bento: its tiles pack the rectangle, and their boxes stand on the grid a gap apart.</summary>
public sealed class AppearanceBentoTests
{
    [Fact]
    public void S2311_the_bento_tiles_pack_its_rectangle_with_no_hole_or_overlap()
    {
        var covered = new int[AppearanceBento.Columns, AppearanceBento.Rows];
        foreach (var tile in AppearanceBento.Tiles)
        {
            Assert.True(tile.Columns >= 1 && tile.Rows >= 1, $"{tile.Kind} spans no cell");
            Assert.True(tile.Column >= 0 && tile.Row >= 0, $"{tile.Kind} starts outside the bento");
            Assert.True(tile.Column + tile.Columns <= AppearanceBento.Columns && tile.Row + tile.Rows <= AppearanceBento.Rows, $"{tile.Kind} reaches outside the bento");
            for (var c = tile.Column; c < tile.Column + tile.Columns; c++)
            {
                for (var r = tile.Row; r < tile.Row + tile.Rows; r++)
                {
                    covered[c, r]++;
                }
            }
        }

        for (var c = 0; c < AppearanceBento.Columns; c++)
        {
            for (var r = 0; r < AppearanceBento.Rows; r++)
            {
                Assert.True(covered[c, r] == 1, $"cell ({c}, {r}) is covered {covered[c, r]} times");
            }
        }
    }

    [Fact]
    public void S24353_the_bento_is_flat_and_no_kind_stands_in_it_twice()
    {
        var tiles = AppearanceBento.Tiles;
        Assert.Equal(tiles.Count, tiles.Select(t => t.Kind).Distinct().Count());
        Assert.True(AppearanceBento.Width >= 2.5 * AppearanceBento.Height, "the preview stays over the page: it is flat");
    }

    [Fact]
    public void S2311_boxes_stand_a_gap_apart_on_the_grid()
    {
        var tiles = AppearanceBento.Tiles;
        var boxes = AppearanceBento.Boxes(tiles);
        Assert.Equal(tiles.Count, boxes.Count);

        // The bento's outer edges are the tiles' outer edges: the whole is a rectangle of Width × Height grid cells.
        Assert.Equal(0, boxes.Min(b => b.X));
        Assert.Equal(0, boxes.Min(b => b.Y));
        Assert.Equal(AppearanceBento.Width, boxes.Max(b => b.Right));
        Assert.Equal(AppearanceBento.Height, boxes.Max(b => b.Bottom));

        for (var i = 0; i < boxes.Count; i++)
        {
            for (var j = i + 1; j < boxes.Count; j++)
            {
                var (a, b) = (boxes[i], boxes[j]);
                var gapX = Math.Max(b.X - a.Right, a.X - b.Right);
                var gapY = Math.Max(b.Y - a.Bottom, a.Y - b.Bottom);
                var apart = Math.Max(gapX, gapY);
                Assert.True(apart >= 0, $"{tiles[i].Kind} and {tiles[j].Kind} overlap");

                // Side by side in the bento (sharing a stretch of a side): exactly the gap apart.
                if (Beside(tiles[i], tiles[j]))
                {
                    Assert.True(apart == AppearanceBento.GapCells, $"{tiles[i].Kind} and {tiles[j].Kind} stand {apart} apart");
                }
            }
        }
    }

    private static bool Beside(BentoTile a, BentoTile b)
    {
        static bool Overlap(int s, int n, int t, int m) => s < t + m && t < s + n;
        var acrossRows = Overlap(a.Row, a.Rows, b.Row, b.Rows) && (a.Column + a.Columns == b.Column || b.Column + b.Columns == a.Column);
        var acrossColumns = Overlap(a.Column, a.Columns, b.Column, b.Columns) && (a.Row + a.Rows == b.Row || b.Row + b.Rows == a.Row);
        return acrossRows || acrossColumns;
    }
}
