using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Mail;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;

namespace Themia.Widget.Email;

/// <summary>
/// [S-6420] [S-16971] Mail on the kit and the item base: its spec, a message as a <see cref="KitItem"/> and as the base's item,
/// and its actions. Pure, so the menu's lines and the items' fields are tested here and not in a view.
/// </summary>
public static class MailSpec
{
    /// <summary>The action ids the view's handler carries out.</summary>
    public const string OpenId = "open";

    public const string ReplyId = "reply";
    public const string ReadId = "read";
    public const string UnreadId = "unread";
    public const string ArchiveId = "archive";
    public const string JunkId = "junk";
    public const string DeleteId = "delete";

    /// <summary>[S-16971] [S-17333] The parts a message has, in its own order: the sender's monogram, the sender, the subject, the account, the time.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.End];

    /// <summary>
    /// [S-16971] The kit's spec of the list: its screens' words (an empty folder says which folder it is, "No messages in
    /// Inbox"), its compact ages; the items are the item base's.
    /// </summary>
    /// <param name="folder">The folder the widget lists now; Inbox when null.</param>
    public static KitSpec Spec(Func<MailFolder>? folder = null)
    {
        string Empty() => Str.WidgetsB_Email_NoMessagesIn.Format(("folder", (folder?.Invoke() ?? MailFolder.Inbox).Label()));
        return new(KitRowLook.Line, KitShow.All, () => string.Empty, Empty, KitTime.Compact) { Unread = true };
    }

    /// <summary>
    /// [S-22042] What the table can say of a message, in the order it matters: from whom, when, the subject, its first words, and the
    /// account where several are read. The subject stands cut from 120, the first words from 160.
    /// </summary>
    public static IReadOnlyList<ItemField> Fields() =>
    [
        new(ItemPart.Title),
        new(ItemPart.End, Right: true),
        new(ItemPart.Subtitle) { Least = 120 },
        new(ItemPart.Subtitle, Cell: 0, Title: Str.Email_Col_Preview.Text()) { Least = 160 },
        new(ItemPart.Note),
    ];

    /// <summary>
    /// [S-22040] [S-22041] [S-2270] A message as the shared list item at <paramref name="now"/>, in the item size <paramref name="config"/>
    /// draws: who wrote, about what, how it begins and how long ago. The sender's monogram leads; unread is the sender strong and
    /// primary over a primary subject, read plain and secondary; no size, height or mark tells it.
    /// </summary>
    /// <param name="address">The sender's address, under the name in a wide card where one account is read; null or the name again: nothing there.</param>
    /// <param name="merged">Several accounts are read: the account's name stands before the age, and under the sender in a wide card.</param>
    public static Themia.Sdk.Items.Item Base(KitItem message, EmailConfig config, DateTimeOffset now, Locale locale, string? address = null, bool merged = false)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(config);
        var unread = message.Emphasis;
        bool Shown(ItemPart part) => !config.HiddenParts.Contains(part);

        var subject = Shown(ItemPart.Subtitle) ? ItemFact.Of(message.Subtitle, unread ? ColourRole.TextPrimary : ColourRole.TextSecondary) : null;
        var preview = Themia.Sdk.Parts.PartRules.Shows(config, EmailDetail.Preview) ? message.Preview : null;
        var account = merged && Shown(ItemPart.Note) && message.Badges is [{ Text: { Length: > 0 } label }, ..] ? label : string.Empty;
        var age = message.When?.At is { } at ? ItemEnd.Age(locale, at, now) : null;
        var table = ((IItemList)config).Arrangement == ItemStyle.Table;

        // A message without a date has its account alone at the end, never a dot with nothing after it.
        var end = age ?? (table || account.Length == 0 ? null : ItemEnd.Text(account));

        return new Themia.Sdk.Items.Item(
            message.Id,
            message.Title,
            new ItemLead(Glyphs.Mail, Monogram: Formatting.Monogram(message.Title)),
            message.Subtitle ?? string.Empty,
            end,
            Note: account,
            Tooltip: message.Tooltip ?? string.Empty,
            Strong: unread,
            Muted: !unread,
            SubtitleRole: unread ? ColourRole.TextPrimary : ColourRole.TextSecondary)
        {
            Lines = Lines(config.Drawn(), subject, preview, unread, account.Length > 0 ? account : string.Equals(address, message.Title, StringComparison.OrdinalIgnoreCase) ? null : address)
                with { Before = age is null ? null : ItemLines.Context(account), BeforeFrom = config.Drawn() == ItemDensity.Compact && subject is not null ? CompactAccountFrom : ItemRows.Narrow },
            Cells = [new ItemCell(preview ?? string.Empty, Role: ColourRole.TextTertiary)],
        };
    }

    /// <summary>[S-22044] A Compact item's one line holds the subject before the account: the account stands from where both have room.</summary>
    private const double CompactAccountFrom = ItemRows.Roomy;

    /// <summary>[S-22040] The lines of a message in <paramref name="density"/>: a larger size says more of the message, never the same larger.</summary>
    private static ItemLines Lines(ItemDensity density, ItemFact? subject, string? preview, bool unread, string? under)
    {
        // The first words stand under what they follow: tertiary on the subject's own line and in a read message.
        var quiet = ItemFact.Of(preview, ColourRole.TextTertiary);
        var words = ItemFact.Of(preview, unread ? ColourRole.TextSecondary : ColourRole.TextTertiary);
        var wide = subject is null ? null : new ItemWide(subject, ItemFact.Of(under), words);
        var lines = new ItemLines { Lead = ItemLeadKind.Person, Wide = wide };
        return density switch
        {
            ItemDensity.Compact => lines with { Also = subject, AlsoCuts = true },
            ItemDensity.Dense => lines with { Second = subject is null ? null : new ItemLine(subject) { After = quiet } },
            _ => lines with { Second = subject is null ? null : new ItemLine(subject), Third = words is null ? null : new ItemLine(words) },
        };
    }

    /// <summary>[S-22047] What the title bar says of the list: "3 unread", as many as are listed; nothing where none is.</summary>
    public static string Phrase(int? unread) => unread is > 0 and var n ? EmailStr.Email_Head_Unread.Plural(n) : string.Empty;

    /// <summary>
    /// [S-22048] Whether an empty folder is said as the small card's count ("0 unread", or its figure alone) in a card <paramref name="width"/> by
    /// <paramref name="height"/>: the sentence "No messages in Inbox" has no room there and would leave its glyph alone.
    /// </summary>
    public static bool CountsNone(double width, double height) => ListFaces.Form(width, height) is ListFaceForm.Word or ListFaceForm.Stamp;

    /// <summary>[S-22048] [S-22523] An empty folder's sentence said shorter, longest first: "0 unread", "0".</summary>
    public static IReadOnlyList<LocalText> EmptyShorter(Locale locale)
        => [LocalText.Fixed(EmailStr.Email_Head_Unread.Plural(locale, 0)), LocalText.Fixed(LocaleFormat.Integer(locale, 0))];

    /// <summary>
    /// [S-22048] What the widget says in a card too small for its list (root [S-22110]): how many are unread, then the list's first message as
    /// the list says it, then who wrote the ones after it.
    /// </summary>
    /// <param name="messages">The messages as the list draws them (<see cref="Base"/>), in its order.</param>
    public static ListFace Face(IReadOnlyList<Themia.Sdk.Items.Item> messages, int unread, EmailConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(config);
        var density = config.Drawn();
        return new ListFace
        {
            Answer = Answer(LocaleFormat.Integer(locale, unread), EmailStr.Email_Head_Unread.Plural(locale, unread)),
            First = messages.Count == 0 ? null : new ListFaceItem(messages[0].Title)
            {
                End = messages[0].End is { } end ? ItemFact.Of(end.Value) : null,
                EndFrom = density == ItemDensity.Compact ? ItemRows.Narrow : ItemRows.Slim,
                EndWaits = density != ItemDensity.Compact,
                Second = config.HiddenParts.Contains(ItemPart.Subtitle) ? null : ItemFact.Of(messages[0].Subtitle, messages[0].SubtitleRole),
                Lead = ItemLeadKind.Person,
            },
            Others = [.. messages.Skip(1).Select(m => m.Title)],
            Row = ItemLayout.RowNatural(density),
            Glyph = Glyphs.Mail,
        };
    }

    /// <summary>The answer in the count's own plural form; its word is what that leaves without the figure.</summary>
    private static ListAnswer Answer(string figure, string said) => ListAnswer.Of(figure, n => said.Replace(figure, n, StringComparison.Ordinal));

    /// <summary>[S-16971] A message's words for its parts: From, Subject, Account, Date.</summary>
    public static string PartName(ItemPart part) => Strings.Get(Strings.Current, part switch
    {
        ItemPart.Subtitle => Str.Email_Col_Subject,
        ItemPart.Note => Str.Email_Col_Account,
        ItemPart.End => Str.Email_Col_Date,
        ItemPart.Title => Str.Email_Col_From,
        _ => Str.Items_Part_Lead,
    });

    /// <summary>
    /// [S-1282] [S-1284] A message as a row: the sender, the subject, the preview, its time; unread is
    /// the strong name in the primary role, read the plain name in the secondary ([S-2270]); no lead.
    /// The account's name is its badge, at every size, never its provider.
    /// </summary>
    /// <param name="account">The account it came to, for its name and the tooltip; null when it is gone.</param>
    public static KitItem Item(MailMessage message, MailAccount? account)
    {
        ArgumentNullException.ThrowIfNull(message);

        var unread = !message.IsRead;
        return new KitItem(
            message.Key,
            message.Sender,
            message.SubjectLine,
            message.Preview,
            KitLead.None,
            message.Received is { } at ? KitWhen.Instant(at) : null,
            unread ? KitTone.Accent : KitTone.Neutral,
            unread,
            account is null ? null : [new KitBadge(account.Label)],
            Tooltip: Tooltip(message, account));
    }

    /// <summary>
    /// [S-544] A message's own actions, offered only where its account allows changes: Open, Reply,
    /// Mark read or unread, Archive and Move to Junk (not in Junk), Copy subject, Delete. The quick
    /// actions on the widest rows are the mark, Archive and Delete ([S-1284]).
    /// </summary>
    /// <param name="canChange">The account lets Themia change it (Gmail is read-only).</param>
    public static IReadOnlyList<KitAction> Actions(MailMessage message, bool canChange)
    {
        ArgumentNullException.ThrowIfNull(message);

        var actions = new List<KitAction>
        {
            new(KitActionKind.Open, Str.CtxMenu_Open.Text(), Id: OpenId),
            new(KitActionKind.OpenTo, EmailStr.CtxMenu_Reply.Text(), KitIcon.Reply, Id: ReplyId),
        };

        if (canChange)
        {
            actions.Add(message.IsRead
                ? new(KitActionKind.Change, EmailStr.WidgetsB_Email_MarkUnread.Text(), KitIcon.MailUnread, Id: UnreadId, Inline: true)
                : new(KitActionKind.Change, EmailStr.WidgetsB_Email_MarkRead.Text(), KitIcon.MailRead, Id: ReadId, Inline: true));

            if (message.Folder != MailFolder.Junk)
            {
                actions.Add(new(KitActionKind.Change, EmailStr.CtxMenu_Archive.Text(), KitIcon.Archive, Id: ArchiveId, Inline: true));
                actions.Add(new(KitActionKind.Change, EmailStr.WidgetsB_Email_MoveToJunk.Text(), KitIcon.Junk, Id: JunkId));
            }
        }

        actions.Add(new(KitActionKind.CopyText, EmailStr.CtxMenu_CopySubject.Text(), Text: message.SubjectLine));

        if (canChange)
        {
            actions.Add(new(KitActionKind.Delete, DeleteLabel(message), Id: DeleteId, Inline: true));
        }

        return actions;
    }

    /// <summary>The change an action id asks for, or null for one that is not a change.</summary>
    public static MailChange? Change(string? id) => id switch
    {
        ReadId => MailChange.MarkRead,
        UnreadId => MailChange.MarkUnread,
        ArchiveId => MailChange.Archive,
        JunkId => MailChange.Junk,
        DeleteId => MailChange.Delete,
        _ => null,
    };

    private static string DeleteLabel(MailMessage message)
        => message.Folder == MailFolder.Deleted ? EmailStr.WidgetsB_Email_DeletePermanently.Text() : Str.Common_Delete.Text();

    /// <summary>Who it is from, the subject, the full date, and which account it came to.</summary>
    private static string Tooltip(MailMessage message, MailAccount? account)
    {
        var from = message.FromAddress.Length > 0 && message.FromName.Length > 0
            ? $"{message.FromName} <{message.FromAddress}>"
            : message.Sender;

        var when = message.Received is { } at ? Environment.NewLine + WhenLong(at.ToLocalTime()) : string.Empty;
        var to = account is null ? string.Empty : Environment.NewLine + account.Label;
        return from + Environment.NewLine + message.SubjectLine + when + to;
    }

    /// <summary>"Sunday, October 4, 2026, 9:05 AM" in the current language.</summary>
    private static string WhenLong(DateTimeOffset local)
        => EmailStr.WidgetsB_Time_DateTime.Format(
            ("date", LocaleFormat.Date(Strings.Current, local.DateTime, DateStyle.Full)),
            ("time", LocaleFormat.Time(Strings.Current, local.DateTime)));
}
