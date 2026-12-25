#if DEBUG
using System.Diagnostics;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23500] Debug only: <c>Themia.exe --check switch &lt;rounds&gt; &lt;out.txt&gt; --times</c>. How long a view switch takes, on a real
/// host and surface off-screen: two full desktops (<see cref="Full"/>: widgets of many kinds and forty icons each) switched
/// between, each switch timed from the press (<see cref="AppHost.ShowView"/>, what a chip's release and a key both call) to the
/// first frame shown after it, to the frame every card stands in, and to rest; the longest the UI thread was held; and, over all rounds after the
/// first (which compiles and loads), what each stage took (<see cref="SwitchProfile"/>).
/// </summary>
internal static class SwitchTimes
{
    private const string Scope = "switch-check";
    private const string DisplayId = "switch-check-display";

    /// <summary>One switch's times, in ms from the press.</summary>
    private sealed record Timed(double Returned, double FirstFrame, double AllThere, double Rest, double Held);

    public static async Task<int> RunAsync(int rounds, string? outPath, int dwell, string? statePath)
    {
        var report = new CheckReport(Scope, outPath);
        StandInDesktop? desk = null;
        try
        {
            AppState state;
            List<ViewState> views;
            if (statePath is not null)
            {
                state = StateDocument.Parse(File.ReadAllText(statePath)).State ?? throw new InvalidDataException($"{statePath} is not a state document");
                views = [.. state.Views];
            }
            else
            {
                views = [Full("Full one", other: false), Full("Full two", other: true)];
                state = new AppState { Views = views, ActiveViewId = views[0].Id };
            }

            state.ShowViewOn(DisplayId, views[0].Id);
            desk = StandInDesktop.Create(Scope, state);
            var surface = desk.Add(StandInDesktop.Display(DisplayId, StandInDesktop.OffScreen(2560, 1440)));
            desk.Show();
            await desk.ReadyAsync("the surface", looks: false).ConfigureAwait(true);
            report.Say($"{string.Join(", ", views.Select(v => $"'{v.Name}' {v.Design.Widgets.Count} widgets"))}; view change {state.Design.TransitionAnimation} {state.Design.TransitionAnimationMs:0} ms");

            var all = new List<Timed>();
            for (var round = 0; round <= rounds; round++)
            {
                if (round == 1)
                {
                    SwitchProfile.Reset();
                }

                foreach (var view in views.Skip(1).Append(views[0]))
                {
                    var timed = await SwitchAsync(desk.Host, surface, view).ConfigureAwait(true);
                    report.Say($"{(round == 0 ? "first" : $"round {round}"),-8} to {view.Name,-12} returned {timed.Returned,6:0} ms  first frame {timed.FirstFrame,6:0} ms  every card {timed.AllThere,6:0} ms  rest {timed.Rest,6:0} ms  UI held {timed.Held,6:0} ms");
                    if (round > 0)
                    {
                        all.Add(timed);
                    }

                    // a timing, not a wait: the user looks at the view before the next switch.
                    await Task.Delay(dwell).ConfigureAwait(true);
                }
            }

            SwitchProfile.On = false;
            double Median(Func<Timed, double> of) => all.Select(of).Order().ElementAt(all.Count / 2);
            report.Say($"median of {all.Count}: returned {Median(t => t.Returned):0} ms, first frame {Median(t => t.FirstFrame):0} ms, every card {Median(t => t.AllThere):0} ms, rest {Median(t => t.Rest):0} ms, UI held {Median(t => t.Held):0} ms");
            foreach (var (stage, ms, count) in SwitchProfile.Stages.Take(40))
            {
                report.Say($"  {stage,-28} {ms / all.Count,7:0.0} ms a switch  ({count / (double)all.Count:0.0} times, {ms / count:0.00} ms each)");
            }

            report.Expect(all.TrueForAll(t => t.FirstFrame < t.AllThere), "[S-23502] every switch showed a frame before its last card was built");
            report.Expect(surface.CardCountForCheck == views[0].Design.Widgets.Count, "every widget of the view shown last has its card");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            SwitchProfile.On = false;
            desk?.Dispose();
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static async Task<Timed> SwitchAsync(AppHost host, DesktopWindow surface, ViewState view)
    {
        var wanted = view.Design.Widgets.Count;
        double first = 0, all = 0, held = 0;
        var from = Stopwatch.GetTimestamp();
        var last = from;
        double Ms() => Stopwatch.GetElapsedTime(from).TotalMilliseconds;
        void OnRendered(object? sender, RenderedEventArgs args)
        {
            first = first > 0 ? first : Ms();
            if (all <= 0 && surface.CardCountForCheck == wanted)
            {
                all = Ms();
            }
        }

        // Every frame asks for the next, so each is seen: a frame that comes late is the UI thread held.
        void OnRendering(object? sender, object args)
        {
            held = Math.Max(held, Stopwatch.GetElapsedTime(last).TotalMilliseconds);
            last = Stopwatch.GetTimestamp();
        }

        CompositionTarget.Rendering += OnRendering;
        await Task.Delay(100).ConfigureAwait(true);
        CompositionTarget.Rendered += OnRendered;
        SwitchProfile.On = true;
        held = 0;
        from = last = Stopwatch.GetTimestamp();
        first = all = 0;
        SwitchProfile.Start();
        host.ShowView(DisplayId, view.Id);
        var returned = Ms();
        while (all <= 0 || surface.NotAtRestForCheck is not null)
        {
            await Task.Delay(1).ConfigureAwait(true);
            if (Ms() > 20_000)
            {
                throw new TimeoutException($"the switch to {view.Name} did not end: {surface.NotAtRestForCheck}, {surface.CardCountForCheck} of {wanted} cards");
            }
        }

        var rest = Ms();
        CompositionTarget.Rendering -= OnRendering;
        CompositionTarget.Rendered -= OnRendered;
        SwitchProfile.On = false;
        return new Timed(returned, first, all, rest, held);
    }

    /// <summary>A full desktop: two dozen widgets of many kinds and forty icons of this PC's own programs.</summary>
    internal static ViewState Full(string name, bool other)
    {
        var view = ViewState.Create(name);
        string[] kinds = other
            ? ["date", "calendarDay", "sun", "moon", "cpuTemperature", "battery", "diskActivity", "gpu", "drives", "notes", "habits", "stock", "airQuality", "weatherForecast", "countdown", "worldClock", "ping", "volume", "header", "music", "stopwatch", "calculator", "wifi", "clock"]
            : ["clock", "cpu", "memory", "network", "gpu", "disk", "topProcesses", "weatherNow", "rainNextHour", "music", "volume", "calendarMonth", "tasks", "notes", "folder", "recentFiles", "screenTime", "timer", "brightness", "bluetooth", "rss", "header", "focusSession", "uptime"];
        var known = ModuleCatalog.Widgets.Select(k => k.Id).ToHashSet();
        var at = 0;
        foreach (var kind in kinds.Select(k => new WidgetId(k)).Where(known.Contains))
        {
            ScratchViews.Place(view, WidgetInstance.Create(kind, new FracRect(0.24 + (at % 5 * 0.15), 0.02 + (at / 5 * 0.19), 0.14, 0.17)));
            at++;
        }

        string[] programs = ["notepad.exe", "explorer.exe", "regedit.exe", "System32\\cmd.exe", "System32\\mspaint.exe", "System32\\charmap.exe", "System32\\control.exe", "System32\\taskmgr.exe"];
        for (var i = 0; i < 40; i++)
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.005 + (i / 10 * 0.055), 0.02 + (i % 10 * 0.09), 0.04, 0.07));
            var target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), programs[i % programs.Length]);
            icon.Config = StateJson.Merged(icon.Config, $$"""{ "target": "{{System.Text.Json.JsonEncodedText.Encode(target)}}", "label": "Program {{i + 1}}" }""");
            ScratchViews.Place(view, icon);
        }

        return view;
    }
}
#endif
