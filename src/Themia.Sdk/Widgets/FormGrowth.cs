using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-20767] One way a face can stand in its card, for <see cref="FormGrowth"/>: the level of what it says, and how large it draws the
/// one thing the widget is about in a room.
/// </summary>
/// <param name="Level">What it says: forms of one level say the same, a higher one all of that and more.</param>
/// <param name="Size">The size its main value is drawn at in a room (inside the insets) of a width and a height; never less in a larger one.</param>
public sealed record GrowForm(int Level, Func<double, double, double> Size)
{
    /// <summary>The least room its level is said in for its sake; infinite: it draws a level other forms open.</summary>
    public (double Width, double Height) Opens { get; init; } = (double.PositiveInfinity, double.PositiveInfinity);

    /// <summary>The least main size all of it is legible at.</summary>
    public double Least { get; init; }

    /// <summary>What its main value is: sizes are compared inside one look alone (a dial's side is no figure's height).</summary>
    public int Look { get; init; }

    /// <summary>
    /// A block scaled as one: it needs <paramref name="need"/> at scale 1, where its main value is <paramref name="main"/>. It opens its level where
    /// its smallest part is legible, or, larger, at the scale <paramref name="across"/> of its width and <paramref name="down"/> of its height;
    /// never with an infinite one.
    /// </summary>
    public static GrowForm Of(int level, FormNeed need, double main, double across = 0, double down = 0)
    {
        var least = Math.Max(need.Text > 0 ? ScaleFloor.Text / need.Text : 0, need.Glyph > 0 ? ScaleFloor.Glyph / need.Glyph : 0);
        return new GrowForm(level, (width, height) => main * Math.Min(width / need.Width, height / need.Height))
        {
            Least = main * least,
            Opens = (need.Width * Math.Max(least, across), need.Height * Math.Max(least, down)),
        };
    }
}

/// <summary>[S-20767] The form a card holds: its place in the list, the size its main value is drawn at, and whether that is held under what the form would fill.</summary>
public readonly record struct Grown(int Index, double Size, bool Held);

/// <summary>
/// [S-20767] The rule for a face whose card grows (WR-157): a part joins and stays, and what the widget is about never gets smaller for it.
/// The levels of what is said open at rooms, each in every larger one too; the highest open one is drawn, in the form that draws the
/// main value largest. Under a room a higher level opens at, the value is held to the size it has there, so it does not shrink when the part
/// joins. Pure.
/// </summary>
public static class FormGrowth
{
    /// <summary>From this length an axis keeps the family's inset; to <see cref="Small"/> a tenth of itself, as centred forms do (<see cref="FamilySpace.CentredInsetAt"/>), between them the line that joins the two.</summary>
    private const double Whole = 74, Small = 40;

    /// <summary>[S-20767] The inset at both ends of an axis <paramref name="length"/> long: one line for every form, so none of them moves its edge when another takes over.</summary>
    public static double InsetAt(double length)
    {
        var small = FamilySpace.CentredInsetAt(Math.Min(length, Small));
        return !double.IsFinite(length) || length >= Whole ? FamilySpace.Inset
            : length <= Small ? small : small + ((FamilySpace.Inset - small) * (length - Small) / (Whole - Small));
    }

    /// <summary>[S-20768] No inset: a transparent card's (WR-127).</summary>
    public static double NoInset(double length) => 0;

    /// <summary>What <paramref name="inset"/> leaves of an axis <paramref name="length"/> long.</summary>
    public static double Within(double length, Func<double, double> inset) => Math.Max(0, length - (2 * inset(length)));

    /// <summary>The form of <paramref name="forms"/> for a card of <paramref name="width"/> by <paramref name="height"/>, each axis less <paramref name="inset"/> at both ends.</summary>
    public static Grown Fit(IReadOnlyList<GrowForm> forms, double width, double height, Func<double, double> inset)
    {
        ArgumentNullException.ThrowIfNull(forms);
        ArgumentNullException.ThrowIfNull(inset);
        var (across, down) = (Within(width, inset), Within(height, inset));

        var level = int.MinValue;
        foreach (var form in forms)
        {
            if (form.Level > level && Opened(form, across, down))
            {
                level = form.Level;
            }
        }

        if (level == int.MinValue)
        {
            level = forms.Min(f => f.Level);
        }

        return At(forms, level, across, down);
    }

    /// <summary>The form of one level in a room.</summary>
    private static Grown At(IReadOnlyList<GrowForm> forms, int level, double across, double down)
    {
        // Held to what the value is in each room a higher level opens at, taken with this one.
        var look = forms.First(f => f.Level == level).Look;
        var held = double.PositiveInfinity;
        foreach (var opener in forms)
        {
            if (opener.Level > level && opener.Look == look && double.IsFinite(opener.Opens.Width) && double.IsFinite(opener.Opens.Height))
            {
                held = Math.Min(held, At(forms, opener.Level, Math.Max(across, opener.Opens.Width), Math.Max(down, opener.Opens.Height)).Size);
            }
        }

        // A form it is legible in before a larger one it is not.
        var (best, size, whole, reads) = (-1, 0.0, 0.0, false);
        for (var i = 0; i < forms.Count; i++)
        {
            if (forms[i].Level != level)
            {
                continue;
            }

            var full = forms[i].Size(across, down);
            var drawn = Math.Min(full, held);
            var legible = Legible(forms[i], drawn);
            if (best < 0 || (legible && !reads) || (legible == reads && drawn > size + 0.01))
            {
                (best, size, whole, reads) = (i, drawn, full, legible);
            }
        }

        return new Grown(best, size, size < whole);
    }

    /// <summary>Whether <paramref name="form"/> is legible with its main value at <paramref name="size"/>.</summary>
    public static bool Legible(GrowForm form, double size)
    {
        ArgumentNullException.ThrowIfNull(form);
        return size >= form.Least - 0.01;
    }

    private static bool Opened(GrowForm form, double across, double down)
        => across >= form.Opens.Width - 0.01 && down >= form.Opens.Height - 0.01;
}
