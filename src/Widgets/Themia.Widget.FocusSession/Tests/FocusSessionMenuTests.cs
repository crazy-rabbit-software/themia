using Themia.Core.Settings;
using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.FocusSession.Tests;

/// <summary>[S-4428] The focus session's options on its page: Appearance, the length typed, do not disturb.</summary>
public sealed class FocusSessionMenuTests
{
    private int _saves;

    private WidgetMenuLines Build(FocusSessionConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        FocusSessionMenu.Lines(lines, config);
        return lines;
    }

    [Fact]
    public void S4428_appearance_then_length_then_do_not_disturb()
    {
        var lines = Build(new FocusSessionConfig());

        Assert.Equal(
            [FocusSessionStr.Panels_Focus_LengthLabel.Text(), FocusSessionStr.Panels_Focus_QuietLabel.Text()],
            lines.Lines.Select(l => l.IsSeparator ? "|" : l.Text));
        Assert.Empty(lines.StyleLines);
        Assert.Equal("30 min", Assert.IsType<SettingsDuration>(lines.Lines[0]).Shown);
    }

    [Fact]
    public void S4428_S20381_the_length_is_a_duration_in_five_minute_steps_inside_its_range()
    {
        var config = new FocusSessionConfig();
        var length = Assert.IsType<SettingsDuration>(Build(config).Lines[0]);

        Assert.Equal((5, 240, 5, DurationUnit.Minutes), (length.Min, length.Max, length.Step, length.Unit));
        length.Set(45);
        Assert.Equal((45, 1), (config.Minutes, _saves));
    }

    [Fact]
    public void S4428_the_do_not_disturb_switch_turns_it_off_and_saves_once()
    {
        var config = new FocusSessionConfig { DoNotDisturb = true };
        Build(config).Lines[1].Action!();

        Assert.False(config.DoNotDisturb);
        Assert.Equal(1, _saves);
    }
}
