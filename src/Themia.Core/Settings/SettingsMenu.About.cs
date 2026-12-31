using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk;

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

    /// <summary>[S-20681] Ask whether to uninstall, in Windows' one dialog, and do what it is answered; nothing before that.</summary>
    void AskUninstall();
}

/// <summary>
/// [S-3580]..[S-3582] About, a tab of the General page, after Karpo's About Karpo (karpo-app, docs/widgets.md §579): the
/// name card (the mark, the version, what it runs on), the studio, the changelog on the website, support, the privacy policy and the data
/// sources; and Uninstall Themia, the last of General's Data section.
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-3580] Lometics' site, which the studio's line opens.</summary>
    public static readonly Uri LometicsSite = new("https://lometics.com/");

    /// <summary>
    /// [S-3580] The About tab, as Karpo's About Karpo (karpo-app, Karpo.Core/KarpoMenu.About.cs, docs/widgets.md §579, §630,
    /// §638): Themia's card (its mark, its name over "Version x.y.z · what it runs on", one line), Lometics GmbH's (its mark,
    /// its name over what it is), then Support and Privacy policy, each a card of its own (WR-131), what each opens a button
    /// in its line. Last, folded in a card of its own, the data sources ([S-23849], [S-24375]).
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
                Beside = [Opens(Keys.About + "/lometics/site", "lometics.com", LometicsSite)], // not-ui: an address
            },
            // [S-24768] The notes of every version, on the website alone.
            new SettingsSeparator(Keys.About + "/-new"),
            new SettingsReading(Keys.About + "/new", Str.Shell_About_WhatsNew.Text(), Glyphs.History, null)
            {
                Beside = [Opens(Keys.About + "/new/page", "themia.app", AboutLinks.Changelog)], // not-ui: an address
            },

            // [S-24709] Rating Themia, in the Store.
            new SettingsSeparator(Keys.About + "/-rate"),
            new SettingsReading(Keys.About + "/rate", Str.Shell_About_Rate.Text(), Glyphs.Important, null)
            {
                Beside = [Opens(Keys.About + "/rate/store", "Microsoft Store", AboutLinks.Rate)], // not-ui: the name
            },
            new SettingsSeparator(Keys.About + "/-support"),

            // [S-1072] What the Store listing points to as well.
            new SettingsReading(Keys.About + "/support", Str.Shell_About_Support.Text(), Glyphs.Mail, null)
            {
                Beside = [Opens(Keys.About + "/support/mail", AboutLinks.SupportAddress, AboutLinks.Support)],
            },
            new SettingsSeparator(Keys.About + "/-privacy"),
            new SettingsReading(Keys.About + "/privacy", Str.Shell_About_Privacy.Text(), Glyphs.Shield, null)
            {
                Beside = [Opens(Keys.About + "/privacy/page", Str.Common_Open.Text(), AboutLinks.Privacy(Strings.Current))],
            },
            new SettingsSubmenu(Keys.About + "/sources", Str.Shell_About_Sources.Text(), Glyphs.Globe, [.. DataSources.All.SelectMany(source => Source(source, Opens))]) { Card = true, Inline = true },
        };

        return new SettingsSubmenu(Keys.About, Str.SettingsPages_General_About.Text(), null, lines);
    }

    /// <summary>
    /// [S-23849] One service (owner, 2026-12-25: "all the sources should be listed under an own section in about"; 2026-12-26: "behind an expand panel"): its name over what
    /// it is used for, its site beside it; what its terms ask for under it, the sentence and the licence.
    /// </summary>
    private static IEnumerable<SettingsLine> Source(DataSource source, Func<string, string, Uri, SettingsCommand> opens)
    {
        var key = Keys.About + "/source/" + source.Name;
        var host = source.Site.Host;
        yield return new SettingsReading(key, source.Name, source.Glyph, null)
        {
            Caption = source.Used.Text(),
            Beside = [opens(key + "/site", host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host, source.Site)],
        };
        if (source.Credit is { } credit)
        {
            yield return new SettingsNote(key + "/credit", string.Format(System.Globalization.CultureInfo.InvariantCulture, credit, DateTime.Today.Year));
        }

        if (source.Licence is { } licence)
        {
            yield return new SettingsReading(key + "/licence", Str.Shell_About_SourceLicence.Format(("name", source.Name)), Glyphs.Info, null)
            {
                Beside = [opens(key + "/licence/text", licence.Name, licence.Text)],
            };
        }
    }

    /// <summary>
    /// [S-3582] [S-20680] Uninstall Themia, the Data section's last row: its words and one button (owner, 2026-12-23, WR-163: "just
    /// one entry with a button you can click. then one final system modal if you are sure and thats it"). The button only asks
    /// (<see cref="UninstallPlan.Dialog"/>); nothing happens before its answer ([S-1555]).
    /// </summary>
    public static SettingsReading Uninstall(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new SettingsReading(Keys.Uninstall, Str.Shell_Uninstall_Title.Text(), Glyphs.Clear, null)
        {
            // [S-24269] The one thing of Themia's that goes to a site of ours is said where it is asked for ([S-1554]).
            Caption = Str.SettingsMenu_UninstallSurvey.Text(),
            Beside = [new SettingsCommand(Keys.Uninstall + "/run", Str.SettingsMenu_UninstallEllipsis.Text(), null, host.About.AskUninstall)],
        };
    }
}
