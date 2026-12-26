#if DEBUG
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24244] Debug only: <c>--check file-query &lt;out.txt&gt; --folder &lt;own folder&gt; [--folders n] [--files n]</c>. How long a query of files takes on
/// a made-up tree the check writes itself (folders of ten, <c>--files</c> in each, every tenth file one the query finds): the search alone, then a
/// real File query widget on a stand-in desktop: until its first file, until it is whole, how long the UI thread was held at a time, until a file
/// that comes is shown, and until the list stands again after its view was left. Numbers alone are written, never a name.
/// </summary>
internal static class FileQueryCheck
{
    private const string Pattern = "*.pptx";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "file-query",
        "<out.txt> --folder <own folder> [--folders n] [--files n]",
        """
        how long the File query widget takes on a made-up tree written into --folder: the search alone, until the first file and the
        whole list, the longest hold of the UI thread, a file that comes, a view left and shown again; PASS or FAIL [S-24244]
        """,
        run => RunAsync(
            new CheckReport("file-query-check", run.PathArg(0)),
            Path.GetFullPath(run.Option("--folder") ?? throw new ArgumentException("--folder is missing")),
            int.Parse(run.Option("--folders") ?? "4000", System.Globalization.CultureInfo.InvariantCulture),
            int.Parse(run.Option("--files") ?? "20", System.Globalization.CultureInfo.InvariantCulture)));

    private static async Task<int> RunAsync(CheckReport report, string into, int folders, int files)
    {
        try
        {
            await DriveAsync(report, into, folders, files).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static async Task DriveAsync(CheckReport report, string into, int folders, int files)
    {
        var root = Path.Combine(into, $"tree-{folders}-{files}");
        var matches = await Task.Run(() => Write(root, folders, files)).ConfigureAwait(true);
        report.Say($"a tree of {folders} folders and {folders * files} files, {matches} of them looked for");

        var query = FileQuery.Create([root], Pattern, subfolders: true, hidden: false)!;
        var alone = new List<double>();
        for (var i = 0; i < 5; i++)
        {
            alone.Add(await Task.Run(() =>
            {
                var timer = Stopwatch.StartNew();
                _ = FileQueryWalk.Run(query, folder => FileQueryWalk.Disk(query, folder), FileQueryLimits.Default, CancellationToken.None);
                return timer.Elapsed.TotalMilliseconds;
            }).ConfigureAwait(true));
        }

        report.Say($"the search alone: {alone.Order().ElementAt(2):0} ms (median of 5; the first {alone[0]:0})");

        var state = AppState.CreateDefault();
        var view = state.Views[0];
        view.RemoveAll(_ => true);
        var other = ViewState.Create("Other");
        state.Views.Add(other);
        state.ShowViewOn("file-query-display", view.Id);
        using var desk = StandInDesktop.Create("file-query-check", state);
        var surface = desk.Add(StandInDesktop.Display("file-query-display", StandInDesktop.OffScreen(1920, 1080)));
        desk.UseCheckButton(static () => false);
        desk.Show();
        await desk.ReadyAsync("the desktop", looks: false).ConfigureAwait(true);

        using var beat = new Beat();
        var widget = WidgetInstance.Create(new WidgetId("fileQuery"), new FracRect(0.1, 0.1, 0.3, 0.6));
        var config = (FileQueryConfig)widget.Config;
        (config.Folders, config.Patterns) = ([root], Pattern);
        var seen = Stopwatch.StartNew();
        desk.Host.Mutate(s => ScratchViews.Place(s.Views[0], widget), undo: null);
        WidgetCard? Card() => surface.CardFor(widget.Id);
        int Rows() => Card() is { View: { } shown } ? Items(shown) : 0;

        if (await Until(() => Rows() > 0, 120).ConfigureAwait(true))
        {
            report.Say($"until the first file is on screen: {seen.ElapsedMilliseconds} ms");
        }

        report.Expect(await Until(() => Rows() > 0 && !Busy(desk, query), 120).ConfigureAwait(true), $"the whole list: {seen.ElapsedMilliseconds} ms");
        report.Say($"the longest the UI thread was held meanwhile: {beat.Longest:0} ms");

        // A file that comes, the newest: first in the list.
        beat.Clear();
        var before = First(Card()!.View!);
        var cpu = Process.GetCurrentProcess().TotalProcessorTime;
        var come = Path.Combine(root, "0", $"new-{Guid.NewGuid():N}.pptx");
        seen.Restart();
        await File.WriteAllTextAsync(come, "new").ConfigureAwait(true);
        var shown = await Until(() => First(Card()!.View!) != before, 45).ConfigureAwait(true);
        report.Expect(shown, $"a file that comes is shown after {seen.ElapsedMilliseconds} ms, {(Process.GetCurrentProcess().TotalProcessorTime - cpu).TotalMilliseconds:0} ms of processor time, the UI thread held {beat.Longest:0} ms at most");
        File.Delete(come);
        await Until(() => First(Card()!.View!) == before, 45).ConfigureAwait(true);

        // The view left and shown again.
        desk.Host.ShowView("file-query-display", other.Id);
        await desk.ReadyAsync("the other view", looks: false).ConfigureAwait(true);
        seen.Restart();
        desk.Host.ShowView("file-query-display", view.Id);
        report.Expect(await Until(() => Rows() > 0, 120).ConfigureAwait(true), $"its view shown again: the list stands after {seen.ElapsedMilliseconds} ms");
    }

    private static bool Busy(StandInDesktop desk, FileQuery query)
    {
        // The widget's own search, joined for a look: one search for all who ask the same.
        using var look = Services.Files.FileQueries.Open(query, static () => { });
        return look.Busy;
    }

    /// <summary>Waits for <paramref name="done"/> a frame at a time, at most <paramref name="seconds"/>.</summary>
    private static async Task<bool> Until(Func<bool> done, int seconds)
    {
        var timer = Stopwatch.StartNew();
        while (!done())
        {
            if (timer.Elapsed.TotalSeconds > seconds)
            {
                return false;
            }

            await Task.Delay(5).ConfigureAwait(true);
        }

        return true;
    }

    private static int Items(DependencyObject under)
        => (under is UIElement { Visibility: Visibility.Visible } item && WidgetItems.IsItem(item) ? 1 : 0) + Children(under).Sum(Items);

    /// <summary>The first item's name, to tell that the list is another: never written down.</summary>
    private static string? First(DependencyObject under)
        => under is FrameworkElement item && WidgetItems.IsItem(item) ? (ToolTipServiceText(item) ?? "?") : Children(under).Select(First).FirstOrDefault(found => found is not null);

    private static string? ToolTipServiceText(FrameworkElement item) => Microsoft.UI.Xaml.Controls.ToolTipService.GetToolTip(item) as string;

    private static IEnumerable<DependencyObject> Children(DependencyObject of)
    {
        if (of is UIElement { Visibility: not Visibility.Visible })
        {
            yield break;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(of); i++)
        {
            yield return VisualTreeHelper.GetChild(of, i);
        }
    }

    /// <summary>The tree, written once: folders ten to a folder, every tenth file one looked for. Returns how many those are.</summary>
    private static int Write(string root, int folders, int files)
    {
        var matches = 0;
        for (var i = 0; i < folders; i++)
        {
            var folder = root;
            foreach (var digit in i.ToString(System.Globalization.CultureInfo.InvariantCulture))
            {
                folder = Path.Combine(folder, digit.ToString());
            }

            var fresh = !Directory.Exists(folder) || !File.Exists(Path.Combine(folder, "done.txt"));
            Directory.CreateDirectory(folder);
            for (var file = 0; file < files; file++)
            {
                var looked = ((i * files) + file) % 10 == 0;
                matches += looked ? 1 : 0;
                if (fresh)
                {
                    File.WriteAllText(Path.Combine(folder, $"Report {file}{(looked ? ".pptx" : ".txt")}"), "x");
                }
            }

            if (fresh)
            {
                File.WriteAllText(Path.Combine(folder, "done.txt"), string.Empty);
            }
        }

        return matches;
    }

    /// <summary>The UI thread's own beat: the longest it went without one is how long something held it.</summary>
    private sealed class Beat : IDisposable
    {
        private readonly Microsoft.UI.Dispatching.DispatcherQueueTimer _timer = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread().CreateTimer();
        private long _last = Stopwatch.GetTimestamp();
        private double _longest;

        public Beat()
        {
            _timer.Interval = TimeSpan.FromMilliseconds(5);
            _timer.Tick += (_, _) =>
            {
                _longest = Longest;
                _last = Stopwatch.GetTimestamp();
            };
            _timer.Start();
        }

        /// <summary>What it went without one until now counts too: a hold may end with the check's own next step.</summary>
        public double Longest => Math.Max(_longest, Stopwatch.GetElapsedTime(_last).TotalMilliseconds);

        public void Clear() => (_longest, _last) = (0, Stopwatch.GetTimestamp());

        public void Dispose() => _timer.Stop();
    }
}
#endif
