#if DEBUG
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Windows.Foundation;
using Windows.System;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23200] The desktop's file work through the real host, its surfaces, the shell's own operations and notifications, on a
/// folder of the check's own in place of the desktop (<see cref="DesktopFolders.StandIn"/>) and a clipboard of its own
/// (<see cref="FileClipboard.StandIn"/>): nothing of the user's is read, renamed or deleted, no real key is pressed and the
/// foreground stays where it is. Keys are posted to the window of this thread that has the focus, as Windows posts them.
/// </summary>
internal static partial class DeskFilesCheck
{
    private const string Scope = "desk-files-check";

    /// <summary>How long a step may take before it is a failure: the shell's work and its notification.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(6);

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "desk-files",
        "<out.txt> [--part rename|files|parity|drags|clicks|views|fences|tabs|grid] [--displays 1|2] [--theme light|dark]",
        """
        the desktop's file work through the real host and the shell, on a folder and a clipboard of the check's own, PASS or
        FAIL [S-23200]: every way into a rename and out of it, new, delete, copy, cut, paste and their undo, the keys
        --part           the renames alone, or everything else alone (default: both)
        --part views     [S-24950] two displays with a view each, pictures of them beside out.txt
        --part fences    [S-25075] the same two, with a fence that stands on every view
        --part tabs      [S-25050] the same two, with fences that become tabs of one frame and fences again
        --displays 1|2   one display, or (the default) two that show the same view
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outPath = Path.GetFullPath(run.PathArg(0));
        var twice = run.Option("--displays") switch
        {
            null or "2" => true,
            "1" => false,
            var other => throw run.Usage($"--displays {other}: 1 or 2"),
        };
        var part = run.Option("--part");
        if (part is not (null or "rename" or "files" or "parity" or "drags" or "clicks" or "views" or "fences" or "tabs" or "grid"))
        {
            throw run.Usage($"--part {part}: rename, files, parity, drags, clicks, views, fences, tabs or grid");
        }

        var report = new CheckReport(Scope, outPath);
        Log.AddSink(static record => Console.WriteLine(LogFormat.Record(record)));
        var folder = Path.Combine(Path.GetDirectoryName(outPath)!, $"desk-files-{Environment.ProcessId}");
        Desk? desk = null;
        try
        {
            desk = await Desk.OpenAsync(folder, twice, report).ConfigureAwait(true);
            if (part is null or "rename")
            {
                await RenamesAsync(desk).ConfigureAwait(true);
            }

            desk.Dispose();
            desk = null;
            if (part is null or "files")
            {
                desk = await Desk.OpenAsync(folder, twice, report).ConfigureAwait(true);
                await FilesAsync(desk).ConfigureAwait(true);
                desk.Dispose();
                desk = null;
            }

            if (part is null or "parity")
            {
                desk = await Desk.OpenAsync(folder, twice, report).ConfigureAwait(true);
                await ParityAsync(desk).ConfigureAwait(true);
                desk.Dispose();
                desk = null;
            }

            if (part is null or "drags")
            {
                desk = await Desk.OpenAsync(folder, twice, report).ConfigureAwait(true);
                await DragsAsync(desk).ConfigureAwait(true);
                desk.Dispose();
                desk = null;
            }

            if (part is null or "clicks")
            {
                // On the view's own screen, then on a coarser one, where what is made is shown scaled.
                foreach (var unscaled in new[] { true, false })
                {
                    desk = await Desk.OpenAsync(folder, twice, report, unscaled).ConfigureAwait(true);
                    await ClicksAsync(desk).ConfigureAwait(true);
                    desk.Dispose();
                    desk = null;
                }
            }

            // The tabs on the view's own screen and where it is shown scaled.
            foreach (var (name, steps, unscaled) in new[] { ("views", (Func<Desk, string, Task>)ViewsPartAsync, false), ("fences", EveryViewPartAsync, false), ("tabs", TabsPartAsync, true), ("tabs", TabsPartAsync, false) })
            {
                if (part is not null && part != name)
                {
                    continue;
                }

                var light = run.Option("--theme") is "light";
                desk?.Dispose();
                desk = null;
                desk = await Desk.OpenAsync(Path.Combine(folder, name + (unscaled ? "-100" : string.Empty)), twice: true, report, unscaled, prepare: (state, at) =>
                {
                    state.Design.Theme = light ? AppTheme.Light : AppTheme.Dark;
                    Before(state, at);
                }).ConfigureAwait(true);
                var pictures = Path.Combine(Path.GetDirectoryName(outPath)!, unscaled ? "at-100" : string.Empty);
                Directory.CreateDirectory(pictures);
                await steps(desk, pictures).ConfigureAwait(true);
            }

            if (part is null or "grid")
            {
                // On the view's own screen at 100 %, then at this PC's scaling, where the view is shown scaled.
                var theme = run.Option("--theme") is "light" ? AppTheme.Light : AppTheme.Dark;
                foreach (var unscaled in new[] { true, false })
                {
                    desk?.Dispose();
                    desk = null;
                    desk = await Desk.OpenAsync(Path.Combine(folder, "grid" + (unscaled ? "-100" : string.Empty)), twice: false, report, unscaled, (state, _) => state.Design.Theme = theme).ConfigureAwait(true);
                    await GridPartAsync(desk, Path.GetDirectoryName(outPath)!, $"{(theme == AppTheme.Light ? "light" : "dark")}{(unscaled ? "-100" : string.Empty)}").ConfigureAwait(true);
                }
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            desk?.Dispose();
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>The stand-in desktop of one run: its folder, the host over it, and the steps a user takes on it.</summary>
    internal sealed class Desk : IDisposable
    {
        private readonly StandInDesktop _stand;
        private readonly CheckNotifyWindow _window;
        private readonly string _root;

        private Desk(StandInDesktop stand, CheckNotifyWindow window, string root, string folder, CheckReport report)
            => (_stand, _window, _root, Folder, Report) = (stand, window, root, folder, report);

        public string Folder { get; }

        public CheckReport Report { get; }

        /// <summary>The fence's widget id: it holds "Zebra".</summary>
        public string Fence { get; private init; } = string.Empty;

        /// <summary>The own icon's widget id.</summary>
        public string Own { get; private init; } = string.Empty;

        public AppHost Host => _stand.Host;

        public IReadOnlyList<DesktopWindow> Surfaces => _stand.Surfaces;

        /// <summary>The view every surface shows.</summary>
        public ViewState View => Host.State.Views[0];

        /// <param name="unscaled">The view is made on the displays' own screen, both at 100 %; otherwise on a finer one, shown scaled.</param>
        public static async Task<Desk> OpenAsync(string root, bool twice, CheckReport report, bool unscaled = false, Action<AppState, string>? prepare = null)
        {
            var folder = Path.Combine(root, "Desktop");
            Directory.CreateDirectory(folder);
            foreach (var name in new[] { "Folder A", "Folder.with.dots", "Folder B", "Zebra" })
            {
                Directory.CreateDirectory(Path.Combine(folder, name));
            }

            foreach (var name in new[] { "Notes.txt", "archive.tar.gz", "Letter.txt", "README" })
            {
                await File.WriteAllTextAsync(Path.Combine(folder, name), name).ConfigureAwait(true);
            }

            await File.WriteAllTextAsync(Path.Combine(folder, "Site.url"), "[InternetShortcut]\r\nURL=https://example.com/\r\n").ConfigureAwait(true);
            DesktopFolders.StandIn = folder;
            FileClipboard.StandIn = true;

            var state = AppState.CreateDefault();
            if (unscaled)
            {
                state.Views[0] = ViewState.Create("Home", new GridSpace(192, 108));
                state.ActiveViewId = state.Views[0].Id;
            }

            var view = state.Views[0];
            view.RemoveAll(_ => true);
            var fence = WidgetInstance.Create(new WidgetId("fence"), new FracRect(0.55, 0.32, 0.30, 0.40));
            var own = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.90, 0.05, 0.07, 0.11));
            ((Widget.DesktopItem.DesktopItemConfig)own.Config).Target = "https://example.com/";
            foreach (var widget in new[] { fence, own })
            {
                widget.Rect = GridBoxes.OnLines(widget.Rect, ScratchViews.Layout(view).Grid);
                ScratchViews.Place(view, widget);
            }

            state.ShowViewOn(Scope + "-1", view.Id);
            state.ShowViewOn(Scope + "-2", view.Id);
            prepare?.Invoke(state, folder);
            var stand = StandInDesktop.Create(Scope + Environment.ProcessId, state);
            stand.UseCheckButton(static () => false);
            for (var i = 0; i < (twice ? 2 : 1); i++)
            {
                var display = StandInDesktop.Display($"{Scope}-{i + 1}", StandInDesktop.OffScreen(1920, 1080, left: 2000 * i));
                (unscaled ? stand.AddAtHundred(display) : stand.Add(display)).CheckActivates = true;
            }

            stand.Show();
            var window = new CheckNotifyWindow();
            var desk = new Desk(stand, window, root, folder, report) { Fence = fence.Id, Own = own.Id };
            await stand.ReadyAsync("the surfaces", looks: false).ConfigureAwait(true);
            stand.Host.FollowDesktopForCheck(window.Handle);
            await desk.UntilAsync(() => desk.WidgetOf("Folder A") is not null).ConfigureAwait(true);
            await stand.ReadyAsync("the stand-in desktop's icons", looks: false).ConfigureAwait(true);
            report.Expect(Directory.GetFileSystemEntries(folder).All(p => desk.WidgetOf(Path.GetFileName(p)) is not null), "every item of the folder stands on the desktop");
            report.Expect(desk.Host.PlaceInFence(desk.Fence, [desk.Key("Zebra")]) && desk.Held().Contains("Zebra"), $"an icon put into the fence is held by it ([{string.Join(", ", desk.Held())}])");
            return desk;
        }

        /// <summary>Every icon drawn, and its picture for a drag kept: none is at work when the desktop goes.</summary>
        public Task ReadyAsync() => _stand.ReadyAsync("the icons", looks: true);

        public string Key(string name) => Path.Combine(Folder, name);

        /// <summary>The icon that stands for <paramref name="name"/> on the view.</summary>
        public ViewWidget? WidgetOf(string name)
            => View.Widgets.FirstOrDefault(w => w.Config is IDesktopItemConfig icon && DesktopItemKeys.Comparer.Equals(icon.Item, Key(name)));

        /// <summary>Where it stands on display <paramref name="on"/>.</summary>
        public FracRect? RectOf(string name, int on = 0) => WidgetOf(name) is { } widget ? Surfaces[on].Layout.Find(widget.Id)?.Rect : null;

        public WidgetCard Card(string name, int on = 0)
            => Surfaces[on].CardFor((WidgetOf(name) ?? throw new InvalidOperationException($"no icon for {name}")).Id) ?? throw new InvalidOperationException($"no card for {name}");

        /// <summary>Until <paramref name="done"/>, looked at after each turn of the queue; false when it never is.</summary>
        public async Task<bool> UntilAsync(Func<bool> done)
        {
            var end = DateTime.UtcNow + Patience;
            while (!done())
            {
                if (DateTime.UtcNow > end)
                {
                    return false;
                }

                await Task.Delay(15).ConfigureAwait(true);
            }

            return true;
        }

        /// <summary>What is queued (focus changes, layout, posted keys) has run.</summary>
        public static async Task TurnsAsync()
        {
            for (var i = 0; i < 4; i++)
            {
                await Task.Delay(20).ConfigureAwait(true);
            }
        }

        /// <summary>The fence's items by their file names, in its order.</summary>
        public IReadOnlyList<string> Held() => [.. ((IHoldsDesktopItems)View.Widgets.First(w => w.Id == Fence).Config).Items.Select(k => Path.GetFileName(k)!)];

        /// <summary>The selection's items by their file names, in the desktop's order.</summary>
        public string Selected() => string.Join(",", View.Widgets.Select(w => w.Config).OfType<IDesktopItemConfig>().Where(c => Host.IsSelected(DesktopItemKeys.Of(c))).Select(c => Path.GetFileName(c.Item)).Order(StringComparer.Ordinal));

        /// <summary>A left click on the icon of <paramref name="name"/> on display <paramref name="on"/>: what its press and release hand on.</summary>
        public void Click(string name, int on = 0, bool ctrl = false, bool shift = false)
        {
            ClickCard(Card(name, on), on, ctrl, shift);
        }

        /// <summary>The same on any icon's card; returns whether it was a second click on the one selected.</summary>
        public bool ClickCard(WidgetCard card, int on = 0, bool ctrl = false, bool shift = false)
        {
            var key = DesktopItemKeys.Of((IDesktopItemConfig)card.Model.Config);
            var items = Surfaces[on].DeskItems;
            items.Press(key, ctrl, shift, card.Model.Id);
            Surfaces[on].KeyboardPress(card);
            return items.Release(key);
        }

        /// <summary>A right-click on the icon of <paramref name="name"/>, its menu opening.</summary>
        public void Context(string name, int on = 0)
        {
            var bounds = Surfaces[on].Monitor.Bounds;
            Surfaces[on].DeskItems.Context(Key(name), bounds.Left + 300, bounds.Top + 300, Surfaces[on].Hwnd, classic: false);
        }

        /// <summary>A right-click on empty desktop, its menu opening.</summary>
        public void Background(int on = 0)
        {
            ClickEmpty(on);
            var metrics = Surfaces[on].Metrics;
            Host.DesktopBackgroundMenu(Surfaces[on], new Point(metrics.Width * 0.3, metrics.Height * 0.8), classic: false);
        }

        /// <summary>The desktop items that stand free on the view, no fence holding them, by their file names.</summary>
        public IReadOnlyList<string> Free()
        {
            var held = Held();
            return [.. View.Widgets.Select(w => w.Config).OfType<IDesktopItemConfig>().Where(c => c.Item.Length > 0).Select(c => Path.GetFileName(c.Item)).Where(n => !held.Contains(n))];
        }

        /// <summary>A line of the menu open on display <paramref name="on"/> chosen, its submenu's line when it has one.</summary>
        public async Task<bool> ChooseAsync(int on, params string[] path)
        {
            var root = Surfaces[on].DebugRoot.XamlRoot;
            IEnumerable<Control> Open() => VisualTreeHelper.GetOpenPopupsForXamlRoot(root).SelectMany(p => Lines(p.Child));
            foreach (var label in path)
            {
                Control? line = null;
                if (!await UntilAsync(() => (line = Open().FirstOrDefault(l => string.Equals(Words(l), label, StringComparison.Ordinal))) is not null).ConfigureAwait(true))
                {
                    Report.Say($"no line \"{label}\" in the menu: {string.Join(" | ", Open().Select(Words))}");
                    return false;
                }

                await TurnsAsync().ConfigureAwait(true);
                switch (line)
                {
                    case AppBarButton { Flyout: { } sub } button:
                        sub.ShowAt(button);
                        break;
                    case MenuFlyoutSubItem:
                        ((IExpandCollapseProvider)Pattern(line, PatternInterface.ExpandCollapse)).Expand();
                        break;
                    default:
                        ((IInvokeProvider)Pattern(line!, PatternInterface.Invoke)).Invoke();
                        break;
                }
            }

            return true;
        }

        /// <summary>The lines of the menu open on display <paramref name="on"/>, once it is there; it is closed again.</summary>
        public async Task<IReadOnlyList<string>> MenuAsync(int on = 0)
        {
            var root = Surfaces[on].DebugRoot.XamlRoot;
            IReadOnlyList<string> lines = [];
            await UntilAsync(() => (lines = [.. VisualTreeHelper.GetOpenPopupsForXamlRoot(root).SelectMany(p => Lines(p.Child)).Select(Words)]).Count > 0).ConfigureAwait(true);
            await TurnsAsync().ConfigureAwait(true);
            foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(root))
            {
                popup.IsOpen = false;
            }

            await TurnsAsync().ConfigureAwait(true);
            return lines;
        }

        private static object Pattern(Control line, PatternInterface pattern)
            => FrameworkElementAutomationPeer.CreatePeerForElement(line).GetPattern(pattern);

        private static string Words(Control line) => line switch
        {
            AppBarButton button => button.Label,
            MenuFlyoutSubItem sub => sub.Text,
            MenuFlyoutItem item => item.Text,
            _ => string.Empty,
        };

        private static IEnumerable<Control> Lines(DependencyObject? at)
        {
            if (at is AppBarButton or MenuFlyoutSubItem or MenuFlyoutItem)
            {
                return [(Control)at];
            }

            return at is null ? [] : Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(at)).SelectMany(i => Lines(VisualTreeHelper.GetChild(at, i)));
        }

        /// <summary>A click on empty desktop.</summary>
        public void ClickEmpty(int on = 0) => Host.DesktopEmptyPressed(Surfaces[on], new Point(Surfaces[on].Metrics.Width * 0.8, Surfaces[on].Metrics.Height * 0.8), ctrl: false, shift: false);

        /// <summary>A key as Windows posts it, to this thread's window with the focus.</summary>
        public static async Task PressAsync(VirtualKey key, bool ctrl = false, bool shift = false)
        {
            var window = Win32.GetFocus();
            if (window == 0)
            {
                throw new InvalidOperationException("no window of the check has the focus");
            }

            Hold(ctrl, shift);
            Win32.PostMessage(window, 0x0100, (nint)key, 1);
            Win32.PostMessage(window, 0x0101, (nint)key, unchecked((nint)0xC0000001));
            await TurnsAsync().ConfigureAwait(true);
            Hold(false, false);
        }

        /// <summary>This thread's own idea of Alt (no real key).</summary>
        public static unsafe void HoldAlt(bool held)
        {
            var keys = stackalloc byte[256];
            new Span<byte>(keys, 256).Clear();
            keys[0x12] = keys[0xA4] = held ? (byte)0x80 : (byte)0;
            Win32.SetKeyboardState(keys);
        }

        /// <summary>This thread's own idea of Ctrl and Shift (no real key).</summary>
        private static unsafe void Hold(bool ctrl, bool shift)
        {
            var keys = stackalloc byte[256];
            new Span<byte>(keys, 256).Clear();
            keys[0x11] = keys[0xA2] = ctrl ? (byte)0x80 : (byte)0;
            keys[0x10] = keys[0xA0] = shift ? (byte)0x80 : (byte)0;
            Win32.SetKeyboardState(keys);
        }

        /// <summary>The rename boxes open now, by display.</summary>
        public List<(int On, TextBox Box)> Boxes()
        {
            var found = new List<(int, TextBox)>();
            for (var i = 0; i < Surfaces.Count; i++)
            {
                Collect(Surfaces[i].DebugRoot, box => found.Add((i, box)));
            }

            return found;

            static void Collect(DependencyObject at, Action<TextBox> add)
            {
                for (var i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
                {
                    var child = VisualTreeHelper.GetChild(at, i);
                    if (child is TextBox box)
                    {
                        add(box);
                    }
                    else
                    {
                        Collect(child, add);
                    }
                }
            }
        }

        /// <summary>The one rename box, open with the focus on display <paramref name="on"/>; null (said) when it is not so.</summary>
        public async Task<TextBox?> BoxAsync(string step, int on = 0)
        {
            await UntilAsync(() => Boxes().Count > 0).ConfigureAwait(true);
            await TurnsAsync().ConfigureAwait(true);
            var boxes = Boxes();
            var ok = boxes.Count == 1 && boxes[0].On == on && boxes[0].Box.FocusState != FocusState.Unfocused;
            Report.Expect(ok, $"{step}: one box with the caret on display {on + 1} (open: [{string.Join(", ", boxes.Select(b => $"{b.On + 1}{(b.Box.FocusState != FocusState.Unfocused ? " focused" : string.Empty)}"))}])");
            return ok ? boxes[0].Box : null;
        }

        /// <summary>What the check's deletes left in the Recycle Bin, put back into its own folder, which goes with it: the user's bin is as it was.</summary>
        private void EmptyOwnFromBin()
        {
            var own = (RecycleBinItems.List() ?? []).Where(i => i.OriginalPath.StartsWith(Folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var item in own)
            {
                if (File.Exists(item.OriginalPath) || Directory.Exists(item.OriginalPath))
                {
                    // Its place is taken by a later one: that one makes room, both are the check's.
                    var aside = Path.Combine(_root, Guid.NewGuid().ToString("N"));
                    Directory.Move(item.OriginalPath, aside);
                }

                if (RecycleBinItems.Restore(item.Id, 0) != RecycleBinRestore.Done)
                {
                    Log.Warn(Scope, $"an item of the check stays in the Recycle Bin: {Path.GetFileName(item.OriginalPath)}");
                }
            }
        }

        public void Dispose()
        {
            Host.LeaveDesktopForCheck();
            _window.Dispose();
            _stand.Dispose();
            DesktopFolders.StandIn = null;
            FileClipboard.StandIn = false;
            try
            {
                EmptyOwnFromBin();
                Directory.Delete(_root, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warn(Scope, $"the check's folder stays ({ex.Message}): {_root}");
            }
        }
    }
}
#endif
