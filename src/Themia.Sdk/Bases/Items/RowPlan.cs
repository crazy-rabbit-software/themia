using System.Collections.Concurrent;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-20613] Every card's form of one item (<see cref="RowForms"/>): how it stands and how large, so that a bigger card never shows less and
/// never draws what the item is about smaller. Both hold by how it is made, not by a limit a form has:
/// <list type="bullet">
/// <item>what a card shows is the richest form legible in it, and a form fits every card larger than one it fits;</item>
/// <item>how large it draws the reading (the name of an item without one) is the least that any card at least as wide and as tall would by itself
/// (<see cref="_most"/>): where a wider card has to draw it smaller to show more, the smaller ones already do.</item>
/// </list>
/// A form counts as legible only at the size every poorer one is legible at too (<see cref="_least"/>), so that size is there to be drawn; a column is narrower than each of them. Pure.
/// </summary>
internal sealed class RowPlan
{
    /// <summary>The cards compared: every cell of the grid to 400, then steps of a tenth, past the largest display.</summary>
    private static readonly double[] Sides = [.. Enumerable.Range(2, 39).Select(i => i * 10.0), .. Enumerable.Range(1, 24).Select(i => 400 * Math.Pow(1.1, i))];

    private const double Noise = 0.01;

    private readonly RowForms.Way[] _ways;

    /// <summary>For each way, the least it may draw what the item is about at.</summary>
    private readonly double[] _least;

    /// <summary>The same with every way that says as much: a stack drawn smaller than that lies down where it can, for a smaller card may hold the line alone.</summary>
    private readonly double[] _alike;

    /// <summary>For each pair of <see cref="Sides"/>, the size the item is drawn at there: the least of every larger card's.</summary>
    private readonly double[,] _most;

    /// <summary>
    /// For each detail, the height from which a line as wide as <see cref="RowForms.LineShape"/> says shows it: a stack says no more than a line does in a card
    /// of its height, or one kind would stand up where its neighbours lie, for its texts and not for the card's shape. An icon and a value alone stand wherever they can be read.
    /// </summary>
    private readonly Dictionary<int, double> _from = [];

    private readonly double _mark, _natural;

    /// <summary>[S-20611] Whether the card takes the inset at its sides back: the parts have its whole width.</summary>
    private readonly bool _bare;

    public RowPlan(RowParts parts, double mark)
    {
        _ways = [.. RowForms.Ways(parts)];
        _mark = mark;
        _bare = parts.Bare;
        _natural = parts.Reading ? parts.EndText : FamilyType.Body.FontSize;
        _least = [.. _ways.Select(w => _ways.Where(o => o == w || (o.Need.Detail < (w.Line ? w.Need.Detail + 1 : w.Need.Detail) && o.Form != RowForm.Column)).Max(o => o.Least))];
        _alike = [.. _ways.Select(w => _ways.Where(o => o.Need.Detail <= w.Need.Detail && o.Form != RowForm.Column).Select(o => o.Least).DefaultIfEmpty(0).Max())];

        foreach (var detail in _ways.Where(w => w.Line && w.Need.Detail > RowForms.PairDetail).Select(w => w.Need.Detail).Distinct().ToList())
        {
            _from[detail] = LineFrom(detail);
        }

        var count = Sides.Length;
        var (across, down) = (new double[_ways.Length, count], new double[_ways.Length, count]);
        for (var i = 0; i < _ways.Length; i++)
        {
            for (var at = 0; at < count; at++)
            {
                (across[i, at], down[i, at]) = (Across(_ways[i], Sides[at]), Down(_ways[i], Sides[at]));
            }
        }

        _most = new double[count, count];
        var room = new (double, double)[_ways.Length];
        for (var x = count - 1; x >= 0; x--)
        {
            for (var y = count - 1; y >= 0; y--)
            {
                for (var i = 0; i < room.Length; i++)
                {
                    room[i] = (across[i, x], down[i, y]);
                }

                var most = Alone(room, Sides[x], Sides[y]);
                most = x + 1 < count ? Math.Min(most, _most[x + 1, y]) : most;
                _most[x, y] = y + 1 < count ? Math.Min(most, _most[x, y + 1]) : most;
            }
        }
    }

    public RowFit Fit(double width, double height)
    {
        if (_ways.Length == 0)
        {
            return new RowFit(RowForm.Full, 1);
        }

        // Everything is held against the card, which a view that stands over its edges is wider than.
        var view = width;
        width = _bare ? FamilySpace.Within(view) : view;
        var room = Array.ConvertAll(_ways, way => (Across(way, width), Down(way, height)));
        var size = SizeAt(width, height);
        var taken = Best(room, width, height, size, wholeFirst: true);
        var scale = taken < 0 ? 0 : Scale(room[taken]);
        taken = taken < 0 ? _ways.Length - 1 : taken;
        var way = _ways[taken];
        scale = scale > 0 ? scale : FormFit.ScaleOf((way.Need with { Cut = 0 }).On(_bare), view, height);
        scale = way.Main > 0 && double.IsFinite(size) ? Math.Min(scale, size / way.Main) : scale;
        var need = way.Need;
        if (way.Line && _mark > 0)
        {
            // As wide as its card must be over the mark's room, which is not drawn at the line's scale.
            var inner = InnerWidth(way, width);
            var more = inner / Math.Max(1, inner - _mark);
            need = need with { Width = need.Width * more, Cut = need.Cut * more };
        }

        return new RowFit(way.Form, scale)
        {
            Inset = (need.On(_bare).InsetAt(view), need.InsetAt(height)),
            Need = need,
            Spare = scale > 0 ? Math.Max(0, ((height - (2 * need.InsetAt(height))) / scale) - need.Height) : 0,
            Wraps = way.Wraps,
        };
    }

    /// <summary>
    /// The size the item is drawn at in any card, also one between two of <see cref="Sides"/> (a view scaled to another display): what the card gives by
    /// itself, never over the larger one's. Over 400 the sides are far apart: the smaller one's holds up to the next.
    /// </summary>
    private double SizeAt(double width, double height)
    {
        static int Under(double length) => Math.Max(0, Array.FindLastIndex(Sides, side => side <= length + Noise));
        var (x, y) = (Under(width), Under(height));
        (width, height) = (width > Close ? Sides[x] : width, height > Close ? Sides[y] : height);
        return Math.Min(Alone(Array.ConvertAll(_ways, way => (Across(way, width), Down(way, height))), width, height), _most[width > Sides[x] + Noise ? x + 1 : x, height > Sides[y] + Noise ? y + 1 : y]);
    }

    /// <summary>Up to here every cell of the grid is compared.</summary>
    private const double Close = 400;

    /// <summary>How large a card draws what the item is about when no other is looked at; infinite where it draws none of it.</summary>
    private double Alone((double Across, double Down)[] room, double width, double height)
    {
        var best = Best(room, width, height, 0, wholeFirst: false);
        if (best < 0 || _ways[best].Main <= 0)
        {
            return double.PositiveInfinity;
        }

        // Never under its natural size where another way of saying as much keeps that: a name is cut, or a stack lies down.
        foreach (var size in new[] { _alike[best], _natural })
        {
            if (Size(best, room) < size - Noise && Best(room, width, height, size, wholeFirst: false) is >= 0 and var other
                && _ways[other].Need.Detail == _ways[best].Need.Detail && (_ways[other].Line || !_ways[best].Line))
            {
                best = other;
            }
        }

        return Size(best, room);
    }

    private static double Scale((double Across, double Down) room) => Math.Min(room.Across, room.Down);

    private double Size(int way, (double Across, double Down)[] room) => _ways[way].Main * Scale(room[way]);

    /// <summary>
    /// The way for a card: of those that draw what the item is about at <paramref name="size"/> or more and of these say most, the one the card's shape
    /// asks for, a column only in one twice as tall as wide, then the one that reads largest. <paramref name="wholeFirst"/>: a text cut only where no whole one stands.
    /// -1: none is legible.
    /// </summary>
    private int Best((double Across, double Down)[] room, double width, double height, double size, bool wholeFirst)
    {
        var line = width >= RowForms.LineShape * height;
        var column = height >= RowForms.ColumnShape * width;
        var detail = -1;
        for (var i = 0; i < _ways.Length; i++)
        {
            detail = _ways[i].Need.Detail > detail && Draws(i, room, size) ? _ways[i].Need.Detail : detail;
        }

        var best = -1;
        var rank = (false, false, false, 0.0);
        for (var i = 0; i < _ways.Length; i++)
        {
            var way = _ways[i];
            if (way.Need.Detail != detail || !Draws(i, room, size))
            {
                continue;
            }

            var reads = (way.Need.Reads > 0 ? way.Need.Reads : way.Main) * (wholeFirst && way.Main > 0 ? 1 : Scale(room[i]));
            var its = (way.Line == line, way.Form != RowForm.Column || column, !wholeFirst || !way.Cuts, reads);
            if (best < 0 || its.CompareTo(rank) > 0)
            {
                (best, rank) = (i, its);
            }
        }

        return best;
    }

    /// <summary>Whether a way stands in the card with what the item is about at <paramref name="size"/> or more.</summary>
    private bool Draws(int i, (double Across, double Down)[] room, double size) => Stands(i, room) && (_ways[i].Main <= 0 || Size(i, room) >= size - Noise);

    /// <summary>
    /// Whether a way is legible in the card, at the size the poorer ones need as well. A line kept small by its card's height alone needs its own only:
    /// no stack stands in a card that low. A second line is cut only where its card is wide enough for it at the natural size.
    /// </summary>
    private bool Stands(int i, (double Across, double Down)[] room)
    {
        var way = _ways[i];
        return FormFit.Legible(way.Need, Scale(room[i]))
            && (!way.Cuts || !new RowFit(way.Form, 1).Extras || room[i].Across >= 1 - 1e-6)
            && (way.Main <= 0 || way.Form == RowForm.Column || (way.Line ? room[i].Across : Scale(room[i])) * way.Main >= _least[i] - Noise);
    }

    private double InnerWidth(RowForms.Way way, double width) => _bare ? width : width - (2 * way.Need.InsetAt(width));

    private double Across(RowForms.Way way, double width)
    {
        var inner = Math.Max(0, InnerWidth(way, width) - (way.Line ? _mark : 0));
        return way.Cuts ? Math.Min(1, inner / way.Need.Cut) : way.Need.Width > 0 ? inner / way.Need.Width : double.PositiveInfinity;
    }

    private double LineFrom(int detail)
    {
        for (var height = Sides[0]; height < Close; height += 5)
        {
            for (var i = 0; i < _ways.Length; i++)
            {
                if (_ways[i].Line && _ways[i].Need.Detail == detail && Stands(i, Array.ConvertAll(_ways, way => (Across(way, height * RowForms.LineShape), Down(way, height)))))
                {
                    return height;
                }
            }
        }

        return Close;
    }

    private double Down(RowForms.Way way, double height)
        => !way.Line && way.Form != RowForm.Column && height < _from.GetValueOrDefault(way.Need.Detail) ? 0
            : way.Need.Height > 0 ? Math.Max(0, height - (2 * way.Need.InsetAt(height))) / way.Need.Height : double.PositiveInfinity;
}

/// <summary>The plans of the last items drawn, dropped together when there are many.</summary>
internal sealed class PlanCache
{
    private const int Most = 128;

    private readonly ConcurrentDictionary<(RowParts Parts, double Mark), RowPlan> _plans = new();

    public RowPlan GetOrAdd((RowParts Parts, double Mark) key, Func<(RowParts Parts, double Mark), RowPlan> make)
    {
        if (_plans.Count >= Most)
        {
            _plans.Clear();
        }

        return _plans.GetOrAdd(key, make);
    }
}
