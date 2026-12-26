#if DEBUG
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23861] Lays the real cards and the real gallery in sizes, scales and states without number and fails where a layout does not come to an end:
/// a cycle Windows gives up on, a part that throws, or a card nothing comes back from (then the check runs out of its time, its last line the card).
/// </summary>
internal static partial class LayoutCycleCheck
{
    private const string Scope = "layout-cycle";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check, "layout-cycle", "<out.txt> [--part known|kinds|mixed|gallery|switch|rescue] [--scale 1,1.5] [--seconds n] [--seed n] [--kinds a,b] [--shard i/n]", """
        No layout goes round without end [S-23861]. Six parts, one after the other without --part; each can run beside the others.
        known: the cards that did, as they stood. kinds: every kind in every style at every width and height of the grid up to twice its natural size
        (--shard 1/4: a quarter of them; --kinds a,b). mixed: --seconds (60) of kinds, settings, looks, states, content scales and sizes dealt by
        --seed; a finding names its seed. gallery: --seconds of the widget gallery opened, resized, searched letter by letter and scrolled.
        switch: --seconds of going from Add widget to Add icon and back on displays of every size and at every moment of it, then through a real host
        and surface (at the PC's scale) [S-23950]; a start after it opens no gallery [S-23951].
        rescue: a layout without end put on a real surface: the widget it is in stops, all else goes on [S-23862].
        --scale: the displays' scales (known has its own, else 1.5). Exit 1 on a finding, named with the elements that go round
        """, run => RunAsync(run, run.PathArg(0)));

    /// <summary>What a layout throws that Windows gave up on.</summary>
    private const int Cycle = unchecked((int)0x88000FA8);

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        if (run.Option("--part") != "rescue") { run.App.DebugSettings.LayoutCycleTracingLevel = LayoutCycleTracingLevel.High; }
        using var trace = new DebugOutput();
        try
        {
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var window = harness.MakeWindow("Themia layout cycle", new Grid());
            window.Show(1200, 900);
            harness.UseServices(sampleMachine: true);
            var parts = (run.Option("--part") ?? "known,mixed,gallery,switch,kinds,rescue").Split(',');
            foreach (var part in parts)
            {
                var clock = Stopwatch.StartNew();
                if (part == "rescue")
                {
                    await RescueAsync(report).ConfigureAwait(true);
                    continue;
                }

                foreach (var scale in part == "known" ? [1.5, 1.75] : Numbers(run.Option("--scale") ?? "1.5"))
                {
                    using var stage = await Stage.OpenAsync(report, trace, window, scale).ConfigureAwait(true);
                    var seconds = Number(run.Option("--seconds"), 60);
                    var seed = Number(run.Option("--seed"), 1);
                    var only = run.Option("--kinds")?.Split(',').ToHashSet(StringComparer.Ordinal);
                    var laid = part switch
                    {
                        "known" => await KnownAsync(stage, harness).ConfigureAwait(true),
                        "kinds" => await KindsAsync(stage, harness, only, [.. (run.Option("--shard") ?? "1/1").Split('/').Select(s => Number(s, 1))]).ConfigureAwait(true),
                        "mixed" => await MixedAsync(stage, harness, only, seconds, seed).ConfigureAwait(true),
                        "gallery" => await GalleryAsync(stage, harness, seconds, seed).ConfigureAwait(true),
                        "switch" => await SwitchAsync(stage, harness, seconds, seed).ConfigureAwait(true),
                        _ => throw new ArgumentException($"no part {part}: known, kinds, mixed, gallery, switch, rescue"),
                    };
                    report.Expect(laid > 0 && stage.Found == 0, $"{part} at {scale:P0}: {laid} layouts, {stage.Found} without an end, {clock.Elapsed.TotalSeconds:0} s");
                }

                if (part == "switch")
                {
                    await SwitchOnDesktopAsync(report).ConfigureAwait(true);
                }
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static List<double> Numbers(string list) => [.. list.Split(',').Select(s => double.Parse(s, CultureInfo.InvariantCulture))];

    private static int Number(string? text, int otherwise) => text is null ? otherwise : int.Parse(text, CultureInfo.InvariantCulture);

    private static IEnumerable<T> All<T>(DependencyObject root)
        where T : class
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T one)
            {
                yield return one;
            }

            foreach (var deeper in All<T>(child))
            {
                yield return deeper;
            }
        }
    }

    /// <summary>A page as on a display of a scale of its own, off the screen, and what laying it found.</summary>
    private sealed class Stage : IDisposable
    {
        private readonly CheckReport _report;
        private readonly DebugOutput _trace;
        private readonly DesktopWindowXamlSource _island = new();
        private int _unhandled = RenderCommands.UnhandledCount;

        private Stage(CheckReport report, DebugOutput trace, double scale) => (_report, _trace, Scale) = (report, trace, scale);

        public static async Task<Stage> OpenAsync(CheckReport report, DebugOutput trace, OffscreenWindow window, double scale)
        {
            var stage = new Stage(report, trace, scale);
            var island = stage._island;
            island.Initialize(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(window.Hwnd));
            island.SiteBridge.OverrideScale = (float)scale;
            island.SiteBridge.MoveAndResize(new Windows.Graphics.RectInt32(0, 0, (int)(3840 * scale), (int)(2160 * scale)));
            island.Content = stage.Root;
            island.SiteBridge.Show();
            stage.Root.Children.Add(stage.Page);
            while (stage.Root.XamlRoot?.RasterizationScale != scale)
            {
                await Task.Delay(16).ConfigureAwait(true);
            }

            return stage;
        }

        public double Scale { get; }

        public Grid Root { get; } = new();

        public Canvas Page { get; } = new();

        /// <summary>How many layouts had no end.</summary>
        public int Found { get; private set; }

        /// <summary>What <paramref name="act"/> changes, laid at once: whether it came to an end.</summary>
        public bool Lay(string what, Action? act = null)
        {
            Exception? thrown = null;
            var clock = Stopwatch.StartNew();
            try
            {
                act?.Invoke();
                Root.UpdateLayout();
            }
            catch (Exception ex)
            {
                // A cycle throws here, and again at the app.
                thrown = ex;
            }

            return Ended(what, thrown, clock);
        }

        /// <summary>What was laid settled soon enough, or it is a finding.</summary>
        public void Settled(bool soon, string what)
        {
            if (!soon)
            {
                Found++;
                _report.Say($"at {Scale:P0} {what}");
            }
        }

        /// <summary>Whether what was done came to an end: said where it did not.</summary>
        public bool Ended(string what, Exception? thrown, Stopwatch? clock = null)
        {
            if (clock is { ElapsedMilliseconds: > 1000 })
            {
                _report.Say($"slow, {clock.ElapsedMilliseconds} ms: {what}");
            }

            if (thrown is null && RenderCommands.UnhandledCount == _unhandled)
            {
                return true;
            }

            _unhandled = RenderCommands.UnhandledCount;
            Found++;
            _report.Say($"at {Scale:P0} {what}: {thrown?.GetType().Name} {thrown?.HResult:X8} {thrown?.Message}{(thrown is not null && thrown.HResult != Cycle ? "\n" + thrown.StackTrace : "")}");
            Names();
            return false;
        }

        /// <summary>The one card standing, its elements named after where they are, laid once more: Windows' last rounds of it, each element with its path.</summary>
        private void Names()
        {
            if (Found > 5 || All<WidgetCard>(Root).Take(2).ToList() is not [var card])
            {
                return;
            }

            Name(card, string.Empty);
            foreach (var width in new[] { card.Width + 40, card.Width })
            {
                _trace.Take();
                try
                {
                    card.Width = width;
                    Root.UpdateLayout();
                }
                catch (Exception ex)
                {
                    _report.Say($"  again {width}: {ex.HResult:X8}");
                }
            }

            foreach (var line in _trace.Take().Where(l => l.Length > 0).Distinct().Take(120))
            {
                var name = line.IndexOf("Name: .", StringComparison.Ordinal);
                var what = line.Replace("[LayoutCycleTracing] ", string.Empty, StringComparison.Ordinal).Split("\",\"")[0];
                _report.Say($"   {what[..Math.Min(90, what.Length)]} {(name < 0 ? string.Empty : string.Join('.', line[(name + 7)..].Split('"')[0].Split('.').TakeLast(6)))}");
            }
        }

        private static void Name(DependencyObject node, string path)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                var child = VisualTreeHelper.GetChild(node, i);
                var at = $"{path}.{child.GetType().Name}{i}";
                if (child is FrameworkElement element)
                {
                    try
                    {
                        element.Name = at;
                    }
                    catch (Exception)
                    {
                        // ignore: a name given in a template stays
                    }
                }

                Name(child, at);
            }
        }

        public void Dispose() => _island.Dispose();
    }
}
#endif
