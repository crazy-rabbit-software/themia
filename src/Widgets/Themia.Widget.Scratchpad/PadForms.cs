using Themia.Core.Model;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;

namespace Themia.Core.Widgets;

/// <summary>[S-20848] How a scratchpad stands in its card, the richest first.</summary>
public enum PadForm
{
    /// <summary>The title bar, the pad and the whole ink bar: inks, nibs, eraser, undo, full screen.</summary>
    Whole,

    /// <summary>The ink bar without its nibs.</summary>
    Inks,

    /// <summary>The ink bar's eraser, undo and full screen, where every ink and nib still is.</summary>
    Tools,

    /// <summary>The title bar and the pad.</summary>
    Titled,

    /// <summary>The pad alone, the drawing as large as the card.</summary>
    Pad,
}

/// <summary>
/// [S-20848] The forms of a scratchpad (<see cref="PadForm"/>), over <see cref="FormFit"/>. The drawing is the widget: it is shown
/// whole at every size, in the card's own shape, and what is round it leaves first, the ink bar by its groups and then the title bar. Pure.
/// </summary>
public static class PadForms
{
    /// <summary>The least pad worth keeping a bar beside.</summary>
    public const double PadLeast = 48;

    /// <summary>The form of <paramref name="config"/>'s pad in a card of <paramref name="width"/> by <paramref name="height"/>. Rolled up it keeps the title bar.</summary>
    public static PadForm Fit(ScratchpadConfig config, double width, double height, int inks, int nibs)
    {
        ArgumentNullException.ThrowIfNull(config);
        var tools = PartRules.Shows(config, ScratchpadPart.Tools);
        if (RollUps.IsUp(config.Head))
        {
            return tools ? PadForm.Whole : PadForm.Titled;
        }

        PadForm[] forms = tools ? Enum.GetValues<PadForm>() : [PadForm.Titled, PadForm.Pad];
        return forms[Math.Max(0, FormFit.Fit([.. forms.Select(form => Need(config, form, inks, nibs))], width, height).Index)];
    }

    /// <summary>What <paramref name="form"/> needs of the card.</summary>
    public static FormNeed Need(ScratchpadConfig config, PadForm form, int inks, int nibs)
    {
        ArgumentNullException.ThrowIfNull(config);
        const double Sides = 2 * FamilySpace.Inset;

        // A card on whole device pixels may be a hair narrower than the bar it is made for.
        const double Hair = 0.5;
        var head = HeadLayout.Height(ItemGrid.Default(), config.Head.Place);
        var barred = head + PadLeast + ScratchpadLayout.Tool + FamilySpace.Inset;
        return form switch
        {
            PadForm.Whole => OneSize.Need(4, ScratchpadLayout.BarWidth(inks, nibs) + Sides - Hair, barred),
            PadForm.Inks => OneSize.Need(3, ScratchpadLayout.InksWidth(inks) + ScratchpadLayout.CommandsWidth + Sides - Hair, barred),
            PadForm.Tools => OneSize.Need(2, ScratchpadLayout.Tool + ScratchpadLayout.CommandsWidth + Sides - Hair, barred),
            PadForm.Titled => OneSize.Need(1, OneSize.BarLeast, head + PadLeast),
            _ => new FormNeed(0, 0, 0, 0),
        };
    }

    /// <summary>
    /// How wide a line is drawn on a pad of <paramref name="width"/> by <paramref name="height"/>, against the width it was drawn at: its
    /// own from the pad's old least size up, thinner with a smaller pad, so a small card shows the drawing and not a blot.
    /// </summary>
    public static double InkScale(double width, double height)
        => width > 0 && height > 0 ? Math.Min(1, Math.Min(width / ScratchpadLayout.Least.Width, height / ScratchpadLayout.Least.Height)) : 1;
}
