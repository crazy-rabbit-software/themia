#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-20939] Debug only: a kit row's menu lent to an element that stands for the row. <c>Themia.exe --check lent-menu
/// &lt;out.txt&gt;</c> draws the habit tracker's sample off-screen, lends its first row's menu to a square, and says whether the
/// square's menu is the one the Menu key opens at the row, whether disposing takes it off, and whether an item that is not there
/// lends nothing. PASS or FAIL.
/// </summary>
internal static class LentMenuCheck
{
    private const string Scope = "lent-menu";
    private const string Kind = "habitTracker";
    private const string State = "sample";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<out.txt>",
        """
        a kit row's menu lent to another element: the same entries as at the row, taken off again when disposed, nothing for an
        item that is not there, PASS or FAIL [S-20939]
        """,
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        var cards = new List<WidgetCard>();
        try
        {
            const double Width = 900, Height = 900;
            var page = new Canvas { Width = Width, Height = Height };
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var window = harness.MakeWindow("Themia lent menu check", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            window.Show(Width, Height);
            harness.UseServices(sampleMachine: true);
            var host = harness.CardHost();
            if (!ModuleCatalog.TryFind(Kind, out var picked))
            {
                report.Fail($"{Kind}: no such kind");
                return await report.FinishAsync().ConfigureAwait(true);
            }

            var tiers = SizeFit.CheckedAt(SizeFit.Of(picked.Id, null));
            host.FixtureState = State;
            WidgetRender.Place(page, host, picked.Id, null, [tiers.FirstOrDefault(t => t.Name == "natural") is { Width: > 0 } natural ? natural : tiers[0]], cards);
            await RenderHarness.SettleAsync(page, Scope).ConfigureAwait(true);
            var card = cards[0];
            if (card.View is IWidgetPreviewState preview)
            {
                await preview.ShowPreviewStateAsync(State).ConfigureAwait(true);
                await RenderHarness.SettleAsync(page, Scope).ConfigureAwait(true);
            }

            if (Find<KitList>(card.View) is not { Items.Count: > 1 } list)
            {
                report.Fail($"{Kind}: no kit list with rows in its view");
                return await report.FinishAsync().ConfigureAwait(true);
            }

            var square = new Border { Width = 40, Height = 40, Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
            card.Children.Add(square); // in the widget, as every element a row's menu is lent to: the menu's bar is its card's [S-23693]
            await RenderHarness.SettleAsync(page, Scope).ConfigureAwait(true);
            var id = list.Items[0].Id;

            // ---- the row's own menu, as the Menu key opens it, and the one opened at the square ----
            list.Focus(0);
            var atRow = await OpenedAsync(page, () => list.HandleKey(WidgetKey.Menu)).ConfigureAwait(true);
            var atSquare = await OpenedAsync(page, () => list.OpenMenu(id, square)).ConfigureAwait(true);
            report.Expect(atRow.Count > 0, $"the row's menu has entries ({string.Join(", ", atRow)})");
            report.Expect(atRow.SequenceEqual(atSquare), $"opened at another element it has the same ({string.Join(", ", atSquare)})");

            // ---- the one the square's right click shows ----
            var lent = list.Lend(square, id);
            var shown = lent is KitList.LentMenu menu ? ItemMenu.InWidget(square, menu.Entries()).Where(e => e.Action is not null).Select(e => e.Text).ToList() : [];
            report.Expect(shown.Order(StringComparer.Ordinal).SequenceEqual(atRow.Order(StringComparer.Ordinal)), $"lent, a right click has the same ({string.Join(", ", shown)})");
            lent.Dispose();
            report.Expect(lent is KitList.LentMenu { Lent: false } off && !off.Entries().Any(), "disposed, it is taken off");

            // ---- an item that is not there ----
            report.Expect(list.Lend(square, "nobody") is not KitList.LentMenu && !list.OpenMenu("nobody", square), "an item that is not there lends nothing");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            foreach (var card in cards)
            {
                card.Detach();
            }
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>The names of the entries of the menu <paramref name="open"/> opens, which is closed again.</summary>
    private static async Task<IReadOnlyList<string>> OpenedAsync(FrameworkElement page, Func<bool> open)
    {
        if (!open())
        {
            return [];
        }

        await RenderHarness.SettleAsync(page, Scope).ConfigureAwait(true);
        await Task.Delay(400).ConfigureAwait(true);
        var names = new List<string>();
        foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(page.XamlRoot))
        {
            Collect(popup.Child, names);
            popup.IsOpen = false;
        }

        await Task.Delay(400).ConfigureAwait(true);
        return [.. names.Distinct()];
    }

    private static void Collect(DependencyObject? node, List<string> names)
    {
        switch (node)
        {
            case null:
                return;
            case AppBarButton button:
                names.Add(AutomationProperties.GetName(button) is { Length: > 0 } name ? name : button.Label);
                return;
            case MenuFlyoutItem item:
                names.Add(item.Text);
                return;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            Collect(VisualTreeHelper.GetChild(node, i), names);
        }
    }

    private static T? Find<T>(DependencyObject node)
        where T : class
    {
        if (node is T found)
        {
            return found;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            if (Find<T>(VisualTreeHelper.GetChild(node, i)) is { } inside)
            {
                return inside;
            }
        }

        return null;
    }
}
#endif
