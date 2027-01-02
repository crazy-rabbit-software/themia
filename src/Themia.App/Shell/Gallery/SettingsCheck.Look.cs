#if DEBUG
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.App.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Gallery;

internal static partial class SettingsCheck
{
    /// <summary>Two drawings of one page that differ in this much hide a change under it: a card not drawn yet. The glass alone moves a few hundred.</summary>
    private const int Restless = 2000;

    /// <summary>What stands on the page while the app's own settings change: words, figures, lists, graphs, tracks, days, hours and file icons.</summary>
    private static readonly string[] Looked =
    [
        "clock", "date", "text", "header", "cpu", "drives", "weatherNow", "weatherForecast", "calendar", "calendarDay", "tasks", "notes", "habitTracker", "stock", "music", "volume", "topProcesses", "fence",
    ];

    /// <summary>
    /// [S-24285] The app's own settings that reach the widgets: every line of the Appearance page and the formats, each changed to each other value (one
    /// a change of another brings, in that state), a page of cards over a wallpaper drawn with it and compared with the one before.
    /// </summary>
    private static async Task LookAsync(Canvas page, RenderHarness harness, string picture, string? kept, CheckReport report)
    {
        using var wallpaper = RenderWallpaper.Use(picture, new ScreenMetrics(PageWidth, PageHeight));
        await RenderWallpaper.WhenLoaded().ConfigureAwait(true);
        var before = RegionFormat.Current;
        var tried = 0;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            async Task StateAsync(IReadOnlyList<(string Path, string To)> made)
            {
                var tries = Lines(Host(made)).Select(l => (l.Path, l.To)).Where(l => !seen.Contains(l.Path)).Distinct().ToList();
                seen.UnionWith(tries.Select(t => t.Path));
                if (tries.Count == 0)
                {
                    return;
                }

                // In the light theme, and what draws nothing there in the dark one too. The first drawing of a look is thrown away: its glass and frost are only made then.
                var grounds = new Dictionary<AppTheme, (Shot Still, Shot Again)>();
                foreach (var theme in new[] { AppTheme.Light, AppTheme.Dark })
                {
                    _ = await DrawAsync(made, theme).ConfigureAwait(true);
                    grounds[theme] = (await DrawAsync(made, theme).ConfigureAwait(true), await DrawAsync(made, theme).ConfigureAwait(true));

                    // On a busy PC the glass comes a drawing or two later: compare from the first page that stands still. Two drawings that
                    // differ hide whatever is under the difference, so a page half drawn in the first of them hid a change of its figures.
                    for (var more = 0; more < 5 && (Hides(grounds[theme]) || (await DrawsAsync(made, theme).ConfigureAwait(true)).Moved); more++)
                    {
                        grounds[theme] = (grounds[theme].Again, await DrawAsync(made, theme).ConfigureAwait(true));
                    }
                }

                var at = string.Concat(made.Select(m => $"[{m.Path} -> {m.To}] "));

                // The page itself has to stand still, or every change would seem to draw.
                foreach (var theme in grounds.Keys.ToList())
                {
                    var (moved, last) = await DrawsAsync(made, theme).ConfigureAwait(true);

                    // A meter's graph goes on by a bar now and then, whenever that falls: looked at again from there. What moves at every drawing still fails.
                    for (var more = 0; more < 4 && (moved || Hides(grounds[theme])); more++)
                    {
                        grounds[theme] = (last, await DrawAsync(made, theme).ConfigureAwait(true));
                        (moved, last) = await DrawsAsync(made, theme).ConfigureAwait(true);
                    }

                    report.Expect(!moved && !Hides(grounds[theme]), $"{at}the page drawn again unchanged is the same page ({theme}{(Hides(grounds[theme]) ? $", {Unlike(grounds[theme])} pixels of it move" : string.Empty)})");
                    if (kept is not null)
                    {
                        await PngFile.EncodeAsync(System.IO.Path.Combine(kept, $"look-{made.Count}-{theme}.png"), Pixels(PageWidth), 2 * Pixels(PageHeight), [.. grounds[theme].Still.Pixels, .. last.Pixels]).ConfigureAwait(true);
                    }
                }

                foreach (var setting in tries.GroupBy(t => t.Path))
                {
                    if (LookAllowed.FirstOrDefault(a => setting.Key.Split(" › ").Any(k => k.StartsWith(a.Setting, StringComparison.Ordinal))) is { Why: { Length: > 0 } why })
                    {
                        report.Say($"ok   {setting.Key}: {why}");
                        continue;
                    }

                    var (all, quiet) = (setting.Count(), new List<string>());
                    foreach (var one in setting)
                    {
                        tried++;
                        if (!(await DrawsAsync([.. made, one], AppTheme.Light).ConfigureAwait(true)).Moved && !(await DrawsAsync([.. made, one], AppTheme.Dark).ConfigureAwait(true)).Moved)
                        {
                            quiet.Add(one.To);
                        }
                    }

                    // As a widget's settings: a value that draws what the held one does is said, a setting no value of which draws is a finding.
                    var what = $"{at}{setting.Key}: {string.Join(" | ", quiet)}";
                    if (quiet.Count == all)
                    {
                        report.Fail($"{what} changes nothing on {Looked.Length} widgets");
                    }
                    else
                    {
                        report.Say(quiet.Count == 0 ? $"     {at}{setting.Key}: {all} changes, all drawn" : $"same {what} draws what it held, {all - quiet.Count} other values do not");
                    }
                }

                static int Unlike((Shot Still, Shot Again) two) => Differs(two.Still.Pixels, two.Still.Pixels, two.Again.Pixels);

                static bool Hides((Shot Still, Shot Again) two) => Unlike(two) >= Restless;

                async Task<(bool Moved, Shot Last)> DrawsAsync(IReadOnlyList<(string Path, string To)> with, AppTheme theme)
                {
                    var changed = await DrawAsync(with, theme).ConfigureAwait(true);
                    return (!Same(grounds[theme].Still, grounds[theme].Again, changed), changed);
                }

                foreach (var one in tries.Where(_ => made.Count < 2))
                {
                    await StateAsync([.. made, one]).ConfigureAwait(true);
                }
            }

            await StateAsync([]).ConfigureAwait(true);
        }
        finally
        {
            RegionFormat.Apply(before);
            DesignApplier.Apply(harness.Design);
            page.RequestedTheme = DesignApplier.Theme;
        }

        report.Expect(tried > 0, $"the app's settings: {tried} changes of {seen.Count} settings tried");

        EditBarRender.RenderSettingsHost Host(IReadOnlyList<(string Path, string To)> made)
        {
            var host = new EditBarRender.RenderSettingsHost();
            host.State.Design = harness.Design.Clone();
            foreach (var (path, to) in made)
            {
                Lines(host).First(l => l.Path == path && l.To == to).Do();
            }

            return host;
        }

        int Pixels(double dips) => (int)(dips * page.XamlRoot.RasterizationScale);

        static List<(string Path, string To, Action Do)> Lines(EditBarRender.RenderSettingsHost host)
        {
            var found = new List<(string, string, Action)>();
            var region = host.State.Preferences.Region;
            var formats = FormatLines.Of(WidgetFormats.Clock | WidgetFormats.WeekStart | WidgetFormats.Temperature, region, RegionFormat.Windows ?? RegionFormat.Language(Strings.Current), store => store(region));
            SettingsTries.Walk([SettingsMenu.Appearance(host), .. formats], string.Empty, found);
            return found;
        }

        async Task<Shot> DrawAsync(IReadOnlyList<(string Path, string To)> made, AppTheme theme)
        {
            var state = Host(made).State;
            if (!made.Any(m => m.Path.EndsWith("/mode", StringComparison.Ordinal)))
            {
                state.Design.Theme = theme;
            }

            DesignApplier.Apply(state.Design);
            page.RequestedTheme = DesignApplier.Theme;
            RegionFormat.Apply(RegionFormat.For(state.Preferences.Region));
            page.Children.Clear();
            var host = new NoticeRender.RenderCardHost(harness.Ticker) { Design = state.Design };
            var cards = new List<WidgetCard>();
            var (x, y, tall) = (Gap, Gap, 0.0);
            foreach (var kind in Looked.Select(id => ModuleCatalog.Widgets.FirstOrDefault(d => d.Id.Value == id)).OfType<WidgetDescriptor>())
            {
                var model = WidgetInstance.Create(kind.Id, new FracRect(0, 0, 0.1, 0.1));
                var box = SizeFit.Of(model).Natural;
                if (x + box.Width > PageWidth)
                {
                    (x, y, tall) = (Gap, y + tall, 0);
                }

                var card = new WidgetCard(host, model) { Width = box.Width, Height = box.Height };
                card.ApplyContentScale(WidgetScale.For(model, 1));
                Canvas.SetLeft(card, x);
                Canvas.SetTop(card, y);
                card.SetLiveRect(new FracRect(x / PageWidth, y / PageHeight, box.Width / PageWidth, box.Height / PageHeight));

                // The first two touch: joined cards have their own line between them.
                (x, tall) = (x + (cards.Count == 0 ? box.Width : Whole(box.Width)), Math.Max(tall, Whole(box.Height)));
                page.Children.Add(card);
                cards.Add(card);
            }

            // What a card shows only under a pointer or when something is missing: an item in each state, and a word that is not available.
            foreach (var lit in new[] { ItemState.Rest, ItemState.Hover, ItemState.Selected, ItemState.Disabled })
            {
                var item = new Border { Width = Whole(Gap * 4), Height = Gap * 2 };
                ItemFill.Paint(item, ItemRole.Chip, lit);
                item.Child = Family.Text(FamilyType.Body, lit == ItemState.Disabled ? ColourRole.TextDisabled : ColourRole.TextPrimary, lit.ToString());
                Canvas.SetLeft(item, Gap + ((int)lit * Whole(item.Width)));
                Canvas.SetTop(item, PageHeight - (Gap * 3));
                page.Children.Add(item);
            }

            try
            {
                page.UpdateLayout();
                WidgetCard.Join(cards, new ScreenMetrics(PageWidth, PageHeight), page.XamlRoot.RasterizationScale, editMode: false, _ => 0);
                await SampleAsync(cards, RenderArguments.PlainState).ConfigureAwait(true);
                await RenderWallpaper.WhenLoaded().ConfigureAwait(true);
                await RenderHarness.SettleAsync(page, "the app's settings").ConfigureAwait(true);
                var bitmap = new RenderTargetBitmap();
                await bitmap.RenderAsync(page);
                var pixels = (await bitmap.GetPixelsAsync()).ToArray();

                // A card's shadow past the page's edge makes the drawing larger: the page alone.
                var wide = Pixels(PageWidth) * 4;
                var rows = Pixels(PageHeight);
                var whole = new byte[wide * rows];
                for (var row = 0; row < Math.Min(rows, bitmap.PixelHeight); row++)
                {
                    Array.Copy(pixels, row * bitmap.PixelWidth * 4, whole, row * wide, Math.Min(wide, bitmap.PixelWidth * 4));
                }

                return new Shot(whole, Parts(page));
            }
            finally
            {
                cards.ForEach(c => c.Detach());
                page.Children.Clear();
            }
        }
    }
}
#endif
