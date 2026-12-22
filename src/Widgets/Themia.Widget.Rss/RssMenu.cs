using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Parts;
using Themia.Sdk.Parts;

namespace Themia.Widget.Rss;

/// <summary>
/// [S-7510] The Rss widget's options, all on its page ([S-3719]): on the Content tab the feeds as the
/// menu's editable list ([S-3729]) and nothing else ([S-20014]), on the Layout tab the
/// density and the switches for the optional fields ([S-20012]). It has no settings page.
/// <para>
/// The typed address is the trust boundary here: whatever is given is fetched on every tick, so it is
/// checked by <see cref="WebInput"/> as it is typed, cannot be given while refused, and the reason is
/// shown under the box. It is never repaired into something that works. [S-1302] Several feeds,
/// merged newest first.
/// </para>
/// </summary>
internal static class RssMenu
{
    /// <summary>What the address box shows while empty: a feed's shape on the reserved domain.</summary>
    private const string Example = "https://example.com/feed.xml";

    public static void Lines(WidgetMenuLines menu, RssConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        // [S-20012] The Layout tab: every list's lines (root [S-19927]), then its parts ([S-19003]): the site, the summary, the age.
        ListLayoutLines.Add(menu, config);
        PartLines.Add<RssPart, RssParts>(menu, config);
        menu.Lines.Add(WidgetMenuLines.SetsUp(Feeds(menu, config)));
    }

    /// <summary>
    /// [S-7510] The feeds, in their order: each a submenu of its address and Remove; [S-20398] under them a box takes
    /// another's address; at twelve it is greyed.
    /// </summary>
    private static SettingsLine Feeds(WidgetMenuLines menu, RssConfig config)
        => menu.List(Glyphs.Rss, RssStr.WidgetsC_Rss_Settings_Feeds.Text(), config.Feeds,
            new MenuList<RssFeed>(Name, RssStr.WidgetsC_Rss_Settings_Empty.Text())
            {
                Glyph = _ => Glyphs.Link,
                Extra = feed =>
                [
                    menu.Path(Glyphs.Link, RssStr.WidgetsC_Rss_Menu_Address.Text(), feed.Url, typed => feed.Url = typed.Trim(), Example, Refusal, allowEmpty: false),
                ],
                AddLines =
                [
                    menu.Path(Glyphs.Add, RssStr.WidgetsC_Rss_Settings_Add_Title.Text(), string.Empty, typed => Add(config, typed), Example, Refusal, allowEmpty: false),
                ],
                Max = RssConfig.MaxFeeds,
            });

    /// <summary>[S-7510] A feed's line: its address without the scheme, which says nothing.</summary>
    internal static string Name(RssFeed feed)
    {
        var url = feed.Url.Trim();
        foreach (var scheme in (string[])["https://", "http://"])
        {
            if (url.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
            {
                return url[scheme.Length..].TrimEnd('/');
            }
        }

        return url;
    }

    /// <summary>
    /// [S-20398] A typed address, checked by <see cref="Refusal"/> before it gets here, as another feed. One already in the
    /// list is not added again: a box keeps what it holds on Enter and once more as it is left.
    /// </summary>
    private static void Add(RssConfig config, string typed)
    {
        var url = typed.Trim();
        if (config.Feeds.Count < RssConfig.MaxFeeds && !config.Feeds.Any(feed => string.Equals(feed.Url, url, StringComparison.Ordinal)))
        {
            config.Feeds.Add(new RssFeed { Url = url });
        }
    }

    /// <summary>
    /// [S-1302] Why a typed feed address is refused (the same gate the feed service checks again), or
    /// null to accept it.
    /// </summary>
    internal static string? Refusal(string typed)
    {
        var checkedUrl = WebInput.Url(typed);
        return checkedUrl.IsValid ? null : WebInput.Explain(checkedUrl.Problem);
    }
}
