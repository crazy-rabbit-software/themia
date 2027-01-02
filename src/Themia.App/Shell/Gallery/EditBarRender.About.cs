#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Licensing;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-3583] settings › General, its Licence, Data and About tabs, open on the stand-in display:
/// <c>-pro-&lt;state&gt;</c> for each licence state the License page's render showed (<c>free</c>,
/// <c>refused</c> (a refusal said on top), <c>pro</c>, <c>grace</c>, <c>offline</c>), and
/// <c>-pro-developer</c> and <c>-pro-developer-with</c> (a development build's two licence tabs), <c>-pro-onsale</c> (the Store's price on Upgrade), <c>-pro-buying</c> (the
/// Store's dialog waited for); <c>-backup</c>, <c>-backup-done</c> (how an export and an import went,
/// under their lines), <c>-backup-import</c> (the question an import asks, over a made-up file, its
/// <c>-popup0</c>), <c>-backup-reset</c> (the reset's "are you sure?"); <c>-about</c>,
/// <c>-uninstall</c> (its row; Windows' dialog is no part of a picture). Stand-in hosts:
/// no Store, file dialog, file or install is reached.
/// </summary>
internal static partial class EditBarRender
{
    private static async Task ProShots(Grid screen, string outDir, string theme)
    {
        var now = DateTimeOffset.UtcNow;
        const string p = SettingsMenu.Keys.Pro;
        var refusal = LicenseText.Refusal(LicenseUsage.Of(AppState.CreateDefault()), 0, 1);

        (string Name, RenderSettingsHost Host, string? Click)[] cases =
        [
            ("-pro-free", new RenderSettingsHost { Status = new(LicenseTier.Free, LicenseBasis.StoreFree) }, null),
            ("-pro-refused", new RenderSettingsHost { Status = new(LicenseTier.Free, LicenseBasis.StoreFree), Refusal = refusal }, null),
            ("-pro-pro", new RenderSettingsHost { Status = new(LicenseTier.Pro, LicenseBasis.StorePro) }, null),
            ("-pro-grace", new RenderSettingsHost { Status = new(LicenseTier.Pro, LicenseBasis.OfflineGrace, now.AddDays(5)) }, null),
            ("-pro-offline", new RenderSettingsHost { Status = new(LicenseTier.Free, LicenseBasis.StoreUnavailable) }, null),
            ("-pro-developer", new RenderSettingsHost(), null),
            ("-pro-onsale", new RenderSettingsHost { Status = new(LicenseTier.Free, LicenseBasis.StoreFree), CanPurchase = true, Price = "CHF 19.00" }, null),
            ("-pro-buying", new RenderSettingsHost { Status = new(LicenseTier.Free, LicenseBasis.StoreFree), CanPurchase = true, Price = "CHF 19.00" }, SettingsMenu.Keys.ProUpgrade),
        ];

        foreach (var (name, host, click) in cases)
        {
            await SettingsShot(screen, outDir, theme, "general" + name, host, p, view => Click(view, click)).ConfigureAwait(true);
        }

        // [S-20670] A development build's other licence tab.
        await SettingsShot(screen, outDir, theme, "general-pro-developer-with", new RenderSettingsHost(), p + "/with").ConfigureAwait(true);

        // [S-23623] Moments of the confetti as the tab opens with Pro, posed: a picture sees no compositor animation.
        foreach (var ms in new[] { 150, 400, 800, 1300, 1800 })
        {
            var pro = new RenderSettingsHost { Status = new(LicenseTier.Pro, LicenseBasis.StorePro) };
            await SettingsShot(screen, outDir, theme, $"general-pro-confetti-{ms:0000}", pro, p, after: flyout => flyout.ShowConfetti().Pose(ms)).ConfigureAwait(true);
        }

        await PurchaseShots(screen, outDir, theme).ConfigureAwait(true);
        await ConfettiCheck(screen, System.IO.Path.Combine(outDir, $"page-{theme}-general-pro-moved.png")).ConfigureAwait(true);
    }

    /// <summary>
    /// [S-23623] The confetti as the app throws it, over a flyout that moves: none on Free, falling as Pro turns on, none more as the
    /// page is drawn again, gone by itself as it ends, and gone at once with the flyout, the rainbow passing meanwhile and no longer. Said as PASS or FAIL.
    /// </summary>
    private static async Task ConfettiCheck(Grid screen, string path)
    {
        var failed = new List<string>();
        void Must(bool holds, string what)
        {
            if (!holds)
            {
                failed.Add(what);
            }
        }

        async Task Until(Func<bool> done, int ms)
        {
            for (var since = System.Diagnostics.Stopwatch.StartNew(); !done() && since.ElapsedMilliseconds < ms;)
            {
                await Task.Delay(20).ConfigureAwait(true);
            }
        }

        screen.Children.Clear();
        var canvas = new Canvas();
        screen.Children.Add(canvas);
        var host = new RenderSettingsHost { Status = new(LicenseTier.Free, LicenseBasis.StoreFree) };
        var view = new PageView(() => PageRows.Of(SettingsPages.General(host)));
        host.Page = view;
        var bar = Bar(new EditBarState(null, 0, SettingsPageId.General, false, ScreenWidth));
        var (barRect, area) = (PlaceBar(canvas, bar, ScreenWidth), new DipRect(0, 0, ScreenWidth, OpenHeight));
        var flyout = HangFlyout(canvas, view, bar, barRect, SettingsPageId.General, area, moves: true);
        flyout.PageResized += () => flyout.Place(FlyoutPlacement.Place(bar.EntryBox(SettingsPageId.General, canvas) ?? barRect, barRect, area, flyout.ContentHeight));
        view.Show();
        view.Open(SettingsPages.PathTo(SettingsPages.General(host), SettingsMenu.Keys.Pro)!);
        await Until(() => flyout.Celebrating, 300).ConfigureAwait(true);
        Must(!flyout.Celebrating, "confetti on Free");

        host.Status = new(LicenseTier.Pro, LicenseBasis.StorePro);
        view.Show();
        await Until(() => flyout.Celebrating, 2000).ConfigureAwait(true);
        Must(flyout.Celebrating, "no confetti as Pro turned on");
        var since = System.Diagnostics.Stopwatch.StartNew();
        await Until(() => !flyout.Celebrating, 5000).ConfigureAwait(true);
        Must(!flyout.Celebrating, "the confetti did not end");
        var took = since.ElapsedMilliseconds;

        // [S-23621] The rainbow has passed as far as the time since: a picture of the storyboard at work.
        var gauges = Gauges(flyout);
        Must(gauges?.Passed is { } passed && passed.TotalMilliseconds > 500, "the rainbow stands still on a page that moves");
        await RenderHarness.SaveAsync(screen, path, "editbar").ConfigureAwait(true);
        view.Show();
        await Until(() => flyout.Celebrating, 300).ConfigureAwait(true);
        Must(!flyout.Celebrating, "confetti again as the page was drawn again");

        var again = flyout.ShowConfetti();
        again.Play(() => failed.Add("a stopped burst said its end"));
        view.Close();
        canvas.Children.Remove(flyout);
        await Until(() => !flyout.Celebrating, 2000).ConfigureAwait(true);
        Must(!flyout.Celebrating, "the confetti outlived its flyout");
        Must(gauges?.Passed is null, "the rainbow passes on a page that is closed");
        Console.WriteLine(failed.Count == 0 ? $"editbar: confetti check PASS (fell {took} ms)" : $"editbar: confetti check FAIL: {string.Join("; ", failed)}");
    }

    private static UsageGauges? Gauges(DependencyObject under)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(under); i++)
        {
            if (VisualTreeHelper.GetChild(under, i) is var child && (child as UsageGauges ?? Gauges(child)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>[S-24776] [S-24777] What stands under Upgrade and Restore purchases when they end otherwise than hoped, with what helps.</summary>
    private static async Task PurchaseShots(Grid screen, string outDir, string theme)
    {
        async Task Shot(string name, string row, MenuOutcome outcome)
        {
            var host = new RenderSettingsHost { Status = new(LicenseTier.Free, LicenseBasis.StoreFree), CanPurchase = true, Price = "CHF 19.00" };
            host.Outcomes.Say(row, outcome);
            await SettingsShot(screen, outDir, theme, "general-pro-" + name, host, SettingsMenu.Keys.Pro).ConfigureAwait(true);
        }

        await Shot("missing", SettingsMenu.Keys.ProUpgrade, MenuOutcome.Of(new PurchaseResult(PurchaseOutcome.StoreMissing))).ConfigureAwait(true);
        await Shot("unfinished", SettingsMenu.Keys.ProUpgrade, MenuOutcome.Of(PurchaseRules.Judge(StoreSaid.NotPurchased, unchecked((int)0x803F8001)))).ConfigureAwait(true);
        await Shot("none", SettingsMenu.Keys.ProRestore, MenuOutcome.Restored(new LicenseStatus(LicenseTier.Free, LicenseBasis.StoreFree), StoreAnswer.NotOwned, StoreApp.Installed)).ConfigureAwait(true);
    }

    private static async Task BackupShots(Grid screen, string outDir, string theme)
    {
        const string b = SettingsMenu.Keys.Backup;

        await SettingsShot(screen, outDir, theme, "general-backup", new RenderSettingsHost(), b).ConfigureAwait(true);

        // [S-3576] How an export and an import went, under their lines; the reset's refusal under its.
        var done = new RenderSettingsHost();
        done.Outcomes.Say(SettingsMenu.Keys.BackupExport, new MenuOutcome(Str.SettingsMenu_Exported.Format(("file", "Themia settings 2026-10-25.json"))));
        done.Outcomes.Say(SettingsMenu.Keys.BackupImport, new MenuOutcome(Str.SettingsMenu_Imported.Format(("backup", "state.before-import-20261025-104200.json"))));
        done.Outcomes.Say(SettingsMenu.Keys.BackupReset, new MenuOutcome(Str.Shell_Transfer_NotAllowed.Text(), Failed: true));
        await SettingsShot(screen, outDir, theme, "general-backup-done", done, b).ConfigureAwait(true);

        // [S-24989] The backups, opened, one just saved.
        var kept = new RenderSettingsHost
        {
            Kept =
            [
                .. new (string At, Core.Storage.BackupReason Why)[]
                {
                    ("2027-01-02 14:03", Core.Storage.BackupReason.Asked),
                    ("2027-01-02 08:12", Core.Storage.BackupReason.Daily),
                    ("2027-01-01 17:45", Core.Storage.BackupReason.Import),
                    ("2027-01-01 09:20", Core.Storage.BackupReason.Daily),
                    ("2026-12-29 10:05", Core.Storage.BackupReason.Upgrade),
                }.Select(b => new Core.Storage.LayoutBackup(b.At, DateTime.Parse(b.At, System.Globalization.CultureInfo.InvariantCulture), b.Why)),
            ],
        };
        kept.Outcomes.Say(SettingsMenu.Keys.Backups, new MenuOutcome(Str.Backups_Saved.Text()));
        await SettingsShot(screen, outDir, theme, "general-backups", kept, SettingsMenu.Keys.Backups).ConfigureAwait(true);
    }

    private static async Task AboutShots(Grid screen, string outDir, string theme)
    {
        const string a = SettingsMenu.Keys.About;
        const string u = SettingsMenu.Keys.Uninstall;

        (string Name, RenderSettingsHost Host, string Open, string? Click)[] cases =
        [
            ("-about", new RenderSettingsHost(), a, null),
            ("-sources", new RenderSettingsHost(), a + "/sources", null),
            ("-sources-end", new RenderSettingsHost(), a + "/source/" + Themia.Sdk.DataSources.All[^1].Name, null),
            ("-uninstall", new RenderSettingsHost(), u, null),
        ];

        foreach (var (name, host, open, click) in cases)
        {
            await SettingsShot(screen, outDir, theme, "general" + name, host, open, view => Click(view, click)).ConfigureAwait(true);
        }
    }

    /// <summary>A line clicked by its key once the menu is open, as a click would.</summary>
    private static void Click(PageView view, string? key)
    {
        if (key is not null && !view.DebugClick(key))
        {
            Console.WriteLine($"editbar: no line {key} to click");
        }
    }
}
#endif
