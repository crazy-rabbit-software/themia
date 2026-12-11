using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Pomodoro.Tests;

/// <summary>
/// [S-18704] [S-1987] The pomodoro's styles and its keys. Moved with the widget from Core's
/// TimeStylesTests and WidgetKeyMapTests, unchanged in what they assert.
/// </summary>
public sealed class PomodoroStyleAndKeyTests
{
    [Fact]
    public void S18704_its_styles_are_the_bases_the_gauge_on_no_item_base()
    {
        Assert.Equal(Themia.Sdk.Bases.ItemBase.Row, new PomodoroConfig().OnBase);
        Assert.Equal(Themia.Sdk.Bases.ItemBase.Thin, new PomodoroConfig { Style = PomodoroStyle.Thin }.OnBase);
        Assert.Equal(Themia.Sdk.Bases.ItemBase.Tile, new PomodoroConfig { Style = PomodoroStyle.Tile }.OnBase);
        Assert.Null(new PomodoroConfig { Style = PomodoroStyle.Gauge }.OnBase);
        Assert.Equal(PomodoroStyle.Tile, ((PomodoroConfig)new PomodoroConfig { Style = PomodoroStyle.Tile }.Clone()).Style);
    }

    [Theory]
    [InlineData(WidgetKey.Space, ControlKey.Toggle)]
    [InlineData(WidgetKey.Enter, ControlKey.Toggle)]
    [InlineData(WidgetKey.Right, ControlKey.Next)]
    [InlineData(WidgetKey.Home, ControlKey.Reset)]
    [InlineData(WidgetKey.Left, ControlKey.None)]
    [InlineData(WidgetKey.Delete, ControlKey.None)]
    [InlineData(WidgetKey.Escape, ControlKey.None)]
    public void S1987_pomodoro_keys_are_its_three_buttons(WidgetKey key, ControlKey expected)
        => Assert.Equal(expected, PomodoroKeys.Of(key));
}
