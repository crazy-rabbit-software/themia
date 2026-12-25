using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>A cell of the gallery's pictures' room, in whole DIPs from its top left corner.</summary>
public readonly record struct GalleryRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;
}

/// <summary>
/// [S-21342] [S-21343] Where the gallery's pictures stand in the room its title bar and its margins leave: one pure rule for both styles and every source. Every cell holds a picture, no
/// picture stands twice, and the cells fill the card.
/// </summary>
/// <param name="Cells">The cells in reading order, the first the picture on show.</param>
/// <param name="Turns">Whether the pictures move on by themselves (a slideshow of more than one).</param>
public sealed record GalleryPlan(IReadOnlyList<GalleryRect> Cells, bool Turns)
{
    /// <summary>The gap between two pictures.</summary>
    public const double Gap = FamilySpace.S1;

    /// <summary>[S-21342] A card longer than this for its height shows the pictures that follow beside the one on show.</summary>
    public const double Strip = 2.4;

    /// <summary>[S-21342] A card higher than this for its width shows them under it.</summary>
    public const double Column = 1.7;

    /// <summary>[S-21342] The least short side a strip or a column of pictures stands in; under it there is one.</summary>
    public const double LeastSide = 30;

    /// <summary>The shape a picture is counted on in a strip.</summary>
    private const double Wide = 16.0 / 9;

    /// <summary>[S-21343] The flattest and the tallest even cell a folder with few pictures gets, as width over height.</summary>
    public const double Flattest = 2.4, Tallest = 1 / 1.4;

    /// <summary>A new gallery's size.</summary>
    public static readonly SizeDip Natural = new(300, 200);

    /// <summary>[S-22842] The least card with a title bar: a smaller one is the picture alone.</summary>
    public const double BarWide = 100, BarFrom = 100;

    /// <summary>[S-21342] A new gallery of either style and any source is one size, its title bar with it.</summary>
    public static WidgetSizing Sizing(GalleryConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(Natural.Width, Natural.Height - HeadLayout.NaturalBand), config.Head);
    }

    /// <summary>The plan for <paramref name="config"/> with <paramref name="available"/> pictures in <paramref name="area"/>.</summary>
    public static GalleryPlan For(WidgetArea area, GalleryConfig config, int available)
    {
        ArgumentNullException.ThrowIfNull(config);
        var (width, height) = (Math.Round(area.Width), Math.Round(area.Height));
        if (config.IsSingleSource || available <= 1)
        {
            return new([new GalleryRect(0, 0, width, height)], Turns: false);
        }

        return config.Style == GalleryStyle.Grid
            ? new(Many(width, height, available), Turns: false)
            : new(One(width, height, available), Turns: true);
    }

    /// <summary>[S-21342] The picture on show, filling the card; in a strip or a column the ones that follow it share what is left.</summary>
    private static List<GalleryRect> One(double width, double height, int available)
    {
        var strip = width > Strip * height && height >= LeastSide;
        var column = height > Column * width && width >= LeastSide;
        if (!strip && !column)
        {
            return [new GalleryRect(0, 0, width, height)];
        }

        var first = strip ? Math.Round(height * Wide) : width;
        var rest = (strip ? width : height) - first - Gap;
        var after = Fit(rest, strip ? height : width / Wide);
        if (after > available - 1)
        {
            // Too few pictures to follow it: all of them share the card alike.
            after = available - 1;
            first = Math.Round((((strip ? width : height) + Gap) / available) - Gap);
            rest = (strip ? width : height) - first - Gap;
        }

        var cells = new List<GalleryRect> { strip ? new(0, 0, first, height) : new(0, 0, width, first) };
        for (var i = 0; i < after; i++)
        {
            var (at, length) = Share(rest, after, i);
            cells.Add(strip ? new(first + Gap + at, 0, length, height) : new(0, first + Gap + at, width, length));
        }

        return cells;
    }

    /// <summary>
    /// [S-21343] As many pictures as the card holds, or all there are: rows of one height that fill the card. Pictures that make no even grid
    /// of a picture's shape stand in rows that differ by one, the shorter rows first, so the first picture is never the smaller.
    /// </summary>
    private static List<GalleryRect> Many(double width, double height, int available)
    {
        var count = Math.Min(Columns(width) * Rows(height), available);
        var rows = RowsFor(width, height, count);
        var (least, more) = Math.DivRem(count, rows);
        var cells = new List<GalleryRect>(count);
        for (var row = 0; row < rows; row++)
        {
            var (y, down) = Share(height, rows, row);
            var columns = least + (row >= rows - more ? 1 : 0);
            for (var column = 0; column < columns; column++)
            {
                var (x, across) = Share(width, columns, column);
                cells.Add(new GalleryRect(x, y, across, down));
            }
        }

        return cells;
    }

    /// <summary>
    /// [S-21343] The columns a card has room for, by its width alone, and the rows by its height alone: so a card larger either way never
    /// shows fewer pictures. Up to three in small cells, from there as many as stand in larger ones.
    /// </summary>
    private static int Columns(double width) => Math.Max(Math.Min(3, Fit(width, 64)), Fit(width, 100));

    /// <inheritdoc cref="Columns"/>
    private static int Rows(double height) => Math.Max(Math.Min(3, Fit(height, 56)), Fit(height, 75));

    /// <summary>[S-21343] In how many rows <paramref name="count"/> pictures stand: even cells of a picture's shape before uneven rows, then the nearest 4 : 3.</summary>
    private static int RowsFor(double width, double height, int count)
    {
        var (best, uneven, off) = (1, true, double.PositiveInfinity);
        for (var rows = 1; rows <= count && Side(height, rows) > 0; rows++)
        {
            var (least, more) = Math.DivRem(count, rows);
            var flat = Side(width, least) / Side(height, rows);
            var narrow = more == 0 ? flat : Side(width, least + 1) / Side(height, rows);
            if (!(narrow > 0))
            {
                continue;
            }

            var odd = more > 0 || flat is < Tallest or > Flattest;
            var from = Math.Max(Math.Abs(Math.Log(flat * 3 / 4)), Math.Abs(Math.Log(narrow * 3 / 4)));
            if ((!odd && uneven) || (odd == uneven && from < off))
            {
                (best, uneven, off) = (rows, odd, from);
            }
        }

        return best;
    }

    /// <summary>How many parts near <paramref name="side"/> long, a gap apart, stand along <paramref name="length"/>; at least one.</summary>
    private static int Fit(double length, double side) => Math.Max(1, (int)Math.Round((length + Gap) / (side + Gap), MidpointRounding.AwayFromZero));

    private static double Side(double length, int count) => (length - ((count - 1) * Gap)) / count;

    /// <summary>The <paramref name="index"/>th of <paramref name="count"/> even parts of <paramref name="length"/>, on whole DIPs.</summary>
    private static (double At, double Length) Share(double length, int count, int index)
    {
        var at = Math.Round(index * (length + Gap) / count);
        return (at, Math.Round((index + 1) * (length + Gap) / count) - Gap - at);
    }

    /// <summary>
    /// [S-20885] How wide a sticker's outline is drawn in a card of <paramref name="width"/> by <paramref name="height"/>: what the
    /// setting says on a new card, the same share of a smaller or larger sticker, at least 1.
    /// </summary>
    public static double OutlineAt(double setting, double width, double height)
        => Math.Max(1, setting * Math.Min(width, height) / Math.Min(Natural.Width, Natural.Height));
}
