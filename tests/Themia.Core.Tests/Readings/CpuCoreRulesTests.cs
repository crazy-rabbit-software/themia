using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>[S-22610] The processors' loads out of Windows' counter.</summary>
public sealed class CpuCoreRulesTests
{
    [Fact]
    public void S22610_the_processors_come_in_order_without_the_totals()
        => Assert.Equal([0.0, 0.2, 0.5, 1.0], CpuCoreRules.Loads([("0,10", 50), ("_Total", 40), ("0,2", 20), ("1,0", 100), ("0,_Total", 41), ("0,0", 0), ("junk", 9)], []));

    [Fact]
    public void S22610_a_reading_that_is_not_a_number_is_unknown_and_an_overshoot_is_full()
        => Assert.Equal([double.NaN, 1.0, 0.0], CpuCoreRules.Loads([("0,0", double.NaN), ("0,1", 104), ("0,2", -3), ("0,1", 7)], []));

    /// <summary>[S-24895] The fault this ends: a processor Windows gave no number for was left out, so every one after it moved up and all their graphs were laid out anew.</summary>
    [Fact]
    public void S24895_a_processor_without_a_reading_keeps_its_place_and_so_do_all_when_a_read_fails()
    {
        var known = new SortedSet<(int, int)>();
        Assert.Equal([0.1, 0.2, 0.3], CpuCoreRules.Loads([("0,0", 10), ("0,1", 20), ("0,2", 30)], known));
        Assert.Equal([0.1, double.NaN, 0.3], CpuCoreRules.Loads([("0,2", 30), ("0,0", 10)], known));
        Assert.Equal([double.NaN, double.NaN, double.NaN], CpuCoreRules.Loads([], known));
        Assert.Equal([0.0, 0.0, 0.0], CpuCoreRules.Loads([("0,0", 0), ("0,1", 0), ("0,2", 0)], known));
    }

    [Theory]
    [InlineData("0,3", 0, 3)]
    [InlineData("12,63", 12, 63)]
    public void S22610_a_processor_is_a_group_and_a_number(string instance, int group, int number)
        => Assert.Equal((group, number), CpuCoreRules.Parse(instance));

    [Theory]
    [InlineData("_Total")]
    [InlineData("0,_Total")]
    [InlineData(",3")]
    [InlineData("0,")]
    [InlineData("a,b")]
    [InlineData("")]
    public void S22610_anything_else_is_no_processor(string instance) => Assert.Null(CpuCoreRules.Parse(instance));
}
