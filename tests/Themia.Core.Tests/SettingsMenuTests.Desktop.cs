using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24967] [S-24970] [S-24971] General's Desktop section.</summary>
public sealed partial class SettingsMenuTests
{
    private static T DesktopLine<T>(FakeHost host, string key) where T : SettingsLine => SettingsMenu.General(host).OfType<T>().Single(l => l.Key == key);

    [Fact]
    public void S24971_how_many_clicks_open_an_item_says_what_windows_is_set_to()
    {
        var host = new FakeHost();
        Assert.Equal("Windows (Double click)", DesktopLine<SettingsChoice>(host, SettingsMenu.Keys.OpenItems).Value);
        host.WindowsOpensOnOneClick = true;
        var line = DesktopLine<SettingsChoice>(host, SettingsMenu.Keys.OpenItems);
        Assert.Equal("Windows (Single click)", line.Value);

        line.Options[2].Pick();
        Assert.Equal(OpenItemsWith.DoubleClick, host.State.Preferences.OpenItems);
        line.Options[1].Pick();
        Assert.Equal(OpenItemsWith.SingleClick, host.State.Preferences.OpenItems);
    }

    [Fact]
    public void S24967_the_double_click_hides_everything_until_told_otherwise()
    {
        var host = new FakeHost();
        var line = DesktopLine<SettingsChoice>(host, SettingsMenu.Keys.DoubleClick);

        Assert.Equal("Hide everything", line.Value);
        Assert.Equal(["Hide everything", "Hide icons and fences", "Open something", "Do nothing"], line.Options.Select(o => o.Text));
        Assert.DoesNotContain(SettingsMenu.General(host), l => l.Key.StartsWith(SettingsMenu.Keys.DoubleClickOpens, StringComparison.Ordinal));

        line.Options[3].Pick();
        Assert.Equal(DesktopDoubleClick.Nothing, host.State.Preferences.DesktopDoubleClick);
    }

    [Fact]
    public void S24970_what_it_opens_is_typed_or_picked_and_a_program_takes_arguments()
    {
        var host = new FakeHost();
        DesktopLine<SettingsChoice>(host, SettingsMenu.Keys.DoubleClick).Options[2].Pick();
        var opens = DesktopLine<SettingsAsk>(host, SettingsMenu.Keys.DoubleClickOpens);

        Assert.NotNull(opens.Refuse("dopus"));
        Assert.Null(opens.Refuse(string.Empty));
        Assert.Null(opens.Refuse(@"C:\Tools\dopus.exe"));
        Assert.DoesNotContain(SettingsMenu.General(host), l => l.Key == SettingsMenu.Keys.DoubleClickArguments);

        host.Picked = @"C:\Docs";
        DesktopLine<SettingsCommand>(host, SettingsMenu.Keys.DoubleClickOpens + "/folder").Run();
        Assert.Equal(@"C:\Docs", host.State.Preferences.DesktopOpens);
        Assert.DoesNotContain(SettingsMenu.General(host), l => l.Key == SettingsMenu.Keys.DoubleClickArguments);

        opens.Done(@" C:\Tools\dopus.exe ");
        Assert.Equal(@"C:\Tools\dopus.exe", host.State.Preferences.DesktopOpens);
        var arguments = DesktopLine<SettingsAsk>(host, SettingsMenu.Keys.DoubleClickArguments);
        Assert.NotNull(arguments.Refuse("a\nb"));
        arguments.Done("/acmd Go NEWTAB");
        Assert.Equal("/acmd Go NEWTAB", host.State.Preferences.DesktopOpensWith);
    }

    [Fact]
    public void S25086_the_key_for_the_desktop_over_the_windows_is_chosen_or_switched_off_and_says_when_another_program_has_it()
    {
        var host = new FakeHost();
        var line = DesktopLine<SettingsChoice>(host, SettingsMenu.Keys.PeekKey);
        Assert.Equal("Win+Shift+W", line.Value);
        Assert.Equal(["Win+Shift+W", "Win+Shift+D", "Win+Ctrl+W", "Win+F9", "Ctrl+Alt+D", "Off"], line.Options.Select(o => o.Text));
        Assert.DoesNotContain(SettingsMenu.General(host), l => l.Key == SettingsMenu.Keys.PeekKey + "/taken");

        host.PeekKeyTaken = true;
        Assert.True(DesktopLine<SettingsNote>(host, SettingsMenu.Keys.PeekKey + "/taken").Critical);

        line.Options[^1].Pick();
        Assert.Equal(PeekKey.Off, host.State.Preferences.PeekKey);
    }
}
