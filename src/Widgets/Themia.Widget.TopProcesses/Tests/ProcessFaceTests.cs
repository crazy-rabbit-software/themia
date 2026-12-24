using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.TopProcesses.Tests;

/// <summary>[S-22184] The words of the process list's small forms.</summary>
public sealed class ProcessFaceTests
{
    private const long Mb = 1024 * 1024;

    [Theory]
    [InlineData(0.061, "6.1%", "6.1")]
    [InlineData(0.234, "23.4%", "23")]
    [InlineData(0.0997, "10.0%", "10")]
    [InlineData(1.0, "100%", "100")]
    public void S22184_the_heaviest_programs_share_three_characters_at_most_in_the_least_box(double cpu, string figure, string bare)
    {
        var face = ProcessFace.Of(Locale.En, [new("dwm", cpu, 212 * Mb), new("code", 0.01, Mb)], ProcessSort.Cpu, ItemStyle.DenseList);
        var reading = face.Reading!;
        Assert.Equal(("dwm", figure, bare, "212 MB"), (reading.Name, reading.Figure, reading.Bare, reading.Note));
        Assert.Null(reading.Level);
        Assert.Equal(["code"], face.Others);
    }

    [Fact]
    public void S22184_by_memory_the_figures_swap()
    {
        var reading = ProcessFace.Of(Locale.En, [new("code", 0.032, 410 * Mb)], ProcessSort.Memory, ItemStyle.DenseList).Reading!;
        Assert.Equal(("410 MB", "410", "3.2% CPU"), (reading.Figure, reading.Bare, reading.Note));
    }

    public static TheoryData<ItemStyle, ProcessSort> Sizes => new()
    {
        { ItemStyle.ColumnList, ProcessSort.Cpu }, { ItemStyle.ColumnList, ProcessSort.Memory }, { ItemStyle.DenseList, ProcessSort.Cpu }, { ItemStyle.DenseList, ProcessSort.Memory },
    };

    [Theory]
    [MemberData(nameof(Sizes))]
    public void S22180_S22184_a_larger_card_never_says_less_of_the_first_program(ItemStyle style, ProcessSort sort)
    {
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            foreach (var program in new[] { new ProcessSample("chrome", 0.061, 712 * Mb, 14), new ProcessSample("Photoshop", 0.234, 4_812 * Mb), new ProcessSample("dwm", 1, 2 * Mb) })
            {
                var item = TopProcessesRules.Items(locale, [program], sort, grouped: true, style)[0].Item;
                var (cpu, memory) = (ReadoutRules.Split(TopProcessesRules.Cpu(locale, program.Cpu)).Value, ReadoutRules.Split(Formatting.Bytes(locale, program.Memory)).Value);
                ListWalk.Contain($"{program.Name} {locale} {style} {sort}", ProcessFace.Of(locale, [program], sort, style), _ => item, style, TopProcessesRules.Shape([], style), [program.Name],
                    new("its processor", cpu, ReadoutRules.Split(Formatting.Percent(locale, program.Cpu)).Value),
                    new("its memory", memory),
                    new("how many processes", program.Count > 1 ? TopProcessesStr.Details_Processes_Count.Plural(locale, program.Count) : "-"));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void S22180_a_programs_figures_change_none_of_its_parts(ItemStyle style, ProcessSort sort)
        => ListWalk.Same("program", style, [.. new[] { 0.001, 0.234, 1 }.SelectMany(cpu => new[] { Mb, 888 * Mb, 9_999 * Mb }.Select(memory =>
            (Func<double, Item>)(_ => TopProcessesRules.Items(Locale.En, [new("dwm", cpu, memory)], sort, grouped: true, style)[0].Item)))]);
}
