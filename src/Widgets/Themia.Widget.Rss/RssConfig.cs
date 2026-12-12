using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Rss;
using Themia.Sdk.Parts;

namespace Themia.Core.Model;

/// <summary>
/// One feed the widget reads. A class rather than a bare string so the settings list can edit an
/// entry in place and tell two identical addresses apart.
/// </summary>
public sealed class RssFeed
{
    /// <summary>The feed address, exactly as typed. Never repaired; refused values stay refused.</summary>
    public string Url { get; set; } = string.Empty;

    public RssFeed Clone() => new() { Url = Url };
}

/// <summary>
/// Headlines from one or several feeds, merged newest first ([S-1302]).
/// <para>
/// The addresses come from a settings list and from a hand-editable JSON file, so each is checked
/// by <see cref="WebInput.Url"/> on the way in from both — see <see cref="ResolvedFeeds"/>. A feed
/// is also the one thing this app reads that is written by somebody else entirely: every title,
/// link and summary that comes back is attacker-controlled text, displayed and never interpreted.
/// </para>
/// </summary>
public sealed class RssConfig : WidgetConfig, IKitConfig, IInterests, IKitRows, IListDensity, IHasParts<RssPart>
{
    /// <summary>[S-11403] A new feed widget's rows.</summary>
    public const int DefaultRows = 5;

    /// <summary>[S-11403] How many headlines each column shows; more scroll inside them. Its height follows.</summary>
    public int Rows { get; set; } = DefaultRows;

    /// <summary>
    /// [S-11403] [S-17330] [S-17470] The headlines' density: Dense by default or Regular (the site's icon, the headline over its
    /// site or its summary, the age at its end), or Compact (one line, the site after the headline). It took the Lines per
    /// headline's place.
    /// </summary>
    public ItemDensity Density { get; set; } = ItemDensity.Dense;

    /// <summary>[S-17330] The lines follow the density: no Lines line, none shared.</summary>
    int IKitRows.Lines
    {
        get => ItemDensities.Lines(Density);
        set => Density = ItemDensities.WithLines(Density, value);
    }

    bool IKitRows.OffersLines => false;

    /// <summary>
    /// [S-11403] [S-17943] The rows as drawn: the chosen count (a new card's height) in its density, one column at every width
    /// (WR-18: no item moves to another place when the card is resized).
    /// </summary>
    [JsonIgnore]
    public KitRowsChoice RowsShown => KitRowsChoice.Of(Rows, Density);

    KitChoices IKitConfig.Choices => new(Shows) { Rows = RowsShown };

    /// <summary>[S-1862] What its Set up row says it waits for.</summary>
    string? ISetupRule.SetupSentence => RssStr.WidgetsC_Rss_Settings_Add_Title.Text();

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        foreach (var url in FeedUrls)
        {
            interests.Of<FeedInterest>().Add(new FeedInterest(url, EffectiveMaxItems, interests.FeedInterval));
        }
    }

    /// <summary>[S-7050] A web source: it reads no account.</summary>
    [JsonIgnore]
    public FeatureId? Needs => null;

    /// <summary>[S-6906] [S-7050] It waits for setup until one address is listed (a refused one says why in the widget).</summary>
    [JsonIgnore]
    public bool Configured => ResolvedFeeds.Count > 0;

    [JsonIgnore]
    public IReadOnlyList<string> AccountIds => [];

    /// <summary>[S-7030] [S-19000] The kit's fields, from the parts shown.</summary>
    [JsonIgnore]
    public KitShow Shows => RssSpec.Shows(PartRules.Shows(this, RssPart.Source), PartRules.Shows(this, RssPart.Preview), PartRules.Shows(this, RssPart.Date));

    /// <summary>How many feeds one widget merges. Each is a request per refresh.</summary>
    public const int MaxFeeds = 12;

    /// <summary>The feeds, in the order the user listed them.</summary>
    public List<RssFeed> Feeds { get; set; } = [];

    /// <summary>
    /// How many items to show, 5 to 50, across all the feeds together.
    /// <para>
    /// A display cap, not a fetch count. Themia asks each address for whatever it serves and then
    /// trims; a host that publishes ten items can never fill a setting of fifty, and raising the
    /// number changes nothing.
    /// </para>
    /// </summary>
    public int MaxItems { get; set; } = 20;

    /// <summary>[S-19000] The parts left out; a new card leaves out Preview.</summary>
    [JsonConverter(typeof(PartsJsonConverter<RssPart>))]
    public List<RssPart> HiddenParts { get; set; } = PartRules.Initial<RssPart, RssParts>();

    [JsonIgnore]
    public int EffectiveMaxItems => Math.Clamp(MaxItems, 5, 50);

    /// <summary>
    /// Every listed address with its verdict, in order, blanks dropped and repeats folded. Read on
    /// every use rather than cached, so a value hand-edited into the state file goes through the
    /// same gate the settings box uses.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<WebUrlResult> ResolvedFeeds
    {
        get
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var list = new List<WebUrlResult>();

            foreach (var feed in Feeds.Take(MaxFeeds))
            {
                if (string.IsNullOrWhiteSpace(feed?.Url))
                {
                    continue;
                }

                var result = WebInput.Url(feed.Url);
                var key = result.IsValid ? result.Url : feed.Url.Trim();

                if (seen.Add(key))
                {
                    list.Add(result);
                }
            }

            return list;
        }
    }

    /// <summary>The addresses that passed the gate, in order. What the widget fetches.</summary>
    [JsonIgnore]
    public IReadOnlyList<string> FeedUrls => [.. ResolvedFeeds.Where(r => r.IsValid).Select(r => r.Url)];

    /// <summary>[S-3780] The shared feeds cadence (settings › Online updates).</summary>
    [JsonIgnore]
    public TimeSpan TickInterval => Sync.UpdateCadence.Interval(Sync.HostCadences.Feeds);

    /// <summary>A hand-edited list with nulls in it, or more feeds than the cap, is put back in shape.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        repairs.AddRange(PartRules.Repair<RssPart, RssParts>(this, "rss"));

        if (Feeds is null)
        {
            Feeds = [];
            repairs.Add("rss: missing feed list");
        }

        var before = Feeds.Count;
        Feeds = [.. Feeds.Where(feed => feed is not null).Take(MaxFeeds)];

        if (Feeds.Count != before)
        {
            repairs.Add($"rss: dropped {before - Feeds.Count} empty or extra feed entries");
        }

        foreach (var feed in Feeds)
        {
            feed.Url ??= string.Empty;
        }

        if (Rows != KitSizing.ClampRows(Rows) || !Enum.IsDefined(Density))
        {
            (Rows, Density) = (KitSizing.ClampRows(Rows), Enum.IsDefined(Density) ? Density : ItemDensity.Dense);
            repairs.Add("rss: rows or density out of range");
        }

        return repairs;
    }

    public override WidgetConfig Clone() => new RssConfig
    {
        Feeds = [.. Feeds.Select(feed => feed.Clone())],
        MaxItems = MaxItems,
        HiddenParts = [.. HiddenParts ?? []],
        Rows = Rows,
        Density = Density,
    };
}

/// <summary>[S-19000] A part of a headline that can be left out; the kit's fields (KitShow) follow from them.</summary>
public enum RssPart
{
    /// <summary>The site the item came from: its favicon, and its name where there is room.</summary>
    Source = 0,
    /// <summary>[S-11403] [S-17330] The summary: in Regular on the second line, after the site's name; a Compact row has no room for it. Left out on a new card.</summary>
    Preview = 1,
    /// <summary>How long ago the item was published.</summary>
    Date = 2,
}

/// <summary>[S-19001] The feed's part table: the site, the summary and the age are each headline's details.</summary>
public sealed class RssParts : IPartTable<RssPart>
{
    private RssParts()
    {
    }

    public static PartGroup Group(RssPart part) => part switch
    {
        RssPart.Source => PartGroup.Details,
        RssPart.Preview => PartGroup.Details,
        RssPart.Date => PartGroup.Details,
    };

    public static string Name(RssPart part) => part switch
    {
        RssPart.Source => RssStr.WidgetsC_Rss_Settings_Source_Label.Text(),
        RssPart.Preview => RssStr.WidgetsC_Rss_Settings_Preview_Label.Text(),
        RssPart.Date => RssStr.WidgetsC_Rss_Settings_Date_Label.Text(),
    };

    public static bool StartsHidden(RssPart part) => part is RssPart.Preview;
}
