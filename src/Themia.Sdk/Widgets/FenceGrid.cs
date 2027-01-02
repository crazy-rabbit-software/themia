using Themia.Core.Widgets;
using Themia.Sdk.Items;

namespace Themia.Sdk;

/// <summary>
/// [S-13019] [S-13040] A fence's cells, as pure layout in any unit: fractions of its display for the host (the desktop
/// icon grid, <c>FenceCells</c>), DIPs for a picture of one. A fence is a grid of icon boxes of its own size
/// ([S-19950]) on the desktop's widget grid (the owner,
/// 2026-11-19: "the fence should basically just be a helper to align the icon on the underlying engine"): its title bar is
/// <see cref="TitleCells"/> rows of the widget grid, and under it its body is whole icon boxes (its cell in whole cells of
/// that grid), its items in reading order, as many to a row as the body holds, box against box from the body's top-left. A body
/// with more items than it holds shows whole rows from <see cref="Layout.Scroll"/>; rolled up it has none. [S-19957] The kinds
/// of list are this one layout too (<see cref="Body"/>): a List one box across, as wide as the body; [S-19958] a Horizontal list
/// one line of boxes that scrolls sideways. [S-20210] On a Transparent fence the boxes stand one block of the grid apart
/// (<see cref="Layout.GapX"/>, <see cref="Layout.GapY"/>), as every list's items do. There is no other layout of a fence's items.
/// </summary>
public static class FenceGrid
{
    /// <summary>[S-13040] The title bar's height in rows of the widget grid ([S-06]): every fence's body starts on a grid line.</summary>
    public const int TitleCells = 3;

    /// <summary>
    /// [S-13012] The title bar as a sizing states it, in whole DIPs: grid-fitted (rounded up to whole cells) it is exactly
    /// <see cref="TitleCells"/> rows on every display. A grid cell is the screen's length over that length / 10 rounded,
    /// 9.5..10.5 DIPs on every real screen, and (3 − 1) × 10.5 &lt; 28 ≤ 3 × 9.5. [S-18800] The head base's own height: every
    /// kind with a head has the fence's.
    /// </summary>
    public const double TitleDip = Bases.Head.HeadLayout.Natural;

    /// <summary>The fewest columns a fence made round a selection is laid out with, and the most.</summary>
    public const int MinColumns = 1;

    public const int MaxColumns = 8;

    /// <summary>
    /// One fence's body as cells, in one unit: its top-left (<see cref="Left"/>, <see cref="Top"/>, under the title bar),
    /// its size, one icon box (<see cref="CellWidth"/> × <see cref="CellHeight"/>) and the first row it shows.
    /// </summary>
    /// <param name="Line">[S-19958] One line of boxes, never a second (a Horizontal list): its scroll counts boxes, not rows.</param>
    /// <param name="GapX">[S-20210] The room between two boxes of a row; none where they touch.</param>
    /// <param name="GapY">[S-20210] The room between two rows; none where they touch.</param>
    public readonly record struct Layout(double Left, double Top, double Width, double Height, double CellWidth, double CellHeight, int Scroll, bool Line = false, double GapX = 0, double GapY = 0)
    {
        /// <summary>[S-20210] From one box's left edge to the next one's.</summary>
        public double PitchX => CellWidth + GapX;

        /// <summary>[S-20210] From one row's top to the next one's: what a step of the scroll moves by.</summary>
        public double PitchY => CellHeight + GapY;

        /// <summary>How many boxes a row holds: at least one.</summary>
        public int Columns => Fit(Width, CellWidth, GapX, atLeastOne: true);

        /// <summary>How many whole rows the body shows: none while rolled up (no height); [S-19958] a line at most one.</summary>
        public int Rows => Line ? Math.Min(1, Fit(Height, CellHeight, GapY, atLeastOne: false)) : Fit(Height, CellHeight, GapY, atLeastOne: false);

        /// <summary>How many boxes the body shows at once.</summary>
        public int Shown => Columns * Rows;

        /// <summary>[S-19958] What the scroll counts over <paramref name="count"/> items: rows, a line's items.</summary>
        public int Steps(int count) => Line ? Math.Max(0, count) : RowsOf(count, Columns);

        /// <summary>[S-19958] How many of those the body shows at once.</summary>
        public int Page => Line ? Columns * Rows : Rows;

        /// <summary>The first item the body shows.</summary>
        public int First => Line ? Scroll : Scroll * Columns;

        /// <summary>The furthest the body scrolls with <paramref name="count"/> items: the rows (a line's items) past what it shows.</summary>
        public int MaxScroll(int count) => Math.Max(0, Steps(count) - Page);

        /// <summary>This layout with its scroll kept between none and <see cref="MaxScroll"/> for <paramref name="count"/> items.</summary>
        public Layout Clamped(int count) => this with { Scroll = Math.Clamp(Scroll, 0, MaxScroll(count)) };

        /// <summary>[S-24959] The scroll that shows item <paramref name="index"/>, by the least way from this one; this one for no item.</summary>
        public int Reveal(int index)
        {
            var step = Line ? index : index / Columns;
            return index < 0 || Page <= 0 ? Scroll : step < Scroll ? step : Math.Max(Scroll, step - Page + 1);
        }

        /// <summary>Whether item <paramref name="index"/> stands in a row the body shows now.</summary>
        public bool Shows(int index)
        {
            if (index < 0)
            {
                return false;
            }

            var at = Line ? index - Scroll : (index / Columns) - Scroll;
            return at >= 0 && at < Page;
        }

        /// <summary>
        /// The box of item <paramref name="index"/>: reading order, <see cref="Columns"/> to a row, from the body's top-left,
        /// the scroll's rows above it. Where the body does not show it the box is outside the body.
        /// </summary>
        public (double X, double Y, double W, double H) Cell(int index)
        {
            var i = Math.Max(0, index);
            if (Line)
            {
                return (Left + ((i - Scroll) * PitchX), Top, CellWidth, CellHeight);
            }

            var columns = Columns;
            return (Left + (i % columns * PitchX), Top + (((i / columns) - Scroll) * PitchY), CellWidth, CellHeight);
        }

        /// <summary>
        /// [S-13040] The place in the order the body's cell under (<paramref name="x"/>, <paramref name="y"/>) stands for (the
        /// scroll's rows counted), or -1 where the point is not on a cell the body shows. [S-20211] Between two boxes that
        /// stand apart the point is the nearer one's, so a drop on the block between them lands beside it.
        /// </summary>
        public int SlotAt(double x, double y)
        {
            if (CellWidth <= 0 || CellHeight <= 0 || !double.IsFinite(x) || !double.IsFinite(y))
            {
                return -1;
            }

            var column = At(x - Left, CellWidth, GapX, Columns);
            var row = At(y - Top, CellHeight, GapY, Rows);
            return column < 0 || row < 0 ? -1 : First + (row * Columns) + column;
        }

        /// <summary>
        /// [S-20460] The place a drop anywhere on the body stands for: the cell under the point (<see cref="SlotAt"/>), beside the
        /// last box of a row the nearest one's, in the empty room under the rows a line's by where the point is along it and else
        /// past every item (<see cref="int.MaxValue"/>). -1 off the body, and where it shows no row.
        /// </summary>
        public int PlaceAt(double x, double y)
        {
            if (Rows <= 0 || !(x >= Left && x < Left + Width && y >= Top && y < Top + Height))
            {
                return SlotAt(x, y);
            }

            var foot = Top + (Rows * PitchY) - GapY;
            if (y >= foot && !Line)
            {
                return int.MaxValue;
            }

            var end = Left + (Columns * PitchX) - GapX;
            return SlotAt(x < end ? x : end - (CellWidth / 2), y < foot ? y : foot - (CellHeight / 2));
        }

        /// <summary>The box of <paramref name="count"/> along an axis the place <paramref name="at"/> is on, or nearest to between two; -1 before the first and past the last.</summary>
        private static int At(double at, double cell, double gap, int count)
            => at < 0 || at >= (count * (cell + gap)) - gap ? -1 : Math.Clamp((int)Math.Floor((at + (gap / 2)) / (cell + gap)), 0, count - 1);

        /// <summary>Whether (<paramref name="x"/>, <paramref name="y"/>) is inside the body's whole boxes.</summary>
        public bool Contains(double x, double y) => SlotAt(x, y) >= 0;
    }

    /// <summary>
    /// [S-19957] [S-19958] A fence's body in the kind of list <paramref name="kind"/>, in one unit: a Grid's boxes at
    /// <paramref name="boxWidth"/> × <paramref name="boxHeight"/>; a List's as wide as the body, one to a row; a Horizontal
    /// list's in one line. [S-20210] <paramref name="gapX"/> and <paramref name="gapY"/> stand between two boxes (<see cref="GapOf"/>).
    /// </summary>
    public static Layout Body(ItemStyle kind, double left, double top, double width, double height, double boxWidth, double boxHeight, int scroll, double gapX = 0, double gapY = 0)
        => new(left, top, width, height, kind == ItemStyle.List && width > 0 ? width : boxWidth, boxHeight, scroll, kind == ItemStyle.RowList, gapX, gapY);

    /// <summary>
    /// [S-20210] How many cells of the widget grid stand between two boxes of a fence in the kind of list <paramref name="kind"/> on
    /// <paramref name="ground"/>: one where every list's items stand apart (<see cref="ItemLayout.Apart"/>), none on its card.
    /// </summary>
    public static int GapOf(ItemStyle kind, Themia.Core.Model.WidgetGround ground) => ItemLayout.Apart(kind, ground) ? 1 : 0;

    /// <summary>How many rows <paramref name="count"/> items take in <paramref name="columns"/>.</summary>
    public static int RowsOf(int count, int columns) => count <= 0 ? 0 : ((count - 1) / Math.Max(1, columns)) + 1;

    /// <summary>
    /// How many whole <paramref name="cell"/>s <paramref name="length"/> holds, <paramref name="gap"/> between two and none after
    /// the last (float noise forgiven, and a hundredth of a cell: a body put on whole device pixels may stand a fraction of a pixel short of its boxes).
    /// </summary>
    private const double FitSlack = 0.01;

    private static int Fit(double length, double cell, double gap, bool atLeastOne)
    {
        var n = cell > 0 && double.IsFinite(length) ? (int)Math.Floor(((length + gap) / (cell + gap)) + FitSlack) : 0;
        return atLeastOne ? Math.Max(1, n) : Math.Max(0, n);
    }

    /// <summary>
    /// [S-13008] [S-13976] The DIP size of a fence that shows <paramref name="count"/> items without scrolling, as near square
    /// as the cells allow (<see cref="MinColumns"/>..<see cref="MaxColumns"/> across), with its title bar: as many columns
    /// as rows for a cell at least as tall as it is wide (text below, icon only); for a wide one (text beside) fewer columns
    /// by the cell's own proportion, so the fence is a list of a column or two rather than a wide band.
    /// </summary>
    public static SizeDip Around(int count, SizeDip cell)
    {
        var wide = cell.Width > cell.Height && cell.Height > 0 ? cell.Height / cell.Width : 1;
        var columns = Math.Clamp((int)Math.Ceiling(Math.Sqrt(Math.Max(1, count) * wide)), MinColumns, MaxColumns);
        return new SizeDip(columns * cell.Width, TitleDip + (RowsOf(Math.Max(1, count), columns) * cell.Height));
    }

    /// <summary>
    /// [S-14263] A fence's title bar and one icon box on <paramref name="grid"/>, each whole cells of it as the host counts them
    /// (<see cref="GridCells"/>), as the host lays them on its display (<c>FenceCells</c>): what a picture of a fence (the
    /// sample, a render) lays its cells by. [S-14501] The fence's own box takes any whole cells; its boxes stand from the
    /// body's top-left, and the sliver at its far edge and foot a box does not fill stays empty.
    /// </summary>
    public static (double Title, SizeDip Box) OnGrid(SizeDip cell, ItemGrid grid)
    {
        double Whole(double length) => GridCells.Up(length / grid.Pitch) * grid.Pitch;
        return (Whole(TitleDip), new SizeDip(Whole(cell.Width), Whole(cell.Height)));
    }

    /// <summary>
    /// [S-10901] [S-13976] The fewest icon boxes a fence's body is across: two, or one for a wide box (text beside), which is
    /// a list's column on its own.
    /// </summary>
    public static int MinAcross(SizeDip cell) => cell.Width > cell.Height ? 1 : 2;
}
