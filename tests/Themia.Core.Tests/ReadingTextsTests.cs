using Themia.Core.Localization;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18900] [S-18901] A reading's item texts (WR-77): its name with the thing in brackets, its values under it.</summary>
public sealed class ReadingTextsTests
{
    [Fact]
    public void S18900_the_title_is_the_name_with_the_one_thing_in_brackets()
    {
        Assert.Equal("Disk (C:)", ReadingTexts.Title(Locale.En, "Disk", "C:"));
        Assert.Equal("Ping (1.1.1.1)", ReadingTexts.Title(Locale.En, "Ping", " 1.1.1.1 "));
    }

    [Fact]
    public void S18900_without_one_thing_the_title_is_the_name_alone()
    {
        Assert.Equal("CPU", ReadingTexts.Title(Locale.En, "CPU", null));
        Assert.Equal("Memory", ReadingTexts.Title(Locale.En, "Memory", " "));
    }

    [Fact]
    public void S18901_the_values_join_by_the_familys_separator_and_skip_what_is_not_read()
    {
        Assert.Equal("R 13 MB/s · W 3.1 MB/s", ReadingTexts.Values("R 13 MB/s", "W 3.1 MB/s"));
        Assert.Equal("3.41 GHz · 52 °C", ReadingTexts.Values("3.41 GHz", null, "", "52 °C"));
        Assert.Equal("12 ms", ReadingTexts.Values(null, "12 ms"));
        Assert.Equal(string.Empty, ReadingTexts.Values(null, " "));
    }
}
