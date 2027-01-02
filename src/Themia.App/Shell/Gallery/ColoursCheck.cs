#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24920] Debug only: the colours a widget says it has against those it draws. Every kind in every style, at its min, natural and max, in its default and each
/// preview state, on the sample machine, with a colour of its own in every slot: a slot no state draws is a finding, and so is a part that kept the theme's colour for
/// a slot. [S-25137] On its card and Transparent, and after each change on its Layout tab: a slot offered then that is not drawn where it was before is a
/// finding too. What a kind draws in a role it has no slot for is listed beside it (a status mark, a failure), no finding.
/// </summary>
internal static class ColoursCheck
{
    private const string Scope = "colours-check";

    /// <summary>A colour for each slot no theme has, and which reads on a card of either mode.</summary>
    private static readonly string[] Hues = ["#B5179E", "#A0522D", "#008B8B", "#8A6D00", "#D4237A", "#5F7F1F", "#7B68EE", "#C04000", "#2E8B8B", "#9932CC", "#B8401F", "#4F7F7F", "#AA5577", "#77774F"];

    /// <summary>Slots no preview state shows, each with what does: a state the sample machine and its accounts are never in.</summary>
    internal static readonly Dictionary<(string Kind, ColourRole Role), string> Unseen = new()
    {
        [("batteryHealth", ColourRole.Caution)] = "a battery between worn and poor",
        [("pingLoss", ColourRole.Caution)] = "a few pings lost, not all",
        [("pingAnswered", ColourRole.Caution)] = "a few pings lost, not all",
        [("weatherWind", ColourRole.Critical)] = "a storm",
        [("meeting", ColourRole.Accent)] = "one calendar without a colour",
        [("calendarWeek", ColourRole.Accent)] = "one calendar without a colour",
        [("calendarStrip", ColourRole.Accent)] = "one calendar without a colour",
        [("calendarDay", ColourRole.Accent)] = "one calendar without a colour",
        [("calendarAgenda", ColourRole.Accent)] = "one calendar without a colour",
    };

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "colours",
        "<out.txt> [--theme light|dark] [--kinds a,b]",
        """
        every kind (or those named) in every style and state, on its card and Transparent, each of its colours changed: one it never draws, or a part that kept the theme's,
        is a finding, PASS or FAIL [S-24920], and one still offered after a change of its layout took it away [S-25137]; beside each kind the roles it draws without a slot
        """,
        RunAsync,
        Theme: args => string.Equals(RenderCommandLine.Option(args, "--theme"), "light", StringComparison.OrdinalIgnoreCase) ? AppTheme.Light : AppTheme.Dark);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outPath = run.PathArg(0);
        var only = run.Option("--kinds")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
        var kinds = ModuleCatalog.Widgets.Select(d => d.Id).Where(id => only is null || only.Contains(id.Value)).ToList();
        if (only?.Except(kinds.Select(k => k.Value), StringComparer.Ordinal).ToList() is { Count: > 0 } unknown)
        {
            throw run.Usage($"no such kind in this build: {string.Join(", ", unknown)}");
        }

        using var harness = RenderHarness.Open(run);
        harness.PutDesignInForce();
        var page = new Canvas();
        var window = harness.MakeWindow("Themia colours check", new Grid { Children = { page } });
        UiLanguage.ApplyLanguageOnly(page);
        window.Show(2400, 1400);
        harness.UseServices(sampleMachine: true);
        var host = harness.CardHost();

        var lines = new List<string>();
        var findings = 0;
        foreach (var kind in kinds)
        {
            var styles = WidgetStyles.For(kind).Select(s => ((int?)s.Value, s.Name)).DefaultIfEmpty(((int?)null, "-"));
            foreach (var (style, name) in styles)
            {
                var model = Styled(kind, style);
                var slots = SlotsOf(model);
                var (drawn, kept, failed) = await DrawnAsync(page, host, kind, style, null).ConfigureAwait(true);
                List<string> wrong = [.. Wrong(kind, slots, drawn, kept, failed)];
                if (slots.Count > 0)
                {
                    var bare = await DrawnAsync(page, host, kind, style, Bare).ConfigureAwait(true);
                    wrong.AddRange(Wrong(kind, slots, bare.Drawn, bare.Kept, bare.Failed).Select(w => $"Transparent: {w}"));
                    wrong.AddRange(await ChangedAsync(page, host, model, style, drawn).ConfigureAwait(true));
                }

                findings += wrong.Count;
                var others = drawn.Where(d => slots.All(s => s.Role != d.Key)).Select(d => $"{ColourSlots.Key(d.Key)} ({d.Value})");
                lines.Add($"{(wrong.Count == 0 ? "ok" : "FINDING")}\t{kind.Value}\t{name}\tslots: {string.Join(", ", slots.Select(s => $"{ColourSlots.Key(s.Role)}={s.Label.Text()}"))}\tno slot: {string.Join(", ", others)}\t{string.Join("; ", wrong)}");
                Console.WriteLine($"colours: {lines[^1]}");
            }
        }

        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outPath)!);
        await File.WriteAllLinesAsync(outPath, lines).ConfigureAwait(true);
        Console.WriteLine($"colours: {(findings == 0 ? "PASS" : "FAIL")} {findings} findings over {lines.Count} faces of {kinds.Count} kinds; wrote {outPath}");
        return findings == 0 ? RenderCommandLine.Passed : RenderCommandLine.Failed;
    }

    private static WidgetInstance Styled(WidgetId kind, int? style)
    {
        var model = WidgetInstance.Create(kind, new FracRect(0, 0, 0.1, 0.1));
        if (style is { } value)
        {
            WidgetStyles.Set(model.Config, value);
        }

        return model;
    }

    private static IReadOnlyList<ColourSlot> SlotsOf(WidgetInstance model) => ModuleCatalog.Of(model.Kind).Colours(model.Config);

    private static void Bare(WidgetInstance model) => model.Background = WidgetGrounds.On(WidgetGround.Transparent, WidgetGrounds.AppWide, model.Background);

    private static IEnumerable<string> Wrong(WidgetId kind, IReadOnlyList<ColourSlot> slots, SortedDictionary<ColourRole, string> drawn, SortedSet<ColourRole> kept, List<string> failed) =>
    [
        .. slots.Where(s => !drawn.ContainsKey(s.Role) && !Unseen.ContainsKey((kind.Value, s.Role))).Select(s => $"{ColourSlots.Key(s.Role)} '{s.Label.Text()}' is never drawn"),
        .. kept.Select(k => $"{ColourSlots.Key(k)} keeps the theme's colour somewhere"),
        .. failed,
    ];

    /// <summary>
    /// [S-25137] The slots <paramref name="model"/> still offers after each change on its Layout tab and no longer draws, looked for in the states that
    /// drew them before (<paramref name="before"/>); one the change brings is looked for in every state.
    /// </summary>
    private static async Task<List<string>> ChangedAsync(Canvas page, NoticeRender.RenderCardHost host, WidgetInstance model, int? style, SortedDictionary<ColourRole, string> before)
    {
        var wrong = new List<string>();
        foreach (var change in SettingsTries.Layout(model).DistinctBy(t => t.Id))
        {
            var changed = model.Clone();
            change.Do(changed);
            var slots = SlotsOf(changed).Where(s => !Unseen.ContainsKey((model.Kind.Value, s.Role))).ToList();
            if (slots.Count == 0)
            {
                continue;
            }

            HashSet<string>? states = slots.TrueForAll(s => before.ContainsKey(s.Role)) ? [.. slots.Select(s => before[s.Role])] : null;
            List<string> missed = [];

            // At its natural size first, where nearly all show; what does not is looked for at the others, then in every state.
            foreach (var (among, naturalAlone) in new[] { (states, true), (states, false), (null, false) })
            {
                var (drawn, _, failed) = await DrawnAsync(page, host, model.Kind, style, change.Do, among, naturalAlone).ConfigureAwait(true);
                missed = [.. Wrong(model.Kind, slots, drawn, [], failed)];
                if (missed.Count == 0)
                {
                    break;
                }
            }

            wrong.AddRange(missed.Select(w => $"{change.Id}: {w}"));
        }

        return wrong;
    }

    /// <summary>
    /// What one face draws over all its states (or <paramref name="only"/> those), which stand side by side: each role with the first state it was seen in, and the
    /// slots a part kept the theme's colour for. <paramref name="change"/> is made on each widget first.
    /// </summary>
    private static async Task<(SortedDictionary<ColourRole, string> Drawn, SortedSet<ColourRole> Kept, List<string> Failed)> DrawnAsync(
        Canvas page, NoticeRender.RenderCardHost host, WidgetId kind, int? style, Action<WidgetInstance>? change, HashSet<string>? only = null, bool naturalAlone = false)
    {
        var drawn = new SortedDictionary<ColourRole, string>();
        var kept = new SortedSet<ColourRole>();
        var failed = new List<string>();
        var faces = new List<(string? State, List<WidgetCard> Cards, List<TextBlock> Labels, List<CheckedSize> Tiers)>();
        try
        {
            var roles = ColourSlots.Roles.ToList();
            void Put(string? state)
            {
                List<CheckedSize> tiers = [.. SizeFit.CheckedAt(SizeFit.Of(kind, style)).Where(t => !naturalAlone || t.Name == CheckedSize.Natural)];
                var cards = new List<WidgetCard>();
                faces.Add((state, cards, WidgetRender.Place(page, host, kind, style, tiers, cards, change), tiers));
                foreach (var card in cards)
                {
                    card.Model.Colours = ModuleCatalog.Of(kind).Colours(card.Model.Config)
                        .Aggregate(WidgetColours.None, (own, slot) => own.With(slot.Role, ColourPair.Of(Hues[roles.IndexOf(slot.Role)])));
                    card.ApplyDesign();
                }
            }

            Put(null);
            await RenderHarness.SettleAsync(page, kind.Value).ConfigureAwait(true);
            if (faces[0].Cards[0].View is IWidgetPreviewState offered)
            {
                foreach (var state in offered.PreviewStates.Where(s => !FamilyCheckRender.Skip.Contains(s) && only?.Contains(s) != false))
                {
                    Put(state);
                }

                await RenderHarness.SettleAsync(page, kind.Value).ConfigureAwait(true);
                foreach (var (state, cards, labels, tiers) in faces.Where(f => f.State is not null))
                {
                    foreach (var card in cards)
                    {
                        if (card.ShowsSetup)
                        {
                            card.RunForPreview();
                        }

                        if (card.View is IWidgetPreviewState preview)
                        {
                            await preview.ShowPreviewStateAsync(state!).ConfigureAwait(true);
                        }
                    }

                    _ = WidgetRender.Refit(page, cards, labels, tiers);
                }

                await RenderHarness.SettleAsync(page, kind.Value).ConfigureAwait(true);
            }

            foreach (var (state, card) in faces.SelectMany(f => f.Cards.Select(c => (f.State, c))))
            {
                foreach (var root in card.FamilyRoots())
                {
                    Visit(root, (role, brush) =>
                    {
                        drawn.TryAdd(role, state ?? "default");
                        if (card.Model.Colours.Of(role).IsSet && ReferenceEquals(brush, DesignApplier.Counterpart(brush, DesignApplier.IsDark)))
                        {
                            kept.Add(role);
                        }
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{kind.Value} could not be checked", ex);
            failed.Add($"could not be drawn: {ex.GetType().Name}");
        }
        finally
        {
            foreach (var card in faces.SelectMany(f => f.Cards))
            {
                card.Detach();
            }

            page.Children.Clear();
        }

        return (drawn, kept, failed);
    }

    /// <summary>Every role a slot may have that something visible under <paramref name="node"/> is drawn in.</summary>
    private static void Visit(DependencyObject node, Action<ColourRole, Brush> visit)
    {
        if (node is UIElement { Visibility: not Visibility.Visible } or UIElement { Opacity: 0 })
        {
            return;
        }

        // A path on a canvas has no size of its own, one with nothing to draw may have its panel's, and a group of lines says no bounds.
        if (node is Microsoft.UI.Xaml.Shapes.Path path ? path.Data is { } drawn && (path.Stroke is not null || drawn.Bounds is { Width: > 0 } or { Height: > 0 }) : node is FrameworkElement { ActualWidth: > 0, ActualHeight: > 0 })
        {
            foreach (var property in InkScope.Colours(node))
            {
                Saw(node.GetValue(property));
            }

            if (node is TextBlock text)
            {
                foreach (var inline in text.Inlines)
                {
                    Saw(inline.GetValue(TextElement.ForegroundProperty));
                }
            }

            if (node is Control control)
            {
                foreach (var value in control.Resources.Values)
                {
                    Saw(value);
                }
            }
        }

        if (node is IconElement)
        {
            return;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            Visit(VisualTreeHelper.GetChild(node, i), visit);
        }

        void Saw(object? value)
        {
            if (value is Brush brush && DesignApplier.ResourceOf(brush) is { } key
                && ColourRoles.Of(key.StartsWith(ColourRoles.FamilyPrefix, StringComparison.Ordinal) ? key[ColourRoles.FamilyPrefix.Length..] : key) is { } role
                && ColourSlots.Roles.Contains(role))
            {
                visit(role, brush);
            }
        }
    }
}
#endif
