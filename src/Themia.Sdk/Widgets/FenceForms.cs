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

    /// <summary>The title bar and the items' icons at 16, without their names.</summary>
    TitledMarks,

    /// <summary>Whole icon boxes alone, of a fence whose title bar the user has hidden.</summary>
    Items,

    /// <summary>The items' icons at 16 alone.</summary>
    Marks,

    /// <summary>The fence's name, the items' icons and their count in one line.</summary>
    Strip,

    /// <summary>The fence as one item: its name and how many it holds.</summary>
    Alone,
}

/// <summary>
/// [S-20844] The forms of a fence (<see cref="FenceForm"/>), over <see cref="FormFit"/>. Its icon boxes keep the one size the user
/// picked, so one too small for its title bar and one box shows small icons in the boxes' place ([S-20849]), then itself as one item. The host, which stands the
/// desktop's icons on the boxes, and the fence's view, which draws what is round them, both ask here, each with its own numbers for
/// the same display, so they never disagree. Pure.
/// </summary>
public static class FenceForms
{
    /// <summary>A box put on whole device pixels may stand a hair short of its icon boxes, as <see cref="FenceGrid"/>'s own fit forgives.</summary>
    private const double Slack = 0.99;

    /// <summary>The narrowest title bar worth a column of icon boxes under it: one Medium box. A narrower one has no room for the name.</summary>
    private const double TitledLeast = 80;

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

        var forms = Forms(fence, title, box).ToArray();
        return forms[Math.Max(0, FormFit.Fit([.. forms.Select(f => f.Need)], width, height).Index)].Form;
    }

    /// <summary>Whether the desktop's icons stand in the fence in <paramref name="form"/>; in the others its view draws what there is of them.</summary>
    public static bool HoldsIcons(FenceForm form) => form is FenceForm.Titled or FenceForm.Items;

    /// <summary>Whether the title bar stands in <paramref name="form"/>.</summary>
    public static bool HasBar(FenceForm form) => form <= FenceForm.TitledMarks;

    /// <summary>What each form needs of the fence's box.</summary>
    private static IEnumerable<(FenceForm Form, FormNeed Need)> Forms(IHoldsDesktopItems fence, double title, SizeDip box)
    {
        var across = BoxLeast(fence, box);
        if (title > 0)
        {
            yield return (FenceForm.Titled, OneSize.Need(5, Math.Max(across, TitledLeast), (title + box.Height) * Slack));
            yield return (FenceForm.TitledMarks, MarkForms.Titled(4, title * Slack, title * Slack));
        }
        else
        {
            yield return (FenceForm.Items, OneSize.Need(3, across, box.Height * Slack));
        }

        foreach (var marks in MarkForms.Alone(2, bare: !(title > 0), FamilyShape.Row1))
        {
            yield return (FenceForm.Marks, marks);
        }

        if (title > 0)
        {
            yield return (FenceForm.Strip, MarkForms.Strip(1));
        }

        yield return (FenceForm.Alone, new FormNeed(0, 0, 0, 0));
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
