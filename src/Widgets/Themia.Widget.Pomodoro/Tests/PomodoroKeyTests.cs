using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Pomodoro.Tests;

/// <summary>[S-1987] The pomodoro's keys.</summary>
public sealed class PomodoroKeyTests
{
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
