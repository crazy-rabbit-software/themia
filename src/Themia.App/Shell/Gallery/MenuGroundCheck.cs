#if DEBUG
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24260] Debug only: <c>Themia.exe --check menu-ground &lt;outDir&gt; [--theme light|dark]</c>. The three ways Themia builds a menu (with a
/// bar of icons, a plain list with a submenu, the view bar's), each opened three times off-screen: as it says it is open, before a frame
/// of it is shown, its ground is opaque already, and so is the first picture taken of it. [S-24598] In windows of its own, as on the desktop,
/// the first picture is the last: its bar, the line under it and every entry come at once.
/// </summary>
internal static class MenuGroundCheck
{
    private const string Scope = "menu-ground";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<outDir> [--theme light|dark]",
        """
        every way a menu is built (with an icon bar, a list with a submenu, the view bar's), opened three times: its ground is there
        and opaque as it opens and in its first picture (written to <outDir>) [S-24260], and nothing of it comes later than that
        picture [S-24598], PASS or FAIL
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outDir = run.PathArg(0);
        System.IO.Directory.CreateDirectory(outDir);
        using var harness = RenderHarness.Open(run);
        harness.PutAppThemeInForce();
        var tag = DesignApplier.Theme == ElementTheme.Light ? "light" : "dark";
        var report = new CheckReport(Scope, System.IO.Path.Combine(outDir, $"menu-ground-{tag}.txt"));
        try
        {
            var root = new Grid { Background = DesignApplier.Brush("SolidBackgroundFillColorBaseBrush", Colors.Black) };
            var window = harness.MakeWindow("Themia menu ground check", root);
            UiLanguage.Apply(root);
            window.Show(600, 600);
            await RenderHarness.SettleAsync(root, "the check's window").ConfigureAwait(true);

            var noop = static () => { };
            ItemMenuEntry[] list =
            [
                new(Glyphs.Open, "Open", noop),
                new(Glyphs.View, "View", null, Children: [new(Glyphs.Folder, "Large icons", noop), new(Glyphs.Folder, "Small icons", noop)]),
                new(Glyphs.Properties, "Properties", noop),
            ];
            ViewBarItem[] views = ViewBarRender.ManyItems(3);
            (string Name, Func<FlyoutBase> Build)[] menus =
            [
                ("bar", () => ItemMenu.Build([new(Glyphs.Copy, "Copy", noop, Quick: QuickCommand.Copy), new(Glyphs.Delete, "Delete", noop, Quick: QuickCommand.Delete), ItemMenuEntry.Separator, .. list])!),
                ("list", () => ItemMenu.Build(list)!),
                ("views", () => ViewBar.ViewMenu(views, ViewBarLabels.IconAndText, static _ => { }, 400)),
            ];
            foreach (var (name, build) in menus)
            {
                for (var time = 1; time <= 3; time++)
                {
                    // [S-24598] Apart from the one move of a plain menu as a whole, all of it is in its first picture; a menu with a bar has none.
                    var timed = build();
                    report.Expect(timed is not CommandBarFlyout || !timed.AreOpenCloseAnimationsEnabled, $"{name}: a bar and its list do not move apart as they open");
                    timed.AreOpenCloseAnimationsEnabled = false;
                    HideFocusRing(timed);
                    var seen = await MenuFrames.OpenAsync(root, timed, new FlyoutShowOptions { Position = new Point(16, 16), ShowMode = FlyoutShowMode.Standard, Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft }, System.IO.Path.Combine(outDir, $"late-{name}-{time}-{tag}")).ConfigureAwait(true);
                    report.Expect(seen.Lacked == 0 && seen.First.Equals(seen.Whole), $"{name}, opened ({time}): whole in its first picture ({seen.First:0} ms after it was asked for, {seen.Popups} popups; {string.Join("; ", seen.Steps)})");
                    timed.Hide();
                    _ = await RenderSettle.PopupsClosedAsync(root.XamlRoot, name).ConfigureAwait(true);

                    await OpenAsync(root, build(), $"{name}, opened {(time == 1 ? "first" : $"again ({time})")}", time == 1 ? System.IO.Path.Combine(outDir, $"{name}-{tag}") : null, report).ConfigureAwait(true);
                }
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// The ring round the first line is no part of the menu that came late: it says where the keys go, a frame after the menu took them, and only
    /// where the last input was a key (what that was here, with no input at all, changes from run to run).
    /// </summary>
    private static void HideFocusRing(FlyoutBase menu)
    {
        IEnumerable<Control> lines = menu switch
        {
            MenuFlyout list => list.Items,
            CommandBarFlyout bar => bar.PrimaryCommands.Concat(bar.SecondaryCommands).OfType<Control>(),
            _ => [],
        };
        foreach (var line in lines)
        {
            line.UseSystemFocusVisuals = false;
        }
    }

    private static async Task OpenAsync(Grid root, FlyoutBase menu, string what, string? picture, CheckReport report)
    {
        List<(Popup Popup, bool Opaque)>? opened = null;
        menu.ShouldConstrainToRootBounds = true;
        menu.Opened += (_, _) => opened = Grounds(root);
        menu.ShowAt(root, new FlyoutShowOptions { Position = new Point(16, 16), ShowMode = FlyoutShowMode.Standard });
        _ = await RenderSettle.UntilAsync(() => opened is not null, what).ConfigureAwait(true);
        report.Expect(opened is { Count: > 0 } && opened.TrueForAll(o => o.Opaque), $"{what}: its ground is drawn as it opens ({opened?.Count ?? 0} popups)");
        await PictureAsync(root, what, picture, report).ConfigureAwait(true);

        if (menu is MenuFlyout list && list.Items.OfType<MenuFlyoutSubItem>().FirstOrDefault() is { } sub
            && Microsoft.UI.Xaml.Automation.Peers.FrameworkElementAutomationPeer.CreatePeerForElement(sub) is Microsoft.UI.Xaml.Automation.Provider.IExpandCollapseProvider opener)
        {
            var before = Grounds(root).Count;
            opener.Expand();
            _ = await RenderSettle.UntilAsync(() => Grounds(root).Count > before, $"{what}, its submenu").ConfigureAwait(true);
            report.Expect(Grounds(root) is { } all && all.Count > before && all.TrueForAll(o => o.Opaque), $"{what}: its submenu's ground too");
            await PictureAsync(root, what + ", its submenu", picture is null ? null : picture + "-sub", report).ConfigureAwait(true);
        }

        menu.Hide();
        _ = await RenderSettle.PopupsClosedAsync(root.XamlRoot, what).ConfigureAwait(true);
    }

    /// <summary>Every popup open now that draws something, and whether an opaque ground stands behind all of it.</summary>
    private static List<(Popup Popup, bool Opaque)> Grounds(Grid root)
        => [.. VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot)
            .Where(static p => p.Child is FrameworkElement { ActualWidth: >= 1, ActualHeight: >= 1 })
            .Select(static p => (p, HasGround((FrameworkElement)p.Child)))];

    /// <summary>Whether an opaque brush lies under nearly the whole of <paramref name="content"/>.</summary>
    private static bool HasGround(FrameworkElement content)
    {
        var room = 0.9 * content.ActualWidth * content.ActualHeight;
        var waiting = new Queue<DependencyObject>([content]);
        while (waiting.TryDequeue(out var next))
        {
            var brush = next switch
            {
                Border border => border.Background,
                Panel panel => panel.Background,
                _ => null,
            };
            if (brush is SolidColorBrush { Color.A: byte.MaxValue, Opacity: 1 } && next is FrameworkElement e && e.ActualWidth * e.ActualHeight >= room)
            {
                return true;
            }

            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(next); i++)
            {
                waiting.Enqueue(VisualTreeHelper.GetChild(next, i));
            }
        }

        return false;
    }

    /// <summary>
    /// The first picture that shows anything of what is open (opening, a menu is uncovered from its edge, words and ground together, so
    /// there may be nothing of it yet): of what is uncovered, nothing but the round corners and the outline is see-through.
    /// </summary>
    private static async Task PictureAsync(Grid root, string what, string? path, CheckReport report)
    {
        var at = 0;
        foreach (var (popup, _) in Grounds(root))
        {
            (int Drawn, int Clear, int Rim) seen = default;
            for (var frame = 0; frame < 120 && seen.Drawn == 0; frame++)
            {
                var bitmap = new RenderTargetBitmap();
                await bitmap.RenderAsync(popup.Child);
                seen = Read((await bitmap.GetPixelsAsync()).ToArray(), bitmap.PixelWidth);
            }

            report.Expect(seen.Drawn > 0 && seen.Clear <= seen.Rim, $"{what}: in its first picture {seen.Clear} pixels are see-through beside {seen.Drawn} drawn (its rim: {seen.Rim} at most)");
            if (path is not null)
            {
                await RenderPng.SaveAsync(popup.Child, $"{path}{(at++ == 0 ? string.Empty : $"-{at}")}.png").ConfigureAwait(true);
            }
        }
    }

    /// <summary>How many pixels of the box round everything drawn are opaque, how many are not, and how many a rim round it takes.</summary>
    private static (int Drawn, int Clear, int Rim) Read(byte[] pixels, int width)
    {
        var (left, top, right, bottom, drawn) = (width, int.MaxValue, -1, -1, 0);
        for (var i = 0; i < pixels.Length / 4; i++)
        {
            var alpha = pixels[(i * 4) + 3];
            if (alpha == 0)
            {
                continue;
            }

            (left, right) = (Math.Min(left, i % width), Math.Max(right, i % width));
            (top, bottom) = (Math.Min(top, i / width), i / width);
            drawn += alpha == byte.MaxValue ? 1 : 0;
        }

        var (w, h) = (right - left + 1, bottom - top + 1);
        return right < 0 ? default : (drawn, (w * h) - drawn, 6 * (w + h));
    }
}
#endif
