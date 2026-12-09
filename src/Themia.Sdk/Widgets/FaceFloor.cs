using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-12833] A face's plan with some of its parts drawn: how wide it is and how tall its ink, at its own size (no inset).</summary>
public readonly record struct FacePlan(double Width, double Ink);

/// <summary>
/// [S-12833] How a face that scales stands in a room: the smallest text it draws (<see cref="Floor"/>: its parts smaller
/// than that give way; 0 while none did, so a piece its kind did not state, a placeholder's reason, is drawn too) and the
/// scale at which the parts left fill the room (<see cref="Scale"/>, as its plan estimates it, never under the main
/// reading's floor): [S-14318] a face grows back into the room a part left, a one-line face too, until one axis stops it
/// (WR-3, WR-4; the owner's "Centred is fine" on the other axis alone).
/// </summary>
public readonly record struct FaceFit(double Floor, double Scale)
{
    /// <summary>Every part drawn, the face as its fit draws it: a room not measured yet.</summary>
    public static FaceFit All => new(0, 1);

    /// <summary>Whether a part of text <paramref name="size"/> is drawn.</summary>
    public bool Draws(double size) => size >= Floor - 1e-9;
}

/// <summary>
/// [S-12833] The one rule for how small a face that scales as one goes (owner, 2026-11-19: "for the widgets that can scale
/// there should basically be no lower limit except for one that makes sense so you can still see the widget"; "the clock has
/// a min height that is way to big"). A face is its <b>main reading</b> (its largest text: a clock's figures, a date's line
/// or its day's number) and smaller parts (a meridiem, the line under, a weekday). The main reading alone sets how small the
/// face goes: until it is drawn at the legibility floor (<see cref="ScaleFloor.Text"/>, 9 DIP). A smaller part is drawn while
/// the face's scale keeps it at that floor too and gives way under it, the smallest first, so no text is ever drawn under 9
/// and none holds the reading large; a part that went never comes back in a smaller room. [S-14318] What is left fills the
/// room (<see cref="FaceFit.Scale"/>), a one-line face (the clock, the date) as a block (<c>ReadingFit</c>, WR-1, WR-4):
/// the clock's world style at 350x70, its city line gone, was held at the scale the line went at and filled neither axis
/// (83 either side, 70 tall). The least box is the main reading alone at its floor in the card's inset
/// (<see cref="LeastBox"/>), never under the grid's least widget.
/// </summary>
public static class FaceFloor
{
    /// <summary>
    /// The least box of the face (no inset): its main reading alone (<paramref name="plan"/> of the largest of
    /// <paramref name="sizes"/>) at the legibility floor.
    /// </summary>
    public static SizeDip LeastBox(IReadOnlyCollection<double> sizes, Func<double, FacePlan> plan)
    {
        ArgumentNullException.ThrowIfNull(sizes);
        ArgumentNullException.ThrowIfNull(plan);
        var levels = Levels(sizes);
        if (levels.Count == 0)
        {
            return new SizeDip(0, 0);
        }

        var main = levels[^1];
        var alone = plan(main);

        // Times the floor, then over the reading's size: a whole box stays whole (364 × 9 / 28 is 117, not 117.00000000000001).
        return ScaleFloor.Least(main) < 1
            ? new SizeDip(alone.Width * ScaleFloor.Text / main, alone.Ink * ScaleFloor.Text / main)
            : new SizeDip(alone.Width, alone.Ink);
    }

    /// <summary>
    /// [S-14790] The size a part of text <paramref name="size"/> gives way at when it goes <paramref name="places"/> places
    /// before the other parts of its size (0: with them). Parts of one size give way together; a kind whose lines of one size
    /// matter in an order (a meeting's time before its place before its organiser) states each a hair under that size, so
    /// they go one at a time in its order, each still judged by its own size (to a millionth of a DIP).
    /// </summary>
    public static double Before(double size, int places) => size - (Math.Max(0, places) * Order);

    /// <summary>[S-14790] The step between two parts of one size in their order of giving way.</summary>
    public const double Order = 1e-6;

    /// <summary>
    /// [S-14790] How near the floor a part is still drawn at it, in DIP: a part an order's step under its size
    /// (<see cref="Before"/>) is judged by its size, so the order decides which goes first, never whether one is legible.
    /// </summary>
    public const double Hair = 1e-4;

    /// <summary>The distinct usable sizes, smallest first.</summary>
    private static List<double> Levels(IReadOnlyCollection<double> sizes)
        => [.. sizes.Where(s => s > 0 && double.IsFinite(s)).Distinct().Order()];
}

/// <summary>
/// [S-12833] A piece of a face (<see cref="FaceParts"/>): its box at the face's own size, the leading in it over its first
/// ink and under its last (from its row's top and bottom), and the text size it gives way at (0: never, it is the main
/// reading or no text: a bar, a ring, a picture).
/// </summary>
public readonly record struct FacePiece(double Width, double Height, double Size = 0, double Over = 0, double Under = 0)
{
    /// <summary>A text line on <paramref name="step"/>, <paramref name="width"/> wide, giving way at <paramref name="size"/> (0: never).</summary>
    public static FacePiece Text(TypeStep step, double width, double size = 0)
    {
        var ink = LineInk.Of(step);
        return new FacePiece(width, step.LineHeight, size, ink.Over, ink.Under);
    }

    /// <summary>A piece that inks its whole box (a bar, a ring, a control row), giving way at <paramref name="size"/> (0: never).</summary>
    public static FacePiece Box(double width, double height, double size = 0) => new(width, height, size);
}

/// <summary>[S-12833] A row of a face's pieces side by side, <paramref name="Gap"/> apart, <paramref name="GapOver"/> under the row above it.</summary>
public sealed record FaceRow(IReadOnlyList<FacePiece> Pieces, double GapOver = 0, double Gap = 0);

/// <summary>
/// [S-12833] A face as <see cref="FaceFloor"/> reads it, stated by its kind: its main reading's text size and its rows of
/// pieces, top to bottom. The sizing takes its least box (<see cref="LeastBox"/>), the view's fit what it draws in a room
/// (<see cref="Fit"/>): the same parts for both.
/// </summary>
public sealed record FaceParts(double Main, IReadOnlyList<FaceRow> Rows)
{
    /// <summary>The text sizes its pieces give way at, the main reading's the largest.</summary>
    public IReadOnlyList<double> Sizes => [Main, .. Rows.SelectMany(r => r.Pieces).Select(p => p.Size).Where(s => s > 0 && s < Main)];

    /// <summary>Whether a piece of text <paramref name="size"/> is drawn where the parts of at least <paramref name="floor"/> are.</summary>
    public bool Keeps(double size, double floor) => size <= 0 || size >= Main || size >= floor - 1e-9;

    /// <summary>Its plan drawing the pieces of at least <paramref name="floor"/>: rows without a piece left go, with their gap.</summary>
    public FacePlan Plan(double floor)
    {
        double width = 0, height = 0, over = 0, under = 0;
        var first = true;
        foreach (var row in Rows)
        {
            var kept = row.Pieces.Where(p => Keeps(p.Size, floor)).ToList();
            if (kept.Count == 0)
            {
                continue;
            }

            var tall = kept.Max(p => p.Height);
            width = Math.Max(width, kept.Sum(p => p.Width) + (row.Gap * (kept.Count - 1)));
            if (first)
            {
                over = kept.Min(p => p.Over);
            }
            else
            {
                height += row.GapOver;
            }

            height += tall;
            under = kept.Min(p => tall - p.Height + p.Under);
            first = false;
        }

        return new FacePlan(width, Math.Max(0, height - over - under));
    }

    /// <summary>What it draws in a room of <paramref name="width"/> × <paramref name="height"/> (the card's content box).</summary>
    public FaceFit Fit(double width, double height) => BlockLayout.Decide(width, height, Sizes, Plan);

    /// <summary>Its least box (no inset): the main reading alone at the floor.</summary>
    public SizeDip LeastBox() => FaceFloor.LeastBox(Sizes, Plan);

    /// <summary>
    /// [S-17842] Its least box (no inset) with every part drawn (WR-18, owner 2026-12-08: "generally speaking a widget should
    /// not change its layout with its size"): the whole face at the scale its smallest text reaches the legibility floor
    /// (<see cref="ScaleFloor.Least"/>), so no part gives way inside a range that starts there.
    /// </summary>
    public SizeDip WholeLeastBox()
    {
        var plan = Plan(0);
        var k = ScaleFloor.Least(Sizes.Min());
        return new SizeDip(plan.Width * k, plan.Ink * k);
    }

    /// <summary>
    /// [S-12833] A Readout on <paramref name="step"/> (<c>ReadoutBlock</c>) as rows: the lead glyph (giving way as the text
    /// it reads like, <see cref="ScaleFloor.AsText"/>), the value (the main reading), the unit (at its step) and the line
    /// under (<paramref name="underWidth"/> wide, its estimate: it is cut to the face's width where it is longer).
    /// </summary>
    public static FaceParts Readout(TypeStep step, ReadoutText text, double underWidth = 0)
    {
        var line = LineInk.Of(step);
        var pieces = new List<FacePiece>(3);
        if (text.Lead)
        {
            var room = (step.LineHeight - step.FontSize) / 2;
            pieces.Add(new FacePiece(step.FontSize + FamilySpace.GlyphGap, step.LineHeight, ScaleFloor.AsText(step.FontSize), room, room));
        }

        pieces.Add(FacePiece.Text(step, HeroFit.Ems(text.Value) * step.FontSize));
        if (!string.IsNullOrEmpty(text.Unit))
        {
            // [S-17841] A unit at the value's size is the value's line: it never gives way before it.
            var size = ReadoutRules.UnitSize(step, text);
            var cap = (step.LineHeight * LineInk.FaceBaseline) - (size * LineInk.FaceCap);
            pieces.Add(new FacePiece(HeroFit.Ems(text.Unit) * size, step.LineHeight, text.UnitAtValue ? 0 : size, Math.Max(line.Over, cap), line.Under));
        }

        List<FaceRow> rows = [new FaceRow(pieces)];
        if (text.LineUnder)
        {
            var under = FamilyType.Under(step);
            rows.Add(new FaceRow([FacePiece.Text(under, underWidth, under.FontSize)]));
        }

        return new FaceParts(step.FontSize, rows);
    }

    /// <summary>These parts and <paramref name="row"/> under them.</summary>
    public FaceParts Then(FaceRow row) => this with { Rows = [.. Rows, row] };

    /// <summary>These parts with <paramref name="piece"/> before their first row's (a glyph beside a reading).</summary>
    public FaceParts Led(FacePiece piece)
        => Rows.Count == 0 ? this with { Rows = [new FaceRow([piece])] } : this with { Rows = [Rows[0] with { Pieces = [piece, .. Rows[0].Pieces] }, .. Rows.Skip(1)] };
}
