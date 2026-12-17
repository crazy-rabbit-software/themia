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
/// PASS or FAIL.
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
        on the UI thread, PASS or FAIL [S-16639]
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

            if (!ModuleCatalog.TryFind(Kind, out var picked))
            {
                report.Fail($"{Kind}: no such kind");
                return await report.FinishAsync().ConfigureAwait(true);
            }

            var tiers = SizeFit.CheckedAt(SizeFit.Of(picked.Id, null));
            var tier = tiers.FirstOrDefault(t => t.Name == "natural") is { Width: > 0 } natural ? natural : tiers[0];
            host.FixtureState = State;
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
            report.Expect(list.Items.Count >= 300 && held > 0 && held < list.Items.Count, $"the list has far more items ({list.Items.Count}) than its card holds ({held})");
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
