using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.App.Shell;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;

namespace Themia.Widget.Notifications;

/// <summary>
/// [S-4400] [S-16970] Windows' notification list on the item base ([S-16940]; owner, 2026-11-23: "notifications and upcoming
/// meetings should get the same base widget as the bluetooth and drive devices"): a notification as an item, its app's icon
/// the lead, its title, its body the subtitle, when it came the end (the kit's compact age), its app's name the note; newest
/// first, or together by app (the app with the newest first); its actions.
/// </summary>
public static class NotificationsSpec
{
    /// <summary>The Open action's id: the view opens the sender.</summary>
    public const string OpenId = "open";

    /// <summary>[S-22067] The view lets an app's notifications stand in place.</summary>
    public const string ShowId = "show";

    /// <summary>Dismiss: the view takes the one notification away (the kit's Delete).</summary>
    public const string DismissId = "dismiss";

    /// <summary>Clear the app's: the view takes every notification of that app away.</summary>
    public const string ClearAppId = "clearApp";

    /// <summary>[S-16970] The parts a notification has, in its own order.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.End];

    public static KitSpec Spec { get; } = new(
        KitRowLook.Line,
        KitShow.Lead | KitShow.Subtitle | KitShow.When,
        static () => string.Empty,
        static () => NotificationsStr.Panels_Notifications_None.Text(),
        KitTime.Compact);

    /// <summary>A notification's id: its number in Windows' list.</summary>
    public static string Id(NotificationItem item) => item.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The sender's name: the app's, or a name made from its id where Windows gives none.</summary>
    public static string App(NotificationItem item) => item.AppName.Length > 0 ? item.AppName : NotificationRules.FallbackName(item.AppId);

    /// <summary>
    /// [S-4401] [S-16970] The notifications in the list's order: newest first, or <paramref name="byApp"/> together by app, the
    /// app with the newest first, each app's newest first.
    /// </summary>
    public static IReadOnlyList<NotificationItem> Ordered(IReadOnlyList<NotificationItem> items, bool byApp)
    {
        ArgumentNullException.ThrowIfNull(items);
        return byApp ? [.. NotificationRules.Groups(items).SelectMany(g => g.Items)] : NotificationRules.Newest(items);
    }

    /// <summary>
    /// [S-4401] A notification as a kit item. [S-20437] What the head's search reads is here: the title, the app's name and the whole
    /// text (the item base draws its own, <see cref="Item"/>).
    /// </summary>
    private static KitItem Kit(NotificationItem item)
        => new(Id(item), item.Title, When: KitWhen.Instant(item.Arrived), Search: $"{item.Title} {App(item)} {item.Body}");

    /// <summary>[S-22067] The table of what a notification says there: its title, when, its message (cut from 96; the title is cut to 60 before it leaves) and its app.</summary>
    public static IReadOnlyList<ItemField> Fields { get; } =
    [
        new(ItemPart.Title) { Least = 60 },
        new(ItemPart.End, Right: true),
        new(ItemPart.Subtitle) { Least = 96 },
        new(ItemPart.Note),
    ];

    /// <summary>
    /// [S-22067] The list's rows: the notifications newest first, or <paramref name="byApp"/> under a heading for each app
    /// (<see cref="Sections"/>), the item that opens an app's rest after its newest, an app as one item where the list is too low. A
    /// <paramref name="query"/> folds nothing, for what it finds must be there to find; its headings stand over the first found and count the found.
    /// </summary>
    /// <param name="height">The list's height; a table's is no matter (infinite), for its column of ages has no place for an app's count.</param>
    public static IReadOnlyList<NotificationRow> Rows(IReadOnlyList<NotificationItem> items, bool byApp, IReadOnlySet<string> open, double height, string query, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(open);
        if (!byApp)
        {
            return [.. Ordered(items, byApp: false).Select(n => new NotificationRow(Kit(n), n))];
        }

        var rows = new List<NotificationRow>();
        if (!string.IsNullOrWhiteSpace(query))
        {
            foreach (var group in NotificationRules.Groups(items))
            {
                var kits = group.Items.Select(Kit).ToList();
                var found = KitSearch.Found(kits, query);
                var heading = new ItemHeading(App(group.Items[0]), End: LocaleFormat.Integer(locale, found.Count));
                rows.AddRange(group.Items.Zip(kits, (n, kit) => new NotificationRow(kit, n) { Heading = found.Count > 0 && found[0].Id == kit.Id ? heading : null }));
            }

            return rows;
        }

        foreach (var section in Sections(items, open, height, locale))
        {
            if (section.Rows.Count == 0)
            {
                rows.Add(new NotificationRow(new KitItem(AppRow + section.AppId, section.Heading, Value: section.Count), null) { Opens = section.AppId, Newest = section.Newest });
                continue;
            }

            var heading = new ItemHeading(section.Heading, End: section.Count);
            rows.AddRange(section.Rows.Select((n, i) => new NotificationRow(Kit(n), n) { Heading = i == 0 ? heading : null }));
            if (section.More.Length > 0)
            {
                rows.Add(new NotificationRow(new KitItem(MoreRow + section.AppId, section.More), null) { Opens = section.AppId });
            }
        }

        return rows;
    }

    /// <summary>What the ids of the two items that are no notification start with: an app alone, an app's rest.</summary>
    private const string AppRow = "app:", MoreRow = "more:";

    /// <summary>
    /// [S-22067] An item that opens an app's notifications in place: the app with how many it has and its newest's title and message, or its
    /// "1 more", a control row ([S-21619]).
    /// </summary>
    public static Item Opener(NotificationRow row, NotificationsConfig config, bool iconless = false)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(config);
        if (!row.Kit.Id.StartsWith(AppRow, StringComparison.Ordinal))
        {
            return Themia.Sdk.Items.Item.ControlRow(row.Kit.Id, row.Kit.Title);
        }

        var lines = new ItemLines { Lead = ItemLeadKind.Picture, KeepsLead = true };
        if (row.Newest is { } newest)
        {
            var title = ItemFact.Of(Title(newest));
            var message = config.HiddenParts.Contains(ItemPart.Subtitle) ? null : ItemFact.Of(Message(newest), ColourRole.TextTertiary);
            lines = config.Drawn() == ItemDensity.Compact ? lines with { Also = title } : lines with { Second = new ItemLine(title) { After = message } };
        }

        return new Item(
            row.Kit.Id,
            row.Kit.Title,
            new ItemLead(Glyphs.Bell, Key: iconless || row.Opens is not { Length: > 0 } app ? null : app),
            End: row.Kit.Value is { } count ? ItemEnd.Text(count) : null)
        {
            Lines = lines,
        };
    }

    /// <summary>A notification's title: its own, else its app's name.</summary>
    private static string Title(NotificationItem item) => item.Title.Length > 0 ? item.Title : NotificationRules.FallbackName(item.AppId);

    /// <summary>What it says, its own breaks read as spaces.</summary>
    private static string Message(NotificationItem item) => item.Body.Length > 0 ? ClipboardFormatting.Preview(item.Body, NotificationRules.MostBody) : string.Empty;

    /// <summary>
    /// [S-22060] [S-16970] A notification as the shared list item at <paramref name="now"/>, in the item size <paramref name="config"/> draws: its
    /// title (else its app's name), its message, its app and how long ago. The app's icon leads; its tooltip says what a click does.
    /// </summary>
    /// <param name="iconless">Whether Windows gave its app no icon: then there is no picture to lead with ([S-22062]).</param>
    /// <param name="heading">The heading over it, the first of its app ([S-22067]).</param>
    public static Item Item(NotificationItem item, NotificationsConfig config, DateTimeOffset now, Locale locale, bool iconless = false, ItemHeading? heading = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(config);
        var (app, title, body) = (App(item), Title(item), Message(item));

        // The app is named once: not beside a title that is its name, nor under its heading, nor where the user left it out.
        var named = config.ByApp || config.HiddenParts.Contains(ItemPart.Note) || string.Equals(app, title, StringComparison.Ordinal) ? string.Empty : app;
        var message = config.HiddenParts.Contains(ItemPart.Subtitle) ? null : ItemFact.Of(body);
        var age = ItemEnd.Age(locale, item.Arrived, now);
        return new Item(
            Id(item),
            title,
            new ItemLead(Glyphs.Bell, Key: iconless || item.AppId.Length == 0 ? null : item.AppId),
            body,
            age,
            Note: config.ByApp ? string.Empty : app,
            Tooltip: NotificationsStr.Panels_Notifications_Open.Format(locale, ("app", app)))
        {
            Lines = Lines(config.Drawn(), message, ItemFact.Of(named, ColourRole.TextTertiary), config.ByApp) with { Before = ItemLines.Context(named) },
            Heading = heading,
        };
    }

    /// <summary>[S-22060] The lines of a notification in <paramref name="density"/>; [S-22061] in a wide card its message beside its title over its app.</summary>
    private static ItemLines Lines(ItemDensity density, ItemFact? message, ItemFact? app, bool grouped)
    {
        // [S-22062] In a narrow card no app is named, so its icon stays to tell a mail from a chat; under its heading it is named.
        var lines = new ItemLines { Lead = ItemLeadKind.Picture, KeepsLead = !grouped, Wide = new ItemWide(message ?? new ItemFact(string.Empty), app) };
        return density switch
        {
            ItemDensity.Compact => lines with { Also = message },
            _ when message is null => lines,
            ItemDensity.Dense => lines with { Second = new ItemLine(message) },
            _ => lines with { Second = new ItemLine(message) { Rows = 2 } },
        };
    }

    /// <summary>[S-22065] What the title bar says of the list: "10 new"; nothing where there is none.</summary>
    public static string Phrase(int count) => count > 0 ? NotificationsStr.Notifications_Head_New.Plural(count) : string.Empty;

    /// <summary>
    /// [S-22066] Whether none is said as the small card's count ("0 new", or its figure alone) in a card <paramref name="width"/> by <paramref name="height"/>:
    /// the sentence "No new notifications" has no room there and would leave its glyph alone.
    /// </summary>
    public static bool CountsNone(double width, double height) => ListFaces.Form(width, height) is ListFaceForm.Word or ListFaceForm.Stamp;

    /// <summary>[S-22066] [S-22523] The empty list's sentence said shorter, longest first: "0 new", "0".</summary>
    public static IReadOnlyList<LocalText> EmptyShorter(Locale locale)
        => [LocalText.Fixed(NotificationsStr.Notifications_Head_New.Plural(locale, 0)), LocalText.Fixed(LocaleFormat.Integer(locale, 0))];

    /// <summary>[S-22068] The list waits for the user to let Themia read it: set up, not something that failed.</summary>
    public static bool AsksAccess(NotificationAccess access) => access is NotificationAccess.Denied or NotificationAccess.Unspecified;

    /// <summary>
    /// [S-22068] What stands in place of the list where Windows does not let it be read, and the same said shorter, longest first: what is
    /// missing, never "Nothing" (which reads as no notifications) nor "Failed". Null where it is read or not answered yet.
    /// </summary>
    public static KitStated? Stated(NotificationAccess access, Locale locale)
    {
        (NotificationsStr Said, string[] Shorter)? words = access switch
        {
            NotificationAccess.Pending or NotificationAccess.Allowed => null,
            NotificationAccess.Denied => (NotificationsStr.Panels_Notifications_Denied,
                [NotificationsStr.Panels_Notifications_NoAccess.Text(locale), Strings.Get(locale, Str.Message_Denied), Strings.Get(locale, Str.Message_Off)]),
            NotificationAccess.Unspecified => (NotificationsStr.Panels_Notifications_Unspecified,
                [NotificationsStr.Panels_Notifications_NoAccess.Text(locale), NotificationsStr.Panels_Notifications_Allow.Text(locale)]),
            _ => (NotificationsStr.Panels_Notifications_Unsupported, [NotificationsStr.Panels_Notifications_NotSupported.Text(locale)]),
        };
        return words is { } w ? new KitStated(w.Said.Text(locale), Problem: false) { Shorter = w.Shorter } : null;
    }

    /// <summary>
    /// [S-22066] What the widget says in a card too small for its list (root [S-22110]): how many are new, then the list's first notification
    /// as the list says it, then the titles after it.
    /// </summary>
    /// <param name="items">The notifications as the list draws them (<see cref="Item"/>), in its order.</param>
    public static ListFace Face(IReadOnlyList<Item> items, NotificationsConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(config);
        var density = config.Drawn();
        return new ListFace
        {
            Answer = Answer(LocaleFormat.Integer(locale, items.Count), NotificationsStr.Notifications_Head_New.Plural(locale, items.Count)),
            First = items.Count == 0 ? null : new ListFaceItem(items[0].Title)
            {
                End = items[0].End is { } end ? ItemFact.Of(end.Value) : null,
                EndFrom = density == ItemDensity.Compact ? ItemRows.Narrow : ItemRows.Slim,
                EndWaits = density != ItemDensity.Compact,
                Second = config.HiddenParts.Contains(ItemPart.Subtitle) ? null : ItemFact.Of(items[0].Subtitle),
                Lead = items[0].Lead?.Key is null ? ItemLeadKind.None : ItemLeadKind.Picture,
            },
            Others = [.. items.Skip(1).Select(i => i.Title)],
            Row = ItemLayout.RowNatural(density),
            Glyph = Glyphs.Bell,
        };
    }

    /// <summary>The answer in the count's own plural form; its word is what that leaves without the figure.</summary>
    private static ListAnswer Answer(string figure, string said) => ListAnswer.Of(figure, n => said.Replace(figure, n, StringComparison.Ordinal));

    /// <summary>[S-22067] The room an app takes with its heading and a notification under it: in a lower list each app is one item.</summary>
    public const double AppRoom = 70;

    /// <summary>[S-22067] What of the last app's notification the card's foot may cut, as it cuts the last item of any list.</summary>
    private const double LastCut = 20;

    /// <summary>
    /// [S-22067] The notifications under a heading for each app, the app with the newest first: its name with how many it has, its newest
    /// <see cref="NotificationRules.FoldAt"/>, then "1 more", which opens the rest in place.
    /// </summary>
    /// <param name="open">The apps whose rest is open, by id.</param>
    /// <param name="height">The list's height: under <see cref="AppRoom"/> an app, an app not opened has no rows.</param>
    public static IReadOnlyList<NotificationSection> Sections(IReadOnlyList<NotificationItem> items, IReadOnlySet<string> open, double height, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(open);
        var groups = NotificationRules.Groups(items);
        var tight = height < (AppRoom * groups.Count) - LastCut;
        return [.. groups.Select(group =>
        {
            var opened = open.Contains(group.AppId);
            var (rows, more) = tight && !opened ? ([], 0) : NotificationRules.Fold(group, opened);
            return new NotificationSection(group.AppId, App(group.Items[0]), LocaleFormat.Integer(locale, group.Items.Count), rows,
                more > 0 ? NotificationsStr.Notifications_Group_More.Format(locale, ("count", LocaleFormat.Integer(locale, more))) : string.Empty)
            {
                Newest = group.Items[0],
            };
        })];
    }

    /// <summary>[S-16970] A notification item's words for its parts: "Title", "Message", "App", "Time".</summary>
    public static string PartName(ItemPart part, Locale locale) => part switch
    {
        ItemPart.Title => NotificationsStr.Notifications_Part_Title.Text(locale),
        ItemPart.Subtitle => NotificationsStr.Notifications_Part_Subtitle.Text(locale),
        ItemPart.Note => NotificationsStr.Notifications_Part_Note.Text(locale),
        ItemPart.End => NotificationsStr.Notifications_Part_End.Text(locale),
        _ => Strings.Get(locale, Str.Items_Part_Lead),
    };

    /// <summary>[S-4401] A notification's menu: Open its app (Enter, a click), Clear the app's, then Dismiss (Delete).</summary>
    public static IReadOnlyList<KitAction> Actions(KitItem item, NotificationItem? notification)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (notification is null)
        {
            // [S-22067] An app, or its "1 more": a click and Enter open its notifications in place.
            return [new KitAction(KitActionKind.Open, item.Title, Id: ShowId)];
        }

        var app = App(notification);
        return
        [
            new KitAction(KitActionKind.Open, NotificationsStr.Panels_Notifications_Open.Format(("app", app)), KitIcon.App, Id: OpenId),
            new KitAction(KitActionKind.Change, NotificationsStr.Panels_Notifications_ClearApp.Format(("app", app)), KitIcon.Clear, Id: ClearAppId),
            new KitAction(KitActionKind.Delete, NotificationsStr.Panels_Notifications_Dismiss.Text(), KitIcon.Dismiss, Id: DismissId),
        ];
    }
}

/// <summary>[S-22067] One app's notifications under its heading.</summary>
/// <param name="AppId">The app, as Windows names it.</param>
/// <param name="Heading">Its name.</param>
/// <param name="Count">How many it has, at the heading's end.</param>
/// <param name="Rows">The ones that stand under it.</param>
/// <param name="More">The quiet item that opens the rest ("1 more"); empty where all stand.</param>
public sealed record NotificationSection(string AppId, string Heading, string Count, IReadOnlyList<NotificationItem> Rows, string More)
{
    /// <summary>Its newest, which its item says where it is one alone.</summary>
    public NotificationItem? Newest { get; init; }
}

/// <summary>[S-22067] An item of the list: a notification, or one that opens an app's notifications in place.</summary>
/// <param name="Kit">What the kit lists, searches and acts on.</param>
/// <param name="Notification">The notification; null for one that opens an app's.</param>
public sealed record NotificationRow(KitItem Kit, NotificationItem? Notification)
{
    /// <summary>The app's heading, over its first.</summary>
    public ItemHeading? Heading { get; init; }

    /// <summary>The app whose notifications it opens, by id; null for a notification.</summary>
    public string? Opens { get; init; }

    /// <summary>Of an app that is one item: its newest notification.</summary>
    public NotificationItem? Newest { get; init; }
}
