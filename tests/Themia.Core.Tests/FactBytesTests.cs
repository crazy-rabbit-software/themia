using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22240] A part of a whole in bytes, in one unit on a whole card.</summary>
public sealed class FactBytesTests
{
    private const double Gb = 1024.0 * 1024 * 1024;

    [Theory]
    [InlineData(2.2, 8, "2.2 of 8 GB", "2.2 GB", "of 8 GB")]
    [InlineData(1, 16, "1.0 of 16 GB", "1.0 GB", "of 16 GB")]
    [InlineData(0.96, 16, "1.0 of 16 GB", "983 MB", "of 16 GB")]
    [InlineData(0, 16, "0 of 16 GB", "0 GB", "of 16 GB")]
    [InlineData(15.4, 32, "15 of 32 GB", "15 GB", "of 32 GB")]
    [InlineData(8, 8, "8.0 of 8 GB", "8.0 GB", "of 8 GB")]
    [InlineData(931, 931, "931 of 931 GB", "931 GB", "of 931 GB")]
    [InlineData(9.9, 931, "9.9 of 931 GB", "9.9 GB", "of 931 GB")]
    [InlineData(0, 931, "0 of 931 GB", "0 GB", "of 931 GB")]
    public void S22240_the_figure_its_short_form_and_its_limit_have_the_whole_s_unit(double part, double whole, string of, string alone, string limit)
    {
        var figures = FactBytes.Figures(Locale.En, part * Gb, whole * Gb);
        Assert.Equal([of, alone], figures.Select(f => f.Text));
        Assert.Equal([true, false], figures.Select(f => f.Limited));
        Assert.All(figures, f => Assert.Equal(f.Text.Split(' ')[0], f.Parts[0].Number));
        Assert.Equal(limit, FactBytes.Limit(Locale.En, whole * Gb).Ways.Single());
        Assert.Equal(of, FactBytes.Line(Locale.En, "Memory", part * Gb, whole * Gb).Row.Values.Single().Text);
    }

    [Theory]
    [InlineData(38, 1843.2, "0.04 of 1.8 TB", "38 GB")]
    [InlineData(888 / 1024.0, 931, "0.87 of 931 GB", "888 MB")]
    [InlineData(0.94, 16, "0.94 of 16 GB", "963 MB")]
    [InlineData(0.00001, 16, "0.0 of 16 GB", "10 KB")]
    public void S22240_a_small_part_keeps_the_whole_s_unit_beside_it_and_has_its_own_alone(double part, double whole, string of, string alone)
    {
        var figures = FactBytes.Figures(Locale.En, part * Gb, whole * Gb);
        Assert.Equal([of, alone], figures.Select(f => f.Text));
        Assert.All(figures, f => Assert.Equal(f.Text.Split(' ')[0], f.Parts[0].Number));
        Assert.Equal(of, FactBytes.Line(Locale.En, "Memory", part * Gb, whole * Gb).Row.Values.Single().Text);
    }

    [Theory]
    [MemberData(nameof(Locales))]
    public void S22240_every_language_s_own_figure_and_unit_stand_whole(Locale locale)
    {
        var figures = FactBytes.Figures(locale, 2.2 * Gb, 8 * Gb);
        var (part, whole) = Formatting.BytesOf(locale, 2.2 * Gb, 8 * Gb);
        Assert.Contains(whole, figures[0].Text, StringComparison.Ordinal);
        Assert.All(figures, f => Assert.Contains(f.Parts, p => p.Number == part));
        Assert.DoesNotContain(whole, figures[1].Text, StringComparison.Ordinal);
        Assert.Contains(figures[1].Text, char.IsLetter);

        var small = FactBytes.Figures(locale, 38 * Gb, 1843.2 * Gb);
        Assert.Contains(small[0].Parts, p => p.Number == LocaleFormat.Number(locale, 38 / 1024.0, 2));
        Assert.Equal(Formatting.Bytes(locale, 38 * Gb), small[1].Text);
    }

    [Theory]
    [InlineData(8, "888 MB")]
    [InlineData(1843.2, "888 GB")]
    public void S22246_the_widest_part_alone_has_three_digits_in_the_unit_under_the_whole_s(double whole, string alone)
        => Assert.Equal(alone, FactBytes.Amount(Locale.En, FactBytes.WidestAlone(whole * Gb), whole * Gb));

    public static TheoryData<Locale> Locales() => [.. LanguageResolver.All];
}
