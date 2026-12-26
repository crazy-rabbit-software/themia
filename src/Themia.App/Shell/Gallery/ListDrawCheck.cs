#if DEBUG
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-16639] Debug only: the list draw check. <c>Themia.exe --check list-draw &lt;out.txt&gt;</c> hands the process list a PC's
/// worth of processes (its <c>many</c> state: 300, every call another read ranked the other way round) in one card at its
/// natural size, off-screen as <c>--render widget</c> does, and counts the item views each read draws: only the items the
/// card's box holds are drawn (a read of 300 drew 300 until 2026-12-17, which was most of the app's processor time at rest),
/// the ones a scroll brings in are drawn as they come, and every item the card shows is the item of its place. It also says
/// what a read costs on the UI thread (the median of thirty; said, not judged: a Debug build's times are not a release's).
/// [S-21594] Then one list in every arrangement, of items with every sort of end (a reading, one with an arrow, a text, a button) and every
/// other part (a bar, a slider, facts): each is built, laid and drawn, and each item's end stands in it once.
/// [S-24470] Then every kind's table at several widths, handed short, long, one, no and many items: its columns stay where they are. PASS or FAIL.
/// </summary>
internal static class ListDrawCheck
{
    private const string Scope = "list-draw";
    private const string Kind = "topProcesses";
    private const string State = "many";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "list-draw",
        "<out.txt>",
        """
        a list handed far more items than its card holds (the process list over 300 processes): each read draws only the
        items the box holds, a scroll draws the ones it brings in, every item shown is its place's; and what a read costs
        on the UI thread; then a list in every arrangement with every sort of end, each drawn once, a folder's rows down to the
        card's foot, and every table's columns the same whatever its items say, PASS or FAIL [S-16639] [S-21594] [S-21603] [S-24470]
        """,
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        var cards = new List<WidgetCard>();
        try
        {
            const double Width = 900, Height = 900;
            var page = new Canvas { Width = Width, Height = Height };
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var window = harness.MakeWindow("Themia list draw check", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            window.Show(Width, Height);
            harness.UseServices(sampleMachine: true);
            var host = harness.CardHost();

            await EndsAsync(report, page, new CardWidgetHost(host)).ConfigureAwait(true);
            await LengthAsync(report, page, new CardWidgetHost(host)).ConfigureAwait(true);
            await LeadAsync(report, page, new CardWidgetHost(host)).ConfigureAwait(true);
            await FootAsync(report, page, host).ConfigureAwait(true);
            await ColumnsAsync(report, page, host).ConfigureAwait(true);
            if (!ModuleCatalog.TryFind(Kind, out var picked))
            {
                report.Fail($"{Kind}: no such kind");
                return await report.FinishAsync().ConfigureAwait(true);
            }

            var tiers = SizeFit.CheckedAt(SizeFit.Of(picked.Id, null));
            var tier = tiers.FirstOrDefault(t => t.Name == "natural") is { Width: > 0 } natural ? natural : tiers[0];
            WidgetRender.Place(page, host, picked.Id, null, [tier], cards);
            var what = $"{Kind} {State} {tier.Width:0}x{tier.Height:0}";
            await RenderHarness.SettleAsync(page, what).ConfigureAwait(true);
            var card = cards[0];
            if (card.ShowsSetup)
            {
                card.RunForPreview();
            }

            if (card.View is not IWidgetPreviewState preview || !preview.PreviewStates.Contains(State))
            {
                report.Fail($"{Kind}: no {State} state");
                return await report.FinishAsync().ConfigureAwait(true);
            }

            async Task ReadAsync()
            {
                await preview.ShowPreviewStateAsync(State).ConfigureAwait(true);
                await RenderHarness.SettleAsync(page, what).ConfigureAwait(true);
                card.UpdateLayout();
            }

            // ---- the first read ----
            await ReadAsync().ConfigureAwait(true);
            if (Find(card.View) is not { } list)
            {
                report.Fail($"{Kind}: no item list in its view");
                return await report.FinishAsync().ConfigureAwait(true);
            }

            var held = list.Lay.Boxes.Count;
            report.Say($"{Scope}: {Kind} at {tier.Width:0}x{tier.Height:0}: {list.Items.Count} items, the card holds {held}");
            report.Expect(held > 0 && list.Items.Count >= 10 * held, $"the list has far more items ({list.Items.Count}) than its card holds ({held})");
            Judge(report, list, "the first read", read: 1, drawn: held);

            // ---- another read: a tick ----
            await ReadAsync().ConfigureAwait(true);
            Judge(report, list, "the next read", read: 2, drawn: held);

            // ---- a scroll to the last item: what it brings in is drawn as it comes, nothing more ----
            if (card.View is IWidgetKeys keys)
            {
                keys.HandleKey(WidgetKey.End);
                await RenderHarness.SettleAsync(page, what).ConfigureAwait(true);
                card.UpdateLayout();
                var last = list.Lay.Boxes.Count > 0 ? list.Lay.Boxes.Max(b => b.Index) : -1;
                report.Expect(last == list.Items.Count - 1, $"End brought the last item into the card (the last placed is {last + 1} of {list.Items.Count})");
                Judge(report, list, "after the scroll", read: 2, drawn: held + list.Lay.Boxes.Count);
                keys.HandleKey(WidgetKey.Home);
                keys.HandleKey(WidgetKey.Escape);
                await RenderHarness.SettleAsync(page, what).ConfigureAwait(true);
                card.UpdateLayout();
            }
            else
            {
                report.Fail($"{Kind}: its view takes no keys");
            }

            // ---- what a read costs: said, not judged ----
            var times = new List<double>();
            for (var i = 0; i < 30; i++)
            {
                var began = Stopwatch.GetTimestamp();
                await preview.ShowPreviewStateAsync(State).ConfigureAwait(true);
                card.UpdateLayout();
                times.Add(Stopwatch.GetElapsedTime(began).TotalMilliseconds);
            }

            times.Sort();
            report.Say($"{Scope}: a read of {list.Items.Count} processes costs {times[times.Count / 2]:0.0} ms on the UI thread (median of {times.Count}; worst {times[^1]:0.0} ms; a Debug build)");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            foreach (var card in cards)
            {
                card.Detach();
            }
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// After read <paramref name="read"/>: every item the card holds is the item of its place, and the item views drawn in that
    /// read (their title begins with the read's mark) are at most <paramref name="drawn"/>, the ones the card held.
    /// </summary>
    private static void Judge(CheckReport report, ItemList list, string when, int read, int drawn)
    {
        var views = list.Children.OfType<ItemView>().ToList();
        var mark = $"read{read}-";
        var fresh = views.Count(v => v.Item is { } item && item.Title.StartsWith(mark, StringComparison.Ordinal));
        var wrong = list.Lay.Boxes.Count(b => b.Index >= views.Count || !Equals(views[b.Index].Item, list.Items[b.Index]));
        report.Expect(wrong == 0, $"{when}: every item the card shows is the item of its place ({list.Lay.Boxes.Count} shown, {wrong} wrong)");
        report.Expect(fresh <= drawn, $"{when}: drew {fresh} of {list.Items.Count} items, the card holding {list.Lay.Boxes.Count} (at most {drawn})");
    }

    /// <summary>
    /// [S-21594] A list in every arrangement, of an item with each sort of end: a part given two places throws where the item is built, and an
    /// end drawn twice or not at all is counted.
    /// </summary>
    private static async Task EndsAsync(CheckReport report, Canvas page, IWidgetHost host)
    {
        Item[] items =
        [
            new("reading", "Reading", new ItemLead(Glyphs.File), "Subtitle", ItemEnd.Reading("45", "%"), new ItemBar(0.45), "Note"),
            new("arrow", "Arrow", new ItemLead(Glyphs.File), "Subtitle", ItemEnd.Reading("3.4", "MB/s") with { Arrow = Glyphs.TrendDown }),
            new("text", "Text", new ItemLead(Glyphs.File), "Subtitle", ItemEnd.Text("3m")),
            new("before", "Before", new ItemLead(Glyphs.File), End: ItemEnd.Text("4m")) { Lines = new ItemLines { Before = ItemLines.Context("Outlook"), Second = new ItemLine(new ItemFact("Subtitle")) } },
            new("button", "Button", new ItemLead(Glyphs.File), "Subtitle", ItemEnd.Action("Join")),
        ];
        ItemPart[] parts = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End, ItemPart.Bar, ItemPart.Note];
        (string Name, ItemStyle Style, ItemCells Cells)[] arrangements =
        [
            ("Compact", ItemStyle.ColumnList, ItemCells.Base),
            ("Dense", ItemStyle.DenseList, ItemCells.Base),
            ("Regular", ItemStyle.List, ItemCells.Base),
            ("Table", ItemStyle.Table, ItemCells.Base),
            ("Grid", ItemStyle.Grid, ItemCells.Icons(DesktopIconSize.Large, DesktopIconLayout.Below, value: true)),
            ("Horizontal list", ItemStyle.RowList, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below, value: true)),
        ];
        foreach (var (name, style, cells) in arrangements)
        {
            const double Width = 800, Height = 400;
            var list = new ItemList(host) { Arrangement = style, Cells = cells, Width = Width, Height = Height };
            page.Children.Add(list);
            list.Size(new WidgetArea(Width, Height));
            list.Show(items, new ItemDraw([], ItemShape.Of(parts, [], action: true) with { Flow = ItemFlow.One }), parts);
            await RenderHarness.SettleAsync(page, $"{Scope} {name}").ConfigureAwait(true);
            list.UpdateLayout();
            var views = list.Children.OfType<ItemView>().ToList();
            foreach (var item in items)
            {
                // A cell has no button: its end is a figure or a text.
                var cell = style is ItemStyle.Grid or ItemStyle.RowList;
                var words = item.End!.Kind == ItemEndKind.Action ? item.End.Value : ItemRows.EndFact(item.End)!.Drawn;
                var view = views.FirstOrDefault(v => v.Item?.Id == item.Id);
                var said = view is null ? 0 : Texts(view).Count(text => text == words);
                var once = cell && item.End.Kind == ItemEndKind.Action ? 0 : 1;
                report.Expect(said == once, $"{name}: the item's {item.Id} stands in it {once} times ({said})");
            }

            page.Children.Remove(list);
        }
    }

    /// <summary>
    /// [S-24307] A list whose length changes with every read builds its item views once: a shorter read hides the ones it has no item
    /// for, a longer one shows them again, each the item of its place.
    /// </summary>
    private static async Task LengthAsync(CheckReport report, Canvas page, IWidgetHost host)
    {
        const double Width = 400, Height = 900;
        const int Long = 20, Short = 14;
        ItemPart[] parts = [ItemPart.Lead, ItemPart.Title, ItemPart.End];
        var list = new ItemList(host) { Arrangement = ItemStyle.DenseList, Width = Width, Height = Height };
        page.Children.Add(list);
        list.Size(new WidgetArea(Width, Height));
        HashSet<ItemView> first = [];
        var read = 0;
        foreach (var count in new[] { Long, Short, Long })
        {
            read++;
            Item[] items = [.. Enumerable.Range(0, count).Select(i => new Item($"{read}-{i}", $"Read {read} item {i}", new ItemLead(Glyphs.File), End: ItemEnd.Reading($"{i}", "%")))];
            list.Show(items, new ItemDraw([], ItemShape.Of(parts, [], reading: true) with { Flow = ItemFlow.One }), parts);
            await RenderHarness.SettleAsync(page, $"{Scope} length").ConfigureAwait(true);
            list.UpdateLayout();
            var views = list.Children.OfType<ItemView>().ToList();
            var shown = views.Where(v => v.Visibility == Visibility.Visible).OrderBy(v => v.ActualOffset.Y).ToList();
            var right = shown.Select(v => v.Item?.Id).SequenceEqual(items.Take(shown.Count).Select(i => i.Id)) && shown.Count == Math.Min(count, list.Lay.Boxes.Count);
            var said = shown.Zip(items).All(p => Texts(p.First).Contains(p.Second.Title));
            report.Expect(right && said, $"a list of {count}: the {shown.Count} rows it shows are its items in their places");
            if (read == 1)
            {
                first = [.. views];
            }

            report.Expect(first.SetEquals(views), $"a list of {count}: it built no row anew ({views.Count(v => !first.Contains(v))} new)");
        }

        page.Children.Remove(list);
    }

    /// <summary>[S-24309] Items that change places with every read build their pictures once: the one standing shows the item that came.</summary>
    private static async Task LeadAsync(CheckReport report, Canvas page, IWidgetHost host)
    {
        const double Width = 400, Height = 400;
        const int Count = 5;
        ItemPart[] parts = [ItemPart.Lead, ItemPart.Title, ItemPart.End];
        var made = 0;
        var list = new ItemList(host)
        {
            Arrangement = ItemStyle.DenseList,
            Width = Width,
            Height = Height,
            Lead = (lead, _) =>
            {
                made++;
                return new Border { Tag = lead.Key };
            },
            LeadAgain = (lead, standing) =>
            {
                standing.Tag = lead.Key;
                return true;
            },
        };
        page.Children.Add(list);
        list.Size(new WidgetArea(Width, Height));
        for (var read = 0; read < 3; read++)
        {
            Item[] items = [.. Enumerable.Range(0, Count).Select(i => (i + read) % Count).Select(i => new Item($"{i}", $"Item {i}", new ItemLead(Glyphs.File, Key: $"picture {i}"), End: ItemEnd.Reading($"{i}", "%")))];
            list.Show(items, new ItemDraw([], ItemShape.Of(parts, [], reading: true) with { Flow = ItemFlow.One }), parts);
            await RenderHarness.SettleAsync(page, $"{Scope} lead").ConfigureAwait(true);
            list.UpdateLayout();
            var wrong = list.Children.OfType<ItemView>().Count(v => v.Item?.Lead is { } lead && !All<Border>(v).Any(b => Equals(b.Tag, lead.Key)));
            report.Expect(wrong == 0 && made == Count, $"items in another order, read {read + 1}: each has its own picture ({wrong} wrong), {made} built for {Count}");
        }

        page.Children.Remove(list);
    }

    /// <summary>
    /// [S-21603] A kind that defines rows on its frame's body (the file lists: the path, the titles, the items) has them alone: its list ends on the
    /// card's foot, and a table's titles stand over its rows.
    /// </summary>
    private static async Task FootAsync(CheckReport report, Canvas page, IWidgetCardHost host)
    {
        const string Files = "folder", Sample = "sample";
        if (!ModuleCatalog.TryFind(Files, out var files))
        {
            report.Fail($"{Files}: no such kind");
            return;
        }

        foreach (var style in new[] { FolderStyle.List, FolderStyle.Details })
        {
            var cards = new List<WidgetCard>();
            try
            {
                WidgetRender.Place(page, host, files.Id, (int)style, [new CheckedSize("foot", 300, 250)], cards);
                await RenderHarness.SettleAsync(page, $"{Scope} {Files}").ConfigureAwait(true);
                if (cards[0].View is IWidgetPreviewState preview)
                {
                    await preview.ShowPreviewStateAsync(Sample).ConfigureAwait(true);
                    await RenderHarness.SettleAsync(page, $"{Scope} {Files}").ConfigureAwait(true);
                }

                cards[0].UpdateLayout();
                var foot = cards[0].ActualHeight;
                var lists = All<ScrollViewer>(cards[0]).Where(v => v is { Visibility: Visibility.Visible, ActualHeight: > 0 }).Select(v => v.TransformToVisual(cards[0]).TransformBounds(new Windows.Foundation.Rect(0, 0, v.ActualWidth, v.ActualHeight))).ToList();
                var ends = lists.Count == 0 ? 0 : lists.Max(b => b.Bottom);
                report.Expect(Math.Abs(ends - foot) <= 2, $"{Files} {style}: its rows end on the card's foot ({ends:0} of {foot:0})");
            }
            finally
            {
                foreach (var card in cards)
                {
                    card.Detach();
                    page.Children.Remove(card);
                }
            }
        }
    }

    /// <summary>[S-24470] Every kind that lists its items in a table, at four widths: the number, the place and the width of its columns are the same whatever its items say.</summary>
    private static async Task ColumnsAsync(CheckReport report, Canvas page, IWidgetCardHost host)
    {
        ItemPart[] parts = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.Bar, ItemPart.End];
        static Item Of(int i, string name, string words, ItemEnd? end) => new($"i{i}", name, new ItemLead(Glyphs.File), words, end, end is null ? null : new ItemBar(0.45), words)
        {
            Cells = [.. Enumerable.Range(0, 6).Select(_ => new ItemCell(words))],
        };
        var small = Of(0, "A", "1", ItemEnd.Reading("1", "%"));
        var large = Of(1, new string('W', 60), "The quick brown fox jumps over the lazy dog", ItemEnd.Reading("88,888.8", "MB/s"));
        (string Name, Item[] Items)[] contents =
        [
            ("short", [small]), ("long", [large]), ("empty cells", [Of(2, "Empty", string.Empty, null)]), ("no items", []),
            ("many", [.. Enumerable.Range(0, 200).Select(i => (i % 3 == 0 ? large : small) with { Id = $"m{i}" })]),
        ];
        foreach (var kind in ModuleCatalog.Widgets.Where(k => WidgetStyles.For(k.Id).Any(s => s.Value == (int)ItemStyle.Table) && WidgetConfig.CreateDefault(k.Id) is IItemList))
        {
            var cards = new List<WidgetCard>();
            try
            {
                double[] widths = [200, 300, 420, 620];
                WidgetRender.Place(page, host, kind.Id, (int)ItemStyle.Table, [.. widths.Select(w => new CheckedSize("table", w, 300))], cards);
                await RenderHarness.SettleAsync(page, $"{Scope} {kind.Id}").ConfigureAwait(true);
                foreach (var (card, width) in cards.Zip(widths))
                {
                    if (card.ShowsSetup)
                    {
                        card.RunForPreview();
                    }

                    if (card.View is IWidgetPreviewState preview && preview.PreviewStates.Contains("sample"))
                    {
                        await preview.ShowPreviewStateAsync("sample").ConfigureAwait(true);
                        await RenderHarness.SettleAsync(page, $"{Scope} {kind.Id}").ConfigureAwait(true);
                    }

                    if (Find(card.View!) is not { } list)
                    {
                        report.Fail($"{kind.Id}: no item list in its view");
                        break;
                    }

                    report.Expect(Math.Abs(list.ActualWidth - width) <= 2, $"{kind.Id} {width:0} wide: its list is as wide ({list.ActualWidth:0})");
                    IReadOnlyList<ItemColumn>? first = null;
                    foreach (var (name, items) in contents)
                    {
                        list.Show(items, new ItemDraw([], ItemShape.Of(parts, [])), parts);
                        list.UpdateLayout();
                        first ??= list.Columns;
                        report.Expect(first.Count > 0 && first.SequenceEqual(list.Columns), $"{kind.Id} {width:0} wide, {name}: {Said(list.Columns)}, as with any other items ({Said(first)})");
                    }
                }
            }
            finally
            {
                foreach (var card in cards)
                {
                    card.Detach();
                    page.Children.Remove(card);
                }
            }
        }

        static string Said(IReadOnlyList<ItemColumn> columns) => string.Join(" ", columns.Select(c => $"{c.X:0}+{c.Width:0}"));
    }

    internal static IEnumerable<T> All<T>(DependencyObject node)
        where T : DependencyObject
    {
        if (node is T found)
        {
            yield return found;
        }

        var count = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            foreach (var under in All<T>(Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(node, i)))
            {
                yield return under;
            }
        }
    }

    /// <summary>The texts an element shows: its visible text blocks' that have a size.</summary>
    internal static IEnumerable<string> Texts(DependencyObject node)
    {
        if (node is UIElement { Visibility: Visibility.Collapsed })
        {
            yield break;
        }

        if (node is TextBlock { ActualWidth: > 0 } text)
        {
            yield return text.Text;
        }

        var count = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            foreach (var words in Texts(Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(node, i)))
            {
                yield return words;
            }
        }
    }

    private static ItemList? Find(DependencyObject node)
    {
        if (node is ItemList list)
        {
            return list;
        }

        var count = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            if (Find(Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(node, i)) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
#endif
