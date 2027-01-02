#if DEBUG
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24285] Debug only: <c>Themia.exe --check settings &lt;out.txt&gt; [--kinds a,b,look] [--pictures dir]</c>. Every setting a widget's page offers
/// (<see cref="SettingsTries"/>), of every kind in every style, changed to each other value on a live card on its sample, as the
/// desktop changes it (the config in place, <see cref="WidgetCard.ApplyConfig"/>), and what is drawn compared with a card nobody
/// changed: at its natural size, then larger, lower and smaller until it shows. A setting that a change of another brings onto the page is
/// tried in that state, [S-25137] and the whole Appearance tab on the other ground too. A change nothing shows is a finding, but for what <see cref="Allowed"/> names with its reason. PASS or FAIL.
/// </summary>
internal static partial class SettingsCheck
{
    private const string Scope = "settings";

    /// <summary>The page the cards of one size stand on, in DIPs; more cards take another page.</summary>
    private const double PageWidth = 2400, PageHeight = 1500, Gap = 20;

    /// <summary>A pixel is another one from this much in a channel; fewer such pixels than <see cref="Few"/> are none.</summary>
    private const int Apart = 6, Few = 3;

    /// <summary>[S-24285] From this many pixels on a picture is another one whatever the tree says; the letters of one text come out a few pixels otherwise now and then.</summary>
    private const int Many = 400;

    /// <summary>How many of a view's states a setting is looked for in.</summary>
    private const int MostStates = 24;

    /// <summary>A card as drawn, and what stands in it.</summary>
    private sealed record Shot(byte[] Pixels, string Parts);

    /// <summary>What <c>--kinds</c> calls the app's own settings (<see cref="LookAsync"/>).</summary>
    private const string LookName = "look";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "settings",
        "<out.txt> [--kinds a,b,look] [--pictures dir]",
        "every setting on the page of every kind and style changed to each other value on a live card: one that changes nothing is a finding, PASS or FAIL [S-24285]; --pictures: before over after, of every change that shows, and the page the app's own settings are tried on",
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        var picture = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"themia-settings-{Environment.ProcessId}.png");
        try
        {
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var page = new Canvas { Width = PageWidth, Height = PageHeight, Background = DesignApplier.Brush("SolidBackgroundFillColorSecondaryBrush", Microsoft.UI.Colors.DimGray) };
            var window = harness.MakeWindow("Themia settings check", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            window.Show(PageWidth, PageHeight);
            harness.UseServices(sampleMachine: true);
            harness.Ticker.Still = true;
            await PictureAsync(page, picture).ConfigureAwait(true);

            var only = run.Option("--kinds")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
            var kinds = ModuleCatalog.Widgets.Select(d => d.Id).Where(k => only is null || only.Contains(k.Value)).ToList();
            var bench = new Bench(page, harness, picture, run.Option("--pictures"), report);
            foreach (var kind in kinds)
            {
                foreach (var style in WidgetStyles.For(kind) is { Count: > 1 } styles ? styles.Select(s => (Name: s.Name, Value: (int?)s.Value)) : [(string.Empty, null)])
                {
                    try
                    {
                        await bench.KindAsync(kind, style.Name, style.Value).ConfigureAwait(true);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(Scope, $"{kind} {style.Name} threw", ex);
                        report.Fail($"{kind} {style.Name}: threw {ex.GetType().Name}: {ex.Message}");
                    }
                }
            }

            if (only is null || only.Contains(LookName))
            {
                await LookAsync(page, harness, picture, run.Option("--pictures"), report).ConfigureAwait(true);
            }

            await SlideAsync(page, report).ConfigureAwait(true);
            report.Expect(kinds.Count > 0 || only is not null, $"{kinds.Count} kinds, {bench.Tried} changes tried, {bench.Shown} of them drawn, {bench.Named} on the allow-list");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            File.Delete(picture);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>[S-24824] A dragged slider shows every step it passes and stores none; taken down while it is held, what holds shows again.</summary>
    private static async Task SlideAsync(Canvas page, CheckReport report)
    {
        var shown = new List<double?>();
        var stored = 0;
        var row = new PageRow("scale", SettingsRowKind.Range) { Text = "Scale", Value = "100%", Number = new MenuSlider(1, 0.5, 2, 0.05, v => $"{v * 100:F0}%", _ => stored++, shown.Add) };
        var drawn = RangeSlider.Row(row);
        page.Children.Clear();
        page.Children.Add(drawn);
        page.UpdateLayout();
        var track = ListDrawCheck.All<Slider>(drawn).First();
        track.Value = 1.05;
        track.Value = 1.1;
        page.Children.Clear();
        await Task.Delay(100).ConfigureAwait(true);
        report.Expect(shown.SequenceEqual([1.05, 1.1, null]) && stored == 0, $"a slider dragged over two steps showed {string.Join(", ", shown.Select(v => v?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "what holds"))}, stored {stored} times");
    }

    /// <summary>A picture to put behind a card: stripes from white to black.</summary>
    private static async Task PictureAsync(Canvas page, string path)
    {
        var stripes = new StackPanel();
        for (var i = 0; i < 12; i++)
        {
            stripes.Children.Add(new Border { Width = 320, Height = 20, Background = new SolidColorBrush((i % 4) switch { 0 => Microsoft.UI.Colors.Teal, 1 => Microsoft.UI.Colors.White, 2 => Microsoft.UI.Colors.Goldenrod, _ => Microsoft.UI.Colors.Black }) });
        }

        page.Children.Add(stripes);
        page.UpdateLayout();
        await RenderPng.SaveAsync(stripes, path).ConfigureAwait(true);
        page.Children.Clear();
    }

    /// <summary>The page, and what is found on it.</summary>
    private sealed class Bench(Canvas page, RenderHarness harness, string picture, string? kept, CheckReport report)
    {
        private double _scale = 1;

        public int Tried { get; private set; }

        public int Shown { get; private set; }

        public int Named { get; private set; }

        public async Task KindAsync(WidgetId kind, string style, int? value)
        {
            var model = WidgetInstance.Create(kind, new FracRect(0, 0, 0.1, 0.1));
            if (value is { } chosen)
            {
                WidgetStyles.Set(model.Config, chosen);
            }

            var name = style.Length > 0 ? $"{kind}/{style}" : kind.ToString();
            var tries = Of(model);
            var seen = tries.Select(t => t.Of).ToHashSet(StringComparer.Ordinal);
            await StateAsync(kind, name, null, model, tries).ConfigureAwait(true);

            // What a change brings onto the page is tried in the state that change left.
            foreach (var first in tries)
            {
                var changed = model.Clone();
                first.Do(changed);
                var brought = Of(changed).Where(t => !seen.Contains(t.Of)).ToList();
                if (brought.Count > 0)
                {
                    seen.UnionWith(brought.Select(t => t.Of));
                    await StateAsync(kind, name, first.Id, changed, brought).ConfigureAwait(true);
                }
            }

            // [S-25137] What the Appearance tab offers on the other ground, offered on the first as well or not.
            if (tries.Find(t => t.Setting == SettingsTries.Background) is { } other)
            {
                var stands = model.Clone();
                other.Do(stands);
                await StateAsync(kind, name, other.Id, stands, [.. SettingsTries.Look(stands, harness.Design.Background, picture).Where(t => t.Setting != SettingsTries.Background)]).ConfigureAwait(true);
            }
        }

        private List<SettingsTry> Of(WidgetInstance model) => SettingsTries.Of(model, harness.Design.Background, picture);

        /// <summary>Every one of <paramref name="tries"/> on a card of <paramref name="model"/>, at sizes until it shows.</summary>
        private async Task StateAsync(WidgetId kind, string name, string? after, WidgetInstance model, List<SettingsTry> tries)
        {
            foreach (var (allowed, settings) in tries.GroupBy(t => Allowed.FirstOrDefault(a => a.Covers(kind, t.Setting))).Where(g => g.Key is not null).Select(g => (g.Key!, g.ToList())))
            {
                Named += settings.Count;
                report.Say($"ok   {name}: {string.Join(", ", settings.Select(t => t.Of).Distinct())}: {allowed.Why}");
            }

            tries = [.. tries.Where(t => !Allowed.Any(a => a.Covers(kind, t.Setting)))];
            Tried += tries.Count;
            var left = tries.Where(t =>
            {
                // One that takes another size, or rolls the card up, is drawn by that.
                var changed = model.Clone();
                t.Do(changed);
                return SameSizing(SizeFit.Of(model), SizeFit.Of(changed)) && RollUps.IsUp(model.Config) == RollUps.IsUp(changed.Config);
            }).ToList();
            foreach (var box in Boxes(SizeFit.Of(model)))
            {
                if (left.Count == 0)
                {
                    break;
                }

                left = await QuietAsync(model, left, box, live: true).ConfigureAwait(true);
            }

            // What the sample does not have: the card without one (its own words or list in the widget's place), then its other states.
            if (left.Count > 0)
            {
                foreach (var state in new[] { string.Empty }.Concat(StatesOf(model).Where(s => s != RenderArguments.PlainState)).Take(MostStates))
                {
                    foreach (var box in Boxes(SizeFit.Of(model)).Take(2))
                    {
                        left = left.Count == 0 ? left : await QuietAsync(model, left, box, live: true, state).ConfigureAwait(true);
                    }
                }
            }

            Shown += tries.Count - left.Count;
            report.Say($"     {name}{(after is null ? string.Empty : $" [{after}]")}: {tries.Count} changes of {tries.Select(t => t.Of).Distinct().Count()} settings, {tries.Count - left.Count} drawn");
            if (left.Count == 0)
            {
                return;
            }

            // What a card built anew would draw: the setting works, the change does not reach the card.
            var natural = Boxes(SizeFit.Of(model))[0];
            var stale = left.Except(await QuietAsync(model, left, natural, live: false).ConfigureAwait(true)).ToList();
            stale = stale.Count == 0 ? stale : [.. stale.Except(await QuietAsync(model, stale, natural, live: false).ConfigureAwait(true))];
            foreach (var setting in left.GroupBy(t => t.Of))
            {
                var all = tries.Count(t => t.Of == setting.Key);
                var what = $"{name}{(after is null ? string.Empty : $" [{after}]")}: {setting.Key}: {string.Join(" | ", setting.Select(t => t.To))}";
                if (setting.Any(stale.Contains))
                {
                    report.Fail($"{what} changes nothing until the card is built again");
                }
                else if (setting.Count() == all)
                {
                    report.Fail($"{what} changes nothing");
                }
                else
                {
                    // One value draws what the held one says too ("Automatic" and the drive it finds); the setting works.
                    report.Say($"same {what} draws what it held, {all - setting.Count()} other values do not");
                }
            }
        }

        private static bool SameSizing(WidgetSizing a, WidgetSizing b) => a.Min.Equals(b.Min) && a.Natural.Equals(b.Natural) && a.Max.Equals(b.Max);

        /// <summary>The states its view can be shown in.</summary>
        private IReadOnlyList<string> StatesOf(WidgetInstance model)
        {
            var card = new WidgetCard(harness.CardHost(), model.Clone());
            try
            {
                return (card.View as IWidgetPreviewState)?.PreviewStates ?? [];
            }
            finally
            {
                card.Detach();
            }
        }

        /// <summary>Its natural size, twice that, one row's worth of it, a narrow and a small one.</summary>
        private static List<SizeDip> Boxes(WidgetSizing sizing)
        {
            var natural = sizing.Fit(sizing.Natural);
            return [.. new[]
            {
                natural,
                sizing.Large,
                sizing.Fit(new SizeDip(natural.Width * 1.5, natural.Height * 0.5)),
                sizing.Fit(new SizeDip(natural.Width * 0.6, natural.Height * 1.4)),
                sizing.Fit(new SizeDip(natural.Width * 0.6, natural.Height * 0.6)),
            }.Select(b => new SizeDip(Math.Min(b.Width, PageWidth - (2 * Gap)), Math.Min(b.Height, PageHeight - (2 * Gap)))).Distinct()];
        }

        /// <summary>The tries of <paramref name="tries"/> that draw at <paramref name="box"/> what a card without them draws.</summary>
        private async Task<List<SettingsTry>> QuietAsync(WidgetInstance model, List<SettingsTry> tries, SizeDip box, bool live, string state = RenderArguments.PlainState)
        {
            // Two cards nobody changes: where they differ, the pixels move by themselves.
            var (across, down) = ((int)((PageWidth - Gap) / Whole(box.Width)), (int)((PageHeight - Gap) / Whole(box.Height)));
            var room = Math.Max(1, (Math.Max(1, across) * Math.Max(1, down)) - 2);
            var quiet = new List<SettingsTry>();
            if (across * down < 3)
            {
                (across, room) = (1, 1);
            }

            foreach (var some in tries.Chunk(room))
            {
                var pictures = new List<Shot>();
                List<SettingsTry?> cards = [null, null, .. some];
                foreach (var sheet in cards.Chunk(Math.Max(1, across * down)))
                {
                    pictures.AddRange(await DrawAsync(model, sheet, box, across, live, state).ConfigureAwait(true));
                }

                for (var i = 0; i < some.Length; i++)
                {
                    if (Same(pictures[0], pictures[1], pictures[i + 2]))
                    {
                        quiet.Add(some[i]);
                    }
                    else if (kept is not null)
                    {
                        var name = string.Concat($"{WidgetStyles.Current(model.Config)}-{some[i].Id}".Select(c => char.IsAsciiLetterOrDigit(c) || c == '-' ? c : '_'));
                        await PngFile.EncodeAsync(System.IO.Path.Combine(kept, $"{model.Kind}-{name}{(live ? string.Empty : "-anew")}.png"), (int)((box.Width + 8) * _scale), 2 * (int)((box.Height + 8) * _scale), [.. pictures[0].Pixels, .. pictures[i + 2].Pixels]).ConfigureAwait(true);
                    }
                }
            }

            return quiet;
        }

        private async Task<List<Shot>> DrawAsync(WidgetInstance model, IReadOnlyList<SettingsTry?> tries, SizeDip box, int across, bool live, string state)
        {
            page.Children.Clear();
            var host = harness.CardHost();
            var cards = new List<WidgetCard>();
            for (var i = 0; i < tries.Count; i++)
            {
                var one = model.Clone();
                if (!live)
                {
                    tries[i]?.Do(one);
                }

                var card = new WidgetCard(host, one) { Width = box.Width, Height = box.Height };
                card.ApplyContentScale(WidgetScale.For(one, 1));
                Canvas.SetLeft(card, Gap + (i % across * Whole(box.Width)));
                Canvas.SetTop(card, Gap + (i / across * Whole(box.Height)));
                page.Children.Add(card);
                cards.Add(card);
            }

            try
            {
                page.UpdateLayout();
                await SampleAsync(cards, state).ConfigureAwait(true);
                if (live)
                {
                    for (var i = 0; i < tries.Count; i++)
                    {
                        if (tries[i] is { } change)
                        {
                            change.Do(cards[i].Model);
                        }

                        cards[i].ApplyContentScale(WidgetScale.For(cards[i].Model, 1));
                        cards[i].ApplyConfig();
                    }

                    page.UpdateLayout();
                    await SampleAsync(cards, state).ConfigureAwait(true);
                }

                await RenderWallpaper.WhenLoaded().ConfigureAwait(true);
                await RenderHarness.SettleAsync(page, $"{model.Kind}").ConfigureAwait(true);
                var bitmap = new RenderTargetBitmap();
                await bitmap.RenderAsync(page);
                var pixels = (await bitmap.GetPixelsAsync()).ToArray();
                _scale = bitmap.PixelWidth / PageWidth;
                return [.. cards.Select(c => new Shot(Cut(pixels, bitmap.PixelWidth, bitmap.PixelHeight, _scale, c, box), Parts(c)))];
            }
            finally
            {
                cards.ForEach(c => c.Detach());
                page.Children.Clear();
            }
        }

        /// <summary>The card's pixels, with a little of the page round it (what it draws past its edge).</summary>
        private static byte[] Cut(byte[] pixels, int width, int height, double scale, WidgetCard card, SizeDip box)
        {
            var (x, y) = ((int)Math.Round((Canvas.GetLeft(card) - 4) * scale), (int)Math.Round((Canvas.GetTop(card) - 4) * scale));
            var (w, h) = ((int)((box.Width + 8) * scale), (int)((box.Height + 8) * scale));
            var cut = new byte[w * h * 4];
            for (var row = 0; row < h && y + row < height; row++)
            {
                Array.Copy(pixels, (((y + row) * width) + x) * 4, cut, row * w * 4, Math.Min(w, width - x) * 4);
            }

            return cut;
        }
    }

    /// <summary>A card and the gap after it, whole pixels at every scale, so each card stands on the pixels as the first does.</summary>
    private static double Whole(double side) => (Math.Ceiling(side / Gap) * Gap) + Gap;

    /// <summary>Every element of a card that is seen: what it is, where, its words, its colours.</summary>
    private static string Parts(UIElement card)
    {
        var said = new System.Text.StringBuilder();
        Walk(card);
        return said.ToString();

        void Walk(DependencyObject node)
        {
            if (node is UIElement ui)
            {
                if (ui.Visibility != Visibility.Visible || ui.Opacity <= 0)
                {
                    return;
                }

                var at = ui is FrameworkElement { ActualWidth: > 0 } sized
                    ? sized.TransformToVisual(card).TransformBounds(new Windows.Foundation.Rect(0, 0, sized.ActualWidth, sized.ActualHeight))
                    : default;
                said.Append(System.Globalization.CultureInfo.InvariantCulture, $"{node.GetType().Name} {at.X:0.#},{at.Y:0.#},{at.Width:0.#},{at.Height:0.#} {ui.Opacity:0.##}");
                said.Append(node switch
                {
                    TextBlock t => $" \"{t.Text}\" {t.FontSize:0.#} {t.FontWeight.Weight} {t.FontFamily.Source} {t.CharacterSpacing} {Microsoft.UI.Xaml.Documents.Typography.GetNumeralAlignment(t)} {t.TextAlignment} {Ink(t.Foreground)} {string.Join(' ', t.Inlines.Select(i => Ink(i.Foreground)))}",
                    FontIcon icon => $" {icon.Glyph} {Ink(icon.Foreground)}",
                    Border b => $" {Ink(b.Background)} {Ink(b.BorderBrush)} {b.CornerRadius}",
                    Panel p => $" {Ink(p.Background)}",
                    Polyline line => $" {Ink(line.Stroke)} {string.Join(' ', line.Points)}",
                    Polygon shape => $" {Ink(shape.Fill)} {string.Join(' ', shape.Points)}",
                    Microsoft.UI.Xaml.Shapes.Path path => $" {Ink(path.Fill)} {Ink(path.Stroke)} {path.StrokeThickness:0.#} {path.Data?.Bounds}",
                    Shape other => $" {Ink(other.Fill)} {Ink(other.Stroke)}",
                    _ => string.Empty,
                });
                said.Append('\n');
            }

            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                Walk(VisualTreeHelper.GetChild(node, i));
            }
        }

        static string Ink(Brush? brush) => brush is SolidColorBrush solid ? $"{solid.Color}@{solid.Opacity:0.##}" : brush?.GetType().Name ?? "-";
    }

    private static async Task SampleAsync(List<WidgetCard> cards, string state)
    {
        // Side by side: a sample that waits for its pictures to be read waits once for all cards.
        await Task.WhenAll(cards.Select(OneAsync)).ConfigureAwait(true);

        async Task OneAsync(WidgetCard card)
        {
            if (card.ShowsSetup)
            {
                card.RunForPreview();
            }

            if (state.Length > 0 && card.View is IWidgetPreviewState preview && preview.PreviewStates.Contains(state, StringComparer.Ordinal))
            {
                await preview.ShowPreviewStateAsync(state).ConfigureAwait(true);
            }
        }
    }

    /// <summary>Another picture, or one glyph drawn a hair otherwise: a small difference counts only where something in it is another too.</summary>
    private static bool Same(Shot still, Shot again, Shot changed)
    {
        var differs = Differs(still.Pixels, again.Pixels, changed.Pixels);
        return differs < Few || (differs < Many && string.Equals(still.Parts, changed.Parts, StringComparison.Ordinal));
    }

    /// <summary>The pixels <paramref name="changed"/> has otherwise than <paramref name="still"/>, but for those that move on their own.</summary>
    private static int Differs(byte[] still, byte[] again, byte[] changed)
    {
        var count = 0;
        for (var i = 0; i < still.Length; i += 4)
        {
            if (Other(still, changed, i) && !Other(still, again, i))
            {
                count++;
            }
        }

        return count;
    }

    private static bool Other(byte[] a, byte[] b, int i)
        => Math.Abs(a[i] - b[i]) > Apart || Math.Abs(a[i + 1] - b[i + 1]) > Apart || Math.Abs(a[i + 2] - b[i + 2]) > Apart || Math.Abs(a[i + 3] - b[i + 3]) > Apart;
}
#endif
