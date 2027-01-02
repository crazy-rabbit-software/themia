using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24967]..[S-24981] What the clicks on the desktop do: hide and show, open with arguments, a folder as a widget.</summary>
public sealed class DesktopClicksTests
{
    private const string Desk = @"C:\Users\me\Desktop\";

    private static readonly ScreenMetrics Screen = new(1920, 1080);

    [Fact]
    public void S24969_a_hidden_display_shows_everything_again_when_told_when_it_shows_another_view_and_when_something_is_put_there()
    {
        var state = AppState.CreateDefault();
        var (first, second) = (state.Views[0], ViewState.Create("Second"));
        state.Views.Add(second);
        state.ShowViewOn("a", first.Id);
        state.ShowViewOn("b", first.Id);
        var hidden = new HiddenDisplays();

        hidden.Hide("a", first.Id);
        Assert.True(hidden.Hides("a", first.Id));
        Assert.False(hidden.Hides("b", first.Id));
        Assert.True(hidden.Show("a"));
        Assert.False(hidden.Hides("a", first.Id));
        Assert.False(hidden.Show("a"));

        // Another view is whole, and so is the first when one comes back to it.
        hidden.Hide("a", first.Id);
        hidden.Follow(state);
        Assert.True(hidden.Hides("a", first.Id));
        state.ShowViewOn("a", second.Id);
        hidden.Follow(state);
        state.ShowViewOn("a", first.Id);
        Assert.False(hidden.Hides("a", first.Id));

        hidden.Hide("a", first.Id);
        hidden.Hide("b", first.Id);
        Assert.False(hidden.ShowView(second.Id));
        Assert.True(hidden.ShowView(first.Id));
        Assert.False(hidden.Hides("a", first.Id) || hidden.Hides("b", first.Id));

        hidden.Hide("b", first.Id);
        Assert.True(hidden.ShowAll());
        Assert.False(hidden.ShowAll());
    }

    [Fact]
    public void S24969_the_way_back_is_the_first_line_of_the_desktops_menu_only_while_everything_is_hidden()
    {
        var shown = DesktopBackground.Menu(new DesktopBackgroundFacts(false, false));
        var hidden = DesktopBackground.Menu(new DesktopBackgroundFacts(false, false, EverythingHidden: true));

        Assert.Equal(DesktopMenuCommand.ShowEverything, hidden[0].Command);
        Assert.True(hidden[1].IsSeparator);
        Assert.Equal(shown.Select(l => (l.Command, l.Group)), hidden.Skip(2).Select(l => (l.Command, l.Group)));
        Assert.DoesNotContain(shown, l => l.Command == DesktopMenuCommand.ShowEverything);
    }

    [Theory]
    [InlineData(@"C:\Tools\dopus.exe", true)]
    [InlineData(@"C:\Tools\DOPUS.EXE", true)]
    [InlineData(@"C:\Tools\run.cmd", false)]
    [InlineData(@"C:\Tools\run.bat", false)]
    [InlineData(@"C:\Tools\run.ps1", false)]
    [InlineData(@"C:\Tools\app.lnk", false)]
    [InlineData(@"C:\Tools", false)]
    [InlineData("dopus.exe", false)]
    [InlineData("https://example.com/a.exe", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void S24970_only_a_program_takes_arguments(string? target, bool takes) => Assert.Equal(takes, LaunchTargets.IsProgram(target));

    [Fact]
    public void S24970_arguments_with_control_characters_or_past_all_measure_are_refused()
    {
        Assert.Equal(LaunchRefusal.None, LaunchTargets.ArgumentsRefusal("/cmd Go \"C:\\My files\" NEWTAB & more"));
        Assert.Equal(LaunchRefusal.None, LaunchTargets.ArgumentsRefusal(null));
        Assert.Equal(LaunchRefusal.ControlCharacters, LaunchTargets.ArgumentsRefusal("/a\n/b"));
        Assert.Equal(LaunchRefusal.ControlCharacters, LaunchTargets.ArgumentsRefusal("/a\0/b"));
        Assert.Equal(LaunchRefusal.TooLong, LaunchTargets.ArgumentsRefusal(new string('a', LaunchTargets.MaxArgumentsLength + 1)));
    }

    [Fact]
    public void S24970_an_import_never_brings_a_program_to_start()
    {
        var state = AppState.CreateDefault();
        var mine = state.Preferences;
        (mine.DesktopDoubleClick, mine.DesktopOpens, mine.DesktopOpensWith) = (DesktopDoubleClick.Nothing, @"C:\mine.exe", "/mine");
        var incoming = AppState.CreateDefault();
        (incoming.Preferences.DesktopDoubleClick, incoming.Preferences.DesktopOpens, incoming.Preferences.DesktopOpensWith) = (DesktopDoubleClick.Open, @"C:\theirs.exe", "/theirs");

        Assert.DoesNotContain(SettingsTransfer.Compare(Themia.Core.Localization.Locale.En, AppState.CreateDefault(), incoming), line => line.Contains("Double-click", StringComparison.Ordinal));
        SettingsTransfer.Apply(state, incoming);
        Assert.Equal((DesktopDoubleClick.Nothing, @"C:\mine.exe", "/mine"), (state.Preferences.DesktopDoubleClick, state.Preferences.DesktopOpens, state.Preferences.DesktopOpensWith));

        incoming = AppState.CreateDefault();
        incoming.Preferences.DesktopDoubleClick = DesktopDoubleClick.HideIcons;
        SettingsTransfer.Apply(state, incoming);
        Assert.Equal((DesktopDoubleClick.HideIcons, @"C:\mine.exe"), (state.Preferences.DesktopDoubleClick, state.Preferences.DesktopOpens));
    }

    [Fact]
    public void S24967_S24971_a_state_without_the_choices_has_the_defaults_and_numbers_that_name_none_are_repaired()
    {
        var preferences = new AppPreferences();
        Assert.Equal((DesktopDoubleClick.HideEverything, OpenItemsWith.Windows), (preferences.DesktopDoubleClick, preferences.OpenItems));
        Assert.Empty(preferences.Repair());

        (preferences.DesktopDoubleClick, preferences.OpenItems, preferences.DesktopOpens, preferences.DesktopOpensWith) = ((DesktopDoubleClick)9, (OpenItemsWith)9, null!, null!);
        Assert.Equal(2, preferences.Repair().Count);
        Assert.Equal((DesktopDoubleClick.HideEverything, OpenItemsWith.Windows, string.Empty, string.Empty), (preferences.DesktopDoubleClick, preferences.OpenItems, preferences.DesktopOpens, preferences.DesktopOpensWith));
    }

    // ---- [S-24981] a folder as a widget ------------------------------------------------------------

    private static WidgetInstance Icon(string name, double x, double y)
        => new() { Id = name, Config = new DeskIconFake { Item = Desk + name }, Rect = new FracRect(x, y, 0.05, 0.1) };

    private static ViewState View(params WidgetInstance[] widgets)
    {
        var view = ViewState.Create("v", new GridSpace(192, 108));
        view.AddRange(widgets);
        return view;
    }

    [Fact]
    public void S24981_the_widget_stands_right_beside_the_icon_and_over_nothing()
    {
        var view = View(Icon("Docs", 0.1, 0.1), Icon("below", 0.2, 0.3));

        var at = FolderBeside.Place(view.Arrangement, Desk + "Docs", (0.2, 0.3), Screen)!.Value;

        Assert.True(at.X >= 0.15 - 1e-6, $"{at}");
        Assert.DoesNotContain(view.Arrangement.Widgets, w => Lattice.Overlaps(w.Rect, at));
    }

    [Fact]
    public void S24981_a_folder_in_a_fence_gets_its_widget_beside_the_fence()
    {
        var fence = new WidgetInstance { Id = "fence", Config = new FenceFake { Items = [Desk + "Docs"] }, Rect = new FracRect(0.3, 0.2, 0.3, 0.3) };
        var view = View(Icon("Docs", 0.05, 0.8), fence);

        var at = FolderBeside.Place(view.Arrangement, Desk + "Docs", (0.2, 0.3), Screen)!.Value;

        Assert.True(at.X >= 0.6 - 1e-6 && at.X < 0.65, $"{at}");
        Assert.False(Lattice.Overlaps(at, fence.Rect));
    }

    [Fact]
    public void S24981_beside_an_icon_at_the_right_edge_it_stands_inside_the_screen()
    {
        var view = View(Icon("Docs", 0.95, 0.9));

        var at = FolderBeside.Place(view.Arrangement, Desk + "Docs", (0.2, 0.3), Screen)!.Value;

        Assert.True(at.Right <= 1 + 1e-6 && at.Bottom <= 1 + 1e-6, $"{at}");
        Assert.False(Lattice.Overlaps(at, view.Arrangement.Widgets[0].Rect));
    }

    [Fact]
    public void S24981_with_no_free_place_it_still_comes_up_inside_the_screen()
    {
        var full = Icon("big", 0, 0);
        full.Rect = new FracRect(0, 0, 1, 1);
        var view = View(Icon("Docs", 0.9, 0.9), full);

        var at = FolderBeside.Place(view.Arrangement, Desk + "Docs", (0.2, 0.3), Screen)!.Value;

        Assert.True(at.X >= 0 && at.Right <= 1 + 1e-6 && at.Bottom <= 1 + 1e-6, $"{at}");
        Assert.Null(FolderBeside.Place(view.Arrangement, Desk + "gone", (0.2, 0.3), Screen));
    }
}
