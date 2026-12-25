#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23822] [S-23823] [S-23824] Debug only: <c>--check refresh &lt;out.txt&gt;</c>. The real host, its web sync and two surfaces on stand-in
/// displays, the network answered by the check (nothing leaves this PC, Windows' location is never asked): a weather widget on the
/// device's location shows no warning while the place or its first answer is out, nor over one request that got no answer; one that
/// goes on failing does. Then Refresh in one widget's menu asks every source of both displays once, with the ring on every widget meanwhile.
/// </summary>
internal static class RefreshCheck
{
    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "refresh",
        "<out.txt>",
        """
        weather on the device's location over a stand-in network: no warning while the place or the first answer is out, one after a
        lasting failure; Refresh in one widget's menu asks every source of two displays once, PASS or FAIL [S-23822] [S-23824]
        """,
        run => RunAsync(new CheckReport("refresh-check", run.PathArg(0))));

    /// <summary>The requests that are out, each waiting for the check's answer.</summary>
    private static readonly List<(string Url, TaskCompletionSource<WebResponse> Answer)> Out = [];

    private static async Task<int> RunAsync(CheckReport report)
    {
        try
        {
            await DriveAsync(report).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            AppServices.WebSync = null;
            AppServices.DebugDeviceLocation = null;
            WebFetch.DebugAnswer = null;
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static async Task DriveAsync(CheckReport report)
    {
        var state = AppState.CreateDefault();
        var first = state.Views[0];
        first.RemoveAll(_ => true);
        var second = ViewState.Create("Second");
        state.Views.Add(second);
        state.ShowViewOn("refresh-check-one", first.Id);
        state.ShowViewOn("refresh-check-two", second.Id);

        AppServices.DebugDeviceLocation = DeviceLocation.Locating;
        WebFetch.DebugAnswer = uri =>
        {
            var answer = new TaskCompletionSource<WebResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (Out)
            {
                Out.Add((uri.Query, answer));
            }

            return answer.Task;
        };

        using var desk = StandInDesktop.Create("refresh-check", state);
        var host = desk.Host;
        using var sync = new WebSync(host.Sync, host.Ticker);
        AppServices.WebSync = sync;
        var one = desk.Add(StandInDesktop.Display("refresh-check-one", StandInDesktop.OffScreen(1920, 1080)));
        var two = desk.Add(StandInDesktop.Display("refresh-check-two", StandInDesktop.OffScreen(1920, 1080, left: 1920)));
        desk.Show();

        WidgetInstance Weather(double x, Action<IPlaced> place)
        {
            var widget = WidgetInstance.Create(new WidgetId("weatherNow"), new FracRect(x, 0.2, 0.2, 0.2));
            place((IPlaced)widget.Config);
            return widget;
        }

        void Here(IPlaced c) => c.UseDeviceLocation = true;
        void There(IPlaced c) => (c.Latitude, c.Longitude, c.PlaceName) = (10, 20, "Elsewhere");
        var here = Weather(0.1, Here);
        var twin = Weather(0.1, Here);
        var there = Weather(0.5, There);
        host.Mutate(
            s =>
            {
                ScratchViews.Place(s.Views[0], here);
                var other = s.Views.First(v => v.Id == second.Id);
                ScratchViews.Place(other, twin);
                ScratchViews.Place(other, there);
            },
            undo: null);
        await desk.ReadyAsync("the widgets added", looks: false).ConfigureAwait(true);
        WidgetCard Card(DesktopWindow on, WidgetInstance widget) => on.CardFor(widget.Id) ?? throw new InvalidOperationException($"no card on {on.Monitor.Id}");
        WidgetCard[] Cards() => [Card(one, here), Card(two, twin), Card(two, there)];
        string Warned() => string.Join(", ", new[] { "here", "twin", "there" }.Zip(Cards(), (n, c) => (n, c)).Where(p => Shows(p.c, Glyphs.Warning)).Select(p => p.n));

        report.Expect(Warned().Length == 0, $"the place is looked for: no warning ({Warned()})");

        AppServices.DebugDeviceLocation = DeviceLocation.At(47.38, 8.54);
        host.DeviceLocationChangedForCheck();
        await SettledAsync(desk).ConfigureAwait(true);
        report.Expect(Asked("47.38") > 0, "the place is found: its weather is asked for");
        report.Expect(Warned().Length == 0, $"its first answer is out: no warning ({Warned()})");

        await AnswerAsync(desk, _ => new WebResponse(FetchStatus.Unreachable, string.Empty, "stand-in")).ConfigureAwait(true);
        report.Expect(Warned().Length == 0, $"one request nobody answered: no warning ({Warned()})");

        // The user's Refresh, from the menu of the one widget on the first display.
        report.Expect(Refresh(Card(one, here)), "the widget's menu has a Refresh");
        await SettledAsync(desk).ConfigureAwait(true);
        List<string> urls;
        lock (Out)
        {
            urls = [.. Out.Select(o => o.Url)];
        }

        report.Expect(urls.Count > 0 && urls.Distinct().Count() == urls.Count, $"every source is asked once ({urls.Count} requests, {urls.Distinct().Count()} sources)");
        report.Expect(Asked("latitude=10") > 0 && Asked("47.38") > 0, "the other display's widgets are refreshed too");
        report.Expect(Cards().All(Rings), "the ring stands on every widget meanwhile");

        await AnswerAsync(desk, _ => new WebResponse(FetchStatus.Unreachable, string.Empty, "stand-in")).ConfigureAwait(true);
        report.Expect(Warned() == "here, twin, there", $"it goes on failing with nothing to show: the warning ({Warned()})");
        report.Expect(!Cards().Any(Rings), "no ring any more");

        Refresh(Card(two, there));
        await SettledAsync(desk).ConfigureAwait(true);
        await AnswerAsync(desk, url => url.Contains("current=", StringComparison.Ordinal)
            ? new WebResponse(FetchStatus.Ok, """{"current":{"temperature_2m":12,"apparent_temperature":11,"relative_humidity_2m":60,"wind_speed_10m":9,"weather_code":2}}""", null)
            : new WebResponse(FetchStatus.Unreachable, string.Empty, "stand-in")).ConfigureAwait(true);
        report.Expect(Warned().Length == 0, $"answered after a Refresh on another widget: no warning on any ({Warned()})");

        Refresh(Card(one, here));
        await SettledAsync(desk).ConfigureAwait(true);
        report.Expect(Asked("current=") == 0, "answered seconds ago: not asked again");

        await AnswerAsync(desk, _ => new WebResponse(FetchStatus.Unreachable, string.Empty, "stand-in")).ConfigureAwait(true);
    }

    /// <summary>The Refresh of a card's own menu, run as a click runs it.</summary>
    private static bool Refresh(WidgetCard card)
    {
        if (card.CardMenu(default).FirstOrDefault(e => e.Quick == QuickCommand.Refresh) is not { Disabled: false, Action: { } run })
        {
            return false;
        }

        run();
        return true;
    }

    private static int Asked(string part)
    {
        lock (Out)
        {
            return Out.Count(o => o.Url.Contains(part, StringComparison.Ordinal));
        }
    }

    private static async Task SettledAsync(StandInDesktop desk)
    {
        // The syncs hand their requests to the pool; the cards are drawn a pass later.
        await Task.Delay(300).ConfigureAwait(true);
        foreach (var surface in desk.Surfaces)
        {
            surface.DebugRoot.UpdateLayout();
        }
    }

    private static async Task AnswerAsync(StandInDesktop desk, Func<string, WebResponse> with)
    {
        List<(string Url, TaskCompletionSource<WebResponse> Answer)> now;
        lock (Out)
        {
            now = [.. Out];
            Out.Clear();
        }

        foreach (var (url, answer) in now)
        {
            answer.SetResult(with(url));
        }

        await SettledAsync(desk).ConfigureAwait(true);
    }

    private static bool Rings(WidgetCard card) => Seen(card).OfType<ProgressRing>().Any(r => r.IsActive);

    private static bool Shows(WidgetCard card, string glyph) => Seen(card).OfType<FontIcon>().Any(i => i.Glyph == glyph);

    /// <summary>What a card draws: nothing collapsed, nothing transparent.</summary>
    private static IEnumerable<UIElement> Seen(UIElement root)
    {
        if (root.Visibility != Visibility.Visible || root.Opacity == 0)
        {
            yield break;
        }

        yield return root;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            if (VisualTreeHelper.GetChild(root, i) is UIElement child)
            {
                foreach (var inside in Seen(child))
                {
                    yield return inside;
                }
            }
        }
    }
}
#endif
