#if DEBUG
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Interop;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Windows.System;
using DeskKeys = Themia.App.Shell.Gallery.DeskFilesCheck.Desk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24590] [S-24592] [S-24593] Debug only: text selected in notes on a real surface, the keys through its window. In every style and both themes
/// the selection is seen, also under its bar and its menu, and gone once the keys are elsewhere; in the middle and in every corner of a display
/// the bar and the menu stand clear of what is selected, inside the display, at the PC's scale and at 100 %. What is selected is read from the
/// picture: what looks different from the same text with nothing selected.
/// </summary>
internal static class TextSelectionCheck
{
    private const string Scope = "text-selection";

    /// <summary>How much a channel must differ for a pixel to be seen as marked.</summary>
    private const int Seen = 24;

    private static readonly (string Name, double X, double Y)[] Places = [("middle", 0.36, 0.36), ("top left", 0.005, 0.005), ("top right", 0.79, 0.005), ("bottom left", 0.005, 0.70), ("bottom right", 0.79, 0.70)];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<outDir> [--on-display]",
        """
        text selected in notes on a real surface, in every style and both themes: seen, also while its bar or its menu is open, by the
        keys too, and gone with them [S-24590]; the bar and the menu clear of it and inside the display, in the middle and in each corner,
        at the PC's scale and at 100 % [S-24592] [S-24593]. Pictures to <outDir>, PASS or FAIL
        --on-display: the notes stand on the first display, not off every one: Windows moves a menu onto a display, so only then is the
        menu's place judged. For a desktop of its own alone (scripts/own-desktop.py), where nobody sees them
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outDir = run.PathArg(0);
        Win32.Rect? display = run.Has("--on-display") ? Monitors.All()[0].Bounds : null;
        System.IO.Directory.CreateDirectory(outDir);
        var report = new CheckReport(Scope, System.IO.Path.Combine(outDir, "text-selection.txt"));
        try
        {
            foreach (var theme in new[] { AppTheme.Dark, AppTheme.Light })
            {
                foreach (var preset in DesignPresets.All)
                {
                    var name = $"{preset.Id} {theme}";
                    using var desk = await Desk.StartAsync(preset.Id, theme, hundred: false, Places[..1], null).ConfigureAwait(true);
                    await SeenAsync(report, desk, name, System.IO.Path.Combine(outDir, name.Replace(' ', '-'))).ConfigureAwait(true);
                }
            }

            foreach (var hundred in new[] { false, true })
            {
                using var desk = await Desk.StartAsync(DesignPresetId.Default, AppTheme.Dark, hundred, Places, display).ConfigureAwait(true);
                for (var i = 0; i < Places.Length; i++)
                {
                    await PlacedAsync(report, desk, i, $"{(hundred ? "100 %" : "the PC's scale")}, {Places[i].Name}", menuToo: display is not null).ConfigureAwait(true);
                }

                await FollowsAsync(report, desk).ConfigureAwait(true);
            }

            await OtherBoxAsync(report).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>The selection under every way to it, in one look.</summary>
    private static async Task SeenAsync(CheckReport report, Desk desk, string look, string pictures)
    {
        var card = desk.Cards[0];
        var box = desk.Box(0);
        await desk.TakeKeysAsync(box).ConfigureAwait(true);
        var none = await Shot.OfAsync(card).ConfigureAwait(true);

        await desk.PreviewAsync(0, "selection").ConfigureAwait(true);
        report.Expect(box.FocusState != FocusState.Unfocused && desk.Popups().Count == 1, $"{look}: the bar is open and the text keeps the keys");
        var bar = await Shot.OfAsync(card).ConfigureAwait(true);
        var least = bar.Marked(none);
        report.Expect(least > 800, $"{look}: the selection is seen under its bar ({least} pixels marked)");
        await RenderPng.SaveAsync(card, pictures + ".png").ConfigureAwait(true);
        if (desk.Popups() is [{ Child: { } drawn }])
        {
            await RenderPng.SaveAsync(drawn, pictures + "-bar.png").ConfigureAwait(true);
        }

        await desk.PreviewAsync(0, "context").ConfigureAwait(true);
        var menu = (await Shot.OfAsync(card).ConfigureAwait(true)).Marked(none);
        report.Expect(menu >= least * 0.9, $"{look}: and under its menu ({menu})");
        await desk.CloseAsync(box).ConfigureAwait(true);

        await desk.TakeKeysAsync(box).ConfigureAwait(true);
        for (var i = 0; i < 6; i++)
        {
            await DeskKeys.PressAsync(VirtualKey.Right, shift: true).ConfigureAwait(true);
        }

        var some = (await Shot.OfAsync(card).ConfigureAwait(true)).Marked(none);
        report.Expect(some > 200, $"{look}: selected with Shift and Right ({some})");
        await DeskKeys.PressAsync(VirtualKey.A, ctrl: true).ConfigureAwait(true);
        var all = (await Shot.OfAsync(card).ConfigureAwait(true)).Marked(none);
        report.Expect(all > some, $"{look}: with Ctrl+A ({all})");

        desk.Surface.DebugRoot.Focus(FocusState.Programmatic);
        await DeskKeys.TurnsAsync().ConfigureAwait(true);
        var left = (await Shot.OfAsync(card).ConfigureAwait(true)).Marked(none);
        report.Expect(left <= some / 4, $"{look}: nothing stays marked once the keys are elsewhere ({left})");
    }

    /// <summary>The bar and the menu in one place of a display.</summary>
    private static async Task PlacedAsync(CheckReport report, Desk desk, int at, string where, bool menuToo)
    {
        var card = desk.Cards[at];
        var box = desk.Box(at);
        await desk.TakeKeysAsync(box).ConfigureAwait(true);
        var none = await Shot.OfAsync(card).ConfigureAwait(true);
        foreach (var state in menuToo ? new[] { "selection", "context" } : ["selection"])
        {
            await desk.TakeKeysAsync(box).ConfigureAwait(true);
            await desk.PreviewAsync(at, state).ConfigureAwait(true);
            var marked = desk.InRoot(card, (await Shot.OfAsync(card).ConfigureAwait(true)).Box(none));
            var open = desk.Popups().ConvertAll(desk.BoundsOf);
            report.Expect(
                open.Count > 0 && marked.Width > 0 && open.TrueForAll(p => !Meets(p, marked) && desk.Holds(p)),
                $"{where}: the {(state == "selection" ? "bar" : "menu")} stands clear of the selection, on the display ({Said(marked)}; {string.Join(", ", open.Select(Said))})");
            await desk.CloseAsync(box).ConfigureAwait(true);
        }
    }

    /// <summary>[S-24592] The bar follows a selection that changes and goes with it.</summary>
    private static async Task FollowsAsync(CheckReport report, Desk desk)
    {
        var card = desk.Cards[0];
        var box = desk.Box(0);
        await desk.TakeKeysAsync(box).ConfigureAwait(true);
        var none = await Shot.OfAsync(card).ConfigureAwait(true);
        await desk.PreviewAsync(0, "selection").ConfigureAwait(true);
        var was = desk.Popups().ConvertAll(desk.BoundsOf);
        await DeskKeys.PressAsync(VirtualKey.Up, shift: true).ConfigureAwait(true);
        await DeskKeys.PressAsync(VirtualKey.Up, shift: true).ConfigureAwait(true);
        var now = desk.Popups().ConvertAll(desk.BoundsOf);
        var marked = desk.InRoot(card, (await Shot.OfAsync(card).ConfigureAwait(true)).Box(none));
        report.Expect(was.Count == 1 && now.Count == 1 && was[0] != now[0] && !Meets(now[0], marked), $"Shift and Up: the bar goes along, clear of the selection ({Said(marked)}; {string.Join(", ", now.Select(Said))})");
        await DeskKeys.PressAsync(VirtualKey.Escape).ConfigureAwait(true);
        report.Expect(desk.Popups().Count == 0 && box.Document.Selection.Length != 0, "Escape closes the bar and leaves the selection");
        await desk.PreviewAsync(0, "selection").ConfigureAwait(true);
        await DeskKeys.PressAsync(VirtualKey.Left).ConfigureAwait(true);
        report.Expect(desk.Popups().Count == 0, "the bar goes with the selection");
        await desk.PreviewAsync(0, "selection").ConfigureAwait(true);
        desk.Surface.DebugRoot.Focus(FocusState.Programmatic);
        await DeskKeys.TurnsAsync().ConfigureAwait(true);
        report.Expect(desk.Popups().Count == 0, "and with the keys");
    }

    /// <summary>The box every other widget types into (a title, a task, a text, a search): Windows' own, its selection seen by itself.</summary>
    private static async Task OtherBoxAsync(CheckReport report)
    {
        using var desk = await Desk.StartAsync(DesignPresetId.Default, AppTheme.Dark, hundred: false, Places[..1], null).ConfigureAwait(true);
        var words = new TextBlock { FontSize = FamilyType.Body.FontSize, LineHeight = FamilyType.Body.LineHeight, Text = "Milk, bread and coffee" };
        var ended = 0;
        var box = InlineBox.Naming(words, words.Text, 100, _ => ended++, null);
        box.Width = 240;
        var root = (Panel)desk.Surface.DebugRoot;
        root.Children.Add(box);
        await desk.TakeKeysAsync(box).ConfigureAwait(true);
        box.Select(0, 0);
        await DeskKeys.TurnsAsync().ConfigureAwait(true);
        var none = await Shot.OfAsync(box).ConfigureAwait(true);
        await DeskKeys.PressAsync(VirtualKey.A, ctrl: true).ConfigureAwait(true);
        var all = (await Shot.OfAsync(box).ConfigureAwait(true)).Marked(none);
        report.Expect(all > 800, $"a widget's one-line box: Ctrl+A is seen ({all})");
        root.Children.Remove(box);
    }

    private static bool Meets(Rect a, Rect b) => a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;

    private static string Said(Rect r) => $"{r.X:0},{r.Y:0} {r.Width:0}x{r.Height:0}";

    /// <summary>A picture of an element and what of it a selection marked.</summary>
    private sealed class Shot(int width, byte[] pixels, double scale)
    {
        public static async Task<Shot> OfAsync(FrameworkElement of)
        {
            // The caret blinks and the marking comes with the next frame.
            await Task.Delay(120).ConfigureAwait(true);
            var bitmap = new RenderTargetBitmap();
            await bitmap.RenderAsync(of);
            return new Shot(bitmap.PixelWidth, (await bitmap.GetPixelsAsync()).ToArray(), bitmap.PixelWidth / of.ActualWidth);
        }

        private bool Differs(Shot from, int at)
        {
            for (var c = 0; c < 4; c++)
            {
                if (Math.Abs(pixels[(at * 4) + c] - from.Pixels[(at * 4) + c]) > Seen)
                {
                    return true;
                }
            }

            return false;
        }

        private byte[] Pixels => pixels;

        public int Marked(Shot from)
        {
            var count = 0;
            for (var i = 0; i < Math.Min(pixels.Length, from.Pixels.Length) / 4; i++)
            {
                count += Differs(from, i) ? 1 : 0;
            }

            return count;
        }

        /// <summary>The box round what is marked, in the element's DIPs: rows with more than a caret's width of it.</summary>
        public Rect Box(Shot from)
        {
            const int Caret = 6;
            var (left, top, right, bottom) = (int.MaxValue, int.MaxValue, -1, -1);
            for (var y = 0; y < pixels.Length / 4 / width; y++)
            {
                var row = Enumerable.Range(0, width).Where(x => Differs(from, (y * width) + x)).ToList();
                if (row.Count > Caret)
                {
                    (left, top, right, bottom) = (Math.Min(left, row[0]), Math.Min(top, y), Math.Max(right, row[^1] + 1), y + 1);
                }
            }

            return right < 0 ? default : new Rect(left / scale, top / scale, (right - left) / scale, (bottom - top) / scale);
        }
    }

    /// <summary>A display with a note in each place.</summary>
    private sealed class Desk(StandInDesktop stand, DesktopWindow surface, List<WidgetCard> cards) : IDisposable
    {
        private bool _held;

        public DesktopWindow Surface => surface;

        public List<WidgetCard> Cards => cards;

        public static async Task<Desk> StartAsync(DesignPresetId preset, AppTheme theme, bool hundred, (string Name, double X, double Y)[] places, Win32.Rect? on)
        {
            var state = AppState.CreateDefault();
            DesignPresets.Apply(state.Design, preset);
            state.Design.Theme = theme;
            DesignApplier.Apply(state.Design);
            var view = state.Views[0];
            view.RemoveAll(_ => true);
            var notes = places.Select(p => WidgetInstance.Create(new WidgetId("notes"), GridBoxes.OnLines(new FracRect(p.X, p.Y, 0.2, 0.24), ScratchViews.Layout(view).Grid))).ToList();
            notes.ForEach(n => ScratchViews.Place(view, n));

            const string Display = "text-selection";
            state.ShowViewOn(Display, view.Id);
            var stand = StandInDesktop.Create(Scope, state);
            try
            {
                var monitor = StandInDesktop.Display(Display, on ?? StandInDesktop.OffScreen(hundred ? 1600 : 2400, hundred ? 1000 : 1500));
                var surface = hundred ? stand.AddAtHundred(monitor) : stand.Add(monitor);
                surface.CheckActivates = true;
                stand.Show();
                await stand.ReadyAsync("the surface", looks: false).ConfigureAwait(true);
                var desk = new Desk(stand, surface, notes.ConvertAll(n => surface.CardFor(n.Id) ?? throw new InvalidOperationException("a note has no card")));
                stand.UseCheckButton(() => desk._held);
                for (var i = 0; i < desk.Cards.Count; i++)
                {
                    await desk.PreviewAsync(i, "writing").ConfigureAwait(true);
                }

                return desk;
            }
            catch
            {
                stand.Dispose();
                throw;
            }
        }

        public RichEditBox Box(int at) => Find<RichEditBox>(cards[at]) ?? throw new InvalidOperationException("the note has no text");

        public Task PreviewAsync(int at, string state) => ((IWidgetPreviewState)cards[at].View!).ShowPreviewStateAsync(state);

        /// <summary>The keys in <paramref name="box"/>, nothing selected, no menu open.</summary>
        public async Task TakeKeysAsync(Control box)
        {
            await CloseAsync(box).ConfigureAwait(true);

            // As a press does: the keys go in while the button is down, the window comes to the front as it is let go.
            _held = true;
            box.Focus(FocusState.Pointer);
            _held = false;
            surface.CheckLetGo();
            (box as RichEditBox)?.Document.Selection.SetRange(0, 0);
            await DeskKeys.TurnsAsync().ConfigureAwait(true);
        }

        public async Task CloseAsync(Control box)
        {
            box.ContextFlyout?.Hide();
            surface.DebugRoot.Focus(FocusState.Programmatic);
            await DeskKeys.TurnsAsync().ConfigureAwait(true);
            _ = await RenderSettle.PopupsClosedAsync(surface.DebugRoot.XamlRoot, "the note").ConfigureAwait(true);
        }

        public List<Popup> Popups()
            => [.. VisualTreeHelper.GetOpenPopupsForXamlRoot(surface.DebugRoot.XamlRoot).Where(static p => p.Child is FrameworkElement { ActualWidth: >= 1, ActualHeight: >= 1 } child && child is not ToolTip)];

        /// <summary>Where a popup stands, in the window's own coordinates.</summary>
        public Rect BoundsOf(Popup popup)
        {
            var child = (FrameworkElement)popup.Child;
            return child.TransformToVisual(null).TransformBounds(new Rect(0, 0, child.ActualWidth, child.ActualHeight));
        }

        public Rect InRoot(FrameworkElement of, Rect box) => box.Width > 0 ? of.TransformToVisual(null).TransformBounds(box) : default;

        public bool Holds(Rect box)
        {
            var size = surface.DebugRoot.XamlRoot.Size;
            return box.Left >= 0 && box.Top >= 0 && box.Right <= size.Width && box.Bottom <= size.Height;
        }

        public void Dispose() => stand.Dispose();

        private static T? Find<T>(DependencyObject at)
            where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
            {
                var child = VisualTreeHelper.GetChild(at, i);
                if ((child as T ?? Find<T>(child)) is { } found)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
#endif
