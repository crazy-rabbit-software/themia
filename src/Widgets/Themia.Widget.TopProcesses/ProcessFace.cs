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
    /// <summary>The heaviest program's reading: its name and the figure it is ranked by, the other figure under it where its item has it too (not in Compact).</summary>
    /// <param name="ranked">The programs listed, heaviest first; at least one.</param>
    /// <param name="style">The arrangement they stand in.</param>
    public static ListFace Of(Locale locale, IReadOnlyList<ProcessSample> ranked, ProcessSort sort, ItemStyle style)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        var first = ranked[0];
        var (cpu, memory) = (TopProcessesRules.Cpu(locale, first.Cpu), Formatting.Bytes(locale, first.Memory));
        var byMemory = sort == ProcessSort.Memory;

        // Three characters at most: from ten percent on the share stands without its decimal.
        var bare = ReadoutRules.Split(byMemory ? memory : first.Cpu >= 0.0995 ? Formatting.Percent(locale, first.Cpu) : cpu).Value;
        return new ListFace
        {
            Glyph = Glyphs.Program,
            Row = ItemLayout.RowNatural(ItemLayout.ValueDensity(style)),
            Others = [.. ranked.Skip(1).Select(s => s.Name)],
            Reading = new ListReading(first.Name, byMemory ? memory : cpu, bare)
            {
                Hold = TopProcessesRules.Held(locale, sort),
                Note = style is ItemStyle.ColumnList or ItemStyle.Table ? null : byMemory ? TopProcessesStr.Details_Processes_Cpu.Format(locale, ("percent", cpu)) : memory,
            },
        };
    }
}
