namespace Themia.Sdk.Bases.Head;

/// <summary>[S-25057] Which tabs of a title bar stand in the room it has, and how wide: the first one, each one's width from there on, and whether the button to the others stands after them.</summary>
public sealed record HeadTabLine(int First, IReadOnlyList<double> Widths, bool More)
{
    /// <summary>What the line takes, the button with it.</summary>
    public double Width => Widths.Sum() + (More ? HeadTabFit.Button : 0);

    /// <summary>Whether the tab at <paramref name="index"/> stands.</summary>
    public bool Holds(int index) => index >= First && index < First + Widths.Count;
}

/// <summary>[S-25057] The tabs of a title bar in a room: each as wide as its name, then all of them narrower alike, then the ones round the shown one beside a button that lists them all.</summary>
public static class HeadTabFit
{
    /// <summary>The least a tab is worth its place: a few letters between its insets.</summary>
    public const double Least = 52;

    /// <summary>The widest a name makes its tab.</summary>
    public const double Most = 200;

    /// <summary>The button that lists them all.</summary>
    public const double Button = Kit.FamilyShape.LineButton;

    /// <summary>The line of tabs of the widths <paramref name="natural"/>, the one at <paramref name="shown"/> always on it, in <paramref name="room"/>.</summary>
    public static HeadTabLine Of(IReadOnlyList<double> natural, int shown, double room)
    {
        ArgumentNullException.ThrowIfNull(natural);
        if (natural.Count == 0)
        {
            return new HeadTabLine(0, [], false);
        }

        double[] widths = [.. natural.Select(w => Math.Min(w, Most))];
        if (!double.IsFinite(room) || widths.Sum() <= room)
        {
            return new HeadTabLine(0, widths, false);
        }

        room = Math.Max(0, room);
        if (widths.Sum(w => Math.Min(w, Least)) <= room)
        {
            return new HeadTabLine(0, Narrowed(widths, room), false);
        }

        // Too little even for the button beside the shown one: that one alone, the wheel and the keys reach the others.
        shown = Math.Clamp(shown, 0, widths.Length - 1);
        var beside = room - Button;
        if (beside < Least / 2)
        {
            return new HeadTabLine(shown, [room], false);
        }

        // As many as stand at their least, the shown one the last of them where it is further along.
        var first = shown;
        var last = shown;
        double Needs(int i) => Math.Min(widths[i], Least);
        var taken = Needs(shown);
        while (first > 0 && taken + Needs(first - 1) <= beside)
        {
            taken += Needs(--first);
        }

        while (last < widths.Length - 1 && taken + Needs(last + 1) <= beside)
        {
            taken += Needs(++last);
        }

        return new HeadTabLine(first, Narrowed(widths[first..(last + 1)], beside), true);
    }

    /// <summary>[S-25054] Where among the tabs of <paramref name="line"/> something let go at <paramref name="x"/> stands: before the first tab whose middle is past it.</summary>
    public static int Gap(HeadTabLine line, double x)
    {
        ArgumentNullException.ThrowIfNull(line);
        var at = 0.0;
        for (var i = 0; i < line.Widths.Count; i++)
        {
            if (x < at + (line.Widths[i] / 2))
            {
                return line.First + i;
            }

            at += line.Widths[i];
        }

        return line.First + line.Widths.Count;
    }

    /// <summary>The widest cap under which <paramref name="widths"/> stand in <paramref name="room"/>: a short name keeps its width, the long ones share the rest.</summary>
    private static double[] Narrowed(double[] widths, double room)
    {
        if (widths.Sum() <= room)
        {
            return widths;
        }

        var left = room;
        var cap = 0.0;
        var sorted = widths.Order().ToArray();
        for (var i = 0; i < sorted.Length; i++)
        {
            cap = left / (sorted.Length - i);
            if (sorted[i] > cap)
            {
                break;
            }

            left -= sorted[i];
        }

        return [.. widths.Select(w => Math.Min(w, cap))];
    }
}
