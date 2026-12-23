using System.Runtime.CompilerServices;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-21400] The GPU and the ping card have one design: a widget saved in a style or a graph type they had loads as it, said.</summary>
public sealed class OneDesignMetersTests
{
    private static string Fixture([CallerFilePath] string here = "")
        => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-every-kind.json"));

    [Theory]
    [InlineData("gpu", "number")]
    [InlineData("gpu", "gauge")]
    [InlineData("gpu", "graphBehind")]
    [InlineData("gpu", "graphBelow")]
    [InlineData("gpu", "gaugeGraphBehind")]
    [InlineData("ping", "number")]
    [InlineData("ping", "graphBehind")]
    [InlineData("ping", "graphBelow")]
    public void S21400_a_saved_style_and_graph_type_load_as_the_one_design_and_are_said(string kind, string style)
    {
        var fixture = Fixture();
        var now = $"\"kind\": \"{kind}\",\n            \"";
        Assert.Contains(now, fixture.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        var old = fixture.ReplaceLineEndings("\n").Replace(now, $"\"kind\": \"{kind}\",\n            \"style\": \"{style}\",\n            \"chart\": \"Candles\",\n            \"", StringComparison.Ordinal);

        var before = StateDocument.Parse(fixture);
        var parsed = StateDocument.Parse(old);

        // Every widget is there, the card's own settings with it.
        Assert.Equal(before.State!.Views.Sum(v => v.Widgets.Count), parsed.State!.Views.Sum(v => v.Widgets.Count));
        var config = Assert.Single(parsed.State.Views.SelectMany(v => v.Widgets), w => w.Kind.Value == kind).Config;
        Assert.False(config is IStyled or IChartLooks);

        var said = parsed.Repairs.Except(before.Repairs).ToList();
        Assert.Contains(said, r => r.Contains("dropped the unknown config key 'style'", StringComparison.Ordinal));
        Assert.Contains(said, r => r.Contains("dropped the unknown config key 'chart'", StringComparison.Ordinal));
        Assert.Equal(2, said.Count);
    }

    [Theory]
    [InlineData("gpu")]
    [InlineData("ping")]
    public void S21400_no_style_is_offered(string kind) => Assert.Empty(WidgetStyles.For(new WidgetId(kind)));
}
