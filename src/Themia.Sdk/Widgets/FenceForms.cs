using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Sdk;

/// <summary>[S-20844] How a fence stands in its box, the richest first.</summary>
public enum FenceForm
{
    /// <summary>The title bar and whole icon boxes under it.</summary>
    Titled,

    /// <summary>Whole icon boxes alone: the box holds one, and an icon goes before the bar.</summary>
    Items,

    /// <summary>The fence as one item: its name and how many it holds.</summary>
    Alone,
}

/// <summary>
/// [S-20844] The forms of a fence (<see cref="FenceForm"/>), over <see cref="FormFit"/>. Its icon boxes keep the one size the user
/// picked, so a fence too small for its title bar and one box gives up the bar, then the box. The host, which stands the
/// desktop's icons on the boxes, and the fence's view, which draws what is round them, both ask here, each with its own numbers for
/// the same display, so they never disagree. Pure.
/// </summary>
public static class FenceForms
{
    /// <summary>A box put on whole device pixels may stand a hair short of its icon boxes, as <see cref="FenceGrid"/>'s own fit forgives.</summary>
    private const double Slack = 0.99;

    /// <summary>
    /// The form of <paramref name="fence"/> in a box of <paramref name="width"/> by <paramref name="height"/>, its title bar
    /// <paramref name="title"/> tall (none while hidden) and its icon box <paramref name="box"/>, all in DIPs. Rolled up it is its title bar.
    /// </summary>
    public static FenceForm Fit(IHoldsDesktopItems fence, double width, double height, double title, SizeDip box)
    {
        ArgumentNullException.ThrowIfNull(fence);
        if (RollUps.IsUp(fence))
        {
            return FenceForm.Titled;
        }

        var forms = Enum.GetValues<FenceForm>();
        return forms[Math.Max(0, FormFit.Fit([.. forms.Select(form => Need(fence, form, title, box))], width, height).Index)];
    }

    /// <summary>What <paramref name="form"/> needs of the fence's box.</summary>
    public static FormNeed Need(IHoldsDesktopItems fence, FenceForm form, double title, SizeDip box)
    {
        var across = BoxLeast(fence, box);
        return form switch
        {
            FenceForm.Titled => OneSize.Need(2, title > 0 ? Math.Max(across, OneSize.BarLeast) : across, (title + box.Height) * Slack),
            FenceForm.Items => OneSize.Need(1, across, box.Height * Slack),
            _ => new FormNeed(0, 0, 0, 0),
        };
    }

    /// <summary>The narrowest an item still reads in: a whole icon box, or a List's icon and the start of its name.</summary>
    public static double BoxLeast(IHoldsDesktopItems fence, SizeDip box)
    {
        var look = DesktopLook.Of(fence);
        return look.IsRow
            ? (2 * FamilySpace.Inset) + look.IconSide + FamilySpace.GlyphGap + RowForms.NameStart
            : box.Width * Slack;
    }
}
