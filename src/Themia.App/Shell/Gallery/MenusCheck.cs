#if DEBUG
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// Debug only: every widget's menus as data. <c>Themia.exe --check menus &lt;out.json&gt;</c> puts every kind's sample card
/// off-screen, reads the menu of its card (in use and in edit mode, one selected and several) and of the first item its
/// Menu key reaches, and holds each to the one structure ([S-23690]..[S-23694], [S-23697]). <c>--png &lt;dir&gt;</c> draws them too.
/// </summary>
internal static class MenusCheck
{
    private const string Scope = "menus";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<out.json> [--kinds a,b] [--png <dir>] [--theme light|dark]",
        """
        every kind's right-click menus (its card's in use and in edit mode, one selected and several, its items'), written as
        data and held to the one structure [S-23690]..[S-23694]: a bar in each, its slots in their order, the shared lines the
        same and last, nothing twice, Show more options on files alone, PASS or FAIL [S-23697]; --png draws each too
        """,
        run => RunAsync(run, run.PathArg(0)));

    /// <summary>One menu read: whose, where, and its entries.</summary>
    internal sealed record Read(string Kind, string Where, IReadOnlyList<ItemMenuEntry> Entries);

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, System.IO.Path.ChangeExtension(outPath, ".txt"));
        var cards = new List<WidgetCard>();
        try
        {
            var page = new Canvas { Width = 1300, Height = 1100 };
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var root = new Grid { Children = { page }, Background = DesignApplier.Brush("SolidBackgroundFillColorBaseBrush", Microsoft.UI.Colors.Black) };
            var window = harness.MakeWindow("Themia menus check", root);
            UiLanguage.ApplyLanguageOnly(page);
            window.Show(1300, 1100);
            harness.UseServices(sampleMachine: true);
            var only = run.Option("--kinds")?.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
            var menus = new List<Read>();
            foreach (var kind in ModuleCatalog.Widgets.Select(w => w.Id).Where(k => only is null || only.Contains(k.Value)))
            {
                menus.AddRange(await ReadAsync(page, harness.Ticker, kind, cards).ConfigureAwait(true));
            }

            await WriteAsync(outPath, menus).ConfigureAwait(true);
            var findings = Findings(menus);
            foreach (var finding in findings)
            {
                report.Expect(false, finding);
            }

            report.Expect(findings.Count == 0 && menus.Count > 0, $"{menus.Count} menus of {menus.Select(m => m.Kind).Distinct().Count()} kinds, {findings.Count} findings");
            if (run.Option("--png") is { } pictures)
            {
                Directory.CreateDirectory(pictures);
                page.Children.Clear();
                foreach (var menu in menus)
                {
                    await MenuRender.RenderAsync(root, menu.Entries, System.IO.Path.Combine(pictures, $"{menu.Kind}.{menu.Where}.png")).ConfigureAwait(true);
                }
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>The menus of <paramref name="kind"/>'s sample card at its natural size.</summary>
    internal static async Task<IReadOnlyList<Read>> ReadAsync(Canvas page, Ticker ticker, WidgetId kind, List<WidgetCard> cards)
    {
        var host = new MenusHost(ticker);
        page.Children.Clear();
        cards.Clear();
        var tiers = SizeFit.CheckedAt(SizeFit.Of(kind, null));
        WidgetRender.Place(page, host, kind, null, [tiers.FirstOrDefault(t => t.Name == "natural") is { Width: > 0 } natural ? natural : tiers[0]], cards);
        await RenderHarness.SettleAsync(page, kind.Value, looks: false).ConfigureAwait(true);
        var card = cards[0];
        if (card.ShowsSetup)
        {
            card.RunForPreview();
        }

        if (card.View is IWidgetPreviewState preview && preview.PreviewStates.Contains("sample"))
        {
            await preview.ShowPreviewStateAsync("sample").ConfigureAwait(true);
        }

        await RenderHarness.SettleAsync(page, kind.Value, looks: false).ConfigureAwait(true);
        var read = new List<Read> { new(kind.Value, "card", card.CardMenu(new Point(8, 8))) };
        foreach (var key in new[] { WidgetKey.Down, WidgetKey.Right })
        {
            if (read.Count > 1 || card.View is not IWidgetKeys keys)
            {
                break;
            }

            ItemMenu.Reader = entries => read.Add(new(kind.Value, "item", entries));
            try
            {
                _ = keys.HandleKey(key);
                _ = keys.HandleKey(WidgetKey.Menu);
            }
            finally
            {
                ItemMenu.Reader = null;
            }
        }

        if (card.View is IWidgetPreviewMenus more)
        {
            // "openwith" is a submenu: a list alone.
            foreach (var (name, entries) in await more.PreviewMenusAsync().ConfigureAwait(true))
            {
                if (name == "openwith")
                {
                    continue;
                }

                read.Add(new(kind.Value, name, ItemMenu.InWidget(card, entries)));
            }
        }

        host.EditMode = true;
        read.Add(new(kind.Value, "card-edit", card.CardMenu(new Point(8, 8))));
        host.SelectionCount = 3;
        read.Add(new(kind.Value, "card-edit-several", card.CardMenu(new Point(8, 8))));
        card.Detach();
        return read;
    }

    /// <summary>[S-23697] Every menu that leaves the one structure, a sentence each.</summary>
    private static List<string> Findings(IReadOnlyList<Read> menus)
    {
        var findings = new List<string>();
        var glyphs = new Dictionary<string, (string? Glyph, string Where)>(StringComparer.Ordinal);
        string[] shared = [Str.Shell_Menu_EditMode.Text(), Str.Shell_Toolbar_AddWidget.Text(), Str.Shell_Card_Desktop.Text()];
        string[] moved = [Str.CtxMenu_Paste.Text(), Str.Common_Refresh.Text()];
        string[] arranging = [Str.Shell_Card_BringToFront.Text(), Str.Shell_Card_SendToBack.Text(), Str.PaintStyle_Copy.Text(), Str.PaintStyle_Paste.Text(), Str.Common_Done.Text(), shared[1]];
        QuickCommand[] inUse = [QuickCommand.Rename, QuickCommand.Refresh, QuickCommand.Settings];
        QuickCommand[] inEditMode = [QuickCommand.Cut, QuickCommand.Copy, QuickCommand.Rename, QuickCommand.Delete, QuickCommand.Settings];
        foreach (var menu in menus)
        {
            var where = $"{menu.Kind} {menu.Where}";
            void Wrong(string what) => findings.Add($"{where}: {what}");

            var split = ItemMenu.Laid(menu.Entries, out var laid);
            var bar = split.Row.Select(i => laid[i]).ToList();
            var lines = split.List.Where(i => i != MenuSplit.SeparatorIndex).Select(i => laid[i]).ToList();
            var slots = bar.Select(e => e.Quick!.Value).ToList();
            var card = menu.Where.StartsWith("card", StringComparison.Ordinal);
            var file = !card && slots.Contains(QuickCommand.Cut);

            // [S-24891] An app's menu is the file rule's without what would change its shortcut: no Cut to know it by, its lines in that rule's order.
            var ruled = file || (menu.Kind == "apps" && !card);

            // [S-23690] The bar.
            if (bar.Count == 0)
            {
                Wrong("no bar");
            }

            // [S-25160] No more than it holds, in every menu.
            if (slots.Count > ContextMenuLayout.MostInRow)
            {
                Wrong($"the bar holds {slots.Count} commands");
            }

            if (!slots.SequenceEqual(slots.Order()))
            {
                Wrong($"the bar's order is {string.Join(", ", slots)}");
            }

            if (bar.Exists(e => string.IsNullOrWhiteSpace(e.Text)))
            {
                Wrong("a bar icon has no name");
            }

            if (!file && slots.LastOrDefault() != QuickCommand.Settings)
            {
                Wrong("the bar does not end with Settings");
            }

            // [S-23692] A card's own slots are there on every widget.
            if (card && (menu.Where == "card" ? inUse : inEditMode).Except(slots).ToList() is { Count: > 0 } missing)
            {
                Wrong($"the bar has no {string.Join(", ", missing)}");
            }

            // [S-23694] Nothing twice, nothing of the bar again, the classic menu on real files alone.
            foreach (var twice in lines.Concat(bar).GroupBy(e => e.Text, StringComparer.CurrentCultureIgnoreCase).Where(g => g.Count() > 1))
            {
                Wrong($"'{twice.Key}' stands twice");
            }

            foreach (var claimed in lines.Where(e => e.Quick is { } quick && slots.Contains(quick)))
            {
                Wrong($"'{claimed.Text}' is a second {claimed.Quick}");
            }

            if (Holds(menu.Entries, Str.WidgetsB_Folder_MoreOptions.Text()) && !(file || menu is { Kind: "folder", Where: "background" }))
            {
                Wrong("Show more options on something that is no file or folder");
            }

            // [S-23691] [S-23692] The groups, and the shared lines the same and last.
            if (!ruled && menu.Where != "background")
            {
                foreach (var loose in lines.Where(e => e.Section is null && e.Quick is null))
                {
                    Wrong($"'{loose.Text}' says no section");
                }
            }

            if (card)
            {
                // [S-25160] What the bar has no room for in edit mode: Paste, and the widget's Refresh in its own words.
                var texts = lines.ConvertAll(e => e.Quick == QuickCommand.Refresh ? Str.Common_Refresh.Text() : e.Text);
                if (menu.Where == "card" ? !texts.TakeLast(shared.Length).SequenceEqual(shared) : !texts.SequenceEqual([.. moved, .. arranging]))
                {
                    Wrong($"the shared lines are {string.Join(", ", texts)}");
                }
            }

            // [S-23970] Edit mode under its pencil, a file's menu included: a line with a state shows a mark or nothing there.
            if (lines.Exists(e => e.Text == Str.Shell_Menu_EditMode.Text() && (e.Checked is not null || e.Glyph != Glyphs.Edit)))
            {
                Wrong("Edit mode has no pencil");
            }

            // One wording, one icon, wherever it stands.
            // A file's menu is Explorer's, whose Open on a folder is an open folder.
            foreach (var line in lines.Where(e => e.Checked is null && !file))
            {
                if (!glyphs.TryAdd(line.Text, (line.Glyph, where)) && glyphs[line.Text].Glyph != line.Glyph)
                {
                    Wrong($"'{line.Text}' has another icon than on {glyphs[line.Text].Where}");
                }
            }
        }

        return findings;
    }

    private static bool Holds(IEnumerable<ItemMenuEntry> entries, string text)
        => entries.Any(e => e.Text == text || (e.Children is { } children && Holds(children, text)));

    private static async Task WriteAsync(string path, List<Read> menus)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        await using var stream = File.Create(path);
        await using var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        json.WriteStartArray();
        foreach (var menu in menus)
        {
            var split = ItemMenu.Laid(menu.Entries, out var laid);
            json.WriteStartObject();
            json.WriteString("kind", menu.Kind);
            json.WriteString("where", menu.Where);
            json.WriteStartArray("bar");
            foreach (var index in split.Row)
            {
                json.WriteStringValue($"{laid[index].Quick}: {laid[index].Text}{(laid[index].Disabled ? " (off)" : string.Empty)}");
            }

            json.WriteEndArray();
            json.WriteStartArray("lines");
            foreach (var index in split.List)
            {
                json.WriteStringValue(index == MenuSplit.SeparatorIndex ? "-" : laid[index].Text + (laid[index].Children is not null ? " >" : string.Empty) + (laid[index].Disabled ? " (off)" : string.Empty));
            }

            json.WriteEndArray();
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    /// <summary>A preview's card host whose edit mode and selection the check sets, and whose desktop menu is the desktop's own.</summary>
    private sealed class MenusHost(Ticker ticker) : PreviewCardHost(ticker), IWidgetCardHost
    {
        public new bool EditMode { get; set; }

        public int SelectionCount { get; set; } = 1;

        bool IWidgetCardHost.IsSelected(WidgetCard card) => EditMode;

        IReadOnlyList<ItemMenuEntry> IWidgetCardHost.DesktopLines(WidgetCard card, Point at) => EditMode ? [] : AppHost.DesktopBackgroundEntries(
            DesktopBackground.OnWidget(new DesktopBackgroundFacts(ClipboardHasFiles: true, HasTerminal: true)), [], static _ => { }, static _ => { });
    }
}
#endif
