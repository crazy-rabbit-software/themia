using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;

namespace Themia.Widget.TopProcesses;

/// <summary>[S-22184] What the process list says in a card too small for its title bar and items ([S-22110]). Pure.</summary>
public static class ProcessFace
{
    /// <summary>The width from which a low card has room for "6.1% CPU" beside a name.</summary>
    private const double WordedFrom = 160;

    /// <summary>Under it (the least card at a widget scale over 1) three characters are cut: two stand, or the kind's glyph.</summary>
    private const double ThreeFrom = 20;

    /// <summary>
    /// The heaviest program's reading: its name and the figure it is ranked by. No title bar says of what a percentage is, so the card does: in the
    /// figure ("6.1% CPU") or on the line under it ("CPU"), which in Dense says the other figure where the first already has its word.
    /// </summary>
    /// <param name="ranked">The programs listed, heaviest first; at least one.</param>
    /// <param name="style">The arrangement they stand in.</param>
    /// <param name="width">The card's width.</param>
    /// <param name="height">The card's height.</param>
    /// <param name="bare">Whether the card is transparent, its view standing over its edges ([S-20611]).</param>
    public static ListFace Of(Locale locale, IReadOnlyList<ProcessSample> ranked, ProcessSort sort, ItemStyle style, double width, double height, bool bare = false)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        var first = ranked[0];
        var (cpu, memory) = (TopProcessesRules.Cpu(locale, first.Cpu), Formatting.Bytes(locale, first.Memory));
        var byMemory = sort == ProcessSort.Memory;
        var slim = style is ItemStyle.ColumnList or ItemStyle.Table;
        string Worded(string share) => TopProcessesStr.Details_Processes_Cpu.Format(locale, ("percent", share));

        // A Compact list says one figure, so its small card has the line under it for that figure's word.
        var worded = !byMemory && Form(width, height, bare) switch
        {
            ListFaceForm.Word or ListFaceForm.Line => width >= WordedFrom,
            ListFaceForm.Strip => !slim && width >= WordedFrom,
            ListFaceForm.Tile => !slim,
            _ => false,
        };
        var figure = byMemory ? memory : cpu;
        var held = TopProcessesRules.Held(locale, sort);
        var least = width < ThreeFrom;
        if (least && (byMemory || first.Cpu >= 0.995))
        {
            return new ListFace { Glyph = Glyphs.Program };
        }

        return new ListFace
        {
            Glyph = Glyphs.Program,
            Row = ItemLayout.RowNatural(ItemLayout.ValueDensity(style)),
            Others = [.. ranked.Skip(1).Select(s => s.Name)],
            Reading = new ListReading(first.Name, worded ? Worded(figure) : figure, ReadoutRules.Split(least ? Formatting.Percent(locale, first.Cpu) : figure).Value)
            {
                Hold = worded ? Worded(held) : held,
                Note = byMemory
                    ? slim ? TopProcessesStr.Details_Settings_Processes_Sort_Memory.Text(locale) : Worded(cpu)
                    : worded && !slim ? memory : TopProcessesStr.Details_Processes_ColCpu.Text(locale),
            },
        };
    }

    /// <summary>The form the card takes; a low transparent one stands in the height its edges leave it, as <see cref="ListFaces.Lay"/> has it.</summary>
    private static ListFaceForm Form(double width, double height, bool bare)
    {
        var form = ListFaces.Form(width, height);
        return bare && form is not (ListFaceForm.Tile or ListFaceForm.List)
            ? ListFaces.Form(width, height - (2 * Math.Max(0, Math.Ceiling(FamilySpace.InsetAt(height)) - FamilySpace.LeastInset)))
            : form;
    }
}
