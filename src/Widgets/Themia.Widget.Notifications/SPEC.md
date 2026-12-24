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
  an item (`NotificationsSpec.Item`): its sender's icon the lead ([S-2271]), its title (else its app's name), its body
  (its own breaks read as spaces), its app's name and when it came, on the lines [S-22060] says; the kinds of list [S-22063] names. Every notification is
  listed and the card decides how many are seen, a new one five (the dense lists' one natural, WR-19; root [S-19929], WR-124:
  the Rows setting is gone). Newest first, or **Grouped by app** ([S-4402]). Its page: Grouped by app;
  the Layout tab ([S-19997]). It takes part in no view link ([S-11930]). Tests
  `NotificationsTests`.
- **[S-20436]** **The head** (owner, 2026-12-22, WR-149: "all the lists like bluetooth devices, device batteries, drives, etc. should
  get the header"; asked about the notifications too: "yes"; root [S-18800], [S-20290]): "Notifications" its title until the
  user renames it, its search, and rolled up how many notifications there are (nothing with none, nor while Windows does not
  let them be read), whatever a search finds. A new card is 30 taller with it; a stored one keeps its box and
  shows a part less.
- **[S-20437]** **Its search** finds a notification whose title, app or text holds every word typed, the whole text
  however much of it is drawn (`KitItem.Search`, root [S-20452]), whether the app's name is shown or not. Tests `NotificationsTests.S20437_`.
- **[S-19995]** *(Retired by [S-22063]: List and Table.)*
- **[S-19996]** **A List's density** (WR-114): `NotificationsConfig.Density`, Dense on a new list (40 tall, the app's icon 16),
  Regular 60, Compact 30 on one line; a value that is no density is repaired to Dense, a config stored before it gets
  Dense. Tests `NotificationsTests.S16970_`, `S22063_S19996_`.
- **[S-19997]** **The Layout tab** (every list's lines, `ListLayoutLines.Add`, root [S-19927]): under List type a List's
  **Density** and **Each item shows**, a Table's **Columns** and **Column titles**. Tests
  `NotificationsTests.S16970_S19997_`.
- **[S-20545]** *(Retired by [S-22063]: no Grid.)*
- **[S-20546]** *(Retired by [S-22063]: no cell, so no tooltip of its own.)*
- **[S-11404]** *(Retired by [S-16970]: rows of one or two lines and the app headings with their "See more" folds are the
  item base's arrangements and the Grouped by app order now; a stored `lines` or `appHeadings` is dropped at load.)*
- **[S-4404]** *(Retired by [S-11404].)*
- **[S-2271]** An item leads with its sender's own icon (`AppIconSource`), at the lead's size in each arrangement; the
  widget's bell stands in only while an icon loads and for a sender Windows gives none. A render reads no notification
  list and so no sender's icon: a glyph for each of the sample's apps stands in ([S-22062]).
- **[S-4409]** Keys while the widget holds the lease, the item base's ([S-16955]): the arrows, Page Up/Down and Home/End
  walk the items, Enter opens the app, Delete dismisses, the Menu key opens the item's menu (Open, Clear all from the app,
  Dismiss), Escape lets go. In edit mode nothing is opened or cleared. Access Windows has not given (Denied:
  Open settings; Unspecified: Allow; [S-22068]) and an unsupported Windows are the kit's state inside the list's first item ([S-7076], root
  [S-16959]: Open settings or Allow at its end); before Windows answers, its loading state there.
- **[S-22060]** **What a notification says on its lines** (the scheme of 2026-12-23, root [S-21591]..[S-21607]; `NotificationsSpec.Item`,
  `ItemLines`). Compact: its title, its message behind it (cut where it must), its age, its app before the age as in Dense. Dense: the title with "Contoso
  Chat · 3m" at the end (the app from where a title of 32 letters stands whole beside it, whole or not at all, root [S-21612]), the message under it. Regular: the same, the message on up to two lines. The app is named once: not beside a
  title that is its name; its box in Each item shows leaves it out (shown on a new list). A table has a column for each. Tests
  `NotificationsTests.S22060_`.
- **[S-22061]** **In a card of 760 and more** (root [S-21601]) the title stands in a column of its own over its app, the message beside it, the age
  right. Tests `NotificationsTests.S22061_`.
- **[S-22062]** **The app's icon leads, or nothing does** (root [S-21591]): an app Windows has no icon for gives no picture, and a list
  of such apps alone has no column of bells. It stays, 16 wide, down to a card of 160, where no app is named beside the age, so a mail and a chat are told
  apart; not under an app's heading, which names it. In the sample a glyph for each app stands in for the icon no preview reads. Tests
  `NotificationsTests.S22062_`.
- **[S-22063]** **List and Table** (`NotificationsConfig.Kinds`): a cell of a Grid says who it is from and not what it says, so there is no
  Grid; a stored one draws the List in its item size and stays in the file until the user picks (root [S-21607]). In a table a title longer than 60 is cut before the message leaves (it stands from 96), so at 300 wide title, message and time stand beside any title. Tests
  `NotificationsTests.S22063_`.
- **[S-22064]** **A new card** is the item base's (`ItemLayout.Sizing`): the title bar and five notifications in the item size it holds, 300 by 230 in Dense,
  180 in Compact, 330 in Regular. Tests `NotificationsTests.S22064_`.
- **[S-22065]** **The title bar's phrase** (root [S-21603]) is how many there are, "10 new" in every language, whatever a search finds; with none, or while
  Windows does not let them be read, it says nothing. Tests `NotificationsTests.S22065_`.
- **[S-22066]** **In a card too small for the list** (root [S-22110], `NotificationsSpec.Face`): how many are new, then the list's first
  notification (title, message, age), then the titles after it; "0 new" with none, also in place of the sentence
  "No new notifications" under 110 wide and under 200 by 54 (`NotificationsSpec.CountsNone`), and wherever else the sentence has no room
  (`NotificationsSpec.EmptyShorter`, root [S-22523]). Tests `NotificationsTests.S22066_`.
- **[S-22067]** **An app's heading** (`NotificationsSpec.Sections`, for Grouped by app): its name with how many it has, its newest three, then
  a control row "1 more" (30 high, root [S-21619]), which opens the rest in place (a click, Enter; open until the widget is loaded again). In a List lower than 70 an app
  (the foot may cut 20 of the last) each app is one item, its icon, its name, how many and its newest's title and message, and opens the same way. A search folds nothing and its headings count what it found. Under
  a heading no notification names its app (`NotificationsSpec.Rows`). Tests `NotificationsTests.S22067_`.
- **[S-22068]** **Where Windows does not let the list be read** the card says what is missing at every size, never "Nothing" (which reads as no
  notifications) nor "Failed" (`NotificationsSpec.Stated`, root [S-22523]): access off "No access", "Denied", "Off"; not asked yet "No access",
  "Allow"; a Windows without the list "Not supported". Access off or not asked yet is set up, not a failure: the quiet set-up message with its button
  (Open settings, Allow) the main one; an unsupported Windows has nothing to press. Tests `NotificationsTests.S22068_`.

Needs a manual pass: the widget on a live desktop ([S-4409]: real toasts arriving, a sender opened, one,
an app's and all dismissed, access asked for and denied, the keys through the lease) and in the packaged
build (the `userNotificationListener` capability), never in a render or a test, which read no list.
