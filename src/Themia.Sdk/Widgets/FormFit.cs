using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-20602] One way a view can stand in its box, stated as data: how much it says and the room it needs for it at its natural
/// size (scale 1), inside the insets. A view lists its forms, the richest first, and <see cref="FormFit"/> picks one; no view
/// compares its size with a number of its own.
/// </summary>
/// <param name="Detail">How much it says: a form with a higher one is taken wherever it is legible. Forms of one detail are two arrangements of the same parts (a row and a stack).</param>
/// <param name="Width">The width its parts need at scale 1, every text whole.</param>
/// <param name="Height">The height its parts need at scale 1.</param>
/// <param name="Text">Its smallest text at scale 1 (0: it has none).</param>
/// <param name="Glyph">Its smallest glyph at scale 1 (0: it has none).</param>
public readonly record struct FormNeed(int Detail, double Width, double Height, double Text, double Glyph = 0)
{
    /// <summary>The width it can still stand in with its long texts cut (a name's ellipsis), at most <see cref="Width"/>; 0: nothing of it is cut.</summary>
    public double Cut { get; init; }

    /// <summary>Its few parts stand in the middle of the card, so it keeps the smaller inset (<see cref="FamilySpace.CentredInsetAt"/>).</summary>
    public bool Centred { get; init; }

    /// <summary>The inset it keeps at both ends of an axis <paramref name="length"/> long.</summary>
    public double InsetAt(double length) => Centred ? FamilySpace.CentredInsetAt(length) : FamilySpace.InsetAt(length);

    /// <summary>[S-20611] The form as it stands in its card, or on a transparent one (<paramref name="bare"/>): there the card takes the inset back, which is the same for every form.</summary>
    public FormNeed On(bool bare) => bare ? this with { Centred = false } : this;

    /// <summary>The size of what the widget is about at scale 1 (its value's text): of two forms of one detail the one that draws this larger wins. 0: <see cref="Text"/>.</summary>
    public double Reads { get; init; }
}

/// <summary>[S-20602] The form a box holds: its place in the list it was picked from, and the one scale its parts are drawn at.</summary>
public readonly record struct FormChoice(int Index, double Scale);

/// <summary>
/// [S-20602] The one rule for what a widget shows at a size (WR-157: "you may add / remove details depending on size, but try to
/// keep it to a minimum"; "design them in a way that they still show useful information even when they are very very small. try
/// to minimize empty spaces as well when they are big"). Of the forms a view states, the richest whose smallest text and glyph
/// are legible (<see cref="ScaleFloor"/>) at the scale that fits the box; of two that say the same, the one that draws what the
/// widget is about larger. The scale is the largest the box holds: a face stops growing only where it reaches the inset on
/// one axis. Where no form is legible the last is drawn, so a widget is never empty. Pure.
/// </summary>
public static class FormFit
{
    /// <summary>The form for a widget of <paramref name="width"/> by <paramref name="height"/>, each inside its insets at that size (<see cref="FormNeed.InsetAt"/>).</summary>
    public static FormChoice Fit(IReadOnlyList<FormNeed> forms, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(forms);
        if (forms.Count == 0)
        {
            return new FormChoice(-1, 1);
        }

        var best = -1;
        var bestScale = 0.0;
        for (var i = 0; i < forms.Count; i++)
        {
            var form = forms[i];
            var scale = ScaleOf(form, width, height);
            if (!Legible(form, scale))
            {
                continue;
            }

            if (best < 0
                || form.Detail > forms[best].Detail
                || (form.Detail == forms[best].Detail && Reads(form) * scale > Reads(forms[best]) * bestScale))
            {
                (best, bestScale) = (i, scale);
            }
        }

        return best >= 0 ? new FormChoice(best, bestScale) : new FormChoice(forms.Count - 1, ScaleOf(forms[^1], width, height));
    }

    /// <summary>
    /// The scale <paramref name="form"/> is drawn at in a widget of that size: as large as its whole parts fit. Where only a long text keeps it
    /// under its natural size, the text is cut (<see cref="FormNeed.Cut"/>) instead, up to the natural size.
    /// </summary>
    public static double ScaleOf(FormNeed form, double width, double height)
    {
        (width, height) = (width - (2 * form.InsetAt(width)), height - (2 * form.InsetAt(height)));
        var whole = Fits(form.Width, form.Height, width, height);
        return form.Cut > 0 && form.Cut < form.Width ? Math.Max(whole, Math.Min(1, Fits(form.Cut, form.Height, width, height))) : whole;
    }

    /// <summary>Whether <paramref name="form"/> reads at <paramref name="scale"/>: its smallest text and glyph at the floor or over it.</summary>
    public static bool Legible(FormNeed form, double scale)
        => (form.Text <= 0 || (form.Text * scale) + LayoutMath.Tolerance >= ScaleFloor.Text)
            && (form.Glyph <= 0 || (form.Glyph * scale) + LayoutMath.Tolerance >= ScaleFloor.Glyph);

    private static double Reads(FormNeed form) => form.Reads > 0 ? form.Reads : form.Text;

    private static double Fits(double needWidth, double needHeight, double width, double height)
    {
        var across = needWidth > 0 ? Math.Max(0, width) / needWidth : double.PositiveInfinity;
        var down = needHeight > 0 ? Math.Max(0, height) / needHeight : double.PositiveInfinity;
        var scale = Math.Min(across, down);
        return double.IsFinite(scale) ? scale : 1;
    }
}
