using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Widget.Rss;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-1305] [S-1306] The Rss widget on the kit: its shape (the rich look, every optional field, up
/// to three columns, ages), the item a feed entry is, and the actions a headline offers. The
/// breakpoints are the kit's ladder's ([S-7031]); the feed is its headlines at every size, with no
/// reading pane beside the list (user decision).
/// </summary>
public static class RssSpec
{
    /// <summary>[S-22095] The rich look without a lead, one column ([S-17943]), a list's short ages.</summary>
    public static KitSpec Spec { get; } = new(
        KitRowLook.Rich,
        KitShow.Subtitle | KitShow.Preview | KitShow.When,
        () => RssStr.WidgetsC_Rss_Untitled.Text(),
        () => RssStr.WidgetsC_Rss_NoArticles.Text(),
        KitTime.Compact);

    /// <summary>The fields the settings turn on; the source is the feed's name.</summary>
    public static KitShow Shows(bool source, bool preview, bool date)
        => (source ? KitShow.Subtitle : KitShow.None)
            | (preview ? KitShow.Preview : KitShow.None)
            | (date ? KitShow.When : KitShow.None);

    /// <summary>
    /// A headline as a kit item: its feed's name ([S-22096], the subtitle), the summary (the preview), its age; nothing leads
    /// it, as a column of site icons told nothing the name does not. Its place in the merged list is its id, so the
    /// keyboard cursor stays on the place it was, as it always has, when the list is merged again.
    /// </summary>
    public static KitItem Item(MergedEntry merged, int index)
    {
        ArgumentNullException.ThrowIfNull(merged);
        var entry = merged.Entry;

        var link = entry.Link.Length > 0 && Uri.TryCreate(entry.Link, UriKind.Absolute, out var uri) ? uri : null;

        return new KitItem(
            index.ToString(System.Globalization.CultureInfo.InvariantCulture),
            entry.Title,
            Subtitle: merged.Feed.Length > 0 ? merged.Feed : null,
            Preview: entry.Summary.Length > 0 ? entry.Summary : null,
            When: entry.Published is { } published ? KitWhen.Instant(published) : null,
            Link: link);
    }

    /// <summary>
    /// [S-22095] What a headline says on its lines, of the parts <paramref name="shows"/>. Compact: itself and its age. Dense: the
    /// feed under it. Regular: a headline that needs two lines takes them, one that needs one has its summary there; the feed under
    /// both. The age stands at the last line's end, so a headline has its whole width.
    /// </summary>
    public static ItemLines Lines(KitItem item, ItemDensity density, KitShow shows)
    {
        ArgumentNullException.ThrowIfNull(item);
        var feed = (shows & KitShow.Subtitle) != 0 ? ItemFact.Of(item.Subtitle, ColourRole.TextTertiary) : null;
        var summary = (shows & KitShow.Preview) != 0 ? ItemFact.Of(item.Preview) : null;
        return density switch
        {
            ItemDensity.Compact => new ItemLines(),
            ItemDensity.Dense => new ItemLines { Second = Line(feed), EndLast = true },
            _ => new ItemLines { Sentence = true, Second = Line(summary), Third = Line(feed), EndLast = true },
        };

        static ItemLine? Line(ItemFact? fact) => fact is null ? null : new ItemLine(fact);
    }

    /// <summary>[S-22095] A headline as the list draws it: its lines, and its age where the date is shown.</summary>
    public static Item Base(KitItem item, ItemDensity density, KitShow shows, DateTimeOffset now)
        => KitText.Row(item, Spec, (shows & KitShow.When) != 0, now) with { Lines = Lines(item, density, shows) };

    /// <summary>[S-22097] The title bar's phrase, "5 today": how many headlines were published on <paramref name="now"/>'s day; null for none.</summary>
    public static string? Phrase(Locale locale, IEnumerable<KitItem> items, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(items);
        var today = Today(items, now);
        return today == 0 ? null : RssStr.Rss_Phrase_Today.Format(locale, ("count", LocaleFormat.Integer(locale, today)));
    }

    /// <summary>
    /// [S-22098] What the list's small forms say (root [S-22110]): how many headlines are of today, "0 today" too; the newest with its age and,
    /// where the item size says it, its feed; the ones after it.
    /// </summary>
    public static ListFace Face(Locale locale, IReadOnlyList<KitItem> items, DateTimeOffset now, ItemDensity density, KitShow shows)
    {
        ArgumentNullException.ThrowIfNull(items);
        var feeds = density != ItemDensity.Compact && (shows & KitShow.Subtitle) != 0;
        return new ListFace
        {
            Answer = ListAnswer.Of(LocaleFormat.Integer(locale, Today(items, now)), n => RssStr.Rss_Phrase_Today.Format(locale, ("count", n))),
            First = items.Count == 0 ? null : new ListFaceItem(items[0].Title.Length > 0 ? items[0].Title : Spec.Untitled())
            {
                End = (shows & KitShow.When) != 0 && items[0].When?.At is { } at ? new ItemFact(KitText.Compact(locale, at, now)) { Hold = KitText.CompactWidest(locale) } : null,
                EndFrom = density == ItemDensity.Compact ? ItemRows.Narrow : ItemRows.Slim,
                Second = feeds ? ItemFact.Of(items[0].Subtitle, ColourRole.TextTertiary) : null,
                Sentence = true,
            },
            Others = [.. items.Skip(1).Select(i => i.Title)],
            Row = density switch { ItemDensity.Compact => 30, ItemDensity.Dense => 40, _ => 60 },
        };
    }

    private static int Today(IEnumerable<KitItem> items, DateTimeOffset now)
        => items.Count(i => i.When?.At is { } at && at.ToOffset(now.Offset).Date == now.Date);

    /// <summary>[S-1306] A headline's menu: open, copy the link; Refresh is the widget's, in the bar ([S-23693]).</summary>
    public static IReadOnlyList<KitAction> Actions(KitItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return
        [
            new KitAction(KitActionKind.Open, Str.Common_Open.Text(), Target: item.Link),
            new KitAction(KitActionKind.CopyLink, RssStr.WidgetsC_Rss_CopyLink.Text(), Text: item.Link?.OriginalString),
        ];
    }
}
