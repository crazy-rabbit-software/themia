#if DEBUG
using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-20642] Every page a render draws is measured as laid out: for each row that stands open, where its name starts in its card
/// and where the first mark of what it opened does (a radio's circle, a check, a box, a row's words), said beside the picture,
/// FAILED where the two are not one edge ([S-20640]) or an option's name stands out of its column.
/// </summary>
internal static partial class EditBarRender
{
    private const string RowTag = "#row";

    /// <summary>Half a DIP: what layout rounding may move an edge.</summary>
    private const double IndentSlack = 0.5;

    /// <summary>What a hairline is at most as tall as, rounded to pixels.</summary>
    private const double HairlineAtMost = 2;

    /// <summary>
    /// [S-20642] <c>--only indents</c>: every row that opens, on every page (the app's five, every kind's, several widgets', the
    /// layout editor's lines), opened on a page of its own and measured; no picture. False where one stands wrong.
    /// </summary>
    private static async Task<bool> IndentSweep(Grid screen, Ticker ticker)
    {
        UseSamplePools();
        AppServices.ScreenTime ??= new SampleScreenTime();
        AppServices.Gallery ??= new GalleryService(ticker, screen.DispatcherQueue);
        using var machine = RenderMachine.Install(ticker, screen.DispatcherQueue);

        static RenderSettingsHost Styled(Action<DesignState> shape)
        {
            var host = new RenderSettingsHost();
            shape(host.State.Design);
            return host;
        }

        var plain = new RenderSettingsHost();
        var glass = Styled(d => DesignPresets.Apply(d, DesignPresetId.LiquidGlass));
        var display = new RenderDisplayHost();
        var views = new RenderViewsHost(5);
        var pane = new LayoutNode { Id = "pane" };
        var edits = new AppLayoutPaneEdits(_ => { }, _ => { }, _ => Task.FromResult<IReadOnlyList<InstalledApp>>([]), (_, _) => { });
        List<(string Name, Func<PageView> Build)> pages =
        [
            ("general", () => new PageView(() => PageRows.Of(SettingsPages.General(plain)))),
            ("accounts", () => new PageView(() => PageRows.Of(SettingsPages.Accounts(plain)))),
            ("display", () => new PageView(() => PageRows.Of(SettingsPages.Display(display)))),
            ("views", () => new PageView(() => PageRows.Of(SettingsPages.Views(views)))),
            ("appearance", () => new PageView(() => PageRows.Of(SettingsPages.Appearance(plain), () => new Grid()))),
            ("appearance-glass", () => new PageView(() => PageRows.Of(SettingsPages.Appearance(glass), () => new Grid()))),
            ("vocabulary", () => Selected(["countdown"], Vocabulary)),
            ("refresh weather", () => Selected(["weatherNow", "weatherForecast"])),
            ("refresh email", () => Selected(["email"])),
            ("several", () => Selected(["clock", "countdown", "clock"])),
            ("several-lists", () => Selected(["contacts", "email", "folder"])),
            ("metrics", () => Selected(["cpu"], set: config => (((MeterConfig)config).Metrics, ((MeterConfig)config).HeadMetrics) = (["processes", "load", "speed"], ["speed", "load"]))),
            ("layout-editor", () => new PageView(() => new PageModel("layout", [new PageSection("pane", null, [.. AppLayoutPane.Lines(pane, LayoutSource.App, edits).Select(l => PageRows.Of(l))])]))),
        ];
        foreach (var module in ModuleCatalog.Widgets)
        {
            pages.Add(("kind " + module.Id.Value, () => Selected([module.Id.Value])));
            foreach (var style in WidgetStyles.For(module.Id).Skip(1))
            {
                pages.Add(($"kind {module.Id.Value} {style.Label.Text()}", () => Selected([module.Id.Value], style: style.Value)));
            }
        }

        // A style's page opens only the rows its kind's own did not have.
        var opened = new HashSet<string>(StringComparer.Ordinal);
        var (rows, wrong, ordered, stuck) = (0, 0, new HashSet<string>(StringComparer.Ordinal), 0);
        foreach (var (name, build) in pages)
        {
            var said = new HashSet<string>(StringComparer.Ordinal);
            var view = build();
            screen.Children.Clear();
            screen.Height = OpenHeight;
            screen.Children.Add(new ScrollViewer { Content = view, Width = Themia.Sdk.Kit.ShellMetrics.Flyout.Width, HorizontalAlignment = HorizontalAlignment.Left });
            view.Show();

            // Each tab as it opens, then each of its rows opened.
            var opening = view.DebugOpening();
            foreach (var (tab, key) in opening.Select(o => o.Tab).Append(null).Distinct().Select(t => (t, (string?)null)).Concat(opening.Select(o => (o.Tab, (string?)o.Key))))
            {
                if (key is not null && name.StartsWith("kind ", StringComparison.Ordinal) && !opened.Add(name.Split(' ')[1] + "/" + key))
                {
                    continue;
                }

                // A tab chosen folds every card; the row's own is opened after it.
                view.DebugTab(tab ?? string.Empty);
                if (key is not null)
                {
                    view.DebugClick(key);
                }

                var turn = new TaskCompletionSource();
                if (!view.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => turn.SetResult()))
                {
                    return false;
                }

                await turn.Task.ConfigureAwait(true);
                view.UpdateLayout();
                foreach (var part in Under<FrameworkElement>(view).Where(p => p.Tag is string))
                {
                    // [S-24900] Each of an ordered list goes a place on when it is held there.
                    if (PartField.DebugDrags(part) is { } drags && ordered.Add($"{name} {part.Tag}"))
                    {
                        stuck += drags ? 0 : 1;
                        Console.WriteLine($"order {name}: {part.Tag}{(drags ? string.Empty : ": FAILED, it cannot be dragged")}");
                    }
                }

                foreach (var (line, ok) in Names(view).Concat(Indents(view)))
                {
                    if (said.Add(line))
                    {
                        rows++;
                        wrong += ok ? 0 : 1;
                        Console.WriteLine($"indent {name}: {line}");
                    }
                }
            }

            view.Close();
        }

        Console.WriteLine($"indents: {rows} opened rows on {pages.Count} pages, {wrong} not in line with their name: {(wrong == 0 ? "PASS" : "FAIL")}");
        Console.WriteLine($"order: {ordered.Count} parts of ordered lists, {stuck} that cannot be dragged: {(stuck == 0 && ordered.Count > 0 ? "PASS" : "FAIL")}");
        return wrong == 0 && stuck == 0 && ordered.Count > 0;
    }

    /// <summary>The selection's page over widgets of <paramref name="kinds"/>, all selected.</summary>
    private static PageView Selected(string[] kinds, Action<WidgetMenuLines>? lines = null, int? style = null, Action<WidgetConfig>? set = null)
    {
        var view = ViewState.Create("render");
        var ids = new List<string>();
        foreach (var kind in kinds)
        {
            var model = WidgetInstance.Create(new WidgetId(kind), new FracRect(0, 0, 0.1, 0.1));
            if (style is { } value)
            {
                WidgetStyles.Set(model.Config, value);
            }

            set?.Invoke(model.Config);
            ScratchViews.Place(view, model);
            ids.Add(model.Id);
        }

        return SelectionPageOf(view, ids, lines);
    }

    /// <summary>What the measured page says beside its picture.</summary>
    private static void SayIndents(PageView page, string path)
    {
        foreach (var (line, _) in Indents(page))
        {
            Console.WriteLine($"editbar: indent {System.IO.Path.GetFileName(path)}: {line}");
        }
    }

    /// <summary>
    /// [S-20641] The rows of a card as they stand, open or shut: a name off its level's x, and [S-20661] the mark under a name that
    /// does not start where the name does; said for each row with such a mark, and for each that stands wrong.
    /// </summary>
    private static IEnumerable<(string Line, bool Ok)> Names(FrameworkElement page)
    {
        foreach (var card in Under<Border>(page).Where(b => b.Tag is string t && t.EndsWith("#card", StringComparison.Ordinal)))
        {
            // The card's own hairline stands before every x in it.
            var edge = card.BorderThickness.Left;
            foreach (var row in Under<Border>(card).Where(b => b.Tag is string t && t.EndsWith(RowTag, StringComparison.Ordinal)))
            {
                var head = Under<Grid>(row).FirstOrDefault(g => g.ColumnDefinitions is [{ Width: { IsAbsolute: true, Value: P.NameAt - P.IconAt } }, _, _]);
                if (head?.Children.OfType<StackPanel>().FirstOrDefault(c => Grid.GetColumn(c) == 1) is not { Children.Count: > 0 } words)
                {
                    continue;
                }

                List<double> at = [.. words.Children.Select(c => Marks(c).FirstOrDefault()).OfType<FrameworkElement>().Select(m => m.TransformToVisual(card).TransformPoint(new Point(0, 0)).X)];
                if (at.Count == 0)
                {
                    continue;
                }

                var steps = (at[0] - edge - P.NameAt) / P.IndentStep;
                var ok = Math.Abs(steps - Math.Round(steps)) * P.IndentStep <= 1 && at.All(x => Math.Abs(x - at[0]) <= IndentSlack);
                if (!ok || words.Children.OfType<StackPanel>().Any())
                {
                    yield return (string.Create(CultureInfo.InvariantCulture, $"{((string)row.Tag)[..^RowTag.Length]}: name at {at[0]:0.#}, under it at {string.Join(" / ", at.Skip(1).Select(x => Math.Round(x, 1)))}{(ok ? string.Empty : ": FAILED")}"), ok);
                }
            }
        }
    }

    private static IEnumerable<(string Line, bool Ok)> Indents(FrameworkElement page)
    {
        foreach (var card in Under<Border>(page).Where(b => b.Tag is string t && t.EndsWith("#card", StringComparison.Ordinal)))
        {
            foreach (var row in Under<Border>(card).Where(b => b.Tag is string t && t.EndsWith(RowTag, StringComparison.Ordinal)))
            {
                // An opened row: its head, a hairline, what it opened.
                if (row.Child is not StackPanel { Children: { Count: > 2 } parts } || parts[0] is not FrameworkElement head || parts[^1] is not FrameworkElement body
                    || Marks(head).FirstOrDefault(m => m is TextBlock) is not { } words)
                {
                    continue;
                }

                double At(FrameworkElement mark) => mark.TransformToVisual(card).TransformPoint(new Point(0, 0)).X;
                var from = At(words);

                // Each line of it (a row, an option, a check, a list's entry) at its first mark, and what stands outside the lines.
                List<double> opened = [.. Lines(body).Select(l => LineAt(l, At)).Where(x => !double.IsNaN(x)), .. Marks(body, lines: false).Select(At)];
                if (opened.Count == 0)
                {
                    continue;
                }

                var first = opened.Min();

                // A line stands at the name or (a child section, a row of the row before it) steps further in; an option of a second column is its column's.
                var odd = Lines(body).Where(l => l is not RadioButton).Select(l => LineAt(l, At)).Where(x => !double.IsNaN(x))
                    .Select(x => x - from).Where(x => Math.Abs(x - (P.IndentStep * Math.Round(x / P.IndentStep))) > IndentSlack).Distinct().ToList();
                var names = Under<RadioButton>(body).Select(r => (Mark: At(Marks(r).First()), Name: At(Marks(r).First(m => m is TextBlock)))).ToList();
                var uneven = names.GroupBy(n => Math.Round(n.Mark)).Any(c => c.Max(n => n.Name) - c.Min(n => n.Name) > IndentSlack);
                var ok = Math.Abs(first - from) <= IndentSlack && !uneven && odd.Count == 0;
                var options = names.Count == 0 ? string.Empty
                    : ", option names at " + string.Join(" / ", names.Select(n => Math.Round(n.Name, 1)).Distinct().Order().Select(x => x.ToString(CultureInfo.InvariantCulture)));
                yield return (string.Create(CultureInfo.InvariantCulture,
                    $"{((string)row.Tag)[..^RowTag.Length]}: name at {from:0.#}, opens at {first:0.#} (+{first - from:0.#}){options}{(odd.Count == 0 ? string.Empty : ", lines at " + string.Join(" / ", odd.Select(x => string.Create(CultureInfo.InvariantCulture, $"+{x:0.#}"))))}{(ok ? string.Empty : ": FAILED")}"), ok);
            }
        }
    }

    /// <summary>
    /// Where a line starts: its first mark (a radio's circle, a check, a button's glyph), or its words where a mark of its own (a
    /// view's, a calendar's colour) hangs in the icon column before them.
    /// </summary>
    private static double LineAt(FrameworkElement line, Func<FrameworkElement, double> at)
    {
        // A ticked list's line keeps its check's room while off: that room is its first mark.
        if (line is Button { Content: StackPanel { Children: [FrameworkElement slot, ..] } })
        {
            return at(slot);
        }

        // An opened row at its head: what it opened is measured against it, not against the row it stands in.
        var marks = Marks(line is Border { Child: StackPanel { Children: { Count: > 2 } parts } } ? parts[0] : line).ToList();
        if (marks.Count == 0)
        {
            return double.NaN;
        }

        var first = marks.Min(at);
        var words = marks.OfType<TextBlock>().Select(at).DefaultIfEmpty(first).Min();
        return Math.Abs(words - first - (P.NameAt - P.IconAt)) <= IndentSlack ? words : first;
    }

    /// <summary>The lines standing in an opened body: its rows (their own borders), options, checks and a list's entries.</summary>
    private static IEnumerable<FrameworkElement> Lines(DependencyObject body)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(body); i++)
        {
            var child = VisualTreeHelper.GetChild(body, i);
            if (IsLine(child))
            {
                yield return (FrameworkElement)child;
            }
            else
            {
                foreach (var line in Lines(child))
                {
                    yield return line;
                }
            }
        }
    }

    private static bool IsLine(DependencyObject part)
        => part is RadioButton or ListViewItem or Border { Tag: string } || (part is Button { Tag: string tag } && tag.EndsWith("#head", StringComparison.Ordinal));

    /// <summary>What is drawn under <paramref name="root"/>, in its order: words, marks, boxes; no ground, no hairline, nothing hidden; without what its lines draw unless <paramref name="lines"/>.</summary>
    private static IEnumerable<FrameworkElement> Marks(DependencyObject root, bool lines = true)
    {
        // [S-24900] A grip stands before the line's name, which starts where every row's does.
        if (root is FrameworkElement { Visibility: Visibility.Collapsed } or FrameworkElement { ActualWidth: 0 }
            || (root is FrameworkElement { Tag: string tag } && tag.EndsWith("#grip", StringComparison.Ordinal)))
        {
            yield break;
        }

        if (root is TextBlock words)
        {
            if (words.Text.Length > 0)
            {
                yield return words;
            }

            yield break;
        }

        if (root is TextBox or IconElement or Viewbox or Image || (root is Shape shape && !(shape is Rectangle && shape.ActualHeight <= HairlineAtMost)))
        {
            yield return (FrameworkElement)root;
            yield break;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            foreach (var mark in !lines && IsLine(child) ? [] : Marks(child, lines))
            {
                yield return mark;
            }
        }
    }

    private static IEnumerable<T> Under<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found)
            {
                yield return found;
            }

            foreach (var inner in Under<T>(child))
            {
                yield return inner;
            }
        }
    }
}
#endif
