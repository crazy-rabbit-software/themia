using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;

namespace Themia.Widget.TopProcesses;

/// <summary>
/// [S-9700] [S-9701] The top processes' options, all on its page ([S-3719]): Rank by ([S-2411]), Group by app
/// ([S-2413]) and the gap; on the Layout tab the kind of list and every list's lines under it ([S-19927]). It has no settings
/// page.
/// </summary>
internal static class TopProcessesMenu
{
    public static void Lines(WidgetMenuLines menu, TopProcessesConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.Add(menu.Choice(Glyphs.Sort, TopProcessesStr.Details_Settings_Processes_Sort_Label.Text(),
            [(ProcessSort.Cpu, TopProcessesStr.Details_Settings_Processes_Sort_Cpu.Text()), (ProcessSort.Memory, TopProcessesStr.Details_Settings_Processes_Sort_Memory.Text())],
            config.SortBy, value => config.SortBy = value));
        menu.Lines.Add(menu.Toggle(Glyphs.Group, TopProcessesStr.Details_Settings_Processes_Group_Label.Text(), config.GroupByName, on => config.GroupByName = on));

        // [S-16673] The gap between the processes; a table has none.
        if (ItemLayout.TakesGap(config.Style))
        {
            menu.Lines.Add(SettingsLine.Separator);
            menu.Lines.Add(ItemMenuLines.Gap(menu, config.Gap, value => config.Gap = value));
        }

        // [S-19927] The Layout tab: every list's.
        ListLayoutLines.Add(menu, config, TopProcessesRules.Parts, ItemMenuLines.DevicePartName);
    }
}
