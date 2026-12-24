using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Xunit;

namespace Themia.Widget.TopProcesses.Tests;

/// <summary>[S-22184] The words of the process list's small forms.</summary>
public sealed class ProcessFaceTests
{
    private const long Mb = 1024 * 1024;

    [Theory]
    [InlineData(0.061, "6.1%", "6.1")]
    [InlineData(0.234, "23%", "23")]
    [InlineData(0.0997, "10%", "10")]
    [InlineData(1.0, "100%", "100")]
    public void S22184_the_heaviest_programs_share_three_characters_at_most_in_the_least_box(double cpu, string figure, string bare)
    {
        var face = ProcessFace.Of(Locale.En, [new("dwm", cpu, 212 * Mb), new("code", 0.01, Mb)], ProcessSort.Cpu, ItemStyle.DenseList, 60, 60);
        var reading = face.Reading!;
        Assert.Equal(("dwm", figure, bare, "CPU"), (reading.Name, reading.Figure, reading.Bare, reading.Note));
        Assert.Null(reading.Level);
        Assert.Equal(["code"], face.Others);
    }

    [Theory]
    [InlineData(0.061, ProcessSort.Cpu, "6")]
    [InlineData(0.234, ProcessSort.Cpu, "23")]
    [InlineData(1.0, ProcessSort.Cpu, null)]
    [InlineData(0.061, ProcessSort.Memory, null)]
    public void S22184_the_least_card_at_a_larger_scale_says_two_digits_or_the_glyph_never_a_cut_figure(double cpu, ProcessSort sort, string? said)
    {
        var face = ProcessFace.Of(Locale.En, [new("dwm", cpu, 212 * Mb)], sort, ItemStyle.DenseList, 16, 16);
        Assert.Equal(said, face.Reading?.Bare);
        Assert.NotNull(face.Glyph);
    }

    [Fact]
    public void S22184_by_memory_the_figures_swap()
    {
        var reading = ProcessFace.Of(Locale.En, [new("code", 0.032, 410 * Mb)], ProcessSort.Memory, ItemStyle.DenseList, 60, 60).Reading!;
        Assert.Equal(("410 MB", "410", "3.2% CPU"), (reading.Figure, reading.Bare, reading.Note));
    }

    [Theory]
    [InlineData(ItemStyle.ColumnList, false)]
    [InlineData(ItemStyle.ColumnList, true)]
    [InlineData(ItemStyle.Table, false)]
    [InlineData(ItemStyle.DenseList, false)]
    [InlineData(ItemStyle.DenseList, true)]
    [InlineData(ItemStyle.Grid, false)]
    public void S22184_a_share_is_said_to_be_the_processors_once_and_wherever_there_is_room(ItemStyle style, bool bare)
    {
        ProcessSample[] ranked = [new("dwm", 0.061, 212 * Mb), new("explorer", 0.04, 60 * Mb)];
        var steps = Enumerable.Range(2, 79).Select(i => i * 10.0).ToList();
        foreach (var (width, height) in steps.SelectMany(w => steps.Select(h => (w, h))).Where(b => (b.w is >= 60 and < 110 && b.h >= (bare ? 80 : 60)) || (b.w >= 110 && b.h >= 80) || b.w >= 160))
        {
            var texts = ListFaces.Lay(ProcessFace.Of(Locale.En, ranked, ProcessSort.Cpu, style, width, height, bare), width, height, ListWalk.Measure, bare: bare).Where(p => p.Words is not null).Select(p => p.Words!.Text).ToList();
            Assert.True(texts.Count == 0 || texts.Count(t => t.Contains("CPU", StringComparison.Ordinal)) == 1, $"{style} {bare} {width}x{height}: {string.Join(" / ", texts)}");
        }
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
                ListWalk.Contain($"{program.Name} {locale} {style} {sort}", (w, h) => ProcessFace.Of(locale, [program], sort, style, w, h), _ => item, style, TopProcessesRules.Shape([], style), [program.Name],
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
