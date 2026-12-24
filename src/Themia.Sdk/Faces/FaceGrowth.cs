using System.Collections.Concurrent;
using Themia.Core.Widgets;

namespace Themia.Sdk.Faces;

/// <summary>
/// [S-21472] A form a face could take in one box: how far down the face's own order of facts it says all (<paramref name="Detail"/>), the step of
/// its main text, and what leads it (<paramref name="Look"/>: two that are led by different things have no size in common).
/// </summary>
public sealed record FaceForm(int Detail, TypeStep Step, int Look, bool Seconds, Func<List<FaceLine>> Lay);

/// <summary>
/// [S-21472] Which form a box takes, one rule for the clock and the date: the one that says most and, of those, the one on the largest step. A box
/// too small for a fact is held to the step the face has where that fact joins, so a card that grows never says less and never draws its text
/// smaller. It asks of a face only that a form which fits a box fits every larger one.
/// </summary>
public static class FaceGrowth
{
    /// <summary>The largest box looked at, and how far apart the boxes are: a cell of the grid.</summary>
    private const double Most = 800, Cell = 10;

    /// <summary>The least box there is.</summary>
    private const double Least = 20;

    /// <summary>The faces remembered: a desktop has a few clocks and dates, each laid again and again in the same boxes.</summary>
    private const int Remembered = 16;

    private static readonly ConcurrentDictionary<object, Face> Faces = new();

    /// <summary>What was found of one face: the best form's detail, look and size in each box looked at, and the steps held to.</summary>
    private sealed class Face
    {
        public ConcurrentDictionary<(double Width, double Height), (int Detail, int Look, double Size)> Boxes { get; } = new();

        public ConcurrentDictionary<(double Width, double Height), double> Held { get; } = new();

        public ConcurrentDictionary<(double Width, double Height), double> Lengths { get; } = new();

        public ConcurrentDictionary<(double Width, double Height), bool> Joined { get; } = new();
    }

    /// <summary>The form of a box; null: none fits. <paramref name="face"/> names what <paramref name="forms"/> depends on besides the box; <paramref name="most"/>: the detail of a face that says all.</summary>
    public static FaceForm? Pick(object face, int most, double width, double height, Func<double, double, IEnumerable<FaceForm>> forms)
    {
        ArgumentNullException.ThrowIfNull(forms);
        var here = forms(width, height).ToList();
        if (Best(here) is not { } best || best.Detail >= most)
        {
            return Best(here);
        }

        var known = Known(face);
        if (!known.Held.TryGetValue((width, height), out var held))
        {
            held = Later(best, most, width, height, (x, y) => known.Boxes.GetOrAdd((x, y), box => Best(forms(box.Width, box.Height)) is { } form ? (form.Detail, form.Look, form.Step.FontSize) : (-1, 0, 0)));
            known.Held[(width, height)] = held;
        }

        var same = here.Where(f => f.Detail == best.Detail && f.Look == best.Look).ToList();
        return Best(same.Where(f => f.Step.FontSize <= held)) ?? same.MinBy(f => f.Step.FontSize);
    }

    /// <summary>
    /// Whether a fact stands in a box because it <paramref name="joins"/> in it or in one it contains: a fact that once stands stays, and one that would
    /// cost the text its size waits for a box where it does not.
    /// </summary>
    public static bool Since(object face, double width, double height, Func<double, double, bool> joins)
    {
        ArgumentNullException.ThrowIfNull(joins);
        var known = Known(face).Joined;
        return Stands(width, height);

        bool Stands(double x, double y)
        {
            if (x < Least || y < Least)
            {
                return false;
            }

            if (known.TryGetValue((x, y), out var stands))
            {
                return stands;
            }

            stands = joins(x, y) || Stands((Math.Ceiling(x / Cell) - 1) * Cell, y) || Stands(x, (Math.Ceiling(y / Cell) - 1) * Cell);
            known[(x, y)] = stands;
            return stands;
        }
    }

    /// <summary>
    /// A length no larger than the one any larger box has, worked out once: <paramref name="length"/> says a box's own, and <paramref name="least"/> what it can
    /// be at the least in a box, so the boxes that cannot be smaller are not looked at.
    /// </summary>
    public static double Hold(object face, double width, double height, Func<double, double, double> length, Func<double, double, double> least)
    {
        ArgumentNullException.ThrowIfNull(length);
        ArgumentNullException.ThrowIfNull(least);
        var known = Known(face);
        if (known.Held.TryGetValue((width, height), out var held))
        {
            return held;
        }

        held = length(width, height);
        for (var y = Math.Ceiling(height / Cell) * Cell; y <= Most; y += Cell)
        {
            for (var x = Math.Ceiling(width / Cell) * Cell; x <= Most; x += Cell)
            {
                held = least(x, y) < held ? Math.Min(held, known.Lengths.GetOrAdd((x, y), box => length(box.Width, box.Height))) : held;
            }
        }

        known.Held[(width, height)] = held;
        return held;
    }

    private static Face Known(object face)
    {
        if (Faces.Count >= Remembered && !Faces.ContainsKey(face))
        {
            Faces.Clear();
        }

        return Faces.GetOrAdd(face, _ => new Face());
    }

    private static FaceForm? Best(IEnumerable<FaceForm> forms)
    {
        FaceForm? best = null;
        foreach (var form in forms)
        {
            if (best is null || form.Detail > best.Detail || (form.Detail == best.Detail && form.Step.FontSize > best.Step.FontSize))
            {
                best = form;
            }
        }

        return best;
    }

    /// <summary>The least step of the boxes a further fact joins at: along each fact's edge, the narrowest box of every height that holds it.</summary>
    private static double Later(FaceForm now, int most, double width, double height, Func<double, double, (int Detail, int Look, double Size)> best)
    {
        var least = double.PositiveInfinity;
        var (from, top) = (Math.Ceiling(width / Cell) * Cell, Math.Ceiling(height / Cell) * Cell);
        for (var detail = now.Detail + 1; detail <= most; detail++)
        {
            var wide = Most;
            for (var high = top; high <= Most; high += Cell)
            {
                var at = best(wide, high);
                if (at.Detail < detail)
                {
                    continue;
                }

                while (wide - Cell >= from && best(wide - Cell, high) is var narrower && narrower.Detail >= detail)
                {
                    (at, wide) = (narrower, wide - Cell);
                }

                least = at.Look == now.Look ? Math.Min(least, at.Size) : least;
                if (wide - Cell < from)
                {
                    break;
                }
            }
        }

        return least;
    }
}
