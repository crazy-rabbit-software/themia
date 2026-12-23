# Notifications

The module `notifications` ([S-6911]): Windows' notification list. Its tags are this file's alone; the
root `SPEC.md` holds the host's sections and what the list shares, with their root tags: the listener
and the words a toast carries ([S-4401]), grouping and Clear all ([S-4402]), access ([S-4403]), the
sender's name ([S-4405]), opening a sender ([S-4406]), dismissals ([S-4407]) and the one feed
([S-4408], the host's `NotificationFeed` behind `IWidgetHost.Notifications`); the rules are the SDK's
`NotificationRules`.

Owning files: everything in this folder: `NotificationsModule.cs` (descriptor, glyph, view factory, its page, JSON
context), `NotificationsConfig.cs` (its order and every item list's layout), `NotificationsSpec.cs`
(its kit spec, a notification as the item base's item, its order, its actions), `NotificationsView.cs` (a kit view on the
item base, `ItemKit`, [S-16958]: the binding over its host's feed, the senders' icons through the installed `AppIconSource`
as the items' leads), `Preview/` (Debug renders: `--state sample|search|searching|searchClosed|many|empty|denied|unspecified|unsupported`),
`Localization/Locales/` (its own `NotificationsStr`, 30 languages). Tests: `Tests/NotificationsTests.cs` (run by
`tests/Themia.Modules.Tests`); that it asks no setting up is the module host's `WindowsPanelsHostTests`.

- **[S-4400]** Kind `Notifications` (121), add menu Calendar & mail ([S-3511]), glyph the bell; never needs setting up.
- **[S-16970]** **On the item base** (owner, 2026-11-23: "notifications and upcoming meetings should get the same base widget
  as the bluetooth and drive devices"; the brief: "lead = app icon, title, body as subtitle, end = time"): a notification is
  an item (`NotificationsSpec.Item`): its sender's icon the lead ([S-2271]), its title (else its app's name), its body on one
  line under it (its own breaks read as spaces), when it came at its end (the kit's compact age), its app's name the note
  (left out by default); the kinds of list [S-19995] names, its parts in order. Every notification is
  listed and the card decides how many are seen, a new one five (the dense lists' one natural, WR-19; root [S-19929], WR-124:
  the Rows setting is gone). Newest first, or **Grouped by app** ([S-4402]). Its page: Grouped by app;
  the Layout tab ([S-19997]). It takes part in no view link (no app headings any more; [S-11930]). Tests
  `NotificationsTests`.
- **[S-20436]** **The head** (owner, 2026-12-22, WR-149: "all the lists like bluetooth devices, device batteries, drives, etc. should
  get the header"; asked about the notifications too: "yes"; root [S-18800], [S-20290]): "Notifications" its title until the
  user renames it, its search, and rolled up how many notifications there are (nothing with none, nor while Windows does not
  let them be read), whatever a search finds. A new card is 30 taller with it; a stored one keeps its box and
  shows a part less.
- **[S-20437]** **Its search** finds a notification whose title, app or text holds every word typed, the whole text
  however much of it is drawn (`KitItem.Search`, root [S-20452]), whether the app's name is shown or not. Tests `NotificationsTests.S20437_`.
- **[S-19995]** **The kind of list first** (WR-117, WR-122: "now go ahead and apply this to all the other list widgets as
  well."): **List type** (root [S-19926]) offers **List** (a new one), **Grid** and **Table** (`NotificationsConfig` is an
  `IItemListLayout`, root [S-19925]); the Horizontal list is not offered. A Grid stands icon cells ([S-20545]). Dense list and
  Compact list are no styles any more: a stored one is repaired to List ([S-6004]). Tests `NotificationsTests.S19995_`.
- **[S-19996]** **A List's density** (WR-114): `NotificationsConfig.Density`, Dense on a new list (40 tall, the app's icon 24),
  Regular 60, Compact 30 on one line; a value that is no density is repaired to Dense, a config stored before it gets
  Dense. Tests `NotificationsTests.S16970_`, `S19995_S19996_`.
- **[S-19997]** **The Layout tab** (every list's lines, `ListLayoutLines.Add`, root [S-19927]): under List type a List's
  **Density** and **Each item shows**, a Grid's **Item style** and **Item size**, a Table's **Columns** and **Column titles**. Tests
  `NotificationsTests.S16970_S19997_`.
- **[S-20545]** **A Grid of desktop icon cells** (WR-116: "the grid items should be redesigned, the should have the same size
  as the desktop icons (including the size selector that the ones on the desktop have as well)"): a notification stands in
  the desktop's icon cell (`ListLayouts.Cells`, root [S-19900]) at the widget's own **Item style**
  (`NotificationsConfig.IconLayout`: the name below the icon, a new grid's; beside it; the icon alone) and **Item size**
  (`IconSize`: Small 32, Medium 48, a new grid's, Large 96). The icon is its app's ([S-2271]), asked for in the pixels it is
  drawn at or more, the bell that stands in at the cell's glyph size (48 at most); the name is its title as the List shows
  it. The body, the app's name and the time are not drawn there. Grouped by app orders a Grid as it orders a List, cell after
  cell along the lines: no heading and no gap between two apps. Renders `--style grid --config {"iconSize":"large"}`,
  `{"iconLayout":"beside"}`. Tests `NotificationsTests.S20545_`.
- **[S-20546]** **A cell's tooltip** says everything the notification says, a line each: its title, its body, its app and
  when it came (the cell draws the title at most, icon only no word). A List's and a Table's stays "Open" with the app's
  name. Tests `NotificationsTests.S20546_`.
- **[S-11404]** *(Retired by [S-16970]: rows of one or two lines and the app headings with their "See more" folds are the
  item base's arrangements and the Grouped by app order now; a stored `lines` or `appHeadings` is dropped at load.)*
- **[S-4404]** *(Retired by [S-11404].)*
- **[S-2271]** An item leads with its sender's own icon (`AppIconSource`), at the lead's size in each arrangement; the
  widget's bell stands in only while an icon loads and for a sender Windows gives none. A render reads no notification
  list and so no sender's icon: every preview item shows that fallback, the bell.
- **[S-4409]** Keys while the widget holds the lease, the item base's ([S-16955]): the arrows, Page Up/Down and Home/End
  walk the items, Enter opens the app, Delete dismisses, the Menu key opens the item's menu (Open, Clear all from the app,
  Dismiss), Escape lets go. In edit mode nothing is opened or cleared. Access Windows has not given (Denied: a problem with
  Open settings; Unspecified: Allow) and an unsupported Windows are the kit's state inside the list's first item ([S-7076], root
  [S-16959]: Open settings or Allow at its end); before Windows answers, its loading state there.

Needs a manual pass: the widget on a live desktop ([S-4409]: real toasts arriving, a sender opened, one,
an app's and all dismissed, access asked for and denied, the keys through the lease) and in the packaged
build (the `userNotificationListener` capability), never in a render or a test, which read no list.
