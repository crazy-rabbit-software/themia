#if DEBUG
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-23861] The parts of the check.</summary>
internal static partial class LayoutCycleCheck
{
    /// <summary>A card that did not come to an end once (the folder held the app still for good): its kind, style, scales, state and size.</summary>
    private sealed record Known(string Kind, int? Style, double Scale, double Content, string State, double Width, double Height);

    private static readonly Known[] Cases =
    [
        new("calendarDay", null, 1.75, 1.25, "searchClosed", 282.18, 544.93),
        new("calendarDay", null, 1.75, 1.1, "days", 100, 30),
        new("folder", 2, 1.5, 1.5, "sample", 300, 200),
    ];

    private static async Task<int> KnownAsync(Stage stage, RenderHarness harness)
    {
        var laid = 0;
        foreach (var one in Cases.Where(c => c.Scale == stage.Scale))
        {
            var widget = WidgetInstance.Create(ModuleCatalog.Widgets.First(w => w.Id.Value == one.Kind).Id, new FracRect(0, 0, 0.2, 0.2));
            if (one.Style is { } style)
            {
                WidgetStyles.Set(widget.Config, style);
            }

            widget.Background = WidgetGrounds.Shown(WidgetGround.Card, WidgetGrounds.AppWide, widget.Background);
            await StandAsync(stage, harness, widget, one.Content, one.State, $"{one.Kind} {one.Style} content {one.Content} {one.State}", async (card, said) =>
            {
                // A day's few minutes over and under: what stands in it moves with the clock.
                for (var dx = -6; dx <= 6; dx++)
                {
                    laid++;
                    stage.Lay($"{said} {one.Width + dx}x{one.Height}", () => (card.Width, card.Height) = (one.Width + dx, one.Height));
                }

                await Task.Yield();
            }).ConfigureAwait(true);
        }

        return laid;
    }

    /// <summary>A card of <paramref name="widget"/> in its state, handed to <paramref name="then"/>, and taken down.</summary>
    private static async Task StandAsync(Stage stage, RenderHarness harness, WidgetInstance widget, double content, string? state, string said, Func<WidgetCard, string, Task> then)
    {
        // Said before it is laid: of one that never comes back it is the last line.
        Console.WriteLine($"> {stage.Scale:P0} {said}");
        var natural = SizeFit.Of(widget.Config).Natural;
        var card = new WidgetCard(harness.CardHost(), widget) { Width = natural.Width, Height = natural.Height };
        try
        {
            card.ApplyEditMode(false);
            card.ApplyContentScale(content);
            if (!stage.Lay(said + " made", () => stage.Page.Children.Add(card)))
            {
                return;
            }

            if (state is not null && card.View is IWidgetPreviewState preview)
            {
                if (card.ShowsSetup)
                {
                    card.RunForPreview();
                }

                await preview.ShowPreviewStateAsync(state).ConfigureAwait(true);
            }
            else
            {
                await SampleCards.ShowAsync([card], () => false, Scope).ConfigureAwait(true);
            }

            if (stage.Lay(said + " shown"))
            {
                await then(card, said).ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            stage.Ended(said + " shown", ex);
        }
        finally
        {
            card.Detach();
            stage.Page.Children.Clear();
        }
    }

    /// <summary>Every kind and style: every width of the grid at its natural height, every height at its natural width, and both together.</summary>
    private static async Task<int> KindsAsync(Stage stage, RenderHarness harness, HashSet<string>? only, int[] shard)
    {
        var laid = 0;
        var at = 0;
        foreach (var kind in ModuleCatalog.Widgets.Select(w => w.Id).Where(k => only is null || only.Contains(k.Value)))
        {
            foreach (var style in WidgetStyles.For(kind).Select(s => ((int, string)?)(s.Value, s.Name)).DefaultIfEmpty(null))
            {
                if (++at % shard[1] != shard[0] % shard[1])
                {
                    continue;
                }

                var widget = WidgetInstance.Create(kind, new FracRect(0, 0, 0.2, 0.2));
                if (style is { } one)
                {
                    WidgetStyles.Set(widget.Config, one.Item1);
                }

                var ground = at / shard[1] % 2 == 0 ? WidgetGround.Card : WidgetGround.Transparent;
                widget.Background = WidgetGrounds.Shown(ground, WidgetGrounds.AppWide, widget.Background);
                var natural = SizeFit.Of(widget.Config).Natural;
                await StandAsync(stage, harness, widget, 1, null, $"{kind.Value} {style?.Item2} {ground}", async (card, said) =>
                {
                    var most = (W: Math.Min(900, natural.Width * 2), H: Math.Min(900, natural.Height * 2));
                    List<(double W, double H)> sizes = [];
                    for (var i = 2; i <= 90; i++)
                    {
                        (double, double)[] three = [(i * 10, natural.Height), (natural.Width, i * 10), (i * 10, i * 10)];
                        sizes.AddRange(three.Where(s => s.Item1 <= most.W && s.Item2 <= most.H));
                    }

                    var found = stage.Found;
                    foreach (var (w, h) in sizes.TakeWhile(_ => stage.Found == found))
                    {
                        stage.Lay($"{said} {w}x{h}", () => (card.Width, card.Height) = (w, h));
                        if (++laid % 30 == 0)
                        {
                            await Task.Delay(1).ConfigureAwait(true);
                        }
                    }
                }).ConfigureAwait(true);
            }
        }

        return laid;
    }

    /// <summary>Cards dealt by the dice: a seed deals the same card, states and sizes again.</summary>
    private static async Task<int> MixedAsync(Stage stage, RenderHarness harness, HashSet<string>? only, int seconds, int seed)
    {
        var kinds = ModuleCatalog.Widgets.Select(w => w.Id).Where(k => only is null || only.Contains(k.Value)).ToList();
        var laid = 0;
        for (var clock = Stopwatch.StartNew(); clock.Elapsed.TotalSeconds < seconds; seed++)
        {
            var dice = new Random(seed);
            var widget = WidgetInstance.Create(kinds[dice.Next(kinds.Count)], new FracRect(0, 0, 0.2, 0.2));
            var said = $"seed {seed} {widget.Kind.Value}";
            if (WidgetStyles.For(widget.Kind) is { Count: > 0 } styles)
            {
                var style = styles[dice.Next(styles.Count)];
                WidgetStyles.Set(widget.Config, style.Value);
                said += " " + style.Name;
            }

            said += Vary(dice, widget.Config);
            var ground = dice.Next(2) == 0 ? WidgetGround.Card : WidgetGround.Transparent;
            widget.Background = WidgetGrounds.Shown(ground, WidgetGrounds.AppWide, widget.Background);
            var content = dice.Next(2) == 0 ? 1 : new[] { 0.75, 0.9, 1.1, 1.25, 1.5 }[dice.Next(5)];
            var states = States(harness, widget);
            var state = states.Count == 0 ? null : states[dice.Next(states.Count)];
            await StandAsync(stage, harness, widget, content, state, $"{said} {ground} content {content} {state}", async (card, name) =>
            {
                var natural = SizeFit.Of(widget.Config).Natural;
                var (wide, tall) = (Math.Min(900, natural.Width * 2.5), Math.Min(900, natural.Height * 2.5));
                var marks = All<KitStatus>(card).ToList();
                var found = stage.Found;
                for (var i = 0; i < 60 && stage.Found == found; i++)
                {
                    // On the grid mostly; between its lines as after a change of the display's scale.
                    double Length(double most) => dice.Next(8) == 0 ? Math.Round(20 + (dice.NextDouble() * most), 2) : 20 + (10 * dice.Next((int)(most / 10)));
                    var (w, h) = (Length(wide), Length(tall));
                    var at = $"{name} {w}x{h}";
                    if (dice.Next(6) == 0)
                    {
                        var (bad, busy) = (dice.Next(2) == 0, dice.Next(2) == 0);
                        at += $" {(bad ? "a problem" : "no problem")}{(busy ? " loading" : string.Empty)}";
                        marks.ForEach(m => m.Show(bad ? ["a problem"] : [], busy));
                    }

                    stage.Lay(at, () => (card.Width, card.Height) = (w, h));
                    if (++laid % 12 == 0)
                    {
                        await Task.Delay(1).ConfigureAwait(true);
                        stage.Lay(at + ", a frame later");
                    }
                }
            }).ConfigureAwait(true);
        }

        return laid;
    }

    private static readonly Dictionary<string, IReadOnlyList<string>> StatesOf = new(StringComparer.Ordinal);

    /// <summary>The states a kind's view can show.</summary>
    private static IReadOnlyList<string> States(RenderHarness harness, WidgetInstance widget)
    {
        if (!StatesOf.TryGetValue(widget.Kind.Value, out var states))
        {
            var card = new WidgetCard(harness.CardHost(), widget);
            StatesOf[widget.Kind.Value] = states = card.View is IWidgetPreviewState preview ? [.. preview.PreviewStates] : [];
            card.Detach();
        }

        return states;
    }

    /// <summary>Up to three settings of <paramref name="config"/> put on another value; what was set.</summary>
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Debug builds only, which are not trimmed")]
    private static string Vary(Random dice, WidgetConfig config)
    {
        var settings = config.GetType().GetProperties()
            .Where(p => p is { CanRead: true, CanWrite: true } && p.GetIndexParameters().Length == 0 && (p.PropertyType == typeof(bool) || p.PropertyType == typeof(int) || p.PropertyType.IsEnum)).ToList();
        var said = string.Empty;
        for (var i = dice.Next(4); i > 0 && settings.Count > 0; i--)
        {
            var one = settings[dice.Next(settings.Count)];
            object value;
            if (one.PropertyType.IsEnum)
            {
                var values = one.PropertyType.GetEnumValuesAsUnderlyingType();
                value = Enum.ToObject(one.PropertyType, values.GetValue(dice.Next(values.Length))!);
            }
            else
            {
                value = one.PropertyType == typeof(bool) ? dice.Next(2) == 0 : dice.Next(1, 12);
            }

            one.SetValue(config, value);
            said += $" {one.Name}={value}";
        }

        return said;
    }

    private static readonly string[] Searches = ["calendar", "weather forecast", "cpu", "zzzz", "notes", "batterie", "e"];

    /// <summary>The widget gallery as it is used, in every width a display has: tabs, grounds, a search letter by letter, scrolled, on another display.</summary>
    private static async Task<int> GalleryAsync(Stage stage, RenderHarness harness, int seconds, int seed)
    {
        var laid = 0;
        for (var clock = Stopwatch.StartNew(); clock.Elapsed.TotalSeconds < seconds; seed++)
        {
            var dice = new Random(seed);
            using var gallery = new WidgetGalleryView(new WidgetGalleryCommands((_, _, _, _) => { }, () => { }), null, harness.Design,
                AddPage.Of([.. ModuleCatalog.Widgets.Select(d => d.Id)], ReadyMadeGroups.Offered()));
            stage.Page.Children.Add(gallery);
            var said = $"gallery seed {seed}";
            var found = stage.Found;
            async Task DoAsync(string what, Action act)
            {
                Console.WriteLine($"> {stage.Scale:P0} {said} {what}");
                laid++;
                stage.Lay($"{said} {what}", act);

                // Its samples come in over the next frames.
                for (var frame = dice.Next(6); frame > 0; frame--)
                {
                    await Task.Delay(16).ConfigureAwait(true);
                    stage.Lay($"{said} {what}, later");
                }
            }

            for (var step = 0; step < 40 && stage.Found == found && clock.Elapsed.TotalSeconds < seconds; step++)
            {
                switch (step == 0 ? 0 : dice.Next(7))
                {
                    case 0:
                        var width = dice.Next(3) == 0 ? new[] { 1280, 1536, 1920, 2194, 2560, 3840 }[dice.Next(6)] : dice.Next(640, 3841);
                        var height = Math.Round(width * new[] { 0.5625, 0.625, 0.42, 1.2 }[dice.Next(4)]);
                        var content = new[] { 1, 1, 0.75, 0.9, 1.1, 1.25, 1.5 }[dice.Next(7)];
                        var work = new DipRect(0, 0, width, height - 48);
                        await DoAsync($"{width}x{height} content {content}", () => gallery.Place(new ScreenMetrics(width, height), stage.Scale, work, 56, work, content, null)).ConfigureAwait(true);
                        break;
                    case 1 or 2:
                        var tab = gallery.Categories[dice.Next(gallery.Categories.Count)].Id;
                        await DoAsync($"tab {tab}", () => gallery.ShowCategory(tab)).ConfigureAwait(true);
                        break;
                    case 3:
                        var ground = WidgetGalleryView.Ground == WidgetGround.Card ? WidgetGround.Transparent : WidgetGround.Card;
                        await DoAsync($"on {ground}", () => gallery.ShowOn(ground)).ConfigureAwait(true);
                        break;
                    case 4:
                        var word = Searches[dice.Next(Searches.Length)];
                        for (var letters = 1; letters <= word.Length; letters++)
                        {
                            await DoAsync($"search {word[..letters]}", () => gallery.Search(word[..letters])).ConfigureAwait(true);
                        }

                        break;
                    default:
                        var to = dice.Next(gallery.MostScroll + 1);
                        await DoAsync($"scrolled {to}", () => gallery.ScrollTo(to)).ConfigureAwait(true);
                        break;
                }
            }

            stage.Page.Children.Clear();
        }

        return laid;
    }
}
#endif
