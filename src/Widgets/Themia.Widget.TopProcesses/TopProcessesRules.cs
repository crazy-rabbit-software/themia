using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.TopProcesses;

/// <summary>[S-9702] One process item and the app it is on its view's links ([S-11932]; null: it is no app, [S-11965]).</summary>
public sealed record ProcessItem(Item Item, string? App);

/// <summary>[S-9702] [S-9703] [S-2437] The ranked processes as the item base's items, the list's state, and which items End task. Pure.</summary>
public static class TopProcessesRules
{
    /// <summary>[S-22182] A program under a tenth of a percent of the processor is not listed: it does nothing worth a line.</summary>
    public const double ListedFrom = 0.001;

    /// <summary>[S-9702] [S-22180] The parts a process item has: its icon, its name, the ranked figure, the facts under the name; no bar (four percent of a bar says nothing).</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.End, ItemPart.Subtitle];

    /// <summary>[S-22180] The least a column of a Compact list is wide: its icon, a name and both figures.</summary>
    public const double CompactColumn = 380;

    /// <summary>[S-9702] [S-22180] What the list draws with <paramref name="hidden"/> left out; a Compact list splits into columns only where each still says the other figure.</summary>
    public static ItemShape Shape(IReadOnlyCollection<ItemPart> hidden, ItemStyle style = ItemStyle.DenseList)
        => ItemShape.Of(Parts, hidden, reading: true) with { ColumnLeast = style == ItemStyle.ColumnList ? CompactColumn : ItemLayout.ColumnLeast };

    /// <summary>[S-22182] What the list holds of a read: ranked by processor the programs that use some of it, the busiest always; by memory every one.</summary>
    public static IReadOnlyList<ProcessSample> Listed(IReadOnlyList<ProcessSample> ranked, ProcessSort sort)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        return sort == ProcessSort.Memory ? ranked : [.. ranked.Where((s, i) => i == 0 || s.Cpu >= ListedFrom)];
    }

    /// <summary>[S-22180] A program's share of the processor: under ten percent, where most stand and whole ones are all alike, with a decimal ("6.1%"); from ten on whole ("23%").</summary>
    public static string Cpu(Locale locale, double share)
    {
        var percent = double.IsFinite(share) ? Math.Clamp(share, 0, 1) * 100 : 0;
        return LocaleFormat.Percent(locale, percent, percent >= 9.95 ? 0 : 1);
    }

    /// <summary>
    /// [S-9702] [S-22180] Each ranked process (or program, grouped) as an item: its key (<see cref="ProcessTable.RowKey"/>) the id; its program's icon
    /// the lead (<see cref="ItemLead.Key"/> the executable's path, the program glyph without one); its name; the figure it is ranked by
    /// at the end; the other figure and how many processes it is under the name. Grouped, an item is its app ([S-11932]); one item per
    /// process is none ([S-11965]).
    /// </summary>
    /// <param name="ranked">The read ranked (<see cref="ProcessTable.Rank"/>), heaviest first.</param>
    /// <param name="style">The arrangement they stand in.</param>
    /// <param name="iconPath">The executable whose icon leads a process; null for none known.</param>
    public static IReadOnlyList<ProcessItem> Items(Locale locale, IReadOnlyList<ProcessSample> ranked, ProcessSort sort, bool grouped, ItemStyle style, IReadOnlyCollection<ItemPart>? hidden = null, Func<ProcessSample, string?>? iconPath = null)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        var byMemory = sort == ProcessSort.Memory;
        var items = new List<ProcessItem>(ranked.Count);
        foreach (var s in ranked)
        {
            var (cpu, memory) = (Cpu(locale, s.Cpu), Formatting.Bytes(locale, s.Memory));
            var said = TopProcessesStr.Details_Processes_Cpu.Format(locale, ("percent", cpu));
            var other = byMemory ? said : memory;
            var count = s.Count > 1 ? TopProcessesStr.Details_Processes_Count.Plural(locale, s.Count) : null;
            var icon = iconPath?.Invoke(s);
            var split = ReadoutRules.Split(byMemory ? memory : cpu);
            var held = byMemory ? TopProcessesStr.Details_Processes_Cpu.Format(locale, ("percent", Held(locale, ProcessSort.Cpu))) : Held(locale, ProcessSort.Memory);
            var fact = new ItemFact(other) { Uncut = true, Hold = held };
            ItemFact[] facts =
            [
                .. count is null ? Array.Empty<ItemFact>() : [ItemFact.Join(other, count)! with { Hold = ItemFact.Join(held, count)!.Text }],
                fact,

                // Beside the memory a percent alone is the processor's.
                .. byMemory ? [new ItemFact(cpu) { Uncut = true, Hold = Held(locale, ProcessSort.Cpu) }] : Array.Empty<ItemFact>(),
            ];
            var item = new Item(
                ProcessTable.RowKey(s, grouped),
                s.Name,
                new ItemLead(Glyphs.Program, Key: icon),
                other,
                ItemEnd.Reading(split.Value, split.Unit) with { Hold = HeldEnd(locale, sort) },
                Tooltip: string.Join(" · ", new[] { s.Name, said, memory, count }.OfType<string>()))
            {
                Lines = new ItemLines
                {
                    Lead = ItemLeadKind.Picture,
                    KeepsLead = true,
                    Also = style == ItemStyle.ColumnList ? fact : null,
                    Second = style == ItemStyle.ColumnList ? null : new ItemLine(facts),
                },
                Facts = [.. new[] { fact, ItemFact.Of(count) }.OfType<ItemFact>()],
                Cells = [new(byMemory ? cpu : memory, End: true), new(grouped ? LocaleFormat.Integer(locale, Math.Max(1, s.Count)) : string.Empty, End: true)],
            };
            items.Add(new ProcessItem(DeviceItems.Without(item, hidden), grouped ? ProcessTable.AppKey(s.Name, icon) : null));
        }

        return items;
    }

    /// <summary>The widest a program's share or its memory is written, whatever it is now: what its place is measured by.</summary>
    public static string Held(Locale locale, ProcessSort figure)
        => figure == ProcessSort.Memory ? Formatting.Bytes(locale, 888L << 20) : Cpu(locale, 1);

    /// <summary>[S-22180] The same as an end draws it: the figure, a space, the unit.</summary>
    public static string HeldEnd(Locale locale, ProcessSort figure)
    {
        var split = ReadoutRules.Split(Held(locale, figure));
        return split.Value + ReadoutRules.Behind(split.Unit);
    }

    /// <summary>[S-22181] A table's columns in the order they matter: Program, the ranked figure, the other one, and grouped how many processes it is. The ranked
    /// figure has no bar to leave (<see cref="ItemField.Bare"/>), so a name gives way to it.</summary>
    /// <param name="grouped">Every process of a program is one row, which says how many it is.</param>
    public static IReadOnlyList<ItemField> Fields(Locale locale, ProcessSort sort, bool grouped = true)
    {
        var cpu = TopProcessesStr.Details_Processes_ColCpu.Text(locale);
        var memory = TopProcessesStr.Details_Processes_ColMemory.Text(locale);
        var byMemory = sort == ProcessSort.Memory;
        return
        [
            new(ItemPart.Title, Title: TopProcessesStr.Details_Processes_ColProgram.Text(locale)),
            new(ItemPart.End, Title: byMemory ? memory : cpu, Right: true) { Hold = Widest(sort), Bare = double.PositiveInfinity },
            new(ItemPart.Subtitle, 0, byMemory ? cpu : memory, Right: true) { Hold = Widest(byMemory ? ProcessSort.Cpu : ProcessSort.Memory) },
            .. grouped ? [new(ItemPart.Subtitle, 1, TopProcessesStr.Details_Processes_ColCount.Text(locale), Right: true) { Hold = LocaleFormat.Integer(locale, 888) }] : Array.Empty<ItemField>(),
        ];

        // [S-24470] The widest of all it can be: a column never grows with a figure.
        string Widest(ProcessSort figure) => figure == ProcessSort.Memory ? Formatting.BytesWidest(locale) : Held(locale, ProcessSort.Cpu);
    }

    /// <summary>
    /// [S-22183] The title bar's phrase, all programs together: "31% CPU", or by memory "17 of 32 GB"; none until it is read. It keeps the room of two digits:
    /// a third, for the moments the processor is full, would take the phrase from the least bar for good.
    /// </summary>
    /// <param name="cpu">The processor's load, 0..1; null while not read.</param>
    /// <param name="memory">The PC's memory; null while not read.</param>
    public static ItemFact? Phrase(Locale locale, ProcessSort sort, double? cpu, MemorySnapshot? memory)
        => sort == ProcessSort.Memory
            ? memory is { Total: > 0 } read ? new ItemFact(MeterWords.Of(locale, MemoryFigures.Used(read), read.Total)) { Hold = MeterWords.Of(locale, 88.8 * (1L << 30), read.Total) } : null
            : cpu is { } load ? new ItemFact(TopProcessesStr.Details_Processes_Cpu.Format(locale, ("percent", Formatting.Percent(locale, load)))) { Hold = TopProcessesStr.Details_Processes_Cpu.Format(locale, ("percent", Formatting.Percent(locale, 0.88))) } : null;

    /// <summary>[S-22183] What is left of the phrase in a narrow title bar: "31% CPU" as it is, for a percentage alone does not say of what; by memory "17 GB".</summary>
    public static ItemFact? PhraseBrief(Locale locale, ProcessSort sort, double? cpu, MemorySnapshot? memory)
        => sort != ProcessSort.Memory ? Phrase(locale, sort, cpu, memory)
            : memory is { Total: > 0 } read ? new ItemFact(Used(locale, MemoryFigures.Used(read))) { Hold = Used(locale, 88.8 * (1L << 30)) } : null;

    private static string Used(Locale locale, double bytes) => Formatting.BytesOf(locale, 0, bytes).Whole;

    /// <summary>
    /// [S-22185] What the rolled-up bar says beside its title, longest first, and the same at the widest it can become: all programs together, as the phrase does, at
    /// every width ("31% CPU", "31%"; by memory "17 of 32 GB", "17 GB"). Nothing until it is read.
    /// </summary>
    public static (IReadOnlyList<IReadOnlyList<MeterRun>> Words, IReadOnlyList<IReadOnlyList<MeterRun>> Held) Rolled(Locale locale, ProcessSort sort, double? cpu, MemorySnapshot? memory)
    {
        if (Phrase(locale, sort, cpu, memory) is not { } phrase)
        {
            return ([], []);
        }

        var figure = sort == ProcessSort.Memory ? PhraseBrief(locale, sort, cpu, memory)! : new ItemFact(Formatting.Percent(locale, cpu!.Value)) { Hold = Formatting.Percent(locale, 1) };
        static MeterRun[] Strong(string text) => [new(text, MeterStep.CaptionStrong, ColourRole.TextPrimary)];
        return ([Strong(phrase.Text), Strong(figure.Text)], [Strong(phrase.Hold), Strong(figure.Hold)]);
    }

    /// <summary>
    /// [S-9703] WR-44, WR-54 through the one rule (<see cref="MessageRules"/>): the hub could not list the processes. With items
    /// shown from an earlier read the face stays (null); with none, the problem message says so in place of the items, shorter where the card is
    /// small, with <paramref name="retry"/> as its way out.
    /// </summary>
    public static ItemListState? Unavailable(Locale locale, bool held, Action retry)
    {
        var @case = MessageRules.Of(FetchStatus.BadResponse, held, list: true);
        return MessageRules.ShowsMessage(@case)
            ? new ItemListState(MessageRules.Tone(@case), TopProcessesStr.Details_Processes_Unavailable.Text(locale),
                new ItemStateAction(Strings.Get(locale, Str.Common_Retry), retry) { Glyph = Glyphs.Refresh })
            {
                Shorter = [Strings.Get(locale, Str.Message_CouldNotLoad), Strings.Get(locale, Str.Message_Failed)],
            }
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
