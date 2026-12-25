#if DEBUG
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-23950] From Add widget to Add icon and back, on every width a display has, and through the bar's own way on a real surface.</summary>
internal static partial class LayoutCycleCheck
{
    /// <summary>How often a head may be shared out anew for one display: the tabs' first width, and what the shares then leave.</summary>
    private const int MostShares = 4;

    /// <summary>Add widget's window with its cards still coming, Add icon's in its place on both tabs, and back.</summary>
    private static async Task<int> SwitchAsync(Stage stage, RenderHarness harness, int seconds, int seed)
    {
        var laid = 0;
        var dice = new Random(seed);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        double[] pixels = [3840, 2560, 3440, 1920, 2256, 2880, 1366, 5120];
        for (var round = 0; clock.Elapsed.TotalSeconds < seconds && stage.Found == 0; round++)
        {
            var width = round < pixels.Length ? pixels[round] / stage.Scale : dice.Next(900, 3841) / stage.Scale;
            var height = width * 0.5625;
            var work = new DipRect(0, 0, width, height - 48);
            foreach (var icons in new[] { false, true, false })
            {
                using var gallery = new WidgetGalleryView(
                    new WidgetGalleryCommands((_, _, _, _) => { }, () => { }) { IconTabs = icons ? SampleTabs(round % 3 * 40) : [] },
                    null, harness.Design, icons ? AddPage.Of([], []) : AddPage.Of([.. ModuleCatalog.Widgets.Select(d => d.Id)], ReadyMadeGroups.Offered()));
                var shares = 0;
                All<SearchBox>(gallery).First().SizeChanged += (_, _) => shares++;
                var said = $"{width:0.##}x{height:0.##} Add {(icons ? "icon" : "widget")}";
                stage.Lay(said, () =>
                {
                    stage.Page.Children.Add(gallery);
                    gallery.Place(new ScreenMetrics(width, height), stage.Scale, work, 56, work, 1, null);
                    if (icons)
                    {
                        gallery.ShowIcons("a");
                    }
                });
                laid++;
                for (var frame = dice.Next(4); frame > 0; frame--)
                {
                    await Task.Delay(16).ConfigureAwait(true);
                    stage.Lay(said + ", later");
                }

                if (icons)
                {
                    stage.Lay(said + ", the other tab", () => gallery.ShowIcons("b"));
                    laid++;
                    await Task.Delay(16).ConfigureAwait(true);
                    stage.Lay(said + ", the other tab, later");
                }

                stage.Settled(shares <= MostShares, $"{said}: its head was shared out {shares} times, the hint {gallery.HintShown}, the search {gallery.SearchBoxShown?.Width:0.##} wide, the tabs' line {gallery.TabsShown?.Width:0.##}");
                stage.Page.Children.Clear();
            }
        }

        return laid;
    }

    /// <summary>The bar's entries on real surfaces, one after the other at any moment of the other's opening; then a start from the state they leave.</summary>
    private static async Task SwitchOnDesktopAsync(CheckReport report)
    {
        const string display = "layout-switch-display";
        List<string> said = [];
        Log.AddSink(record =>
        {
            if (record.Level >= LogLevel.Warn && record.Scope is ("layout" or "surface"))
            {
                said.Add($"{record.Scope}: {record.Message}");
            }
        });

        foreach (var (width, height) in new[] { (3840, 2160), (2560, 1440), (3440, 1440), (1920, 1080), (2256, 1504) })
        {
            var state = AppState.CreateDefault();
            state.Views[0].RemoveAll(_ => true);
            state.ShowViewOn(display, state.Views[0].Id);
            using var desk = StandInDesktop.Create(Scope, state);
            var surface = desk.Add(StandInDesktop.Display(display, StandInDesktop.OffScreen(width, height)));
            desk.UseCheckButton(static () => false);
            desk.Show();
            await desk.ReadyAsync("the surface", looks: false).ConfigureAwait(true);
            desk.Host.SetEditMode(true);
            await desk.ReadyAsync("edit mode", looks: false).ConfigureAwait(true);
            said.Clear();
            var before = RenderCommands.UnhandledCount;
            var opened = 0;
            for (var tab = 0; tab == 0 || tab < surface.DebugGallery!.Categories.Count; tab++)
            {
                surface.OpenWidgetGallery();
                var gallery = surface.DebugGallery!;
                gallery.Show(tab);
                gallery.ShowOn(tab % 2 == 0 ? WidgetGround.Card : WidgetGround.Transparent);
                await Task.Delay(tab * 35 % 200).ConfigureAwait(true);
                gallery.ScrollTo(tab % 3 * gallery.MostScroll / 2);

                surface.OpenIconGallery(tab % 4 == 3 ? DesktopWindow.NotOnViewTab : DesktopWindow.ThisPcTab);
                await Task.Delay(tab * 50 % 180).ConfigureAwait(true);
                surface.DebugGallery!.ShowIcons(DesktopWindow.NotOnViewTab);
                await Task.Delay(16).ConfigureAwait(true);
                opened++;
                if (tab % 5 == 4)
                {
                    surface.OpenPage(Themia.Core.Settings.SettingsPageId.Views, []);
                }

                surface.OpenWidgetGallery();
            }

            surface.OpenIconGallery();
            report.Expect(opened > 5 && RenderCommands.UnhandledCount == before && said.Count == 0 && LayoutRescue.Lay(surface.DebugRoot) is null && surface.DebugGallery is { ForIcons: true },
                $"{width}x{height} pixels: {opened} times from Add widget to Add icon and back, nothing unhandled, the gallery open");
            said.ForEach(s => report.Say("  log: " + s));
            report.Expect(await FramesAsync().ConfigureAwait(true), $"{width}x{height} pixels: frames are drawn on");
            if (width != 3840)
            {
                continue;
            }

            // [S-23951] What the next start reads while the gallery stands open.
            var saved = System.Text.Json.JsonSerializer.Serialize(state, StateJson.AppState);
            using var next = StandInDesktop.Create(Scope + "-next", System.Text.Json.JsonSerializer.Deserialize(saved, StateJson.AppState)!);
            var again = next.Add(StandInDesktop.Display(display, StandInDesktop.OffScreen(width, height, left: 4000)));
            next.UseCheckButton(static () => false);
            next.Show();
            await next.ReadyAsync("the next start", looks: false).ConfigureAwait(true);
            report.Expect(!next.Host.EditMode && again.DebugGallery is null && again.OpenPageForCheck is null, "a start from there stands on the plain desktop: no edit mode, no gallery, no page");
        }
    }

    private static IReadOnlyList<IconTab> SampleTabs(int count)
    {
        IconPageCommands Page(IReadOnlyList<IconOffer> icons) => new(() => new IconPageModel(icons) { None = "None", Box = new SizeDip(96, 112) }, _ => { }, _ => { }, (_, _) => Task.FromResult<Microsoft.UI.Xaml.Media.ImageSource?>(null), SampleThings.Feeds);
        var things = SampleThings.Feeds;
        var pc = IconOffers.ThisPc(Strings.Current, Str.IconGallery_Shortcut.Text(), things.Drives.Drives, things.Bluetooth.Last, things.Batteries.Last, things.Networks.Last, new ViewState { Id = "v", Name = string.Empty }.Design);
        IReadOnlyList<IconOffer> many = [.. Enumerable.Range(0, count).Select(i => pc[0] with { Key = "sample:" + i })];
        return
        [
            new IconTab("a", () => (Str.IconGallery_ThisPc.Text(), 0, null), () => new IconPageView(Page(pc))),
            new IconTab("b", () => (UnplacedItems.Title("Home"), count, count > 0 ? "x" : null), () => new IconPageView(Page(many))),
        ];
    }
}
#endif
