using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.TopProcesses;

/// <summary>[S-9702] One process item and the app it is on its view's links ([S-11932]; null: it is no app, [S-11965]).</summary>
public sealed record ProcessItem(Item Item, string? App);

/// <summary>[S-9702] [S-9703] [S-2437] The ranked processes as the item base's items, the list's state, and which items End task. Pure.</summary>
public static class TopProcessesRules
{
    /// <summary>[S-9702] The parts a process item has: the device item's (lead, name, the other figure, the ranked one, its bar).</summary>
    public static IReadOnlyList<ItemPart> Parts => DeviceItems.Parts;

    /// <summary>[S-9702] What the list draws with <paramref name="hidden"/> left out: the device item's shape (the reading at the end, its bar beside it).</summary>
    public static ItemShape Shape(IReadOnlyCollection<ItemPart> hidden) => DeviceItems.Shape(hidden);

    /// <summary>
    /// [S-9702] [S-2412] [S-2413] [S-2414] [S-2433] Each ranked process (or program, grouped) as an item: its key
    /// (<see cref="ProcessTable.RowKey"/>) the id; its program's icon the lead (<see cref="ItemLead.Key"/> the executable's path,
    /// the program glyph without one); its name the title (a group of several with its count, "brave (26)"); the other figure the
    /// subtitle (memory when ranked by processor, processor when ranked by memory); the ranked figure the reading at the end with
    /// its bar: the processor share, or the share of the memory every process listed uses. Grouped, an item is its app
    /// ([S-11932]); one item per process is none ([S-11965]).
    /// </summary>
    /// <param name="ranked">The read ranked (<see cref="ProcessTable.Rank"/>), heaviest first.</param>
    /// <param name="iconPath">The executable whose icon leads a process; null for none known.</param>
    public static IReadOnlyList<ProcessItem> Items(Locale locale, IReadOnlyList<ProcessSample> ranked, ProcessSort sort, bool grouped, Func<ProcessSample, string?>? iconPath = null)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        var memoryTotal = ranked.Sum(s => (double)s.Memory);
        var items = new List<ProcessItem>(ranked.Count);
        foreach (var s in ranked)
        {
            var cpu = Formatting.Percent(locale, s.Cpu);
            var memory = Formatting.Bytes(locale, s.Memory);
            var name = s.Count > 1 ? $"{s.Name} ({LocaleFormat.Integer(locale, s.Count)})" : s.Name;
            var icon = iconPath?.Invoke(s);
            var byMemory = sort == ProcessSort.Memory;
            var split = ReadoutRules.Split(byMemory ? memory : cpu);
            var share = byMemory ? (memoryTotal > 0 ? s.Memory / memoryTotal : 0) : s.Cpu;
            var item = new Item(
                ProcessTable.RowKey(s, grouped),
                name,
                new ItemLead(Glyphs.Program, Key: icon),
                byMemory ? cpu : memory,
                ItemEnd.Reading(split.Value, split.Unit),
                new ItemBar(Math.Clamp(share, 0, 1)),
                Tooltip: $"{name} · {cpu} · {memory}");
            items.Add(new ProcessItem(item, grouped ? ProcessTable.AppKey(s.Name, icon) : null));
        }

        return items;
    }

    /// <summary>
    /// [S-9703] WR-44, WR-54 through the one rule (<see cref="MessageRules"/>): the hub could not list the processes. With items
    /// shown from an earlier read the face stays (null); with none, the problem message says so in place of the items.
    /// </summary>
    public static ItemListState? Unavailable(Locale locale, bool held)
    {
        var @case = MessageRules.Of(FetchStatus.BadResponse, held, list: true);
        return MessageRules.ShowsMessage(@case)
            ? new ItemListState(MessageRules.Tone(@case), Glyphs.ListLayout, TopProcessesStr.Details_Processes_Unavailable.Text(locale))
            : null;
    }

    /// <summary>
    /// [S-2437] Whether an item offers End task: it stands for processes the read still has (<paramref name="members"/>,
    /// <see cref="ProcessTable.Members"/>), none of them Themia itself (<paramref name="ownPid"/>).
    /// </summary>
    public static bool Ends(IReadOnlyCollection<ProcessIdentity> members, int ownPid)
    {
        ArgumentNullException.ThrowIfNull(members);
        return members.Count > 0 && members.All(p => p.Pid != ownPid);
    }
}
