using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;

namespace Themia.Widget.Clipboard;

/// <summary>
/// [S-1441] [S-22105] The Clipboard widget on the kit ([S-7074]): rows of the rich look, an entry's text the name on one line
/// or two (BodyStrong and "Ready to paste" for what is on the clipboard now), a colour's swatch as its lead ([S-22106]) and
/// when it was copied as the value, compact ("4m"). A single
/// click copies an entry back ([S-7075]): the worst a mis-click can do. Nothing is ever opened.
/// </summary>
public static class ClipboardSpec
{
    /// <summary>The Delete action's id: the view takes the entry off the shared history.</summary>
    public const string RemoveId = "remove";

    /// <summary>[S-1442] The lead's key of a colour entry: this, then its colour as #RRGGBB.</summary>
    public const string ColourLead = "colour:";

    public static KitSpec Spec { get; } = new(
        KitRowLook.Rich,
        KitShow.Lead | KitShow.When,
        static () => string.Empty,
        static () => ClipboardStr.WidgetsA_Clipboard_Empty.Text(),
        KitTime.Compact)
    {
        ClickRuns = true,

        // [S-21600] A copied text is a sentence: in two columns it was cut where one column said it whole.
        Flow = Sdk.Items.ItemFlow.One,
    };

    /// <summary>
    /// [S-1441] [S-22105] An entry as a kit item: its text's fingerprint is its id (the history holds each text once, and a
    /// text may be far longer than an id), its preview the title, how much it is the tooltip, the first one emphasised, a
    /// colour's swatch the lead. In Regular a text of several lines has its first line as its title and the next as its
    /// preview. [S-20431] The search reads the whole copied text, not how much it is.
    /// </summary>
    public static KitItem Item(ClipboardEntry entry, bool current, Locale locale, ItemDensity density = ItemDensity.Compact)
    {
        string[] lines = density == ItemDensity.Regular ? [.. entry.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(2)] : [];
        var (first, second) = lines.Length == 2 ? (lines[0], lines[1]) : (Said(entry.Text), null);
        return new KitItem(
            Id(entry.Text),
            ClipboardFormatting.Preview(first, ClipboardLayout.PreviewLength),
            Preview: second is null ? null : ClipboardFormatting.Preview(second, ClipboardLayout.PreviewLength),
            Lead: LeadKey(entry.Text) is { } key ? new KitLead(KitLeadKind.Icon, key) : KitLead.None,
            When: KitWhen.Instant(entry.CapturedAt),
            Emphasis: current,
            Tooltip: ClipboardFormatting.Describe(entry.Text, locale),
            Search: entry.Text);
    }

    /// <summary>[S-1441] An entry's id: its text's fingerprint (<see cref="KitItems.Fingerprint"/>), never the text itself.</summary>
    public static string Id(string text) => KitItems.Fingerprint(text);

    /// <summary>[S-22105] A text as its row says it: a link without the "https://" every one starts with.</summary>
    public static string Said(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        const string Scheme = "https://";
        var trimmed = text.Trim();
        return ClipboardLayout.Classify(trimmed) == ClipboardContent.Link && trimmed.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase) && trimmed.Length > Scheme.Length
            ? trimmed[Scheme.Length..]
            : text;
    }

    /// <summary>[S-22106] What leads an entry: a colour's own swatch; null for any other text.</summary>
    public static string? LeadKey(string text)
        => ClipboardLayout.TryColour(text, out var colour) ? $"{ColourLead}#{colour.R:X2}{colour.G:X2}{colour.B:X2}" : null;

    /// <summary>
    /// [S-22105] What an entry says on its lines: Compact its text, with "Ready to paste" behind it on the entry that is on the
    /// clipboard now; Regular two lines of its text, those words on the last line. The time is at the end of the last line.
    /// </summary>
    public static ItemLines Lines(KitItem item, ItemDensity density)
    {
        ArgumentNullException.ThrowIfNull(item);
        var ready = item.Emphasis ? ItemFact.Of(ClipboardStr.Clipboard_ReadyToPaste.Text()) : null;
        var lead = item.Lead.Kind == KitLeadKind.None ? ItemLeadKind.None : ItemLeadKind.Mark;
        return density == ItemDensity.Compact
            ? new ItemLines { Lead = lead, Also = ready }
            : new ItemLines
            {
                Lead = lead,
                Sentence = true,
                Second = item.Preview is { Length: > 0 } next ? new ItemLine(new ItemFact(next)) : null,
                Third = ready is null ? null : new ItemLine(ready),
                EndLast = true,
            };
    }

    /// <summary>
    /// [S-22107] What the list's small forms say (root [S-22110]): there is no count worth one, so the text on the clipboard now and its age, in
    /// Regular that it is ready to paste (a narrow Compact list has no room for the words either); the texts after it. Where no text fits, <paramref name="glyph"/>.
    /// </summary>
    public static ListFace Face(Locale locale, IReadOnlyList<KitItem> items, DateTimeOffset now, ItemDensity density, bool ages, string glyph)
    {
        ArgumentNullException.ThrowIfNull(items);
        return new ListFace
        {
            First = items.Count == 0 ? null : new ListFaceItem(items[0].Title)
            {
                End = ages && items[0].When?.At is { } at ? new ItemFact(KitText.Compact(locale, at, now)) { Hold = KitText.CompactWidest(locale) } : null,
                EndFrom = density == ItemDensity.Compact ? ItemRows.Narrow : ItemRows.Slim,
                Second = density != ItemDensity.Compact && items[0].Emphasis ? ItemFact.Of(ClipboardStr.Clipboard_ReadyToPaste.Text(locale)) : null,
                Lead = items[0].Lead.Kind == KitLeadKind.None ? ItemLeadKind.None : ItemLeadKind.Mark,
                Sentence = true,
                Strong = items[0].Emphasis,
            },
            Others = [.. items.Skip(1).Select(i => i.Title)],
            Row = density == ItemDensity.Compact ? 30 : 60,
            Glyph = glyph,
        };
    }

    /// <summary>[S-1444] An entry's menu: Copy <paramref name="text"/> (the click's, Enter's and Ctrl+C's), then Remove (Delete).</summary>
    public static IReadOnlyList<KitAction> Actions(string? text)
    {
        if (text is null)
        {
            return [];
        }

        return
        [
            new KitAction(KitActionKind.CopyText, Str.Common_Copy.Text(), Text: text),
            new KitAction(KitActionKind.Delete, ClipboardStr.WidgetsA_Clipboard_Remove.Text(), Id: RemoveId),
        ];
    }
}
