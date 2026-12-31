using Themia.Core.Model;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-22602] The forms a meter's body has, by its size alone.</summary>
public enum MeterForm
{
    /// <summary>Under 60 wide: the figure, its name over it.</summary>
    Alone,

    /// <summary>Under 50 high: one line, the name and the figure.</summary>
    Line,

    /// <summary>Under 80 high and from 240 wide, without a title bar: the name and its line, the figure at the end.</summary>
    Row,

    /// <summary>The figure over its line.</summary>
    Card,
}

/// <summary>
/// [S-22602] What a body of a size gives every kind alike (WR-176: "for the same size the texts in all the widgets should be the same size as
/// well", "the spacing should be the same"): the type steps, the sides and the heights. It takes no facts, so no kind can have its own.
/// </summary>
/// <param name="Side">The text's inset from the card's sides.</param>
/// <param name="Top">Where the first text begins under the body's top.</param>
/// <param name="Name">The height the name takes in the body; 0 under a title bar.</param>
/// <param name="Line">Whether the line under the figure stands.</param>
/// <param name="Graph">[S-22604] Where the graph's space begins under the body's top; null: there is no graph. It never shares its space with a text.</param>
public sealed record MeterSize(MeterForm Form, MeterStep Figure, MeterStep Unit, MeterStep NameStep, double Side, double Top, double Name, bool Line, double? Graph)
{
    /// <summary>
    /// [S-22608] Whether the body is the graph alone (WR-187): under a title bar, where the user hid that, and on a card too small for one. Only a
    /// card too low for a graph is a line of words, unless its title bar is hidden; so is one without a title bar whose graph has nothing to draw yet.
    /// </summary>
    public static bool Alone(MeterFacts? facts, MeterRoom room)
        => room.Style != MeterStyle.Values && MeterLayout.Graphed(facts) && facts is not { Bare: true } && (room.Bar > 0 || (facts?.Picture is not (MeterColumns { Empty: true } or MeterFramed { Empty: true }) && (!room.Named || (facts is not { Worded: true } && !Low(room)))));

    /// <summary>Under 60 high and wide enough for the name beside the figure.</summary>
    private static bool Low(MeterRoom room) => room.Height < CardForms.Of(60) && room.Width >= CardForms.Of(100);

    public static MeterSize Of(MeterRoom room, bool alone = false, bool low = false)
    {
        var (w, h) = (Math.Floor(room.Width), Math.Floor(Math.Max(0, room.Height - room.Bar)));
        static double G(double length) => CardForms.Of(length);
        var bar = room.Bar > 0;
        double Side(double inset) => room.Edgeless ? 0 : inset;
        if (bar || alone)
        {
            return new(MeterForm.Card, MeterStep.BodyStrong, MeterStep.Caption, MeterStep.BodyStrong, Side(FamilySpace.Inset), FamilySpace.S2, 0, false, MeterLayout.Edge(room).End);
        }

        if (w < G(60))
        {
            var step = w < G(32) ? MeterStep.Least : w < G(48) ? MeterStep.CaptionStrong : MeterStep.BodyStrong;
            var over = !room.Named || h < G(44) || w < G(32) ? 0 : MeterSteps.Line(MeterStep.Caption);
            return new(MeterForm.Alone, step, step == MeterStep.Least ? MeterStep.Least : MeterStep.Caption, MeterStep.Caption, 0, 0, over, false, null);
        }

        if (h < G(50) || (low && Low(room)))
        {
            return new(MeterForm.Line, MeterStep.BodyStrong, MeterStep.Caption, MeterStep.BodyStrong, Side(w < G(100) ? FamilySpace.S2 : FamilySpace.Inset), 0, MeterSteps.Line(MeterStep.BodyStrong), false, null);
        }

        var nameStep = w < G(100) ? MeterStep.Caption : MeterStep.BodyStrong;
        if (w >= G(240) && h < G(80))
        {
            return new(MeterForm.Row, MeterStep.Title, MeterStep.Caption, nameStep, Side(FamilySpace.Inset), 0, MeterSteps.Line(nameStep), true, null);
        }

        var name = !room.Named ? 0 : MeterSteps.Line(nameStep);
        var figure = w >= G(240) && h >= G(80) ? MeterStep.Big : w >= G(100) ? MeterStep.Title : MeterStep.BodyStrong;
        var content = name + MeterSteps.Line(figure);
        var small = MeterSteps.Line(MeterStep.Caption);
        var line = content + small <= h - FamilySpace.S1;
        var top = Math.Clamp(Math.Floor((h - content - (line ? small : 0)) / 2), 0, FamilySpace.Inset);
        return new(
            MeterForm.Card,
            figure,
            figure == MeterStep.Big ? MeterStep.Body : MeterStep.Caption,
            nameStep,
            Side(w < G(100) ? FamilySpace.S2 : FamilySpace.Inset),
            top,
            name,
            line,
            null);
    }
}
