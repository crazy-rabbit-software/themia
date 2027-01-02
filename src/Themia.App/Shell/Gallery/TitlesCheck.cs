#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-25029] Debug only: <c>--check titles &lt;out.txt&gt;</c>. Title bars with a font and a colour of their own and buttons that wait for the pointer, on a real
/// host and surface off-screen: what is drawn, that it reads on the card, who shows the buttons, and that nothing in the bar moves. With pictures.
/// </summary>
internal static class TitlesCheck
{
    private static readonly string[] Kinds = ["fence", "tasks", "stopwatch", "folder"];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "titles",
        "<out.txt>",
        """
        title bars with a font and a colour of their own, and buttons that show on hover, on a real host and surface
        off-screen: what is drawn, who shows its buttons, and that nothing moves; PASS or FAIL, with pictures [S-25029]
        """,
        run => RunAsync(new CheckReport("titles-check", run.PathArg(0)), Path.GetDirectoryName(run.PathArg(0))!));

    private static async Task<int> RunAsync(CheckReport report, string folder)
    {
        try
        {
            using var desk = await FirstDragCheck.Desk.StartAsync([.. Kinds.Select(k => ModuleCatalog.Of(new WidgetId(k)))]).ConfigureAwait(true);
            var (host, surface) = (desk.Host, desk.Surface);
            WidgetCard[] cards = [.. desk.Cards.Select(c => c.Card)];
            string[] ids = [.. cards.Select(c => c.Model.Id)];
            HeadView Head(WidgetCard card) => Find<HeadView>(card) ?? throw new InvalidOperationException($"{card.Model.Kind} shows no title bar");
            List<UIElement> Buttons(WidgetCard card) => [.. Standing(Head(card))];
            string Seen() => string.Join(", ", cards.Select(c => $"{c.Model.Kind} {string.Join("/", Buttons(c).Select(b => b.Opacity))}"));
            bool Only(WidgetCard? shown) => cards.All(c => Buttons(c).TrueForAll(b => b.Opacity.Equals(ReferenceEquals(c, shown) ? 1.0 : 0.0)));
            List<double> Places() => [.. cards.SelectMany(c => Buttons(c).Append(Head(c).Words)).Select(e => Math.Round(e.TransformToVisual(surface.DebugRoot).TransformPoint(default).X, 2))];
            async Task PictureAsync(string name)
            {
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                await RenderPng.SaveAsync(surface.DebugRoot, Path.Combine(folder, $"titles-{name}.png")).ConfigureAwait(true);
            }

            if (surface.DebugRoot is Panel root)
            {
                // A wallpaper under the cards: a render fixture, not design.
                root.Background = new LinearGradientBrush(
                    [new GradientStop { Color = Windows.UI.Color.FromArgb(255, 30, 110, 190), Offset = 0 }, new GradientStop { Color = Windows.UI.Color.FromArgb(255, 230, 150, 70), Offset = 1 }], 45);
            }

            await PictureAsync("plain").ConfigureAwait(true);
            report.Expect(cards.All(c => Buttons(c) is { Count: > 0 } all && all.TrueForAll(b => b.Opacity.Equals(1.0))), $"as they come, every title bar shows its buttons ({Seen()})");
            var places = Places();

            host.SetEditMode(true);
            foreach (var id in ids)
            {
                host.Select(id);
                host.SetTitleButtonsOnHover([id], onHover: true);
            }

            host.SetEditMode(false);
            await RenderSettle.IdleAsync().ConfigureAwait(true);

            // From here on: the tasks' demo list comes with the first change of their widget.
            var without = cards.Where(c => !Stands(Head(c), c)).Select(c => c.Model.Kind.Value).ToList();
            report.Expect(without.Count == 0, $"every widget here draws its title bar{(without.Count == 0 ? string.Empty : ", but " + string.Join(", ", without))}");
            report.Expect(Only(null), $"on hover only, none shows one while nobody is there ({Seen()})");
            report.Expect(places.SequenceEqual(Places()), $"and no title and no button moved ({string.Join(' ', places)} / {string.Join(' ', Places())})");
            await PictureAsync("rest").ConfigureAwait(true);

            foreach (var card in cards)
            {
                var (x, y) = (card.Body.X + (card.Body.Width / 2), card.Body.Bottom - 6);
                surface.TitlePointerForCheck(new(x, y));
                report.Expect(Only(card), $"the pointer low in {card.Model.Kind} shows its buttons, its alone ({Seen()})");
            }

            surface.TitlePointerForCheck(new(cards[0].Body.X + 20, cards[0].Body.Y + 20));
            await PictureAsync("pointer").ConfigureAwait(true);
            surface.TitlePointerForCheck(null);
            report.Expect(Only(null), "the pointer gone, so are they");

            ((IWidgetSurface)cards[2]).AskAttention(true);
            report.Expect(Only(cards[2]), $"a widget that asks for attention shows its buttons ({Seen()})");
            ((IWidgetSurface)cards[2]).AskAttention(false);

            Head(cards[1]).OpenSearch("a", takeKeys: false);
            report.Expect(Buttons(cards[1]).Exists(b => b.Opacity.Equals(1.0)), $"an open search keeps the cross that ends it ({Seen()})");
            Head(cards[1]).CloseSearch();
            report.Expect(Only(null), "the search closed, they wait again");

            // A dark blue on a dark card: it has to be moved to read.
            var picked = "#1B2A6B";
            host.SetEditMode(true);
            foreach (var id in ids)
            {
                host.Select(id);
                host.SetTitleFont([id], "Georgia");
                host.SetTitleColour([id], ColourPair.Of(picked));
            }

            host.SetEditMode(false);
            foreach (var theme in new[] { AppTheme.Dark, AppTheme.Light })
            {
                host.Mutate(s => s.Design.Theme = theme);
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                foreach (var card in cards)
                {
                    var words = Head(card).Words;
                    var colour = ((SolidColorBrush)words.Foreground).Color;
                    var ground = DesignLook.Ground(DesignLook.Card(host.State.Design.Background, DesignApplier.IsDark, frosted: false), DesignApplier.IsDark);
                    var contrast = ReadableColour.Contrast(new RgbColor(colour.R, colour.G, colour.B), ground);
                    report.Expect(words.FontFamily.Source == "Georgia" && contrast >= 4.45, $"{theme}: {card.Model.Kind}'s title is in Georgia, in its colour at {contrast:0.0}:1 ({colour})");
                }

                await PictureAsync(theme == AppTheme.Dark ? "own-dark" : "own-light").ConfigureAwait(true);
            }

            host.SetEditMode(true);
            foreach (var id in ids)
            {
                host.Select(id);
                host.SetGround([id], WidgetGround.Transparent);
            }

            host.SetEditMode(false);
            await PictureAsync("transparent").ConfigureAwait(true);
            report.Expect(cards.All(c => ((SolidColorBrush)Head(c).Words.Foreground).Color is { R: 0x1B, G: 0x2A, B: 0x6B }), "straight on the wallpaper the colour is the one picked");

            host.SetEditMode(true);
            foreach (var id in ids)
            {
                host.Select(id);
                host.SetTitleFont([id], string.Empty);
                host.SetTitleColour([id], ColourPair.None);
                host.SetTitleButtonsOnHover([id], onHover: false);
            }

            host.SetEditMode(false);
            await RenderSettle.IdleAsync().ConfigureAwait(true);
            report.Expect(cards.All(c => Buttons(c).TrueForAll(b => b.Opacity.Equals(1.0)) && Head(c).Words.ReadLocalValue(TextBlock.FontFamilyProperty) == DependencyProperty.UnsetValue), $"all back to Default: the card's font, every button ({Seen()})");
            await TabsAsync().ConfigureAwait(true);

            // [S-25066] A fence of several tabs: every name is in the title's font and colour and has its room, and the button that lists the tabs waits with the others.
            async Task TabsAsync()
            {
                var (id, fences) = (ids[0], host.Fences);
                List<IHoldsDesktopItems> All() => [.. FenceTabs.Of((IHoldsDesktopItems)cards[0].Model.Config)];
                fences.AddTab(id);
                host.Mutate(_ => (All()[0].Name, All()[1].Name) = ("Illia", "Work"));
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                var bar = Find<HeadTabs>(cards[0]) ?? throw new InvalidOperationException("the fence shows no tabs");
                List<TextBlock> Names() => [.. Every<TextBlock>(bar).Where(t => All().Exists(a => a.Name == t.Text))];
                var plain = Names().ConvertAll(t => t.ActualWidth);
                host.SetTitleFont([id], "Courier New");
                host.SetTitleColour([id], ColourPair.Of("#FFD060"));
                host.SetTitleButtonsOnHover([id], onHover: true);
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                var names = Names();
                var shade = ((SolidColorBrush)Head(cards[0]).Words.Foreground).Color;
                report.Expect(shade is { R: 0xFF, G: 0xD0, B: 0x60 }, $"the fence is transparent, its icons on cards of their own: on the wallpaper the title's colour is the one picked ({shade})");
                report.Expect(names.Count == 2 && names.TrueForAll(t => t.FontFamily.Source == "Courier New" && ((SolidColorBrush)t.Foreground).Color == shade && !t.IsTextTrimmed)
                    && names.Sum(t => t.ActualWidth) > plain.Sum() + 10,
                    $"every tab's name is in the title's font and colour and has its room ({string.Join(", ", names.Select((t, i) => $"{t.Text} {t.FontFamily.Source} {((SolidColorBrush)t.Foreground).Color} {plain[i]:0}>{t.ActualWidth:0}"))}; the title's {shade})");
                await PictureAsync("tabs").ConfigureAwait(true);

                for (var i = 0; i < 6; i++)
                {
                    fences.AddTab(id);
                }

                host.Mutate(_ => All().ForEach(t => t.Name = t.Name.Length > 0 ? t.Name : "Another long name"));
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                surface.TitlePointerForCheck(null);
                var (listed, hidden) = (bar.ListButton is { Visibility: Visibility.Visible }, bar.ListButton?.Opacity);
                surface.TitlePointerForCheck(new(cards[0].Body.X + 20, cards[0].Body.Y + 20));
                report.Expect(listed && hidden is 0 && bar.ListButton?.Opacity is 1, $"the button that lists the tabs stands there ({listed}), waits for the pointer ({hidden}) and comes with it ({bar.ListButton?.Opacity})");
                await PictureAsync("tabs-many").ConfigureAwait(true);
                host.SetTitleFont([id], string.Empty);
                host.SetTitleColour([id], ColourPair.None);
                host.SetTitleButtonsOnHover([id], onHover: false);
                surface.TitlePointerForCheck(null);
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                report.Expect(bar.ListButton?.Opacity is 1 && Names().TrueForAll(t => t.ReadLocalValue(TextBlock.FontFamilyProperty) == DependencyProperty.UnsetValue), "all back to Default, the tabs too");
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>Whether the bar is drawn: a widget too small for one keeps it, collapsed, and says its name on its face.</summary>
    private static bool Stands(HeadView head, WidgetCard card)
    {
        for (DependencyObject? at = head; at is not null && !ReferenceEquals(at, card); at = VisualTreeHelper.GetParent(at))
        {
            if (at is UIElement { Visibility: Visibility.Collapsed } or UIElement { Opacity: 0 })
            {
                return false;
            }
        }

        return head.ActualHeight > 0;
    }

    /// <summary>The buttons of <paramref name="head"/> that stand in its row now.</summary>
    private static IEnumerable<UIElement> Standing(DependencyObject head)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(head); i++)
        {
            if (VisualTreeHelper.GetChild(head, i) is not UIElement { Visibility: Visibility.Visible } child)
            {
                continue;
            }

            if (child is Border && ToolLine.In(child).FirstOrDefault() is { } tool && ReferenceEquals(tool, child))
            {
                yield return child;
                continue;
            }

            foreach (var within in Standing(child))
            {
                yield return within;
            }
        }
    }

    private static IEnumerable<T> Every<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            foreach (var found in child is T one ? [one] : Every<T>(child))
            {
                yield return found;
            }
        }
    }

    private static T? Find<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if ((child as T ?? Find<T>(child)) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
#endif
