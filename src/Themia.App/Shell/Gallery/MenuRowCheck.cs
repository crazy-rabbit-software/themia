#if DEBUG
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-25160] [S-25162] Debug only: <c>Themia.exe --check menu-row &lt;out.txt&gt; [--lang &lt;code&gt;]</c>. The bar of every menu of the shell, opened for
/// real in every language Themia has (or the one named) and at Windows' normal and largest text size: no more commands than it holds, all
/// beside each other, each word on one line. At the normal size no word is cut.
/// </summary>
internal static class MenuRowCheck
{
    private const string Scope = "menu-row";

    private static readonly double[] TextScales = [1, 2.25];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<out.txt> [--lang <code>]",
        """
        the bar of every menu of the shell in every language, at Windows' normal and largest text size: five commands at most, in one
        line, each word on one line and whole at the normal size; PASS or FAIL [S-25160] [S-25162]
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var report = new CheckReport(Scope, run.PathArg(0));
        var spoken = Strings.Current;
        ItemMenu.Explorer = static () => ExplorerMenu.Standard;
        try
        {
            using var harness = RenderHarness.Open(run);
            harness.PutAppThemeInForce();
            var root = new Grid { Background = DesignApplier.Brush("SolidBackgroundFillColorBaseBrush", Microsoft.UI.Colors.Black) };
            var window = harness.MakeWindow("Themia menu row check", root);
            window.Show(1000, 820);

            var view = ViewState.Create("Check");
            var drives = WidgetInstance.Create(new WidgetId("drives"), new FracRect(0.3, 0.6, 0.2, 0.2));
            ScratchViews.Place(view, drives);
            var host = new MenuRender.MenuRenderHost(harness.Ticker, view, []);
            var card = new WidgetCard(host, drives) { Width = 260, Height = 200 };
            root.Children.Add(new Canvas { Children = { card } });
            await RenderHarness.SettleAsync(root, "the card").ConfigureAwait(true);

            foreach (var locale in run.Option("--lang") is null ? LanguageResolver.All : [spoken])
            {
                Strings.SetLocale(locale);
                UiLanguage.Apply(root);
                var wrong = new List<string>();
                var cut = new SortedSet<string>(StringComparer.Ordinal);
                var bars = 0;
                foreach (var scale in TextScales)
                {
                    ItemMenu.TextScaleForCheck = scale;

                    // The largest is asked of the fullest bars alone.
                    foreach (var (name, entries) in Menus(host, card).Where(m => scale <= 1 || ItemMenu.Laid(m.Entries, out _).Row.Count == ContextMenuLayout.MostInRow && m.Name is not "files"))
                    {
                        await MeasureAsync(root, $"{name} at {scale:0.##}", entries, scale, wrong, cut).ConfigureAwait(true);
                        bars++;
                    }
                }

                report.Expect(wrong.Count == 0, $"{locale}: {bars} bars{(cut.Count > 0 ? $", cut at the largest size: {string.Join(", ", cut)}" : string.Empty)}{string.Concat(wrong.Select(w => Environment.NewLine + "       " + w))}");
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            ItemMenu.TextScaleForCheck = null;
            Strings.SetLocale(spoken);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>Every menu of the shell with a bar of its own, in the words of the language in force, by the builders a right-click runs.</summary>
    private static List<(string Name, List<ItemMenuEntry> Entries)> Menus(MenuRender.MenuRenderHost host, WidgetCard card)
    {
        var noop = static () => { };
        var facts = new DeskMenuFacts(CanEmptyBin: true, CanEditLayout: true, ClipboardHasFiles: true);
        static DeskIcon Item(string name) => new(@"C:\Desk\" + name, DeskIconKind.Item, @"C:\Desk\" + name, string.Empty, Opens: true, PathExists: true, ItemClickMode.Default);
        List<ItemMenuEntry> Desk(bool folder, params DeskIcon[] icons)
            => AppHost.DeskMenuEntries(DesktopCommands.Menu(icons, facts, _ => folder), folder, static _ => { }, static () => []);

        host.Set(editMode: false, selection: 1, canPaste: true);
        var used = card.CardMenu(default);
        host.Set(editMode: true, selection: 1, canPaste: true);
        var edited = card.CardMenu(default);
        host.Set(editMode: true, selection: 12, canPaste: true, icons: 12);
        var several = card.CardMenu(default);
        return
        [
            ("a widget", used),
            ("a widget in edit mode", edited),
            ("twelve widgets in edit mode", several),
            ("empty surface in edit mode", DesktopWindow.SurfaceEntries(new SurfaceMenuFacts(EditMode: true, Placing: false, CanPaste: true, HasWidgets: true), new SurfaceMenuActions(noop, noop, noop, noop, noop, noop, noop, noop))),
            ("a file", Desk(folder: false, Item("a.txt"))),
            ("files", Desk(folder: false, Item("a.txt"), Item("b.txt"))),
            ("a folder", Desk(folder: true, Item("a"))),
        ];
    }

    private static async Task MeasureAsync(Grid root, string what, List<ItemMenuEntry> entries, double scale, List<string> wrong, SortedSet<string> cut)
    {
        if (ItemMenu.Build(entries) is not CommandBarFlyout menu)
        {
            wrong.Add($"{what}: no bar");
            return;
        }

        menu.ShouldConstrainToRootBounds = true;
        for (var tries = 1; ; tries++)
        {
            try
            {
                menu.ShowAt(root, new FlyoutShowOptions { Position = new Point(16, 16), ShowMode = FlyoutShowMode.Standard });
                break;
            }
            catch (COMException ex) when (tries < 5)
            {
                // Among hundreds opened one after another Windows refuses one now and then (E_FAIL), its own buttons alone in it too.
                Log.Warn(Scope, $"{what}: Windows did not open the menu, try {tries}: {ex.HResult:X8}");
                await RenderSettle.IdleAsync().ConfigureAwait(true);
            }
        }

        _ = await RenderSettle.PopupsAsync(root.XamlRoot, 1, what).ConfigureAwait(true);
        var buttons = menu.PrimaryCommands.OfType<AppBarButton>().ToList();
        if (buttons.Count is 0 or > ContextMenuLayout.MostInRow)
        {
            wrong.Add($"{what}: {buttons.Count} commands");
        }

        // One that does not fit is moved into the list by the bar itself.
        if (buttons.Exists(static b => b.IsInOverflow || b.ActualWidth < 1))
        {
            wrong.Add($"{what}: {string.Join(", ", buttons.Where(static b => b.IsInOverflow || b.ActualWidth < 1).Select(static b => b.Label))} did not fit into the bar");
        }
        else if (buttons.Select(b => Math.Round(b.TransformToVisual(root).TransformPoint(default).Y)).Distinct().Count() > 1)
        {
            wrong.Add($"{what}: its commands stand in more than one line");
        }

        foreach (var button in buttons)
        {
            if (Word(button) is not { ActualHeight: > 0 } word)
            {
                wrong.Add($"{what}: '{button.Label}' has no word");
                continue;
            }

            // Two lines are at least twice the letters' size high and a half more; a tall script's one line is not.
            if (word.ActualHeight > word.FontSize * 2.2 || word.TextWrapping != TextWrapping.NoWrap)
            {
                wrong.Add($"{what}: '{button.Label}' stands on {word.ActualHeight / word.FontSize:0.0} times its letters");
            }

            if (word.IsTextTrimmed && scale <= 1)
            {
                wrong.Add($"{what}: '{button.Label}' is cut");
            }
            else if (word.IsTextTrimmed)
            {
                _ = cut.Add(button.Label); // ignore: whether it was there
            }

            if (ToolTipService.GetToolTip(button) is not string tip || !tip.Contains(button.Label, StringComparison.CurrentCultureIgnoreCase) && entries.TrueForAll(e => e.Word != button.Label && !tip.StartsWith(e.Text, StringComparison.Ordinal)))
            {
                wrong.Add($"{what}: '{button.Label}' has no tooltip with the whole words");
            }
        }

        menu.Hide();
        _ = await RenderSettle.PopupsClosedAsync(root.XamlRoot, what).ConfigureAwait(true);
    }

    private static TextBlock? Word(DependencyObject under)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(under); i++)
        {
            var child = VisualTreeHelper.GetChild(under, i);
            if ((child is TextBlock { Name: "TextLabel" } word ? word : Word(child)) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
#endif
