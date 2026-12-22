using Themia.App.Shell;
using Themia.Core.Localization;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3580] What settings › General › About reads and does: the version and what it runs on, the links (through
/// the app's one launcher), and the uninstall: the plan for this install, the "also delete my data"
/// choice of a loose build (a draft, unticked again when the menu closes) and the uninstall itself.
/// </summary>
public interface IAboutMenuHost
{
    /// <summary>The running version ("1.0.0").</summary>
    string Version { get; }

    /// <summary>What the build runs on: ".NET 10.0.0 · Windows App SDK 1.8.x".</summary>
    string Runtime { get; }

    /// <summary>Open a page or a mail (lometics.com, the privacy policy, the support address, a data source's site).</summary>
    void Open(Uri page);

    /// <summary>[S-1552] [S-1553] What uninstalling would do here, with the data folders named (as if they went).</summary>
    UninstallPlan Uninstall { get; }

    /// <summary>[S-1553] A loose build's "Also delete my widgets, settings and accounts", as ticked now.</summary>
    bool DeleteData { get; }

    /// <summary>[S-1553] Tick or untick it.</summary>
    void SetDeleteData(bool on);

    /// <summary>[S-1552] [S-1071] Uninstall, the data too where <paramref name="deleteData"/> (packaged: always). Already asked.</summary>
    void UninstallNow(bool deleteData);
}

/// <summary>
/// [S-3580]..[S-3582] About, a tab of the General page, after Karpo's About Karpo (karpo-app, docs/widgets.md §579): the
/// name card (the mark, the version, what it runs on), the studio, support and the privacy policy; and Uninstall Themia,
/// the Data tab's last section.
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-3580] Lometics' site, which the studio's line opens.</summary>
    public static readonly Uri LometicsSite = new("https://lometics.com/");

    /// <summary>
    /// [S-3580] The About tab, as Karpo's About Karpo (karpo-app, Karpo.Core/KarpoMenu.About.cs, docs/widgets.md §579, §630,
    /// §638): Themia's card (its mark, its name over "Version x.y.z · what it runs on", one line), Lometics GmbH's (its mark,
    /// its name over what it is), then Support and Privacy policy, each a card of its own (WR-131), what each opens a button
    /// in its line. The weather's source is the weather widgets' to credit, never this page's (WR-131).
    /// </summary>
    public static SettingsSubmenu About(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        var about = host.About;
        SettingsCommand Opens(string key, string words, Uri page) => new(key, words, null, () => about.Open(page));
        var lines = new List<SettingsLine>
        {
            // The runtime between left-to-right marks (U+200E), so a right-to-left language keeps its dots in place.
            new SettingsReading(Keys.About + "/name", "Themia", null, null) // not-ui: the name
            {
                Picture = MenuPicture.ThemiaLogo,
                Caption = Str.Shell_About_Version.Format(("version", about.Version)) + " · \u200E" + about.Runtime + "\u200E",
            },
            new SettingsSeparator(Keys.About + "/-maker"),

            // [S-493] Made by: its name over what it is, its site beside it.
            new SettingsReading(Keys.About + "/lometics", "Lometics GmbH", null, null) // not-ui: the name
            {
                Picture = MenuPicture.Lometics,
                Caption = Str.Shell_About_Studio.Text(),
                Beside = Opens(Keys.About + "/lometics/site", "lometics.com", LometicsSite), // not-ui: an address
            },
            new SettingsSeparator(Keys.About + "/-support"),

            // [S-1072] What the Store listing points to as well.
            new SettingsReading(Keys.About + "/support", Str.Shell_About_Support.Text(), Glyphs.Mail, null)
            {
                Beside = Opens(Keys.About + "/support/mail", AboutLinks.SupportAddress, AboutLinks.Support),
            },
            new SettingsSeparator(Keys.About + "/-privacy"),
            new SettingsReading(Keys.About + "/privacy", Str.Shell_About_Privacy.Text(), Glyphs.Shield, null)
            {
                Beside = Opens(Keys.About + "/privacy/page", Str.Common_Open.Text(), AboutLinks.Privacy(Strings.Current)),
            },
        };

        return new SettingsSubmenu(Keys.About, Str.SettingsPages_General_About.Text(), null, lines);
    }

    /// <summary>
    /// [S-3582] Uninstall Themia, the Data tab's last section: a loose build's "Also delete my data" (unticked), then
    /// Uninstall…, asked first as Windows asks before it destroys something: what happens (packaged, the package goes with
    /// the data; loose, Installed apps opens) and, ticked, that the data goes too and the folders it goes from. Nothing is
    /// removed or deleted before that answer ([S-1555]).
    /// </summary>
    public static SettingsSubmenu Uninstall(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        var about = host.About;
        var plan = about.Uninstall;
        const string key = Keys.Uninstall;
        var detail = plan.Route == UninstallRoute.RemovePackage ? Str.Shell_Uninstall_Package.Text() : Str.Shell_Uninstall_InstalledApps.Text();
        var lines = new List<SettingsLine>();

        // [S-1070] Packaged, the data goes with the package: keeping it is no choice to offer; nor is deleting none.
        var offersData = !plan.DataGoesWithPackage && plan.FoldersToDelete.Count > 0;
        var deleteData = offersData && about.DeleteData;
        if (offersData)
        {
            lines.Add(new SettingsToggle(key + "/data", Str.SettingsMenu_UninstallDeleteData.Text(), Glyphs.Delete, deleteData, about.SetDeleteData));
        }

        if (deleteData)
        {
            // [S-1553] The question names the folders, so it is plain what goes.
            detail += "\n" + Str.SettingsMenu_UninstallDataGoes.Text() + "\n" + string.Join("\n", plan.FoldersToDelete);
        }

        // [S-2351] Asked first, in place in its card; only the answer uninstalls.
        lines.Add(SettingsCommand.Asking(key + "/now", Str.SettingsMenu_UninstallEllipsis.Text(), Glyphs.Clear, new SettingsConfirm(
            Str.Shell_Uninstall_Confirm.Text(),
            Str.Shell_Uninstall_Action.Text(),
            () => about.UninstallNow(deleteData),
            detail,
            Danger: true)) with
        {
            Danger = true,
        });

        return new SettingsSubmenu(key, Str.Shell_Uninstall_Title.Text(), null, lines);
    }
}
