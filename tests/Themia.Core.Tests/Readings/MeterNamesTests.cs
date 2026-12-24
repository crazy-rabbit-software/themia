using Themia.Core.Widgets;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>[S-20959] A name in the room it has, each letter one wide.</summary>
public sealed class MeterNamesTests
{
    private static readonly string[] Drive = ["photographs (P:)", "P:"];

    private static string? In(double room, params string[] names) => MeterNames.Fit(names, room, t => t.Length);

    [Theory]
    [InlineData(16, "photographs (P:)")]
    [InlineData(15, "photograp… (P:)")]
    [InlineData(9, "pho… (P:)")]
    [InlineData(8, "P:")]
    [InlineData(2, "P:")]
    [InlineData(1, null)]
    public void S20959_a_name_that_ends_in_its_short_one_is_cut_before_it_and_keeps_three_letters(double room, string? said) => Assert.Equal(said, In(room, Drive));

    [Fact]
    public void S20959_any_other_name_is_said_whole_or_shorter_never_cut()
    {
        Assert.Equal("Read (C:)", In(12, "Disk read (C:)", "Read (C:)", "Read"));
        Assert.Equal("Ping", In(12, "Ping (1.1.1.1)", "Ping"));
        Assert.Null(In(5, "Battery"));
        Assert.Null(MeterNames.Cut(["Battery"], 5, t => t.Length));
    }

    [Fact]
    public void S20959_a_cut_leaves_no_open_bracket_and_no_half_letter()
    {
        Assert.Equal("media… (Z:)", In(14, @"media (\\nas) (Z:)", "Z:"));
        Assert.Equal("abc… (P:)", In(10, "abc\U0001F4F7defgh (P:)", "P:"));
    }

    [Fact]
    public void S20959_more_room_never_says_less_of_the_name()
    {
        var before = 0;
        for (var room = 2; room <= 20; room++)
        {
            var now = In(room, Drive)!.Length;
            Assert.True(now >= before && now <= room, $"{room}: {now} after {before}");
            before = now;
        }
    }
}
