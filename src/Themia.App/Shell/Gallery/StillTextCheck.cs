#if DEBUG
using System.Diagnostics;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23547] Debug only: a widget's text that is written in where it is read (a note) stands still. Every character's place is measured in the
/// card at rest, with the keys and the caret in the text, after a letter typed and taken back, and at rest again: from the top and scrolled,
/// at several sizes, in both themes, a serif, at a larger text size and without a title bar. Then the design changed while it stands, and the
/// time a long note takes.
/// </summary>
internal static class StillTextCheck
{
    private const string Name = "still-text";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "still-text",
        "<out.txt> [--long]",
        "a note's text at rest, with the keys in it, typed in and at rest again: no character moves, at several sizes and designs, PASS or FAIL [S-23547]",
        run => RunAsync(run, run.PathArg(0)));

    /// <summary>How a card is drawn: a change of the harness' design, and whether its title bar stands.</summary>
    private readonly record struct Look(string Name, Action<DesignState>? Change = null, bool Bar = true);

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Name, outPath);
        try
        {
            var page = new Canvas { Width = 1300, Height = 1000 };
            var elsewhere = new Button { Content = "elsewhere" };
            Canvas.SetTop(elsewhere, 960);
            page.Children.Add(elsewhere);
            var cards = new Canvas();
            page.Children.Add(cards);
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var window = RenderRaster.MakeWindow(harness, "Themia still text", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            RenderRaster.Show(window, 1300, 1000);
            harness.UseServices(sampleMachine: true);

            (double, double)[] sizes = [(300, 230), (110, 100), (160, 90), (200, 420), (640, 300), (1000, 800)];
            Look[] looks =
            [
                new("light", static d => d.Theme = AppTheme.Light),
                new("dark", static d => d.Theme = AppTheme.Dark),
                new("serif", static d => d.FontFamily = DesignLook.SerifFont),
                new("large text", static d => d.FontScale = 1.5),
                new("no title bar", Bar: false),
            ];
            var plain = harness.Design;
            foreach (var look in run.Has("--long") ? [] : looks)
            {
                foreach (var size in look.Name switch { "light" => sizes, "large text" => [(300, 230), (640, 300)], _ => sizes[..3] })
                {
                    foreach (var state in new[] { "sample", "marks", "long", "empty" })
                    {
                        var design = plain.Clone();
                        look.Change?.Invoke(design);
                        DesignApplier.Apply(design);
                        var host = new NoticeRender.RenderCardHost(harness.Ticker) { Design = design, FixtureState = state };
                        var label = $"{state} {size.Item1:0}x{size.Item2:0} {look.Name}";
                        await OneAsync(report, cards, host, new CheckedSize(state, size.Item1, size.Item2), state, look.Bar, elsewhere, label).ConfigureAwait(true);
                    }
                }
            }

            await FollowsAsync(report, cards, harness, plain).ConfigureAwait(true);
            await LongAsync(report, cards, harness, plain).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static async Task<(WidgetCard Card, RichEditBox Text)?> StandAsync(Canvas page, IWidgetCardHost host, CheckedSize size, string state, bool bar, string label)
    {
        var made = new List<WidgetCard>();
        WidgetRender.Place(page, host, new WidgetId("notes"), null, [size], made);
        var card = made[0];
        if (!bar && card.Model.Config is IHeaded headed)
        {
            headed.Head.Place = HeadPlace.Hidden;
            card.ApplyConfig();
        }

        await RenderHarness.SettleAsync(page, label).ConfigureAwait(true);
        await ((IWidgetPreviewState)card.View).ShowPreviewStateAsync(state).ConfigureAwait(true);
        await RenderHarness.SettleAsync(page, label).ConfigureAwait(true);
        return Find<RichEditBox>(card) is { } text ? (card, text) : null;
    }

    private static async Task OneAsync(CheckReport report, Canvas page, IWidgetCardHost host, CheckedSize size, string state, bool bar, Control elsewhere, string label)
    {
        if (await StandAsync(page, host, size, state, bar, label).ConfigureAwait(true) is not { } stood)
        {
            report.Fail($"{label}: no text stands");
            page.Children.Clear();
            return;
        }

        var (card, box) = stood;
        try
        {
            var failures = new List<string>();
            foreach (var scrolled in new[] { false, true })
            {
                elsewhere.Focus(FocusState.Programmatic);
                if (Find<ScrollViewer>(box) is not { } scroll || (scrolled && scroll.ScrollableHeight < 1))
                {
                    continue;
                }

                if (scrolled)
                {
                    scroll.ChangeView(null, Math.Round(scroll.ScrollableHeight / 2), null, disableAnimation: true);
                }

                await RenderSettle.IdleAsync().ConfigureAwait(true);
                box.Document.GetText(TextGetOptions.None, out var before);
                var rest = Places(card, box);
                var drawn = Drawn(box);
                var caret = Seen(card, box, rest);
                void Same(string when, int upTo = int.MaxValue)
                {
                    var now = Places(card, box);
                    var moved = Enumerable.Range(0, Math.Min(Math.Min(rest.Count, now.Count), upTo)).Where(i => Math.Abs(rest[i].X - now[i].X) > 0.01 || Math.Abs(rest[i].Y - now[i].Y) > 0.01).ToList();
                    if (moved.Count > 0 || (upTo == int.MaxValue && now.Count != rest.Count))
                    {
                        failures.Add($"{(scrolled ? "scrolled, " : string.Empty)}{when}: {moved.Count} of {rest.Count} moved{(moved.Count > 0 ? $", character {moved[0]} from {rest[moved[0]]} to {now[moved[0]]}" : string.Empty)}");
                    }
                }

                // An empty note's hint stands where the first letter will: measured on a letter, the control says nothing true of an empty text.
                double? hinted = state == "empty" && Find<TextBlock>(box) is { ActualHeight: > 0 } hint
                    ? hint.TransformToVisual(card).TransformPoint(default).Y + hint.Padding.Top + hint.BaselineOffset : null;

                // As a click does: the keys and the caret at once.
                box.Focus(FocusState.Pointer);
                box.Document.Selection.SetRange(caret, caret);
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                Same("with the keys");
                if (Drawn(box) is var focused && focused != drawn)
                {
                    failures.Add($"with the keys it is set as {focused}, at rest as {drawn}");
                }

                // A letter typed moves nothing before its line, and taken back nothing at all.
                box.Document.Selection.TypeText("x");
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                Same("a letter typed", LineStart(before, caret));
                if (hinted is { } stands && Places(card, box)[0].Y is var letter && Math.Abs(stands - letter) > 0.75)
                {
                    failures.Add($"the hint stands at {stands:0.##}, the first letter at {letter:0.##}");
                }

                box.Document.GetRange(caret, caret + 1).SetText(TextSetOptions.None, string.Empty);
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                box.Document.GetText(TextGetOptions.None, out var after);
                if (after != before)
                {
                    failures.Add("the text is another");
                }

                // Its line was drawn by itself, the note whole: both the same.
                if (Drawn(box) is var again && again != drawn)
                {
                    failures.Add($"the line drawn alone is set as {again}, the note as {drawn}");
                }

                Same("the letter taken back");
                elsewhere.Focus(FocusState.Programmatic);
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                Same("at rest again");
            }

            report.Expect(failures.Count == 0, failures.Count == 0 ? label : $"{label}: {string.Join("; ", failures)}");
        }
        finally
        {
            card.Detach();
            page.Children.Clear();
        }
    }

    /// <summary>The theme, the text size and the font changed under a note that stands: its text is drawn as a new one would be.</summary>
    private static async Task FollowsAsync(CheckReport report, Canvas page, RenderHarness harness, DesignState plain)
    {
        var design = plain.Clone();
        design.Theme = AppTheme.Light;
        DesignApplier.Apply(design);
        var host = new NoticeRender.RenderCardHost(harness.Ticker) { Design = design, FixtureState = "marks" };
        if (await StandAsync(page, host, new CheckedSize("marks", 300, 400), "marks", bar: true, "design").ConfigureAwait(true) is not { } stood)
        {
            report.Fail("design: no text stands");
            return;
        }

        var before = Drawn(stood.Text);
        design.Theme = AppTheme.Dark;
        design.FontScale = 1.5;
        design.FontFamily = DesignLook.SerifFont;
        DesignApplier.Apply(design);
        stood.Card.ApplyDesignChange();
        await RenderSettle.IdleAsync().ConfigureAwait(true);
        var after = Drawn(stood.Text);
        stood.Card.Detach();
        page.Children.Clear();

        var fresh = await StandAsync(page, host, new CheckedSize("marks", 300, 400), "marks", bar: true, "design").ConfigureAwait(true);
        var wanted = Drawn(fresh!.Value.Text);
        report.Expect(before != after && after == wanted, $"the design changed under a standing note: {before} to {after}, a new one {wanted}");
        fresh.Value.Card.Detach();
        page.Children.Clear();
        DesignApplier.Apply(plain);
    }

    private static string Drawn(RichEditBox box)
    {
        string At(int i)
        {
            var format = box.Document.GetRange(i, i + 1).CharacterFormat;
            return $"{format.Name} {format.Size:0.##} {format.Weight} {format.ForegroundColor}";
        }

        // Every character's: a line's end too.
        box.Document.GetText(TextGetOptions.None, out var text);
        return $"[{string.Join("; ", Enumerable.Range(0, text.Length).Select(At).Distinct().Order(StringComparer.Ordinal))}; {box.FontSize:0.#}; {Colour(box.Foreground)}; {Colour(Find<TextBlock>(box)?.Foreground)}]";
    }

    private static string Colour(Brush? brush) => brush is SolidColorBrush solid ? solid.Color.ToString() : "no colour";

    /// <summary>[S-1361] Long notes: what showing one takes, and a letter typed in it (its line alone is drawn).</summary>
    private static async Task LongAsync(CheckReport report, Canvas page, RenderHarness harness, DesignState plain)
    {
        DesignApplier.Apply(plain);
        var host = new NoticeRender.RenderCardHost(harness.Ticker) { Design = plain, FixtureState = "sample" };
        var stood = (await StandAsync(page, host, new CheckedSize("sample", 300, 230), "sample", bar: true, "long").ConfigureAwait(true))!.Value;
        foreach (var lines in new[] { 300, 1000, 3000 })
        {
            var text = string.Concat(Enumerable.Range(0, lines / 3).Select(i => $"## Part {i}\r- [ ] A task with a **bold** word in it\rA line of text with `code` and *more* of it.\r"));
            var watch = Stopwatch.StartNew();
            stood.Text.Document.SetText(TextSetOptions.None, text);
            var set = watch.ElapsedMilliseconds;
            await RenderSettle.IdleAsync().ConfigureAwait(true);
            var load = watch.ElapsedMilliseconds;

            // The control types where the keys are: without them it faults.
            stood.Text.Focus(FocusState.Programmatic);
            stood.Text.Document.Selection.SetRange(text.Length / 2, text.Length / 2);
            await RenderSettle.IdleAsync().ConfigureAwait(true);
            const int letters = 20;
            var worst = 0L;
            watch.Restart();
            for (var i = 0; i < letters; i++)
            {
                var from = watch.ElapsedMilliseconds;
                stood.Text.Document.Selection.TypeText("x");
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                worst = Math.Max(worst, watch.ElapsedMilliseconds - from);
            }

            var each = watch.ElapsedMilliseconds / (double)letters;
            report.Say($"a note of {lines} lines ({text.Length} characters): set in {set} ms, drawn after {load} ms, a letter in {each:0.#} ms, at most {worst}");
            if (lines == 300)
            {
                report.Expect(each < 60, $"a letter typed in a note of {lines} lines stays within a few frames");
            }

            report.Expect(load < 3000, $"a note of {lines} lines is there without a long wait");

            // A fence opened where the reader is (not at the edge of what is seen, where the control follows the caret on) sets all below it as
            // code: the text over it stays where it was.
            var scroll = Find<ScrollViewer>(stood.Text)!;
            scroll.ChangeView(null, scroll.VerticalOffset + 60, null, disableAnimation: true);
            await RenderSettle.IdleAsync().ConfigureAwait(true);
            var stoodAt = scroll.VerticalOffset;
            stood.Text.Document.GetText(TextGetOptions.None, out var typed);
            var start = LineStart(typed, stood.Text.Document.Selection.StartPosition);
            stood.Text.Document.Selection.SetRange(start, start);
            stood.Text.Document.Selection.TypeText("```\r");
            await RenderSettle.IdleAsync().ConfigureAwait(true);
            report.Expect(Math.Abs(scroll.VerticalOffset - stoodAt) < 1 && stood.Text.Document.Selection.StartPosition == start + 4,
                $"a fence opened in {lines} lines leaves the scroll and the caret: {stoodAt:0.#} to {scroll.VerticalOffset:0.#}, {start + 4} to {stood.Text.Document.Selection.StartPosition}");
        }

        // The control alone, for what of a letter's time is its own.
        stood.Card.Detach();
        var alone = Stopwatch.StartNew();
        for (var i = 0; i < 20; i++)
        {
            stood.Text.Document.Selection.TypeText("x");
            await RenderSettle.IdleAsync().ConfigureAwait(true);
        }

        report.Say($"the control alone at that length: a letter in {alone.ElapsedMilliseconds / 20.0:0.#} ms");
        page.Children.Clear();
    }

    /// <summary>Where every character's baseline begins, in the card.</summary>
    private static List<Point> Places(WidgetCard card, RichEditBox box)
    {
        box.Document.GetText(TextGetOptions.None, out var text);
        var origin = box.TransformToVisual(card).TransformPoint(new Point(box.Padding.Left, box.Padding.Top));
        var places = new List<Point>();
        for (var i = 0; i < text.Length; i++)
        {
            box.Document.GetRange(i, i).GetPoint(HorizontalCharacterAlignment.Left, VerticalCharacterAlignment.Baseline, PointOptions.ClientCoordinates, out var at);
            places.Add(new Point(origin.X + at.X, origin.Y + at.Y));
        }

        return places;
    }

    /// <summary>A character in the middle of the card, where a click would be.</summary>
    private static int Seen(WidgetCard card, RichEditBox box, List<Point> places)
    {
        var top = box.TransformToVisual(card).TransformPoint(default).Y;
        var middle = top + (box.ActualHeight / 2);
        return places.Count == 0 ? 0 : Enumerable.Range(0, places.Count).MinBy(i => Math.Abs(places[i].Y - middle));
    }

    private static int LineStart(string text, int at) => at <= 0 ? 0 : text.LastIndexOf('\r', at - 1) + 1;

    private static T? Find<T>(DependencyObject node)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            if (child is UIElement { Visibility: Visibility.Visible } && (child as T ?? Find<T>(child)) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
#endif
