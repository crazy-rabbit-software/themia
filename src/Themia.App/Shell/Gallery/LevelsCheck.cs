#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Readings;
using Themia.Sdk.WinUI.Timers;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-25147] Debug only: a value's level colours the value and its graph, never what they stand on. Every kind in every style and preview state, at its
/// min, natural and max, on Card and on Transparent, held to two things. A state that warns has the grounds, the edges and the places of its parts that
/// one that does not has. And the same words in the plain colour, in caution and in critical stand in the same boxes, part by part.
/// </summary>
internal static class LevelsCheck
{
    private const string Scope = "levels-check";

    /// <summary>Kinds whose colour says what a press did or will do, no value's level: they keep their ground ([S-21059]).</summary>
    private static bool Presses(FrameworkElement view) => view is PowerButtonView or QuickToggleView;

    /// <summary>What a still picture lies on, where a live one lies on nothing: the picture covers it.</summary>
    private const string PictureGround = "ControlSolidFillColorDefaultBrush";

    /// <summary>A thing that is not there has no reading, and so no graph to stand where one that is there has it ([S-21386]): no value's level.</summary>
    private const string Absent = "unavailable";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "levels",
        "<out.txt> [--theme light|dark] [--kinds a,b]",
        """
        every kind (or those named) in every style and state, on Card and on Transparent: a background or an edge that changes with a value's
        level, or a part that moves or changes size with it, is a finding, PASS or FAIL [S-25147]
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
        var window = harness.MakeWindow("Themia levels check", new Grid { Children = { page } });
        UiLanguage.ApplyLanguageOnly(page);
        window.Show(2400, 1400);
        harness.UseServices(sampleMachine: true);
        var host = harness.CardHost();

        var lines = new List<string>();
        var (findings, warned, turned) = (0, 0, 0);
        foreach (var kind in kinds)
        {
            foreach (var (style, name) in WidgetStyles.For(kind).Select(s => ((int?)s.Value, s.Name)).DefaultIfEmpty(((int?)null, "-")))
            {
                foreach (var ground in new[] { WidgetGround.Card, WidgetGround.Transparent })
                {
                    var face = await FaceAsync(page, host, kind, style, ground).ConfigureAwait(true);
                    findings += face.Wrong.Count;
                    warned += face.Warned.Count;
                    turned += face.Turned;
                    lines.Add($"{(face.Wrong.Count == 0 ? "ok" : "FINDING")}\t{kind.Value}\t{name}\t{ground}\twarns in: {string.Join(", ", face.Warned.Order(StringComparer.Ordinal))}\trecoloured: {face.Turned}\t{string.Join("; ", face.Wrong)}");
                    if (face.Wrong.Count > 0)
                    {
                        Console.WriteLine($"levels: {lines[^1]}");
                    }
                }
            }
        }

        // A check that found nothing to look at says nothing.
        if (only is null && (warned == 0 || turned == 0))
        {
            findings++;
            lines.Add("FINDING\tno state warned, or no face was recoloured");
        }

        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outPath)!);
        await File.WriteAllLinesAsync(outPath, lines).ConfigureAwait(true);
        Console.WriteLine($"levels: {(findings == 0 ? "PASS" : "FAIL")} {findings} findings over {lines.Count} faces of {kinds.Count} kinds, {warned} states that warn, {turned} faces recoloured; wrote {outPath}");
        return findings == 0 ? RenderCommandLine.Passed : RenderCommandLine.Failed;
    }

    private sealed record Face(List<string> Wrong, SortedSet<string> Warned, int Turned);

    private static async Task<Face> FaceAsync(Canvas page, NoticeRender.RenderCardHost host, WidgetId kind, int? style, WidgetGround ground)
    {
        var (wrong, warned, turned) = (new List<string>(), new SortedSet<string>(StringComparer.Ordinal), 0);
        var fill = ground == WidgetGround.Transparent ? new FillChoice { Kind = FillKind.Transparent } : new FillChoice();
        var faces = new List<(string State, List<WidgetCard> Cards, List<TextBlock> Labels, List<CheckedSize> Tiers)>();
        try
        {
            void Put(string state)
            {
                List<CheckedSize> tiers = [.. SizeFit.CheckedAt(SizeFit.Of(kind, style))];
                var cards = new List<WidgetCard>();
                faces.Add((state, cards, WidgetRender.Place(page, host, kind, style, tiers, cards, m => m.Background = fill.Clone()), tiers));
            }

            Put("default");
            await RenderHarness.SettleAsync(page, kind.Value).ConfigureAwait(true);
            if (faces[0].Cards[0].View is IWidgetPreviewState offered)
            {
                foreach (var state in offered.PreviewStates.Where(s => !FamilyCheckRender.Skip.Contains(s)))
                {
                    Put(state);
                }

                await RenderHarness.SettleAsync(page, kind.Value).ConfigureAwait(true);
                foreach (var (state, cards, labels, tiers) in faces.Skip(1))
                {
                    foreach (var card in cards)
                    {
                        if (card.ShowsSetup)
                        {
                            card.RunForPreview();
                        }

                        if (card.View is IWidgetPreviewState preview)
                        {
                            await preview.ShowPreviewStateAsync(state).ConfigureAwait(true);
                        }
                    }

                    _ = WidgetRender.Refit(page, cards, labels, tiers);
                }

                await RenderHarness.SettleAsync(page, kind.Value).ConfigureAwait(true);
            }

            var looks = faces.SelectMany(f => f.Cards.Select((c, i) => (f.State, Tier: i, Card: c, Look: LookOf(c)))).ToList();
            foreach (var (state, tier, card, look) in looks.Where(l => l.Look.Warns && !l.Look.Troubled && !Presses(l.Card.View)))
            {
                warned.Add(state);
                if (look.Grounds.Any(g => g.Contains("CautionBackground", StringComparison.Ordinal) || g.Contains("CriticalBackground", StringComparison.Ordinal)))
                {
                    wrong.Add($"{state} {tier}: lies on its level's own ground");
                }

                // The first state of the same size that does not warn and is the widget itself, no message.
                if (looks.FirstOrDefault(l => l.Tier == tier && l.Look is { Warns: false, Messaged: false } && !l.Card.ShowsSetup && ItemGrounds(l.Card) == ItemGrounds(card) && l.Card.Width == card.Width && l.Card.Height == card.Height) is { Card: not null } plain)
                {
                    if (!look.Grounds.SequenceEqual(plain.Look.Grounds))
                    {
                        wrong.Add($"{state} {tier}: stands on {string.Join("+", look.Grounds)}, {plain.State} on {string.Join("+", plain.Look.Grounds)}");
                    }

                    if (look.Edges != plain.Look.Edges)
                    {
                        wrong.Add($"{state} {tier}: its edges are {look.Edges}, {plain.State}'s {plain.Look.Edges}");
                    }

                    if (state != Absent && !look.Bodies.SequenceEqual(plain.Look.Bodies))
                    {
                        wrong.Add($"{state} {tier}: its parts stand at {string.Join(" ", look.Bodies)}, {plain.State}'s at {string.Join(" ", plain.Look.Bodies)}");
                    }
                }
            }

            foreach (var (state, tier, card, _) in looks)
            {
                turned += Recolour(card, what => wrong.Add($"{state} {tier}: {what}"));
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{kind.Value} could not be checked", ex);
            wrong.Add($"could not be drawn: {ex.GetType().Name} {ex.Message}");
        }
        finally
        {
            foreach (var card in faces.SelectMany(f => f.Cards))
            {
                card.Detach();
            }

            page.Children.Clear();
        }

        return new Face(wrong, warned, turned);
    }

    /// <summary>The same words of every frame on <paramref name="card"/> in the plain colour, in caution and in critical: how many were, and what moved.</summary>
    private static int Recolour(WidgetCard card, Action<string> found)
    {
        ColourRole[] roles = [ColourRole.TextPrimary, ColourRole.Caution, ColourRole.Critical];
        var done = 0;
        foreach (var node in Visible(card).ToList())
        {
            Action<ColourRole>? show = node switch
            {
                MeterFrame { Shown: { Bare: false } facts } meter => role => meter.Show(facts with { Role = role }),
                TimeFrameView { Shown: { } shown } time => role => time.Show(shown with { Role = role }),
                HeadView { Phrase: { IsEmpty: false } phrase } head => role => head.Phrase = new ItemFact([.. phrase.Runs.Select(r => r with { Role = role })]),
                _ => null,
            };
            if (show is null)
            {
                continue;
            }

            done++;

            // Once beforehand: what the first new words lay out again for any reason is no colour's.
            show(ColourRole.Caution);
            card.UpdateLayout();
            List<string>? plain = null;
            foreach (var role in roles)
            {
                show(role);
                card.UpdateLayout();
                var stands = Boxes(card);
                plain ??= stands;
                if (!plain.SequenceEqual(stands))
                {
                    found($"{node.GetType().Name} in {role}: {string.Join(", ", stands.Except(plain).Take(3))} for {string.Join(", ", plain.Except(stands).Take(3))}");
                }
            }
        }

        return done;
    }

    private sealed record Look(bool Warns, bool Troubled, bool Messaged, List<string> Grounds, string Edges, List<string> Bodies);

    /// <summary>How many of its items have a ground each on a Transparent card ([S-16640]): one alone is as large as the widget.</summary>
    private static int? ItemGrounds(WidgetCard card) => (card.View as IWidgetGrounds)?.Grounds?.Count;

    private static Look LookOf(WidgetCard card)
    {
        var all = Visible(card).ToList();
        return new Look(
            all.Any(n => Inks(n).Any(k => k is "SystemFillColorCautionBrush" or "SystemFillColorCriticalBrush")),
            all.Any(n => n is MessageView { State.Kind: StatusKind.Problem }),
            all.Any(n => n is MessageView { State: not null }),
            [.. all.OfType<FrameworkElement>().Where(e => Covers(e, card)).SelectMany(Fills).Where(f => f != PictureGround)],
            card.View.Margin.ToString(),
            [.. all.OfType<FrameworkElement>().Where(e => e is HeadView or MeterPanel or TimeFace).Select(e => Box(e, card))]);
    }

    /// <summary>Every part that is drawn: what it is, what it says and its box, without the shadows, which are the level's own.</summary>
    private static List<string> Boxes(WidgetCard card)
        => [.. Visible(card).OfType<FrameworkElement>().Where(static e => !Inks(e).Contains("ThemiaInkShadowBrush"))
            .Select(e => $"{e.GetType().Name} {(e is TextBlock text ? string.Concat(text.Inlines.OfType<Run>().Select(r => r.Text)) + " " : string.Empty)}{Box(e, card)}{string.Concat(Covers(e, card) ? Fills(e) : [])}")];

    private static string Box(FrameworkElement element, WidgetCard card)
    {
        var at = element.TransformToVisual(card).TransformPoint(default);
        return $"{at.X:0.#},{at.Y:0.#} {element.ActualWidth:0.#}x{element.ActualHeight:0.#}";
    }

    /// <summary>Whether it is large enough to be what the widget stands on.</summary>
    private static bool Covers(FrameworkElement element, WidgetCard card)
        => element.ActualWidth >= card.ActualWidth * 0.8 && element.ActualHeight >= card.ActualHeight * 0.8;

    private static IEnumerable<string> Fills(FrameworkElement element)
    {
        Brush? fill = element switch
        {
            Border border => border.Background,
            Panel panel => panel.Background,
            ContentPresenter presenter => presenter.Background,
            Rectangle rectangle => rectangle.Fill,
            _ => null,
        };
        if (fill is SolidColorBrush { Color.A: 0 } or null)
        {
            yield break;
        }

        yield return DesignApplier.ResourceOf(fill) ?? (fill is SolidColorBrush solid ? solid.Color.ToString() : fill.GetType().Name);
    }

    /// <summary>The theme resources of a text's or a glyph's colours.</summary>
    private static IEnumerable<string> Inks(DependencyObject node)
    {
        IEnumerable<Brush?> brushes = node switch
        {
            TextBlock { Inlines.Count: > 0 } text => [text.Foreground, .. text.Inlines.OfType<Run>().Select(r => r.Foreground)],
            IconElement icon => [icon.Foreground],
            _ => [],
        };
        return brushes.OfType<Brush>().Select(DesignApplier.ResourceOf).OfType<string>();
    }

    private static IEnumerable<DependencyObject> Visible(DependencyObject node)
    {
        if (node is UIElement { Visibility: not Visibility.Visible } or UIElement { Opacity: 0 })
        {
            yield break;
        }

        yield return node;
        if (node is IconElement)
        {
            yield break;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            foreach (var inner in Visible(VisualTreeHelper.GetChild(node, i)))
            {
                yield return inner;
            }
        }
    }
}
#endif
