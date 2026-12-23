using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-3916] The quick-setting toggles' two styles, one list for every target.</summary>
public sealed class ToggleStylesTests
{
    [Fact]
    public void S3916_all_thirteen_targets_share_one_list_of_styles_round_first()
    {
        var first = WidgetStyles.For(new WidgetId("quickToggle"));
        Assert.Equal(["round", "switch"], first.Select(s => s.Name));

        foreach (var target in QuickToggleRules.All)
        {
            var config = new QuickToggleConfig { Target = target };
            Assert.Same(first, ((IStyled)config).Styles);
            Assert.Equal(QuickToggleStyle.Round, config.Style);
        }
    }

    [Fact]
    public void S3916_a_stored_toggle_style_reads_back()
    {
        var toggle = (QuickToggleConfig)ConfigJson.Read("QuickToggle", """{"kind":"quickToggle","target":"bluetooth","style":"switch"}""");
        Assert.Equal(QuickToggleStyle.Switch, toggle.Style);
        Assert.Equal(QuickToggleStyle.Switch, ((QuickToggleConfig)toggle.Clone()).Style);
        Assert.False(WidgetStyles.Set(toggle, 2));
    }
}
