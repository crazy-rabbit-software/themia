#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-13950] Debug only: the inline check. <c>Themia.exe --check inline &lt;out.txt&gt;</c> draws every widget's inline box
/// open over the state it opens on (the add row, a row's rename, typed words longer than the row, a fence's title, a
/// folder item's name, a search box taking the keys, a search opened on a tool line or on a list's first line, typed in
/// and closed again), one card at a time at the kind's min, natural and max, off-screen
/// as <c>--render widget</c> does; measures every text, glyph, picture, row and list viewport in the card at rest and open
/// (<see cref="Collect"/>), and judges them by <see cref="InlineFit.Judge"/>: the box is the box of the words it stands
/// in for and nothing else moves, grows or goes. Writes one line per case (none: "ok", else FAIL and its findings), PASS or FAIL.
/// </summary>
internal static class InlineCheckRender
{
    private const string Scope = "inline-check";

    /// <summary>
    /// Every inline input a widget has, by the render state that opens it over its rest state, and how it is judged: Open (a
    /// box stands open), Closed (opened, typed in and closed again: no box, nothing moved), Filters (a search over a list:
    /// the list's rows say other things, never stand elsewhere, <see cref="InlineFit.Judge"/>). Not here: a desktop icon's
    /// rename box, which is Explorer's own (wider than the name and over the icons below, [S-5607]: it moves nothing, but
    /// it is not the name's box).
    /// </summary>
    private static readonly (string Kind, string? Style, string AtRest, string Open, Judged How)[] Cases =
    [
        ("tasks", null, "sample", "adding", Judged.Open),
        ("tasks", null, "sample", "typing", Judged.Open),
        ("tasks", null, "sample", "renaming", Judged.Open),
        ("habitTracker", null, "sample", "adding", Judged.Open),
        ("habitTracker", null, "sample", "typing", Judged.Open),
        ("habitTracker", null, "sample", "renaming", Judged.Open),
        ("folder", null, "sample", "renaming", Judged.Open),
        ("folder", "details", "sample", "renaming", Judged.Open),
        ("folder", "grid", "sample", "renaming", Judged.Open),
        ("fence", null, "sample", "title", Judged.Open),

        // [S-13950] [S-18803] The head's search (root [S-18800]) on every kind that has a head: open in the title's place,
        // typed in (the items filter), closed again; and its title renamed in place where the kind lets it.
        ("fence", null, "sample", "search", Judged.Open),
        ("fence", null, "sample", "searching", Judged.Filters),
        ("fence", null, "sample", "searchClosed", Judged.Closed),
        ("folder", null, "sample", "search", Judged.Open),
        ("folder", null, "sample", "searching", Judged.Filters),
        ("folder", null, "sample", "searchClosed", Judged.Closed),
        ("contacts", null, "sample", "search", Judged.Open),
        ("contacts", null, "sample", "searching", Judged.Filters),
        ("contacts", null, "sample", "searchClosed", Judged.Closed),
        ("email", null, "sample", "search", Judged.Open),
        ("email", null, "sample", "searching", Judged.Filters),
        ("email", null, "sample", "searchClosed", Judged.Closed),
        ("tasks", null, "sample", "search", Judged.Open),
        ("tasks", null, "sample", "searching", Judged.Filters),
        ("tasks", null, "sample", "searchClosed", Judged.Closed),
        ("contacts", null, "sample", "title", Judged.Open),
        ("email", null, "sample", "title", Judged.Open),
        ("tasks", null, "sample", "title", Judged.Open),

        // [S-3850] The add row on the card's foot with none, a few and more rows than fit, and under a section (WR-110).
        ("tasks", null, "few", "few", Judged.Rests),
        ("tasks", null, "empty", "empty", Judged.Rests),
        ("tasks", null, "done", "done", Judged.Rests),
        ("habitTracker", null, "few", "few", Judged.Rests),
        ("habitTracker", null, "empty", "empty", Judged.Rests),
    ];

    /// <summary>How a case is judged.</summary>
    private enum Judged
    {
        /// <summary>A box stands open: it is its words' box, nothing else moved.</summary>
        Open,

        /// <summary>A search over a list stands open: round the list nothing moved, the list's rows stand on their places.</summary>
        Filters,

        /// <summary>Opened, typed in and closed: no box, nothing moved.</summary>
        Closed,

        /// <summary>A state with no box at all, drawn twice: nothing moved, its list's foot on the card's foot ([S-3850]).</summary>
        Rests,
    }

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "inline",
        "<out.txt>",
        """
        every widget's inline box (add row, rename, title, search) open over its rest state at min, natural and max: a finding
        per part that moved, grew or went, PASS or FAIL [S-13950]
        """,
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        var findingCount = 0;
        try
        {
            const double Width = 1300, Height = 1100;
            var page = new Canvas { Width = Width, Height = Height };
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var window = harness.MakeWindow("Themia inline check", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            window.Show(Width, Height);
            ConfirmFlyout.RenderInWindow = true;
            harness.UseServices(sampleMachine: false);
            var host = harness.CardHost();

            foreach (var (name, styleName, rest, open, how) in Cases)
            {
                if (!ModuleCatalog.TryFind(name, out var picked))
                {
                    report.Fail($"{name}: no such kind");
                    findingCount++;
                    continue;
                }

                var kind = picked.Id;
                int? style = styleName is not null && WidgetStyles.Find(kind, styleName) is { } found ? found.Value : null;
                foreach (var tier in SizeFit.CheckedAt(SizeFit.Of(kind, style)))
                {
                    var label = $"{name}{(styleName is null ? string.Empty : "/" + styleName)} {open} {tier.Name}";
                    var before = await DrawAsync(page, host, kind, style, tier, rest).ConfigureAwait(true);
                    var after = await DrawAsync(page, host, kind, style, tier, open).ConfigureAwait(true);
                    IReadOnlyList<string> findings = (how, after.Box) switch
                    {
                        (Judged.Closed or Judged.Rests, not null) => ["a box is still open"],
                        (Judged.Open or Judged.Filters, null) => ["no box is open"],
                        _ => InlineFit.Judge(before.Card, after.Card, after.Box, before.Parts, after.Parts, filters: how == Judged.Filters),
                    };
                    findingCount += findings.Count;
                    if (findings.Count == 0)
                    {
                        report.Say($"{label}: ok");
                    }
                    else
                    {
                        report.Fail($"{label}: {string.Join("; ", findings)}");
                    }
                }
            }

            report.Say($"inline-check: {findingCount} findings");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>One card of <paramref name="kind"/> at <paramref name="tier"/> in <paramref name="state"/>: its size, its parts and its open box.</summary>
    private static async Task<((double Width, double Height) Card, List<InlinePart> Parts, InlinePart? Box)> DrawAsync(
        Canvas page, NoticeRender.RenderCardHost host, WidgetId kind, int? style, CheckedSize tier, string state)
    {
        var cards = new List<WidgetCard>();
        host.FixtureState = state;
        try
        {
            WidgetRender.Place(page, host, kind, style, [tier], cards);
            var what = $"{kind.Value} {state} {tier.Width:0}x{tier.Height:0}";
            await RenderHarness.SettleAsync(page, what).ConfigureAwait(true);
            var card = cards[0];
            if (card.ShowsSetup)
            {
                card.RunForPreview();
            }

            if (card.View is IWidgetPreviewState preview)
            {
                await preview.ShowPreviewStateAsync(state).ConfigureAwait(true);
            }

            await RenderHarness.SettleAsync(page, what).ConfigureAwait(true);
            card.UpdateLayout();
            var (parts, box) = Collect(card);
            return ((card.ActualWidth, card.ActualHeight), parts, box);
        }
        finally
        {
            foreach (var card in cards)
            {
                card.Detach();
            }

            page.Children.Clear();
        }
    }

    /// <summary>
    /// Every text, glyph, picture, row and list viewport drawn in the card's view, by what it is and says (numbered where that repeats),
    /// with its box in the card; and the open text or search box, whose own parts are its and not counted.
    /// </summary>
    private static (List<InlinePart> Parts, InlinePart? Box) Collect(WidgetCard card)
    {
        var parts = new List<InlinePart>();
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        InlinePart? box = null;
        if (card.View is DependencyObject view)
        {
            Walk(card, view, parts, seen, ref box, listed: false);
        }

        return (parts, box);
    }

    private static void Walk(WidgetCard card, DependencyObject node, List<InlinePart> parts, Dictionary<string, int> seen, ref InlinePart? box, bool listed)
    {
        if (node is UIElement { Visibility: not Visibility.Visible })
        {
            return;
        }

        // The box: a text box, or the one search box whole (the line's magnifier is the line's own).
        if (node is TextBox or AutoSuggestBox or SearchBox)
        {
            box ??= Place(card, (FrameworkElement)node, "box", listed);
            return;
        }

        if (node is FrameworkElement { ActualWidth: > 0, ActualHeight: > 0 } element && KeyOf(element) is { } key)
        {
            // A list's parts are counted apart from the parts round it: a search showing fewer rows renumbers the rows only.
            var counted = listed ? "listed " + key : key;
            var n = seen.GetValueOrDefault(counted);
            seen[counted] = n + 1;
            parts.Add(Place(card, element, n == 0 ? key : $"{key} #{n + 1}", listed));
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            Walk(card, VisualTreeHelper.GetChild(node, i), parts, seen, ref box, listed || Lists(node));
        }
    }

    /// <summary>
    /// [S-13950] What a search filters: a list's viewport, the item base's list, a kit list (its add row its foot, which follows
    /// its last row), or a part a view names as its items' area (<see cref="InlineFit.ListName"/>, a fence's icon cells).
    /// </summary>
    private static bool Lists(DependencyObject node)
        => node is ScrollViewer or Themia.Sdk.WinUI.Items.ItemList or KitList || node is FrameworkElement { Name: InlineFit.ListName };

    private static string? KeyOf(FrameworkElement element) => element switch
    {
        TextBlock { Text.Length: > 0 } text => $"text {text.Text}",
        FontIcon { Glyph.Length: > 0 } glyph => $"glyph {(int)glyph.Glyph[0]:X4}",
        Image => "picture",
        RowBlock => InlineFit.RowKey,

        // A list's viewport: a list cut shorter (its last row no longer shown) is a shift too.
        ScrollViewer => InlineFit.ScrollKey,

        // A list's foot, its add row: a filtering search may move it up under the last row, never drop it.
        { Name: InlineFit.FootName } => InlineFit.FootKey,
        _ => null,
    };

    private static InlinePart Place(WidgetCard card, FrameworkElement element, string key, bool listed)
    {
        var at = element.TransformToVisual(card).TransformPoint(new Windows.Foundation.Point(0, 0));
        return new InlinePart(key, at.X, at.Y, element.ActualWidth, element.ActualHeight, listed);
    }
}
#endif
