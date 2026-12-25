#if DEBUG
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-13950] Debug only: the inline check. <c>Themia.exe --check inline &lt;out.txt&gt;</c> draws every widget's inline box
/// open over the state it opens on (the add row, a row's rename, typed words longer than the row, a fence's title, a
/// folder item's name, a search box taking the keys, a search opened on a tool line or on a list's first line, typed in
/// and closed again), one card at a time at the kind's min, natural and max, off-screen
/// as <c>--render widget</c> does; measures every text, glyph, picture, row and list viewport in the card at rest and open
/// (<see cref="Collect"/>), and judges them by <see cref="InlineFit.Judge"/>: the box is the box of the words it stands
/// in for and nothing else moves, grows or goes. [S-15793] The box's text is in its words' type (face, size, weight), and
/// where it holds their very words (a rename, a title) it inks them where they inked, measured on the card's pixels
/// (<see cref="InlineFit.Inked"/>); the boxes open are drawn again in a design font that is not Segoe UI's (the serif) (WR-111).
/// Writes one line per case (none: "ok", else FAIL and its findings), PASS or FAIL.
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

        // [S-20232] [S-20237] The calendar and a note: typed in, their body is another list, so it is not judged as a filter.
        ("calendar", null, "sample", "search", Judged.Open),
        ("calendar", null, "sample", "searchClosed", Judged.Closed),
        ("notes", null, "sample", "search", Judged.Open),
        ("notes", null, "sample", "searchClosed", Judged.Closed),
        ("notes", null, "sample", "title", Judged.Open),

        // [S-20451] Every other kind with a head: its title renamed in place (a file list and a calendar name what
        // they show: no rename), its search where it has one. A state the kind's own preview does not list is driven on its head (HeadState).
        ("clipboard", null, "sample", "search", Judged.Open),
        ("clipboard", null, "sample", "searching", Judged.Filters),
        ("clipboard", null, "sample", "searchClosed", Judged.Closed),
        ("clipboard", null, "sample", "title", Judged.Open),
        ("notifications", null, "sample", "search", Judged.Open),
        ("notifications", null, "sample", "searching", Judged.Filters),
        ("notifications", null, "sample", "searchClosed", Judged.Closed),
        ("notifications", null, "sample", "title", Judged.Open),
        ("rss", null, "sample", "search", Judged.Open),
        ("rss", null, "sample", "searchClosed", Judged.Closed),
        ("rss", null, "sample", "title", Judged.Open),
        ("recentFiles", null, "sample", "search", Judged.Open),
        ("recentFiles", null, "sample", "searchClosed", Judged.Closed),
        ("fileQuery", null, "sample", "search", Judged.Open),
        ("fileQuery", null, "sample", "searchClosed", Judged.Closed),
        ("calendarWeek", null, "sample", "search", Judged.Open),
        ("calendarStrip", null, "sample", "search", Judged.Open),
        ("calendarDay", null, "sample", "search", Judged.Open),
        ("calendarYear", null, "sample", "search", Judged.Open),
        ("calendarAgenda", null, "sample", "search", Judged.Open),
        ("scratchpad", null, "sample", "title", Judged.Open),
        ("bluetooth", null, "sample", "title", Judged.Open),
        ("deviceBatteries", null, "sample", "title", Judged.Open),
        ("drives", null, "sample", "title", Judged.Open),
        ("networkAdapters", null, "sample", "title", Judged.Open),
        ("topProcesses", null, "sample", "title", Judged.Open),
        ("screenTimeApps", null, "sample", "title", Judged.Open),
        ("mixer", null, "sample", "title", Judged.Open),
        ("weatherForecast", null, "sample", "title", Judged.Open),
        ("habitTracker", null, "sample", "title", Judged.Open),

        // [S-23701] The header's title in every form it has (HeaderSizes): alone, with a glyph, a place, a caption, in the middle and at the end.
        ("header", null, "sample", "renaming", Judged.Open),
        ("header", null, "plain", "renamingPlain", Judged.Open),
        ("header", null, "placed", "renamingPlaced", Judged.Open),
        ("header", null, "captioned", "renamingCaptioned", Judged.Open),
        ("header", null, "untitled", "renamingUntitled", Judged.Open),
        ("header", null, "centred", "renamingCentred", Judged.Open),
        ("header", null, "ended", "renamingEnded", Judged.Open),

        // [S-3850] The add row on the card's foot with none, a few and more rows than fit, and under a section (WR-110).
        ("tasks", null, "few", "few", Judged.Rests),
        ("tasks", null, "empty", "empty", Judged.Rests),
        ("tasks", null, "done", "done", Judged.Rests),
        ("habitTracker", null, "few", "few", Judged.Rests),
        ("habitTracker", null, "empty", "empty", Judged.Rests),
    ];

    /// <summary>[S-23701] The boxes that give the header each of its forms, beside its min, natural and max: the lists' bar, a heading of one line, of two, a tall one, a narrow one.</summary>
    private static readonly CheckedSize[] HeaderSizes =
        [new("bar", 300, 30), new("narrow bar", 80, 30), new("60 high", 300, 60), new("two lines", 200, 90), new("tall", 600, 200), new("narrow", 100, 60)];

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
        "<out.txt> [--kinds a,b] [--raster 100]",
        """
        every widget's inline box (add row, rename, title, search) open over its rest state at min, natural and max: a finding
        per part that moved, grew or went, PASS or FAIL [S-13950]; --raster 100: drawn at 100 % whatever the display's scale [S-2377]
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
            var window = RenderRaster.MakeWindow(harness, "Themia inline check", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            RenderRaster.Show(window, Width, Height);

            // The sample machine: this PC's processes, adapters and drives move between the two drawings.
            harness.UseServices(sampleMachine: true);
            var host = harness.CardHost();

            // [S-15793] The design's own font, then a serif one (WR-111): the platform's box draws a face its own way.
            var serif = harness.Design.Clone();
            serif.FontFamily = DesignLook.SerifFont;
            var only = run.Option("--kinds")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
            foreach (var (name, styleName, rest, open, how, look) in Cases.Select(c => (c.Kind, c.Style, c.AtRest, c.Open, c.How, (DesignState?)null))
                .Concat(Cases.Where(c => c.How == Judged.Open).Select(c => (c.Kind, c.Style, c.AtRest, c.Open, c.How, (DesignState?)serif))))
            {
                if (only is not null && !only.Contains(name))
                {
                    continue;
                }

                DesignApplier.Apply(look ?? harness.Design);
                if (!ModuleCatalog.TryFind(name, out var picked))
                {
                    report.Fail($"{name}: no such kind");
                    findingCount++;
                    continue;
                }

                var kind = picked.Id;
                int? style = styleName is not null && WidgetStyles.Find(kind, styleName) is { } found ? found.Value : null;
                foreach (var tier in SizeFit.CheckedAt(SizeFit.Of(kind, style)).Concat(name == "header" && look is null ? HeaderSizes : []))
                {
                    var label = $"{name}{(styleName is null ? string.Empty : "/" + styleName)} {open} {tier.Name}{(look is null ? string.Empty : " [serif]")}";
                    var before = await DrawAsync(page, host, kind, style, tier, rest).ConfigureAwait(true);
                    var after = await DrawAsync(page, host, kind, style, tier, open).ConfigureAwait(true);
                    IReadOnlyList<string> findings = (how, after.Box) switch
                    {
                        (Judged.Closed or Judged.Rests, not null) => ["a box is still open"],
                        // [S-23703] A box with no word in it (a header's glyph alone) has nothing to type over.
                        (Judged.Open, null) when !before.Parts.Any(p => p.Key.StartsWith(TextKey, StringComparison.Ordinal)) => [],
                        (Judged.Open or Judged.Filters, null) => ["no box is open"],
                        _ => [.. InlineFit.Judge(before.Card, after.Card, after.Box, before.Parts, after.Parts, filters: how == Judged.Filters), .. Inked(before, after), .. Hinted(before, after)],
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

    /// <summary>
    /// [S-15793] A box holding its words' very text (a rename, a title) inks them where the words inked at rest (WR-111): the
    /// ink's edges in the words' box at rest and in the box open, on the card's pixels; null where the box holds other words.
    /// </summary>
    private static IEnumerable<string> Inked(Drawn rest, Drawn open)
    {
        if (open is not { Box: { } box, BoxText: { Length: > 0 } text, Pixels: { } openPixels } || rest.Pixels is not { } restPixels
            || rest.Parts.FirstOrDefault(p => p.Key == TextKey + text) is not { Width: > 0 } words || rest.Trimmed.Contains(words.Key))
        {
            yield break;
        }

        var large = words.Type is { } type && type.Size >= FamilyType.Title.FontSize;
        var across = large && openPixels.Scale != Math.Round(openPixels.Scale);
        if (InkOf(restPixels, words) is { } was && InkOf(openPixels, box) is { } now && InlineFit.Inked(was, now, 1 / openPixels.Scale, large ? (was.Right - was.Left) * 0.015 : 0, across) is { } finding)
        {
            yield return finding;
        }
    }

    /// <summary>
    /// [S-15793] An empty box's hint (WR-111): in a list's foot (the add row) it is the row's own words, and a hint that is the
    /// very words the box stands in for inks them where they inked at rest, on the card's pixels: a click changes nothing but
    /// the caret.
    /// </summary>
    private static IEnumerable<string> Hinted(Drawn rest, Drawn open)
    {
        if (open is not { Box: { } box, Hint: { Length: > 0 } hint })
        {
            yield break;
        }

        // The words the box stands in for: the text drawn at rest and not open that the box covers most.
        var shown = open.Parts.Select(p => p.Key).ToHashSet(StringComparer.Ordinal);
        var covered = rest.Parts
            .Where(p => p.Key.StartsWith(TextKey, StringComparison.Ordinal) && !shown.Contains(p.Key) && p.Overlap(box) > 0)
            .OrderByDescending(p => p.Overlap(box))
            .ToList();
        if (covered.Count == 0)
        {
            yield break;
        }

        var words = covered[0];
        var said = words.Key[TextKey.Length..];
        var footed = rest.Parts.Any(p => p.Key.StartsWith(InlineFit.FootKey, StringComparison.Ordinal) && p.Overlap(box) > 0);
        if (footed && InlineFit.Hinted(said, hint) is { } other)
        {
            yield return other;
        }

        if (said == hint && !rest.Trimmed.Contains(words.Key) && rest.Pixels is { } restPixels && open.Pixels is { } openPixels
            && InkOf(restPixels, words, CaretRoom) is { } was && InkOf(openPixels, box, CaretRoom) is { } now && InlineFit.Inked(was, now, 1 / openPixels.Scale) is { } finding)
        {
            yield return "its hint: " + finding;
        }
    }

    /// <summary>
    /// The empty box's caret stands on its hint's first edge, as tall as the face's line (under most of a box's height in some
    /// faces, so no column of its own to tell by): that much of the words' and the hint's left edge is left out of both.
    /// </summary>
    private const double CaretRoom = 2;

    /// <summary>What a text's key starts with (<see cref="KeyOf"/>).</summary>
    private const string TextKey = "text ";

    /// <summary>The card's pixels: premultiplied BGRA rows, and device pixels per DIP.</summary>
    private sealed record Pixels(byte[] Bgra, int Width, int Height, double Scale);

    /// <summary>What a card drew: its size, its parts, its open box and the box's text (null where it is wider than the box), and its pixels.</summary>
    /// <param name="Trimmed">The texts cut with their ellipsis (the box holds their whole words, which ink further) or struck
    /// through (a done item's line, which the box does not draw): their ink is not the box's to match.</param>
    /// <param name="Hint">What the open box says while it is empty (its placeholder); null where it holds text or says nothing.</param>
    private sealed record Drawn((double Width, double Height) Card, List<InlinePart> Parts, InlinePart? Box, string? BoxText, Pixels? Pixels, HashSet<string> Trimmed, string? Hint = null);

    /// <summary>
    /// The edges of the ink inside <paramref name="part"/>'s box (pixels standing off the box's commonest colour), in DIPs; the
    /// caret left out (a column inked down most of the box's height), and the first <paramref name="skipLeft"/> DIPs of the box.
    /// Null where nothing is inked.
    /// </summary>
    private static InkEdges? InkOf(Pixels pixels, InlinePart part, double skipLeft = 0)
    {
        var x0 = Math.Max(0, (int)Math.Floor((part.X + skipLeft) * pixels.Scale));
        var y0 = Math.Max(0, (int)Math.Floor(part.Y * pixels.Scale));
        var x1 = Math.Min(pixels.Width, (int)Math.Ceiling((part.X + part.Width) * pixels.Scale));
        var y1 = Math.Min(pixels.Height, (int)Math.Ceiling((part.Y + part.Height) * pixels.Scale));
        if (x1 <= x0 || y1 <= y0)
        {
            return null;
        }

        int Shade(int x, int y)
        {
            var i = ((y * pixels.Width) + x) * 4;
            return (pixels.Bgra[i] + (2 * pixels.Bgra[i + 1]) + pixels.Bgra[i + 2] + pixels.Bgra[i + 3]) / 5;
        }

        var ground = Enumerable.Range(y0, y1 - y0).SelectMany(y => Enumerable.Range(x0, x1 - x0).Select(x => Shade(x, y)))
            .GroupBy(v => v).MaxBy(g => g.Count())!.Key;
        const int InkStep = 40;
        int? left = null, top = null, right = null, bottom = null;
        for (var x = x0; x < x1; x++)
        {
            var rows = Enumerable.Range(y0, y1 - y0).Where(y => Math.Abs(Shade(x, y) - ground) > InkStep).ToList();
            if (rows.Count == 0 || rows.Count >= 0.85 * (y1 - y0))
            {
                continue;
            }

            left ??= x;
            right = x;
            top = Math.Min(top ?? int.MaxValue, rows[0]);
            bottom = Math.Max(bottom ?? int.MinValue, rows[^1]);
        }

        return left is { } l && top is { } t && right is { } r && bottom is { } b
            ? new InkEdges(l / pixels.Scale, t / pixels.Scale, (r + 1) / pixels.Scale, (b + 1) / pixels.Scale)
            : null;
    }

    /// <summary>[S-20451] The states a head has on every kind.</summary>
    private static readonly string[] HeadStates = ["title", "search", "searchClosed"];

    /// <summary>
    /// [S-20451] Bring <paramref name="card"/>'s head to <paramref name="state"/> through the head itself, for a kind whose
    /// preview does not list it. Without the keys, as the kinds' own: a render's cards each show their box.
    /// </summary>
    private static void HeadState(WidgetCard card, string state)
    {
        if (Find<HeadFrame>(card) is not { } frame)
        {
            return;
        }

        if (state == "title")
        {
            frame.Rename();
            return;
        }

        frame.Head.OpenSearch(string.Empty, takeKeys: false);
        if (state == "searchClosed")
        {
            frame.Head.CloseSearch();
        }
    }

    /// <summary>One card of <paramref name="kind"/> at <paramref name="tier"/> in <paramref name="state"/>: its size, its parts and its open box.</summary>
    private static async Task<Drawn> DrawAsync(
        Canvas page, NoticeRender.RenderCardHost host, WidgetId kind, int? style, CheckedSize tier, string state)
    {
        var cards = new List<WidgetCard>();
        host.FixtureState = HeadStates.Contains(state) ? "sample" : state;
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

            var preview = card.View as IWidgetPreviewState;
            var onHead = HeadStates.Contains(state) && preview?.PreviewStates.Contains(state) != true;
            if (preview is not null)
            {
                await preview.ShowPreviewStateAsync(onHead ? "sample" : state).ConfigureAwait(true);
            }

            if (onHead)
            {
                await RenderHarness.SettleAsync(page, what).ConfigureAwait(true);
                HeadState(card, state);
            }

            await RenderHarness.SettleAsync(page, what).ConfigureAwait(true);
            card.UpdateLayout();
            var (parts, box, trimmed) = Collect(card);
            // The box's words unselected for the pixels (a rename opens with them all selected): their ink, not the highlight.
            if (Find<TextBox>(card) is { SelectionLength: > 0 } selected)
            {
                selected.Select(selected.Text.Length, 0);
                card.UpdateLayout();
            }

            var bitmap = new RenderTargetBitmap();
            await bitmap.RenderAsync(card);
            var bgra = (await bitmap.GetPixelsAsync()).ToArray();
            var pixels = card.ActualWidth > 0 ? new Pixels(bgra, bitmap.PixelWidth, bitmap.PixelHeight, bitmap.PixelWidth / card.ActualWidth) : null;
            // A box whose words are wider than it scrolls them to its caret at their end: another stretch of them than the words show.
            var open = Find<TextBox>(card);
            var whole = open is not null && !Wider(open) ? open.Text : null;
            var hint = open is { Text.Length: 0, PlaceholderText.Length: > 0 } ? open.PlaceholderText : null;
            return new Drawn((card.ActualWidth, card.ActualHeight), parts, box, whole, pixels, trimmed, hint);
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
    /// <summary>Whether <paramref name="box"/>'s words in its type are wider than it.</summary>
    private static bool Wider(TextBox box)
    {
        var words = new TextBlock { Text = box.Text, FontFamily = box.FontFamily, FontSize = box.FontSize, FontWeight = box.FontWeight, CharacterSpacing = box.CharacterSpacing };
        words.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return words.DesiredSize.Width > box.ActualWidth;
    }

    /// <summary>The first shown <typeparamref name="T"/> under <paramref name="node"/>, or null.</summary>
    private static T? Find<T>(DependencyObject node)
        where T : DependencyObject
    {
        if (node is UIElement { Visibility: not Visibility.Visible })
        {
            return null;
        }

        if (node is T found)
        {
            return found;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            if (Find<T>(VisualTreeHelper.GetChild(node, i)) is { } inner)
            {
                return inner;
            }
        }

        return null;
    }

    private static (List<InlinePart> Parts, InlinePart? Box, HashSet<string> Trimmed) Collect(WidgetCard card)
    {
        var parts = new List<InlinePart>();
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        var trimmed = new HashSet<string>(StringComparer.Ordinal);
        InlinePart? box = null;
        if (card.View is DependencyObject view)
        {
            Walk(card, view, parts, seen, trimmed, ref box, listed: false);
        }

        return (parts, box, trimmed);
    }

    private static void Walk(WidgetCard card, DependencyObject node, List<InlinePart> parts, Dictionary<string, int> seen, HashSet<string> trimmed, ref InlinePart? box, bool listed)
    {
        if (node is UIElement { Visibility: not Visibility.Visible })
        {
            return;
        }

        // The box: a text box, or the one search box whole (the line's magnifier is the line's own).
        if (node is TextBox or AutoSuggestBox or SearchBox)
        {
            box ??= Place(card, (FrameworkElement)node, "box", listed) with
            {
                Type = node is TextBox text ? TypeOf(text.FontFamily, text.FontSize, text.FontWeight.Weight) : null,
                Align = (node as TextBox)?.TextAlignment switch { TextAlignment.Center => ContentAlign.Center, TextAlignment.Right => ContentAlign.Right, _ => ContentAlign.Left },
            };
            return;
        }

        if (node is FrameworkElement { ActualWidth: > 0, ActualHeight: > 0 } element && KeyOf(element) is { } key)
        {
            // A list's parts are counted apart from the parts round it: a search showing fewer rows renumbers the rows only.
            var counted = listed ? "listed " + key : key;
            var n = seen.GetValueOrDefault(counted);
            seen[counted] = n + 1;
            var part = Place(card, element, n == 0 ? key : $"{key} #{n + 1}", listed) with
            {
                Type = element is TextBlock words ? TypeOf(words.FontFamily, words.FontSize, words.FontWeight.Weight) : null,
            };
            parts.Add(part);
            if (element is TextBlock { IsTextTrimmed: true } or TextBlock { TextDecorations: not Windows.UI.Text.TextDecorations.None })
            {
                trimmed.Add(part.Key);
            }
        }

        // A glyph is one part: the text block a font icon draws it with is not another (the head's button would lose its magnifier
        // to the cross).
        if (node is FontIcon)
        {
            return;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            Walk(card, VisualTreeHelper.GetChild(node, i), parts, seen, trimmed, ref box, listed || Lists(node));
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
        TextBlock { Text.Length: > 0 } text => TextKey + text.Text,

        // The head's button, magnifier or cross: the same part in the same place.
        FontIcon { Name: InlineFit.SearchName } => InlineFit.SearchKey,
        FontIcon { Glyph.Length: > 0 } glyph => $"glyph {(int)glyph.Glyph[0]:X4}",
        Image => "picture",
        RowBlock => InlineFit.RowKey,

        // A list's viewport: a list cut shorter (its last row no longer shown) is a shift too.
        ScrollViewer => InlineFit.ScrollKey,

        // A list's foot, its add row: a filtering search may move it up under the last row, never drop it.
        { Name: InlineFit.FootName } => InlineFit.FootKey,
        _ => null,
    };

    /// <summary>[S-15793] A text's type: the face DirectWrite draws for its family at its size, its size and weight.</summary>
    private static InlineType TypeOf(FontFamily? family, double size, int weight) => new(InkMeter.FaceOf(family?.Source, size), size, weight);

    private static InlinePart Place(WidgetCard card, FrameworkElement element, string key, bool listed)
    {
        var at = element.TransformToVisual(card).TransformPoint(new Windows.Foundation.Point(0, 0));

        // A text held at its box's middle or end says the box of its letters' width from the box's left edge: its box is the one it was given.
        if (element is TextBlock { TextAlignment: TextAlignment.Center or TextAlignment.Right, HorizontalAlignment: HorizontalAlignment.Stretch, Parent: PlacedPanel }
            && LayoutInformation.GetLayoutSlot(element) is { Width: > 0 } slot)
        {
            var from = ((UIElement)element.Parent).TransformToVisual(card).TransformPoint(new Windows.Foundation.Point(slot.X, slot.Y));
            return new InlinePart(key, from.X, at.Y, slot.Width, element.ActualHeight, listed);
        }

        return new InlinePart(key, at.X, at.Y, element.ActualWidth, element.ActualHeight, listed);
    }
}
#endif
