using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-2141] The look tokens on the Appearance page: a number's range is the token's, one write each.</summary>
public sealed partial class SettingsMenuTests
{
    private static List<SettingsLine> AppearanceLines(FakeHost host)
        => [.. Flat(SettingsPages.Appearance(host).Sections.SelectMany(s => s.Lines))];

    /// <summary>[S-20350] A look that reads every token: glass, vibrant items.</summary>
    private static FakeHost EveryToken() => Dressed(d => (d.Material, d.Tokens.InnerSurface) = (CardMaterial.LiquidGlass, InnerSurface.Vibrant));

    /// <summary>[S-24355] The two numbers of the look with a row; every other is its style's.</summary>
    [Theory]
    [InlineData("accentTint")]
    [InlineData("trackOpacity")]
    public void S2141_a_number_tokens_slider_has_its_range_and_writes_it_alone(string key)
    {
        var n = LookTokens.Number(key)!;
        var host = EveryToken();
        var slider = Look<SettingsSlider>(host, key);
        Assert.Equal((n.Min, n.Max, n.Step), (slider.Min, slider.Max, slider.Step));
        Assert.Equal(n.Default, slider.Value);

        var value = n.Default == n.Max ? n.Min : n.Max;
        slider.Set(value);
        Assert.Equal(1, host.Mutations);
        Assert.Equal(value, n.Get(host.State.Design.Tokens));
        Assert.All(LookTokens.Numbers.Where(o => o != n), o => Assert.Equal(o.Default, o.Get(host.State.Design.Tokens)));

        slider.Set(n.Max + 1000);
        Assert.Equal(n.Max, n.Get(host.State.Design.Tokens));
    }

    [Fact]
    public void S2141_every_enum_token_is_one_choice_and_figures_a_toggle()
    {
        string[] choices = ["rendering", "headerWeight", "readoutWeight", "bodyWeight", "innerSurface", "rowDividers"];
        var lines = AppearanceLines(new FakeHost());
        foreach (var key in choices)
        {
            Assert.Single(lines.OfType<SettingsChoice>(), c => c.Key.EndsWith("/" + key, StringComparison.Ordinal));
        }

        var host = new FakeHost();
        var weight = AppearanceLines(host).OfType<SettingsChoice>().Single(c => c.Key.EndsWith("/readoutWeight", StringComparison.Ordinal));
        Assert.Equal(6, weight.Options.Count);
        weight.Options.Single(o => o.Key.EndsWith("/" + TypeWeight.Light, StringComparison.Ordinal)).Pick();
        Assert.Equal(TypeWeight.Light, host.State.Design.Tokens.ReadoutWeight);

        var dividers = AppearanceLines(host).OfType<SettingsChoice>().Single(c => c.Key.EndsWith("/rowDividers", StringComparison.Ordinal));
        dividers.Options.Single(o => o.Key.EndsWith("/" + RowDivider.Inset, StringComparison.Ordinal)).Pick();
        Assert.Equal(RowDivider.Inset, host.State.Design.Tokens.RowDividers);

        var figures = Assert.Single(AppearanceLines(host).OfType<SettingsToggle>(), t => t.Key.EndsWith("/tabularNumerals", StringComparison.Ordinal));
        figures.Set(true);
        Assert.True(host.State.Design.Tokens.TabularNumerals);
    }
}
