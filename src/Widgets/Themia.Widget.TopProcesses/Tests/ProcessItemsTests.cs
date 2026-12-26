using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.TopProcesses.Tests;

/// <summary>[S-9702] [S-9703] [S-9704] [S-22180]..[S-22183] A process as an item, the programs listed, the phrase, the list's state and which items offer End task.</summary>
public sealed class ProcessItemsTests
{
    private const long Mb = 1024 * 1024;

    private static ProcessSample P(string name, double cpu, long memory, int pid, long created = 1, int count = 1)
        => new(name, cpu, memory, count, new ProcessIdentity(pid, created));

    private static readonly ProcessSample[] Read =
    [
        P("chrome", 0.10, 300 * Mb, 20, 5), P("Chrome", 0.20, 100 * Mb, 21, 6), P("code", 0.25, 600 * Mb, 30), P("svchost", 0.05, 0, 40),
    ];

    private static string[] Texts(ItemLine? line) => [.. (line?.Left ?? []).Select(f => f.Text)];

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S9702_S22180_by_processor_an_item_is_its_icon_name_and_share_its_memory_and_count_under_it(Locale locale)
    {
        var ranked = ProcessTable.Rank(Read, ProcessSort.Cpu, group: true);
        var items = TopProcessesRules.Items(locale, ranked, ProcessSort.Cpu, grouped: true, ItemStyle.DenseList, iconPath: s => s.Name == "code" ? @"C:\VS\Code.exe" : null);

        Assert.Equal(["chrome", "code", "svchost"], items.Select(i => i.Item.Id));
        var chrome = items[0].Item;
        var (memory, count) = (Formatting.Bytes(locale, 400 * Mb), TopProcessesStr.Details_Processes_Count.Plural(locale, 2));
        Assert.Equal(("chrome", LocaleFormat.Percent(locale, 30, 0)), (chrome.Title, chrome.End!.Value + chrome.End.Unit));
        Assert.Equal([$"{memory} · {count}", memory], Texts(chrome.Lines!.Second));
        Assert.Null(chrome.Bar);
        Assert.Equal((Glyphs.Program, null), (chrome.Lead!.Glyph, chrome.Lead.Key));
        Assert.Equal((ItemLeadKind.Picture, true), (chrome.Lines.Lead, chrome.Lines.KeepsLead));
        Assert.Equal(@"C:\VS\Code.exe", items[1].Item.Lead!.Key);

        // One process says no count; Compact says the memory alone.
        Assert.Equal([Formatting.Bytes(locale, 600 * Mb)], Texts(items[1].Item.Lines!.Second));
        var compact = TopProcessesRules.Items(locale, ranked, ProcessSort.Cpu, grouped: true, ItemStyle.ColumnList)[0].Item;
        Assert.Equal((memory, null), (compact.Lines!.Also!.Text, compact.Lines.Second));
    }

    [Fact]
    public void S9702_S22180_by_memory_the_figures_swap()
    {
        var ranked = ProcessTable.Rank(Read, ProcessSort.Memory, group: true);
        var items = TopProcessesRules.Items(Locale.En, ranked, ProcessSort.Memory, grouped: true, ItemStyle.DenseList);

        Assert.Equal(["code", "chrome", "svchost"], items.Select(i => i.Item.Id));
        Assert.Equal(["25% CPU", "25%"], Texts(items[0].Item.Lines!.Second));
        Assert.Equal(("600", " MB"), (items[0].Item.End!.Value, items[0].Item.End!.Unit));
        Assert.Equal(["30% CPU · 2 processes", "30% CPU", "30%"], Texts(items[1].Item.Lines!.Second));
    }

    [Fact]
    public void S22182_a_program_that_does_nothing_is_not_listed_by_processor_the_busiest_always_is()
    {
        ProcessSample[] read = [P("a", 0.02, 1, 1), P("b", 0.001, 1, 2), P("c", 0.0009, 1, 3), P("d", 0, 9 * Mb, 4)];
        Assert.Equal(["a", "b"], TopProcessesRules.Listed(read, ProcessSort.Cpu).Select(s => s.Name));
        Assert.Equal(["d"], TopProcessesRules.Listed([read[3]], ProcessSort.Cpu).Select(s => s.Name));
        Assert.Equal(4, TopProcessesRules.Listed(read, ProcessSort.Memory).Count);
    }

    [Fact]
    public void S22183_the_phrase_is_the_whole_and_empty_until_it_is_read()
    {
        const ulong Gb = 1024UL * 1024 * 1024;
        Assert.Equal("31% CPU", TopProcessesRules.Phrase(Locale.En, ProcessSort.Cpu, 0.31, null)!.Text);
        Assert.Equal(MeterWords.Of(Locale.En, 16.0 * Gb, 32.0 * Gb), TopProcessesRules.Phrase(Locale.En, ProcessSort.Memory, 0.31, new MemorySnapshot(32 * Gb, 16 * Gb))!.Text);
        Assert.Null(TopProcessesRules.Phrase(Locale.En, ProcessSort.Cpu, null, new MemorySnapshot(32 * Gb, 16 * Gb)));
        Assert.Null(TopProcessesRules.Phrase(Locale.En, ProcessSort.Memory, 0.31, null));
    }

    [Theory]
    [InlineData(0.0, "0.0%")]
    [InlineData(0.0994, "9.9%")]
    [InlineData(0.0996, "10%")]
    [InlineData(0.234, "23%")]
    [InlineData(1.0, "100%")]
    public void S22180_a_share_has_a_decimal_under_ten_percent_alone(double cpu, string said) => Assert.Equal(said, TopProcessesRules.Cpu(Locale.En, cpu));

    [Fact]
    public void S22181_a_table_as_narrow_as_170_says_the_ranked_figure_beside_the_longest_name()
    {
        foreach (var sort in new[] { ProcessSort.Cpu, ProcessSort.Memory })
        {
            var fields = TopProcessesRules.Fields(Locale.En, sort);
            for (var width = 170; width <= 300; width += 10)
            {
                var columns = ItemTable.Choose([.. fields.Select(f => (f, f.Part == ItemPart.Title ? 300 : Math.Max(f.Hold.Length, f.Title!.Length) * 6.0))], f => fields.ToList().IndexOf(f), width - 24, lead: true);
                Assert.Contains(columns, c => c.Part == ItemPart.End);
                Assert.True(columns.Single(c => c.Part == ItemPart.Title).Width >= ItemTable.NameLeastByReading, $"{sort} {width}");
            }
        }
    }

    [Fact]
    public void S22185_rolled_up_the_bar_says_all_programs_together_at_every_width()
    {
        const ulong Gb = 1024UL * 1024 * 1024;
        static string[] Said(IReadOnlyList<IReadOnlyList<MeterRun>> words) => [.. words.Select(w => string.Concat(w.Select(r => r.Text)))];
        var cpu = TopProcessesRules.Rolled(Locale.En, ProcessSort.Cpu, 0.31, null);
        Assert.Equal(["31% CPU", "31%"], Said(cpu.Words));
        Assert.Equal(cpu.Words.Count, cpu.Held.Count);
        Assert.Equal(["17 of 32 GB", "17 GB"], Said(TopProcessesRules.Rolled(Locale.En, ProcessSort.Memory, null, new MemorySnapshot(32 * Gb, 15 * Gb)).Words));
        Assert.Empty(TopProcessesRules.Rolled(Locale.En, ProcessSort.Cpu, null, null).Words);
    }

    [Fact]
    public void S22183_a_narrow_title_bar_keeps_the_phrases_word()
    {
        const ulong Gb = 1024UL * 1024 * 1024;
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            var said = Themia.Sdk.Bases.Head.HeadPhrase.Wordings(TopProcessesRules.Phrase(locale, ProcessSort.Cpu, 0.31, null), TopProcessesRules.PhraseBrief(locale, ProcessSort.Cpu, 0.31, null));
            Assert.True(said.Figured);
            Assert.Contains("CPU", Assert.Single(said.Words).Text);
        }

        var memory = new MemorySnapshot(32 * Gb, 15 * Gb);
        Assert.Equal(["17 of 32 GB", "17 GB"], Themia.Sdk.Bases.Head.HeadPhrase.Wordings(TopProcessesRules.Phrase(Locale.En, ProcessSort.Memory, null, memory), TopProcessesRules.PhraseBrief(Locale.En, ProcessSort.Memory, null, memory)).Words.Select(w => w.Text));
    }

    [Fact]
    public void S22186_no_made_up_process_has_an_id_or_a_program_windows_would_be_asked_for()
    {
        foreach (var read in new[] { SampleRows.Many(1), SampleRows.Many(2) })
        {
            var asked = new List<int>();
            var paths = new ProcessPathCache(pid =>
            {
                asked.Add(pid);
                return null;
            });
            Assert.All(read, s => Assert.Null(paths.PathOf(s.Process)));
            Assert.Empty(asked);

            // An executable that is said, though empty, is not looked for by the process's name either.
            Assert.All(read, s => Assert.Equal(string.Empty, s.Image));
            Assert.Equal(300, read.Select(s => ProcessTable.RowKey(s, grouped: false)).Distinct().Count());
        }

        Assert.NotEqual(SampleRows.Many(1).MaxBy(s => s.Cpu).Name[^3..], SampleRows.Many(2).MaxBy(s => s.Cpu).Name[^3..]);
    }

    [Fact]
    public void S22181_a_tables_columns_follow_the_ranking()
    {
        var ranked = ProcessTable.Rank(Read, ProcessSort.Cpu, group: true);
        Assert.Equal(["Program", "CPU", "Memory", "Processes"], TopProcessesRules.Fields(Locale.En, ProcessSort.Cpu).Select(f => f.Title));
        Assert.Equal(["Program", "Memory", "CPU", "Processes"], TopProcessesRules.Fields(Locale.En, ProcessSort.Memory).Select(f => f.Title));
        Assert.Equal(["Program", "CPU", "Memory"], TopProcessesRules.Fields(Locale.En, ProcessSort.Cpu, grouped: false).Select(f => f.Title));
        Assert.Equal(["400 MB", "2"], TopProcessesRules.Items(Locale.En, ranked, ProcessSort.Cpu, grouped: true, ItemStyle.Table)[0].Item.Cells.Select(c => c.Text));
        Assert.Empty(TopProcessesRules.Items(Locale.En, ranked, ProcessSort.Cpu, grouped: false, ItemStyle.Table)[0].Item.Cells[1].Text);
    }

    [Fact]
    public void S9702_S11965_ungrouped_each_process_is_an_item_of_its_own_and_no_app_grouped_an_item_is_its_app()
    {
        var single = TopProcessesRules.Items(Locale.En, ProcessTable.Rank(Read, ProcessSort.Cpu, group: false), ProcessSort.Cpu, grouped: false, ItemStyle.DenseList, iconPath: _ => @"C:\chrome.exe");
        Assert.Equal(4, single.Count);
        Assert.Contains("Chrome#21", single.Select(i => i.Item.Id));
        Assert.All(single, i => Assert.Null(i.App));
        Assert.Equal("chrome", single.Single(i => i.Item.Id == "chrome#20").Item.Title);

        var grouped = TopProcessesRules.Items(Locale.En, ProcessTable.Rank(Read, ProcessSort.Cpu, group: true), ProcessSort.Cpu, grouped: true, ItemStyle.DenseList, iconPath: s => s.Name == "code" ? @"C:\VS\Code.exe" : null);
        Assert.Equal(["chrome", "code", "svchost"], grouped.Select(i => i.App));
    }

    [Fact]
    public void S9703_windows_not_listing_the_processes_is_the_problem_message_unless_a_read_is_shown()
    {
        var retried = 0;
        var state = TopProcessesRules.Unavailable(Locale.En, held: false, () => retried++);

        Assert.NotNull(state);
        Assert.Equal(StatusKind.Problem, state.Kind);
        Assert.Equal(TopProcessesStr.Details_Processes_Unavailable.Text(Locale.En), state.Sentence);
        Assert.Null(TopProcessesRules.Unavailable(Locale.En, held: true, () => { }));

        Assert.Equal("Failed", state.Shorter[^1]);
        state.Action!.Run();
        Assert.Equal((Strings.Get(Locale.En, Str.Common_Retry), 1), (state.Action.Label, retried));
        ListWalk.Message(state);
    }

    [Fact]
    public void S9704_end_task_is_offered_for_processes_the_read_has_never_for_themias_own()
    {
        Assert.True(TopProcessesRules.Ends(ProcessTable.Members(Read, "chrome", grouped: true), ownPid: 99));
        Assert.False(TopProcessesRules.Ends(ProcessTable.Members(Read, "chrome", grouped: true), ownPid: 21));
        Assert.False(TopProcessesRules.Ends(ProcessTable.Members(Read, "notepad", grouped: true), ownPid: 99));
    }
}
