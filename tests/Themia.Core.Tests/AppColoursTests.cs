using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22691] The colours apps are told apart by in a graph, from their icons.</summary>
public sealed class AppColoursTests
{
    private static byte[] Icon(params (string Hex, int Pixels, byte Alpha)[] parts)
        => [.. parts.SelectMany(p =>
        {
            Assert.True(HexColor.TryParse(p.Hex, out var r, out var g, out var b));
            byte Under(byte channel) => (byte)(channel * p.Alpha / 255);
            return Enumerable.Repeat(new[] { Under(b), Under(g), Under(r), p.Alpha }, p.Pixels).SelectMany(x => x);
        })];

    private static void Near(string expected, string actual, int off = 3)
    {
        Assert.True(HexColor.TryParse(expected, out var r, out var g, out var b));
        Assert.True(HexColor.TryParse(actual, out var x, out var y, out var z));
        Assert.True(Math.Abs(r - x) <= off && Math.Abs(g - y) <= off && Math.Abs(b - z) <= off, $"{expected}: {actual}");
    }

    [Fact]
    public void S22691_an_icons_colour_is_the_hue_most_of_it_has_never_its_white_or_black()
    {
        Near("#1ED760", AppColours.OfIcon(Icon(("#1ED760", 300, 255), ("#000000", 500, 255), ("#FFFFFF", 900, 255))));
        Near("#0078D4", AppColours.OfIcon(Icon(("#0078D4", 400, 255), ("#F25022", 100, 255))));
    }

    [Fact]
    public void S22691_a_half_clear_pixel_counts_by_its_own_colour_and_an_empty_picture_is_plain()
    {
        Near("#E01E5A", AppColours.OfIcon(Icon(("#E01E5A", 200, 128), ("#00FF00", 400, 20))), 5);
        Assert.Equal(AppColours.Plain, AppColours.OfIcon([]));
        Assert.Equal(AppColours.Plain, AppColours.OfIcon(new byte[64]));
    }

    [Fact]
    public void S22691_an_icon_without_a_colour_is_its_grey()
        => Near("#808080", AppColours.OfIcon(Icon(("#808080", 500, 255), ("#FF0000", 5, 255))));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S22691_the_first_app_keeps_its_icons_colour_and_a_like_one_after_it_gets_another(bool onLight)
    {
        var drawn = AppColours.Of(["#0F7FD0", "#0F7FD0", "#1080D0"], onLight);
        Near("#0F7FD0", drawn[0], 2);
        Assert.Equal(3, drawn.Distinct().Count());
        Assert.Equal(drawn, AppColours.Of(["#0F7FD0", "#0F7FD0", "#1080D0"], onLight));
    }

    /// <summary>Ten apps, the most a graph has, all blue or all without an icon: no two alike, none lost on its card.</summary>
    [Theory]
    [InlineData("#0078D4", false)]
    [InlineData("#0078D4", true)]
    [InlineData(AppColours.Plain, false)]
    [InlineData(AppColours.Plain, true)]
    [InlineData("#000000", false)]
    [InlineData("#FFFFFF", true)]
    public void S22691_ten_of_one_colour_are_told_apart_and_stand_out_on_the_card(string icon, bool onLight)
    {
        var drawn = AppColours.Of([.. Enumerable.Repeat(icon, 10)], onLight);
        Assert.Equal(10, drawn.Distinct().Count());
        var card = onLight ? 0.95 : 0.013;
        foreach (var hex in drawn)
        {
            Assert.True(HexColor.TryParse(hex, out var r, out var g, out var b));
            var own = ColorFormats.RelativeLuminance(new RgbColor(r, g, b));
            Assert.True((Math.Max(own, card) + 0.05) / (Math.Min(own, card) + 0.05) >= 1.7, hex);
            Assert.All(drawn.Where(d => d != hex), other =>
            {
                Assert.True(HexColor.TryParse(other, out var x, out var y, out var z));
                Assert.True(Math.Abs(r - x) + Math.Abs(g - y) + Math.Abs(b - z) >= 24, $"{hex} and {other}");
            });
        }
    }
}
