using Themia.Core.Model;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-20840] The forms of a widget whose parts keep one size (a folder's rows and cells, a fence's icons, a note's lines): a
/// larger card shows more of them and a smaller one fewer, so a form holds in a box or does not, and nothing is scaled.
/// <see cref="FormFit"/> picks among them as among any others. Pure.
/// </summary>
public static class OneSize
{
    /// <summary>The narrowest a title bar still says something in: the insets, the start of the title and its search button.</summary>
    public const double BarLeast = (2 * FamilySpace.Inset) + RowForms.NameStart + FamilyShape.LineButton;

    /// <summary>What a kind with such forms tells its title bar's frame: they say where the bar stands, so it asks for no room of its own ([S-20791]).</summary>
    public static readonly HeadItem FormsDecide = new(0, 0, Own: true);

    /// <summary>A form that needs a card of <paramref name="width"/> by <paramref name="height"/>, its insets included, and is chosen in no smaller one.</summary>
    public static FormNeed Need(int detail, double width, double height)
        => new(detail, FamilySpace.Within(width), FamilySpace.Within(height), Whole);

    /// <summary>A type size legible down to a hundredth under scale 1, for a display whose cells are no whole DIP. What <see cref="FormFit.Legible"/> forgives is taken off, or a form would hold in a card a twentieth too small.</summary>
    private const double Whole = (ScaleFloor.Text - LayoutMath.Tolerance) * 1.01;
}

/// <summary>
/// [S-20841] When a title bar that gives way to a small card's content stays all the same: while the widget is rolled up into
/// it, and while it opens again. The card passes every height between then, and the forms of those heights are not its own.
/// </summary>
public sealed class BarHold
{
    private bool _up;
    private bool _opening;

    /// <summary>Whether the bar stays whatever the card's size. <paramref name="room"/>: the size has room for it anyway, so an opening card has arrived.</summary>
    public bool Holds(HeadConfig? head, bool room)
    {
        var up = RollUps.IsUp(head);
        _opening = !up && !room && (_opening || _up);
        _up = up;
        return up || _opening;
    }
}
