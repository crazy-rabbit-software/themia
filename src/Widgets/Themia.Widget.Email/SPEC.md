# Email

The module `email` ([S-6911]): recent mail of the signed-in accounts, as a list or a table.
Its tags are this file's alone; the root `SPEC.md` holds what it shares with the host, with their
root tags: the mail service, its folders, IMAP and MIME ([S-545]..[S-556]), opening, the merged list
and the screens ([S-547]..[S-549], the SDK's `MailScreens`), writing ([S-558]) and the Refresh line
([S-559]), the shared list keys and fade ([S-1281], [S-1288]).

Owning files: everything in this folder: `EmailModule.cs` (descriptor, view factory, JSON context),
`EmailConfig.cs` (the style, the folder, the fields and columns, `EmailFolders`), `MailSpec.cs` (a
message as a kit item, its actions, the style's kit spec), `EmailView.cs` (over `IWidgetHost.Mail`,
its rows the kit's `KitList`), `EmailMenu.cs` (its properties-menu lines), `Preview/` (Debug renders:
`--state sample|accounts|empty|hovered|focused|stale|offline`),
`Localization/Locales/` (its own `EmailStr`, 30 languages). Tests: `Tests/MailSpecTests.cs` and `Tests/EmailMenuTests.cs` (run by
`tests/Themia.Modules.Tests`; the ladder's are the kit's, `KitLinedTests`); the config's and the screens' are the module host's (`MailFeedTests`).

- **[S-540]** `EmailConfig` keeps the classic wire names (`folder: inbox|sentitems|drafts|deleteditems|junkemail`,
  `viewMode: list|compact|row`, `listFields`, `rowColumns`, `accountIds`).
  Every closed set is read leniently: an unknown or mistyped value becomes the default and is
  logged, never a throw that would refuse the state file. `WidgetConfig.Repair()` runs at load from
  `StateRepair.Repair`; for mail it keeps at least one row
  column. No hearth-era field is read ([S-1050]).
- **[S-541]** `accountIds` empty means every mail account, including ones added later (the classic
  widget showed "select an account" instead); a non-empty list reads those accounts that are still
  signed in. Its menu's Accounts block lists the signed-in mail accounts as switches under All accounts ([S-20030]) and
  opens ⚙ › Accounts ([S-7512], [S-3558]); no account is ever signed in from the widget. Folders: Inbox,
  Sent, Drafts, Deleted, Junk [S-12].
- **[S-542]** The messages on the item base ([S-16971]); the newest N, newest first [S-17]. No card
  header ([S-12480]): the kit's status over the content's top end ([S-12481]) carries the kit's problem glyph ([S-7064]:
  one line per account that failed or needs signing in, a tap → Accounts where only the user can mend it) and a busy ring
  only for a refresh the user asked for. The card menu offers Refresh and Write email ([S-558]);
  the folder [S-20] and the style are settings only ([S-1746], root [S-23694]).
- **[S-543]** *(Retired by [S-16971]: the subject, the account and the date are the item's parts, shown and ordered in the item
  base's one checklist ([S-16950]); the table's columns are those parts in that order; the preview is a switch.)*
- **[S-6403]** *(Retired by [S-16971]: Mail's styles are the item base's arrangements; a stored `listFields`, `rowColumns` or
  `lines` is dropped at load, a stored `compact` style is read as the default.)*
- **[S-16971]** **Mail on the item base** (owner, 2026-11-23: "same should be done for email and contacts too"; "there should
  also be a base style where this data is shown as a table"): a message is an item (`MailSpec.Base`): its sender the title
  (unread strong and primary, read plain and secondary, [S-2270]), what it says on its lines [S-22040], in a wide card [S-22041], in a table [S-22042]; the kinds of list [S-22043]
  names (a table's column titles on by default). Every message of the shelf is
  listed ([S-1286]) and the card decides how many are seen, a new one five (root [S-19929], WR-124: the Rows setting is gone). It
  stays a kit view through `ItemKit` ([S-16958]): a click opens a message, the Menu key and a right click its menu
  ([S-544]), Delete deletes it where its account allows. Tests `EmailItemTests`, `EmailMenuTests`.
- **[S-19990]** *(Retired by [S-22043]: List and Table.)*
- **[S-20535]** *(Retired by [S-22043]: no Grid.)*
- **[S-19991]** **A List's density** (WR-114): `EmailConfig.Density`, Dense on a new list (40 tall), Regular
  60, Compact 30 on one line; a value that is no density is repaired to Dense, a config stored before it gets Dense. Tests
  `EmailItemTests.S16971_`, `EmailMenuTests.S22043_S19991_`.
- **[S-19992]** **The Layout tab** (every list's lines, `ListLayoutLines.Add`, root [S-19927]): under List type a List's
  **Density** and **Each item shows**, a Table's
  **Columns** and **Column titles**; the preview's switch is one of what each item shows ([S-20116]) and there is no Details card. The other tab keeps Accounts and
  Folder. Tests `EmailMenuTests.S19992_`.
- **[S-20116]** **Preview is in Each item shows** (owner, 2026-12-22, WR-139: "for the mail the Details preview should go into
  the each item shows section."): a row with its box right under Subject, wherever the parts' order puts that (a Table's:
  under Columns), as its words end the subject's line. It has no place of its own to drag (root [S-20115]). Tests `EmailMenuTests.S19992_S20116_`, `S20116_`.
- **[S-20117]** **Where the first words are never drawn they are not offered** (WR-136; `EmailConfig`'s `Offers`): in a Compact list,
  whose one line ends with the subject, and with Subject left out. What is stored stays for the looks that draw them. Tests
  `EmailMenuTests.S20117_`.
- **[S-544]** Message right-click: Open, Reply, Mark read/unread, Archive, Move to Junk, Copy subject,
  Delete [S-21], built by the kit's one menu builder ([S-7011], [S-7013]: Reply an OpenTo, the marks,
  Archive and Junk changes): Copy subject and Delete are its icon row, Enter, Ctrl+C and Delete are
  shown beside their lines. Gmail is read through `gmail.readonly`, so its messages offer only Open, Reply and
  Copy [S-22]. Delete moves to Deleted (Graph move, IMAP UID MOVE); only a message already in Deleted
  is removed for good (Graph DELETE; IMAP `\Deleted` + `UID EXPUNGE`, UIDPLUS-scoped). A change shows
  at once and waits in the account's queue until the provider has it ([S-2610], [S-2624]); a refusal
  is the status's warning tooltip and the next probe fetches the truth.
- **[S-11402]** *(Retired by [S-16971]: its rows are the item base's, a new card five ([S-19929]),
  one face a message, the table's widths the base's.)*
- **[S-1280]** *(Retired by [S-11402]: what a row shows is its lines, never the tile.)* Mail's ladder (the kit's message and table looks on the family's rows, [S-7032],
  [S-7034]): a Row block per message, the sender the name (BodyStrong while unread), the time the
  value, the subject with the account after it ("Quarterly numbers · Work") on the second line
  from a regular tile, the preview on the third from an expanded one; the rows that fit whole, the
  rest a scroll away. The table's column titles from 140px of height. No provider name and no
  folder summary ([S-1285], retired). With no mail account the Set up row says "Add an account to
  show your mail" ([S-1862]).
- **[S-1282]** *(Retired by [S-2270]: no envelope leads a row.)* Unread is the strong name alone: no
  accent envelope, no accent bar, no accent time.
- **[S-2270]** No row leads: an envelope on every row tells nothing ([S-6711]: a lead only where it
  tells rows apart), so the sender's name starts at the inset, in line with the content's text edge. Unread
  is told by the name alone: BodyStrong in the primary role unread, Body in the secondary role read
  (`KitSpec.Unread`, the kit's quiet row, `RowRules.Roles(quiet)`), in the stacked looks and the
  table's From column alike; the second line, the badge and the time are as before.
- **[S-1283]** Retired (G2, 2026-10-29): one-line rows with a sender column, the subject and preview
  after an en dash and an account column on a strip or a wide tile. Every row is the Row block; a
  strip shows one line, the sender and the time; Compact holds the rows to the sender and subject.
- **[S-1284]** The account tag and the tooltip name the account alone at every size (the provider
  name, "Work (Microsoft)", is retired, [S-666]). Mark read or unread, archive and delete are the
  item menu's and the keys' (the quick actions a one-line row swapped in for its time under the
  pointer are retired with [S-7033]).
- **[S-6420]** Mail on the kit (`MailSpec`): a message is a `KitItem` (the sender its title, the subject its subtitle, the
  preview, the account's name its badge, unread its emphasis) mapped onto the item base's item ([S-16971]), its menu lines
  `KitAction`s; its keys are the item base's ([S-16955]).
- **[S-6421]** Mail is a kit view ([S-7061]): `MailKitSource` reads the host's one mail source for
  the config's accounts, folder and count (the feed is pushed; Refresh is the feed's), its messages as
  items, each account read as an outcome (signed out: sign in again; not answered: loading; failed:
  its status, stamped with when its list is from), the accounts' states, the unread count for the
  badge, and a change waiting, refused or a command that failed as the header's notes until the next
  update. The binding draws the kit's screens, state panel and status: one stale rule ([S-7042]: the
  problem glyph, one line per account, the age on the Refresh line). The ring shows only for a refresh the user asked for.
- **[S-1286]** How many messages is not a setting (user decision): every Mail widget asks for the
  whole shelf the sync keeps per folder (`EmailConfig.FetchCount` = `MailShelves.MaxPerFolder`, 50),
  newest first, and the list scrolls past the rows that fit, so a big tile is never half empty and
  resizing never refetches. A `maxCount` left in a hand-edited file is ignored.
- **[S-1287]** *(Retired by [S-16971]: the table's columns are the parts shown, the user's alone.)*
- **[S-1289]** *(Retired by [S-12481]: no card header, so no header buttons. The order is the page's
  setting; writing a new email is the card menu's line, one per account, [S-558].)*

- **[S-19015]** **Mail's detail:** `EmailDetail.Preview`, the message's first words, stored once in
  `hiddenDetails` (shown on a new card, [S-22045]); it shares the subject's slot, so it is a detail and no part (SPEC PARTS, [S-19010],
  [S-19011]), its switch among the parts' ([S-20116]).
- **[S-7512]** Its options are on the properties menu ([S-3719], user request 2026-10-19; the settings page is gone): **Accounts** (the block
  every account widget has, root [S-20030]), the Layout tab's lines ([S-19992]), then **Folder** (Inbox, Sent, Drafts, Deleted,
  Junk).

- **[S-22040]** **What a message says on its lines** (the scheme of 2026-12-23, root [S-21591]..[S-21607]; `MailSpec.Base`, `ItemLines`): who
  wrote, about what, how it begins, how long ago. The sender's initials lead as a person (32; none in Compact). Compact: the
  sender, the subject behind it (cut where it must), the age. Dense: the sender and the age, the subject and the first words
  behind it. Regular: the sender and the age, the subject, the first words. Unread is the sender strong and primary over a
  primary subject, read plain and secondary; the first words are secondary (unread, on a line of their own) or tertiary. No
  size, height, dot or accent tells it. Tests `EmailItemTests.S22040_`.
- **[S-22041]** **In a card of 760 and more** (root [S-21601]) the sender stands in a column of its own over its address, the subject beside
  it over the first words, the age right; a sender without a name is its address, said once. Where several accounts are read the account stands in the
  address's place, so a wider card never loses it. Tests `EmailItemTests.S22041_`.
- **[S-22042]** **A table's columns** (root [S-21606]; `MailSpec.Fields`), in the order the room is given out: From, Date, Subject, the first
  words, Account. The subject stands cut from 96, the first words from 160 (root [S-21614]); a sender longer than 60 is cut
  before the subject leaves, so at 300 wide who, what and when stand in every language and beside any name. Tests `EmailItemTests.S22042_`.
- **[S-22043]** **List and Table** (`EmailConfig.Kinds`): a cell of a Grid names the sender and not what the mail is about, so there is no
  Grid; a stored one draws the List in its item size and stays in the file until the user picks (root [S-21607]). Tests
  `EmailMenuTests.S22043_`.
- **[S-22044]** **The account's name** stands before the age ("Work · 4m", from where a name of 32 letters stands whole beside it; whole or not at all, root [S-21612]) where the widget reads several accounts, in a table in a column of
  its own; with one account it is never drawn ([S-12801]). Its box in Each item shows leaves it out. Tests `EmailItemTests.S22044_`.
- **[S-22045]** **The first words are shown on a new list**; their switch ([S-20116]) takes them away in every size. Tests
  `EmailItemTests.S22045_`.
- **[S-22046]** **A new card** is the item base's (`ItemLayout.Sizing`): the title bar and five messages in the item size it holds, 300 by 230 in Dense, 180 in Compact,
  330 in Regular. Tests `EmailItemTests.S22046_`.
- **[S-22047]** **The title bar's phrase** (root [S-21603]) is how many of the messages listed are unread, "3 unread", in every language and
  its plural forms; with none unread it says nothing. Tests `EmailItemTests.S22047_`.
- **[S-22048]** **In a card too small for the list** (root [S-22110], `MailSpec.Face`): how many are unread, then the list's first message
  (sender, subject, age), then who wrote the ones after it; "0 unread" with none, also in place of the sentence "No messages in Inbox"
  under 110 wide and under 200 by 54, where only the sentence's glyph would fit (`MailSpec.CountsNone`), and wherever else the sentence has no room (`MailSpec.EmptyShorter`, root [S-22523]). Tests `EmailItemTests.S22048_`.
- **[S-22050]** **A stored style that is no longer offered** draws the List: a kind of list Mail had is drawn as it, anything else is repaired on
  the load ([S-6004]). Test `EmailItemTests.S22050_`.

- **[S-2043]** **A click on the card opens nothing** (owner, 2026-12-18, WR-113: "the others should only open the webpage or app when you click the item itself like an email or meeting entry, not just anywhere." Root [S-2005]): the
  view is no `IWidgetOpens`. A message opens from its own click ([S-2004]); a click on the head or on the room under the
  last message does nothing. Before, such a click opened the account's mail on the web. Tests `EmailOpenTests.S2043_`.

Needs a live pass: a signed-in Microsoft, Google and IMAP account (the three styles, opening and
replying, the quick actions, Mark read and Delete landing on the server, Write email), and the
showcase views on the live desktop.
- View links: a row is its message, never its sender: the pointer on it lights that row alone and publishes the
  message, and the row that is the same message in another mail widget of the view takes the hover fill; another
  mail from the same sender stays as it is ([S-11942], [S-11965], [S-11966]).
- **[S-18840]** **The mail's head** (owner, 2026-12-17, WR-108: "implement the same for the email and task as well"): the head
  base on the card's top edge (root [S-18800], `HeadView`), the messages right under it, its band counted in the least,
  natural and most (`EmailModule.Sizing`, root [S-18801]). Its title is the list's own (`EmailConfig.Title`, renamed in place
  by a double-click on it or the card menu's Rename, root [S-18802]), else "Mail", the kind's word; the kit's status stands in
  it before the search icon. The icon turns it into the search (root [S-18803]): the messages filter as typed by their sender
  and subject (`KitBinding.Query`, root [S-18805]), Enter or Down puts the cursor on the first found, none found says
  "Nothing matches." in the state row. No other control joins it (compose and the folder stay on the card menu). Renders
  `--state search`, `searching`, `searchClosed`, `title`. Tests `EmailItemTests.S18840_`.
