using Themia.App.Shell;
using Themia.Core.Licensing;
using Themia.Core.Localization;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3570] What settings › Licence reads and asks for: the licence as the Store last gave it, whether Pro
/// can be bought here and at what price, why a create was refused (said once), and the Store's purchase
/// and its asking again. How each ended is said under its line (<see cref="ISettingsMenuHost.Outcomes"/>).
/// </summary>
public interface ILicenceMenuHost
{
    /// <summary>[S-1064] The tier and why, as the licence service has it now.</summary>
    LicenseStatus Status { get; }

    /// <summary>[S-1067] Packaged, and the add-on's Store id is a real one.</summary>
    bool CanPurchase { get; }

    /// <summary>Pro's price as the Store shows it to this user ("CHF 19.00"), once it is known; null until then.</summary>
    string? Price { get; }

    /// <summary>[S-3573] Why the last create was refused, when that is what opened the menu; null otherwise.</summary>
    string? Refusal { get; }

    /// <summary>[S-3572] Open the Store's purchase dialog for Pro; how it ended stands under Upgrade.</summary>
    void Purchase();

    /// <summary>[S-3572] Ask the Store again ("Restore purchases"); what it said stands under the line.</summary>
    void Restore();
}

/// <summary>
/// [S-20670] One state of a copy and the tab that shows it: its lines' key, the tab's title, the licence they read, and whether it
/// is this copy's own (<paramref name="Real"/>): only then do its buttons reach the Store.
/// </summary>
internal sealed record ProState(string Key, string Title, LicenseStatus Status, bool Real);

/// <summary>
/// [S-3570]..[S-3574] Licence, a tab of the General page, after Karpo's settings › Karpo Pro (karpo-app,
/// docs/widgets.md §339): what this copy is and why, what it holds as gauges ([S-23621] of no limit with Pro), Upgrade with the Store's price beside Restore purchases.
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-3574] "Themia Pro": the add-on's name, as Windows' Store writes it in every language.</summary>
    private const string ProName = "Themia Pro";

    /// <summary>The Store's name, the same in every language.</summary>
    private const string StoreName = "Microsoft Store";

    /// <summary>
    /// [S-20670] The states shown, a tab each: what this copy is, and nothing else; in a build without a package (a developer's,
    /// which has no licence of its own to show) a copy without Pro and one with it, each as its user sees it.
    /// </summary>
    internal static IReadOnlyList<ProState> ProStates(LicenseStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        return status.Basis != LicenseBasis.DeveloperBuild
            ? [new ProState(Keys.Pro, Str.Shell_License_Tab.Text(), status, Real: true)]
            :
            [
                new ProState(Keys.Pro, Str.Shell_License_TabFree.Text(), new LicenseStatus(LicenseTier.Free, LicenseBasis.StoreFree), Real: false),
                new ProState(Keys.Pro + "/with", Str.Shell_License_TabPro.Text(), new LicenseStatus(LicenseTier.Pro, LicenseBasis.StorePro), Real: false),
            ];
    }

    /// <summary>[S-3570] [S-23620] The Licence tab, or [S-20670] a development build's two.</summary>
    public static IReadOnlyList<SettingsSubmenu> Pro(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return [.. ProStates(host.Licence.Status).Select(s => new SettingsSubmenu(s.Key, s.Title, null, StateLines(host, s)))];
    }

    /// <summary>[S-3570] What a copy of <paramref name="state"/> is told: what it is and why, what it holds, the Store's lines.</summary>
    private static List<SettingsLine> StateLines(ISettingsMenuHost host, ProState state)
    {
        var (key, status) = (state.Key, state.Status);
        var lines = new List<SettingsLine>();

        // [S-3573] A refusal that opened the menu: said once, on top, while the limits apply.
        if (host.Licence.Refusal is { Length: > 0 } refusal && status.IsLimited)
        {
            lines.Add(new SettingsReading(key + "/refused", Str.Shell_License_LimitReached.Text(), Glyphs.Warning, null));
            lines.Add(new SettingsNote(key + "/refused/why", refusal));
            lines.Add(new SettingsSeparator(key + "/-status"));
        }

        lines.Add(new SettingsReading(key + "/status", LicenseText.Title(status), status.Tier == LicenseTier.Free ? Glyphs.Certificate : Glyphs.Themia, null));
        lines.Add(new SettingsNote(key + "/status/detail", LicenseText.Detail(status)));

        // [S-23622] The thank-you is Pro's detail; while the Store cannot confirm it, the detail says that and the thank-you follows.
        if (status is { Tier: LicenseTier.Pro, Basis: not LicenseBasis.StorePro })
        {
            lines.Add(new SettingsNote(key + "/status/thanks", LicenseText.Thanks()));
        }

        lines.Add(Usage(host, key, status));

        if (Store(host, state).ToList() is { Count: > 0 } store)
        {
            lines.Add(new SettingsSeparator(key + "/-store"));
            lines.AddRange(store);
        }

        return lines;
    }

    /// <summary>
    /// [S-3571] What this copy holds, gauges side by side under the words (owner, 2026-12-25): "2 of 3" views and "12 of 20"
    /// widgets (every view and its widgets) of the free allowance; [S-23621] with Pro "12 · Unlimited", full. [S-24774] The icons are the third, of no limit in either.
    /// </summary>
    private static SettingsGauges Usage(ISettingsMenuHost host, string key, LicenseStatus status)
    {
        var usage = LicenseUsage.Of(host.State);
        SettingsGauge Gauge(Str name, int used, int limit) => status.IsLimited
            ? new(name.Text(), Of(used, limit), (double)used / limit)
            : Unlimited(name, used);
        static SettingsGauge Unlimited(Str name, int used)
            => new(name.Text(), Str.Shell_License_Unlimited.Format(("count", used)), 1) { Unlimited = true };
        return new SettingsGauges(key + "/usage",
        [
            Gauge(Str.Settings_License_QuotaViews, usage.Views, LicenseRules.FreeViewLimit),
            Gauge(Str.Settings_License_QuotaWidgets, usage.Widgets, LicenseRules.FreeWidgetLimit),
            Unlimited(Str.Shell_License_QuotaIcons, usage.Icons),
        ]);
    }

    /// <summary>[S-3571] "12 of 20", in the language's numbers.</summary>
    public static string Of(int used, int limit)
        => Str.Shell_View_Position.Format(("n", used), ("total", limit));

    /// <summary>
    /// [S-3572] The Store's row where Pro is not had: Restore purchases and Upgrade side by side at its end (Upgrade with its price once
    /// known; greyed with why while it is not on sale), both greyed while the Store is being asked, how it ended under them. [S-20670] In a state that is not this copy's they look as the Store's build
    /// draws them and ask nothing: a press says so under its line.
    /// </summary>
    private static IEnumerable<SettingsLine> Store(ISettingsMenuHost host, ProState state)
    {
        var (outcomes, licence) = (host.Outcomes, host.Licence);
        var (upgrade, restore) = (state.Key + "/upgrade", state.Key + "/restore");
        var asking = outcomes.Busy(upgrade) || outcomes.Busy(restore);
        var onSale = licence.CanPurchase || !state.Real;
        Action Asks(string row, Action store)
            => state.Real ? store : () => outcomes.Say(row, new MenuOutcome(Str.Shell_License_NothingAsked.Text()));

        if (state.Status.Tier != LicenseTier.Pro)
        {
            var words = licence.Price is { Length: > 0 } price
                ? Str.Shell_License_UpgradePrice.Format(("price", price))
                : Str.Common_Upgrade.Text();
            yield return new SettingsReading(upgrade, ProName, Glyphs.Shop, null)
            {
                Caption = onSale ? null : LicenseText.Purchase(PurchaseOutcome.NotConfigured),
                Beside =
                [
                    Restore(),
                    new SettingsCommand(upgrade + "/run", words, null, Asks(upgrade, licence.Purchase)) { Disabled = !onSale || asking },
                ],
            };

            // [S-24778] Before the first try, not only after a failed one.
            yield return new SettingsNote(upgrade + "/account", Str.Shell_License_WhoCanBuy.Text());

            foreach (var line in Outcome(host, upgrade).Concat(Outcome(host, restore)))
            {
                yield return line;
            }
        }
        else if (state.Status.Basis != LicenseBasis.StorePro)
        {
            // Pro the Store cannot confirm now: it can be asked again. Pro it confirmed has nothing to restore.
            yield return new SettingsReading(restore, StoreName, Glyphs.Refresh, null) { Beside = [Restore()] };
            foreach (var line in Outcome(host, restore))
            {
                yield return line;
            }
        }

        SettingsCommand Restore() => new(restore + "/run", Str.Shell_License_Restore.Text(), null, Asks(restore, licence.Restore)) { Disabled = asking };
    }

    /// <summary>[S-24776] How a line's asking ended, then what helps with it, a button each.</summary>
    private static IEnumerable<SettingsLine> Outcome(ISettingsMenuHost host, string row)
    {
        yield return OutcomeNote(host.Outcomes, row);
        foreach (var help in host.Outcomes.Of(row)?.Helps ?? [])
        {
            var (text, glyph, link) = help switch
            {
                PurchaseHelp.OpenStore => (Str.Shell_License_OpenStore.Text(), Glyphs.Shop, AboutLinks.Store),
                _ => (Str.Shell_License_ContactSupport.Text(), Glyphs.Mail, AboutLinks.Support),
            };
            yield return new SettingsCommand($"{row}/{(help == PurchaseHelp.OpenStore ? "store" : "support")}", text, glyph, () => host.About.Open(link));
        }
    }

    /// <summary>[S-3572] [S-3576] What stands under a line of <paramref name="row"/>: a note that takes no room while there is none.</summary>
    private static SettingsNote OutcomeNote(SettingsOutcomes outcomes, string row)
        => outcomes.Of(row) is { } said
            ? new SettingsNote(row + "/outcome", said.Text) { Busy = said.Busy, Critical = said.Failed }
            : new SettingsNote(row + "/outcome", string.Empty);
}
