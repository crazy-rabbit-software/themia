using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24184] Which texts are numbers: what the design's number weight is for.</summary>
public sealed class FigureTextTests
{
    [Theory]
    [InlineData("84")]
    [InlineData("84%")]
    [InlineData("9 °C")]
    [InlineData("-2.3%")]
    [InlineData("\u22121.5")]
    [InlineData("€418.62")]
    [InlineData("98,412")]
    [InlineData("10:42")]
    [InlineData("10:42 AM")]
    [InlineData("3h 41m")]
    [InlineData("<1m")]
    [InlineData("3.4 MB/s")]
    [InlineData("120 Mbit/s")]
    [InlineData("1012 hPa")]
    [InlineData("60 of 60")]
    [InlineData("3/5")]
    [InlineData("192.168.1.42")]
    [InlineData("--")]
    [InlineData("\u2013")]
    public void S24184_a_number_with_its_unit_is_one(string text) => Assert.True(FigureText.Is(Locale.En, text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Saturday")]
    [InlineData("SMP")]
    [InlineData("Li-ion")]
    [InlineData("December 2026")]
    [InlineData("Starts in 15m")]
    [InlineData("Fine dust PM2.5")]
    [InlineData("5 open")]
    [InlineData("2nd floor meeting")]
    [InlineData("·")]
    public void S24184_words_are_none_whatever_number_is_in_them(string? text) => Assert.False(FigureText.Is(Locale.En, text));

    [Fact]
    public void S24184_a_time_and_a_length_of_time_are_numbers_in_every_language()
    {
        foreach (var locale in Enum.GetValues<Locale>())
        {
            foreach (var hour in new[] { 9, 21 })
            {
                var time = LocaleFormat.Time(locale, new TimeOnly(hour, 42), HourCycle.H12);
                Assert.True(FigureText.Is(locale, time), $"{locale}: {time}");
            }

            var span = Formatting.Duration(locale, new TimeSpan(2, 5, 41, 9), 4);
            Assert.True(FigureText.Is(locale, span), $"{locale}: {span}");
        }
    }
}
