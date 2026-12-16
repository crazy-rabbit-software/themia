using Themia.Core.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Tests;
using Themia.Widget.DesktopItem;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-1880]..[S-1882], [S-1886] Which widgets are live: only those of a view a display shows, only
/// once set up; a surface releases the cards that go before it builds the ones that come.
/// </summary>
public class WidgetLivenessTests
{
    private static readonly FracRect Cell = new(0.1, 0.1, 0.2, 0.2);

    private static WidgetInstance Clock() => WidgetInstance.Create(new WidgetId("clock"), Cell);

    private static WidgetInstance Weather(bool placed)
    {
        var widget = WidgetInstance.Create(new WidgetId("weatherNow"), Cell);
        if (placed && widget.Config is WeatherNowConfig weather)
        {
            weather.Latitude = 47.4;
            weather.Longitude = 8.5;
        }

        return widget;
    }

    /// <summary>Three views: the first two each on a display, the third shown nowhere.</summary>
    private static (AppState State, ViewState Left, ViewState Right, ViewState Hidden) ThreeViews()
    {
        var left = ViewState.Create("Left");
        left.Add(Clock());
        left.Add(Weather(placed: true));

        var right = ViewState.Create("Right");
        right.Add(Clock());

        var hidden = ViewState.Create("Hidden");
        hidden.Add(Clock());
        hidden.Add(Weather(placed: true));

        var state = new AppState { Views = [left, right, hidden], ActiveViewId = left.Id };
        state.ShowViewOn("a", left.Id);
        state.ShowViewOn("b", right.Id);
        return (state, left, right, hidden);
    }

    [Fact]
    public void S1880_a_widget_in_a_view_no_display_shows_is_never_live()
    {
        var (state, left, right, hidden) = ThreeViews();

        var live = WidgetLiveness.Live(state, ["a", "b"], FeatureSet.None);

        Assert.Equal(left.Widgets.Concat(right.Widgets), live);
        Assert.DoesNotContain(live, w => hidden.Widgets.Contains(w));
    }

    [Fact]
    public void S1880_a_view_on_two_displays_counts_once()
    {
        var (state, left, _, _) = ThreeViews();
        state.MonitorViews["b"] = left.Id;

        Assert.Equal([left], WidgetLiveness.ShownViews(state, ["a", "b"]));
        Assert.Equal(left.Widgets, WidgetLiveness.Live(state, ["a", "b"], FeatureSet.None));
    }

    [Fact]
    public void S1880_a_display_without_its_own_view_shows_the_active_one()
    {
        var (state, left, _, _) = ThreeViews();
        state.ActiveViewId = left.Id;

        Assert.Equal([left], WidgetLiveness.ShownViews(state, ["new-display"]));
    }

    [Fact]
    public void S1880_no_display_means_nothing_runs()
    {
        var (state, _, _, _) = ThreeViews();

        Assert.Empty(WidgetLiveness.Live(state, [], FeatureSet.None));
    }

    [Fact]
    public void S12835_a_widget_that_needs_setting_up_runs_and_keeps_its_face()
    {
        // WR-10 (owner, 2026-11-19): "No data, no account, not set up, offline: the widget keeps its face".
        Assert.True(WidgetLiveness.Runs(Weather(placed: false).Config, FeatureSet.None));
        Assert.True(WidgetLiveness.Runs(Weather(placed: true).Config, FeatureSet.None));
        Assert.True(WidgetLiveness.Runs(new StockConfig(), FeatureSet.None));
        Assert.True(WidgetLiveness.Runs(new RssConfig { Feeds = [] }, FeatureSet.None));
        Assert.True(WidgetLiveness.Runs(new EmailConfig(), FeatureSet.None));
        Assert.True(WidgetLiveness.Runs(new EmailConfig(), HostFeatures.Mail));
    }

    [Fact]
    public void S12835_every_kind_runs_set_up_or_not_and_only_the_ones_set_up_in_place_draw_their_own_line()
    {
        foreach (var kind in ModuleCatalog.Widgets.Select(w => w.Id).ToArray())
        {
            var config = WidgetConfig.CreateDefault(kind);
            Assert.True(WidgetLiveness.Runs(config, FeatureSet.None), kind.ToString());

            // [S-12832] The calendar draws its compact Set up row in its period line's place; an own desktop icon its
            // waiting look. Every other kind waiting for setup is the card's compact line over its face.
            var own = kind == new WidgetId("desktopItem") || kind.Value.StartsWith("calendar", StringComparison.Ordinal) || kind == new WidgetId("contacts") || kind == new WidgetId("contact"); // [S-15785]
            Assert.True(WidgetLiveness.SetUpInPlace(config) == own, kind.ToString());
        }
    }

    [Fact]
    public void S1881_an_own_desktop_icon_that_opens_nothing_yet_keeps_running_to_take_a_drop()
    {
        var empty = new DesktopItemConfig();

        Assert.True(WidgetSetup.Needed(empty, FeatureSet.None));
        Assert.True(WidgetLiveness.Runs(empty, FeatureSet.None));
    }

    [Fact]
    public void S1881_a_desktop_item_waits_for_nothing_and_runs()
    {
        var item = new DesktopItemConfig { Item = @"C:\Users\me\Desktop\Report.docx" };

        Assert.False(WidgetSetup.Needed(item, FeatureSet.None));
        Assert.True(WidgetLiveness.Runs(item, FeatureSet.None));
    }

    [Fact]
    public void S12835_an_unconfigured_widget_on_screen_is_live_and_keeps_its_face()
    {
        var view = ViewState.Create("Shown");
        var unplaced = Weather(placed: false);
        view.Add(Clock());
        view.Add(unplaced);
        var state = new AppState { Views = [view], ActiveViewId = view.Id };

        var live = WidgetLiveness.Live(state, ["a"], FeatureSet.None);

        Assert.Equal(2, live.Count);
        Assert.Contains(unplaced.Widget, live);
    }

    private sealed record Card(WidgetInstance Model);

    [Fact]
    public void S1882_a_view_switch_releases_every_old_card_and_builds_every_new_one()
    {
        var (_, left, right, _) = ThreeViews();
        var cards = left.OnlyLayout().Widgets.Select(w => new Card(w)).ToList();

        var change = WidgetLiveness.Reconcile(cards, c => c.Model, right.OnlyLayout().Widgets);

        Assert.Equal(cards, change.Release);
        Assert.All(change.Slots, s => Assert.Null(s.Existing));
        Assert.Equal(right.OnlyLayout().Widgets, change.Slots.Select(s => s.Model));
    }

    [Fact]
    public void S1882_a_card_is_kept_only_for_the_same_widget_object()
    {
        var kept = Clock();
        var gone = Clock();
        var restored = Clock();
        var cards = new List<Card> { new(kept), new(gone), new(restored) };

        // An undo brings "restored" back as a new object with the same id: its card is rebuilt.
        var again = new WidgetInstance { Id = restored.Id, X = 0.1, Y = 0.1, W = 0.2, H = 0.2, Config = restored.Config };
        var added = Clock();

        var change = WidgetLiveness.Reconcile(cards, c => c.Model, [kept, again, added]);

        Assert.Equal([cards[1], cards[2]], change.Release.OrderBy(c => cards.IndexOf(c)));
        Assert.Same(cards[0], change.Slots[0].Existing);
        Assert.Null(change.Slots[1].Existing);
        Assert.Same(again, change.Slots[1].Model);
        Assert.Null(change.Slots[2].Existing);
    }

    [Fact]
    public void S19602_a_card_is_kept_for_another_placement_of_the_same_widget()
    {
        // A display that comes to show another layout of its view (a preview saved, made again, the size changed) shows
        // the same widgets placed there: their cards stay and are rebound to the new placements.
        var shown = Clock();
        var cards = new List<Card> { new(shown) };
        var elsewhere = new WidgetInstance(shown.Widget) { Rect = new FracRect(0.5, 0.5, 0.2, 0.2) };

        var change = WidgetLiveness.Reconcile(cards, c => c.Model, [elsewhere]);

        Assert.Empty(change.Release);
        Assert.Same(cards[0], Assert.Single(change.Slots).Existing);
        Assert.Same(elsewhere, change.Slots[0].Model);
    }

    [Fact]
    public void S1882_nothing_changes_when_the_same_view_is_laid_out_again()
    {
        var (_, left, _, _) = ThreeViews();
        var cards = left.OnlyLayout().Widgets.Select(w => new Card(w)).ToList();

        var change = WidgetLiveness.Reconcile(cards, c => c.Model, left.OnlyLayout().Widgets);

        Assert.Empty(change.Release);
        Assert.Equal(cards, change.Slots.Select(s => s.Existing));
    }

    [Fact]
    public void S1882_a_duplicate_card_for_one_widget_is_released()
    {
        var widget = Clock();
        var cards = new List<Card> { new(widget), new(widget) };

        var change = WidgetLiveness.Reconcile(cards, c => c.Model, [widget]);

        Assert.Same(cards[1], Assert.Single(change.Release));
        Assert.Same(cards[0], Assert.Single(change.Slots).Existing);
    }

    [Fact]
    public void S1886_not_set_up_is_never_a_warning()
    {
        Assert.Equal(LogLevel.Debug, FetchState.LogLevelFor(FetchStatus.NotConfigured));
        Assert.Equal(LogLevel.Debug, FetchState.LogLevelFor(FetchStatus.Loading));
        Assert.Equal(LogLevel.Info, FetchState.LogLevelFor(FetchStatus.Ok));

        foreach (var status in new[] { FetchStatus.Offline, FetchStatus.Unreachable, FetchStatus.TimedOut, FetchStatus.RateLimited, FetchStatus.BadResponse, FetchStatus.Empty, FetchStatus.Refused })
        {
            Assert.Equal(LogLevel.Warn, FetchState.LogLevelFor(status));
        }
    }

    /// <summary>
    /// [S-1881] Regression (the switch check, 2026-12-16: nine detached Character views still alive after three rounds): a
    /// routed handler is removed with the delegate object it was added with, held in a field. <c>RemoveHandler</c> matches
    /// that object, so a new delegate or a cast method group there removes nothing, and a handler left on the display's
    /// root keeps the detached view alive (and is heard twice once it is added again).
    /// </summary>
    [Fact]
    public void S1881_a_routed_handler_is_removed_with_the_delegate_it_was_added_with()
    {
        var fresh = new System.Text.RegularExpressions.Regex(@"RemoveHandler\([^;]*,\s*(new\s|\(\w*Handler\))");
        var offenders = RepoFiles.CSharp(RepoFiles.Src)
            .SelectMany(f => File.ReadLines(f)
                .Select((line, i) => (Line: line, At: i + 1))
                .Where(l => !l.Line.TrimStart().StartsWith("//", StringComparison.Ordinal) && fresh.IsMatch(l.Line))
                .Select(l => $"{Path.GetRelativePath(RepoFiles.Root, f).Replace('\\', '/')}:{l.At}"))
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Empty(offenders);
    }
}
