using Themia.Sdk;
using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Ping.Tests;

/// <summary>[S-1175] [S-109] The ping meter's options on its page: the host (checked as typed), the time span.</summary>
public sealed class PingMenuTests
{
    private int _saves;
    private WidgetTextAsk? _asked;

    private WidgetMenuLines Build(PingConfig config)
    {
        var menu = new WidgetMenuLines(() => _saves++);
        PingMenu.Lines(menu, config);
        return menu;
    }

    /// <summary>The host's line; the metrics and the time span always end the menu ([S-24835], [S-20965]).</summary>
    private static SettingsLine Host(WidgetMenuLines menu)
    {
        Assert.Equal([Str.Readings_Metrics.Text(), Str.Readings_HeadMetrics.Text(), Str.Readings_TimeSpan.Text()], menu.Lines.TakeLast(3).Select(static l => l.Text));
        return Assert.Single(menu.Lines.SkipLast(3));
    }

    [Fact]
    public void S1175_the_first_level_is_the_host_and_under_style_the_graphs_type()
    {
        var menu = Build(new PingConfig());

        var host = Host(menu);
        Assert.Equal(Str.WidgetsB_Settings_Ping_Host_Label.Text(), host.Text);
        Assert.Equal(Str.Chart_Type.Text(), Assert.Single(menu.StyleLines).Text); // [S-22966]
    }

    [Fact]
    public void S1175_with_no_host_typed_the_line_says_the_default_resolver()
    {
        Assert.Equal(HostAddress.DefaultPingHost, Host(Build(new PingConfig())).Value);
        Assert.Equal("example.com", Host(Build(new PingConfig { Host = "example.com" })).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("example.com")]
    [InlineData("192.168.1.1")]
    [InlineData("::1")]
    public void S1175_a_plausible_host_or_none_is_accepted(string typed)
        => Assert.Null(PingHostLine.Refuse(typed));

    [Theory]
    [InlineData("-t example.com")]
    [InlineData("/c calc")]
    [InlineData("exa mple.com")]
    [InlineData(".example.com")]
    public void S1175_what_is_not_a_host_is_refused_as_typed(string typed)
        => Assert.Equal(Str.WidgetsB_Settings_Ping_NotAHost.Text(), PingHostLine.Refuse(typed));

    [Fact]
    public void S1175_a_host_given_is_stored_trimmed_once_and_the_same_host_stores_nothing()
    {
        var config = new PingConfig { Host = "example.com" };
        _asked = Typed.Ask(Host(Build(config)));

        Assert.NotNull(_asked);
        Assert.Equal("example.com", _asked.Initial);
        Assert.True(_asked.AllowEmpty);

        _asked.Done("example.com");
        Assert.Equal(0, _saves);

        _asked.Done("  1.1.1.1 ");
        Assert.Equal("1.1.1.1", config.Host);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void S1175_an_emptied_box_measures_the_default_and_a_refused_one_is_never_stored()
    {
        var config = new PingConfig { Host = "example.com" };
        _asked = Typed.Ask(Host(Build(config)));

        _asked!.Done("-bad");
        Assert.Equal("example.com", config.Host);
        Assert.Equal(0, _saves);

        _asked.Done(string.Empty);
        Assert.Equal(string.Empty, config.Host);
        Assert.Equal(1, _saves);
    }
}
