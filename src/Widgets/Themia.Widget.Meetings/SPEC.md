# Meeting and Meetings (MEETINGS)

The module family `meeting` and `meetings` ([S-6911], [S-6901]): the meetings of the synced calendars on the item base
(root SPEC ITEMS, [S-16940]), replacing Next meeting and After this (owner, 2026-11-23: "notifications and upcoming meetings
should get the same base widget as the bluetooth and drive devices ... the meetings should get a join button on the right
side for example instead of the percent thingy. there should also be a single meeting that you can place (you can choose
it to show your next meeting for example) or you can have a list of meetings that you can also filter by account, order,
have them show past meetings, have them show future meetings, etc. same component as the bluetooth one as well. also with
spacing capability."; on the old widgets: "Replace them"). Its tags are this file's alone; the root `SPEC.md` holds the
SDK's rules it is drawn by, with their root tags: which meeting is next ([S-4821], `NextMeetingRules.Pick`), the join link
([S-4822], `MeetingLinks`), when in words ([S-4823]) and the feed both read (`MeetingFeed`).

Owning files: everything in this folder: `MeetingsModule.cs` (the two descriptors, their menus, the meetings a Meeting's
page offers, the JSON context), `MeetingsConfig.cs` (`MeetingConfig`, `MeetingsConfig` over their shared
`MeetingsBaseConfig`, a `CalendarConfig`), `MeetingItems.cs` (pure: which meetings, which one, a meeting as an item),
`MeetingView.cs` (one meeting on `ItemFace`), `MeetingsView.cs` and `.Links.cs` (the list, a kit view on `ItemKit`),
`Samples/`, `Preview/` (Debug renders: Meeting `--state sample|running|none|nolink`, Meetings `--state
sample|search|searching|searchClosed|running|none`), `Localization/Locales/` (its own `MeetingsStr`; Next meeting's and After this's strings moved here).
Tests: `Tests/MeetingsTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-16960]** **Meeting** (`meeting`): one meeting on the item base's face ([S-16957]): the next one (`Pick` Next: the one
  that matters now, [S-4821]) or one the user picked (`Pick` Chosen, its fingerprint in `Chosen`; once it is over, the next
  one again). Its page: **Meeting shown** (the next one, or one of the meetings coming up the meeting widgets read last,
  `MeetingsSeen`; a picked one no longer read is offered as "A meeting that is over"), **Each item shows** (its parts in
  order with its place and organiser, [S-16950]), then the calendar accounts and calendars without colours ([S-4826]). Its
  card one item tall, 220..520 wide; a click on the meeting opens it in its calendar ([S-1268]), Join joins it, with no
  meeting a click on the card opens nothing ([S-2041]). The card lights as its meeting, also for the same meeting pointed at on
  the view ([S-4825]). No meeting keeps the face: "--" and why (nothing coming up, loading, a problem; WR-10). Tests
  `MeetingsTests.S16960_`.
- **[S-16961]** **Meetings** (`meetings`): the meetings of the chosen accounts and calendars as an item list on the kit
  ([S-16958]): the office feed's screens (no account, loading, a problem) and the stale rule are the kit's, the items the
  item base's in the config's arrangement, its layout every item list's ([S-20000]..[S-20002]); every meeting of its time is
  listed and the card decides how many are seen, a new one three (root [S-19929], WR-124: the Rows setting is gone); a click opens a
  meeting in its calendar, its menu Open and Join, Join on its end joins it. Nothing in its time says which: "Nothing coming
  up", "Nothing after this" with the next one left out, "No meetings in this time" for the past.
- **[S-20433]** **The Meetings' head** (owner, 2026-12-22, WR-149: "all the lists like bluetooth devices, device batteries, drives, etc.
  should get the header"; asked about the meetings too: "yes"; root [S-18800], [S-20290]): "Meetings" its title until the user
  renames it, and a search over the meetings' subjects. A new card is 30 taller with it, 90 at least; a stored one keeps its
  box and shows a part less. The Meeting is one meeting, no list, and has none. Tests `MeetingsTests.S16961_`.
- **[S-20434]** **Rolled up, the head says how many of its meetings are left today** (`MeetingItems.LeftToday`): those it lists that
  are not over, one under way too, and begin by the end of the viewer's day; the next one left out ([S-11408]) is not counted,
  and a list of the past says nothing. Followed every minute. Tests `MeetingsTests.S20434_`.
- **[S-16962]** **What the list shows** (`MeetingItems.Select`): the timed meetings not declined: **Coming up** (not over: one
  under way too) to the end of the last day of its reach, **Past** (over) back to the start of the first day of it, or
  **Both**; its reach **Time span** (Today, 2 days, 7 days, 14 days, a new one 14); **Order** soonest or latest first (a tie as
  `Pick` breaks it); **Leave out the next meeting** (After this's rule, [S-11408]: only those still to start after it). The
  feed asks for the days its reach covers (`MeetingFeed`'s window: from yesterday ahead, back as far for the past). Tests
  `MeetingsTests.S16962_`.
- **[S-20383]** **Time span** is an amount: the slider with the steps (root [S-20122]). Test `MeetingsTests.S20383_`. With no calendar
  account chosen none of the lines that pick meetings is there (root [S-20373]).
- **[S-16963]** **A meeting as an item** (`MeetingItems.Item`): its title the subject ("No title"), its lead the meeting's glyph
  (an online meeting's, else the calendar's; left out by default: "they dont neccesarily need to have an icon"), its
  subtitle when (the time range, "Tomorrow · 9:30 – 10:00" on another day, "in 18 min · 11:00 – 11:45" soon or under way,
  with a join link or without: WR-21, "An item's value stands at one place"), its end **Join** where it has a join link and
  is not over, else nothing (the start or how long until it stood at the end without a link until 2026-12-10, when the
  widget audit found "in 18 min." at two places under WR-21), its bar how far one under way has run (left out by default), its note the place and the organiser as its details **Place** and
  **Organiser** show them (`MeetingDetail`, the Details card under its looks, [S-19012]); one under way strong, one over secondary; its short word when it starts (its minutes within the hour, else its start), all a card too
  small for its subject draws (`Item.Brief`, [S-20607]). Its parts' words: Meeting, When, Join,
  Progress, Where. Tests `MeetingsTests.S16963_`.
- **[S-19012]** **Meetings:** `MeetingDetail` Place and Organizer (both in the note, shown on a new card; Details card) on
  the Meeting and the Meetings list alike. (SPEC PARTS, [S-19010], [S-19011].)
- **[S-16964]** **The old meeting widgets replaced in place** (owner: "Replace them"): a placed Next meeting becomes a Meeting
  showing the next meeting (`MergeFrom` `{ "pick": "Next" }`, its hidden details, accounts and calendars kept);
  a placed After this becomes a Meetings list coming up with the next one left out, a List in the Compact density (`{ "afterNext": true,
  "style": "list", "density": "Compact" }`, its accounts and calendars kept). The ready-made groups My day and Next meeting stand a
  Meeting over such a list. Tests `MeetingsTests.S16964_`.
- **[S-16965]** **The Table's least** (`MeetingItems.Sizing`, `TableLeast`; WR-14): the Meetings as a Table is never
  narrower than its row's insets and every column shown (in the user's order) as wide as its head, where the titles are on,
  and a sample cell ("Design review", "11:00 AM – 11:45 AM", "Room 4.12", Join's button), the lead's glyph and a bar's most
  where they are shown, with the gaps between (the shared 260 had read "M…", "W…" over one letter each). Its natural and
  most never under it; the List (in every density) and the Grid keep the item base's. Tests `MeetingsTests.S16965_`.
- **[S-20000]** **The kinds of list** (owner, 2026-12-22, WR-117, WR-122: "now go ahead and apply this to all the other list
  widgets as well."): `MeetingsConfig` is an `IItemListLayout` (root [S-19925]); **List type** (root [S-19926]) offers
  **List** (a new one), **Grid** ([S-20540]) and **Table**; the Horizontal list is not offered. The Column list is no kind
  any more, it is the List's Compact density; a stored one is repaired to List ([S-6004]). Tests `MeetingsTests.S20000_`.
- **[S-20540]** **A Grid's meetings stand in desktop icon cells** (WR-116: "the grid items should be redesigned, the should have
  the same size as the desktop icons (including the size selector that the ones on the desktop have as well)"; decided
  2026-12-23, until then they were the item base's 110 x 100 tiles): the shared cells (`ListLayouts.Cells`, root [S-19900])
  at the config's **Item size** (`IconSize`: Small, Medium, Large; a new one Medium) and **Item style** (`IconLayout`: name
  below, name beside, icon only; a new one below). The icon is the meeting's lead glyph ([S-16963]), drawn there also while
  Each item shows leaves the icon out of a List; the name is its subject, one under way strong, one over secondary. Its time
  is not in the cell: the shared value under a name is an item's end ([S-19941]), and a meeting's end is Join; the tooltip
  says the subject, when, the place and the organiser. A cell has no Join button: a click opens the meeting in its calendar
  and its menu holds Join. The card's sizes follow the cell (Medium, name below: 160 x 130 least, 240 x 130 natural). The
  Meeting is one item, no Grid, and keeps its looks. Renders `--style grid --config {"iconSize":"small"}`,
  `{"iconLayout":"beside"}`. Tests `MeetingsTests.S20540_`.
- **[S-20001]** **A List's density** (WR-114): Regular on a new list (60 a meeting, the rows it always drew), Dense 40, Compact
  30 on one line; an unknown one is repaired to Regular. Tests `MeetingsTests.S20001_`.
- **[S-20002]** **Its page**: the Layout tab holds, under List type, a List's **Density** and **Each item shows**, a Grid's
  **Item style** and **Item size** ([S-20540]), a Table's **Columns** and **Column titles** (`ListLayoutLines.Add`, root [S-19927]), then the
  **Details** card ([S-19012]); the other tab **Show**, **Order**, **Time span**, **Leave out the next meeting** (not for the
  past), the accounts and calendars ([S-4826]). Tests `MeetingsTests.S20002_`.

What Next meeting and After this said that still holds, and what went:

- **[S-4825]** On a view ([S-3300]), pointing at a meeting publishes `HoveredEvent`: the same event lights in the calendar
  widgets there; when another widget points at the Meeting's meeting its whole card takes the item layer's hover fill
  ([S-11903], [S-11962], [S-11963]), a list's item that meeting's item alone.
- **[S-4826]** First the calendar widgets' **Accounts** block, each account's **Calendars** under it (`OfficeMenuLines.CalendarAccounts`,
  [S-561], [S-20030]) without their colours (`colours: false`, [S-6070]); no birthdays line (never a meeting: `Repair` puts
  `showBirthdays` back to false).
- **[S-2041]** **A click on the card opens nothing** (owner, 2026-12-18, WR-113: "the others should only open the webpage or app when you click the item itself like an email or meeting entry, not just anywhere." Root [S-2005]):
  neither the Meeting nor the Meetings view is an `IWidgetOpens`. A meeting opens from its own click ([S-1268]) and Join
  joins it; a click on the Meeting's card with no meeting on it, or on the list's card beside its meetings, does nothing,
  and the Meeting's card lights under the pointer only while it shows a meeting (WR-92). Before, the Meeting's card with no
  meeting on it opened the account's calendar on the web. Tests `MeetingsOpenTests.S2041_`.
- **[S-11408]** After this's rule, kept as the list's **Leave out the next meeting** ([S-16962]): the meetings after the one a
  Meeting shows, those not under way that start after now and not before it (`NextMeetingRules.After`).
- **[S-14262]** No meeting keeps the face (WR-10): "--" and why under it, never a status line alone.
- **[S-4820]**, **[S-11407]**, **[S-2591]**, **[S-2592]**, **[S-14793]**, **[S-14792]**, **[S-5710]**, **[S-2160]**, **[S-2161]**:
  *(Retired by [S-16960]..[S-16964]: the meeting block, its lines giving way, its countdown over Join and its sizes are the
  item base's item now; Join stands at the item's end.)*

- **[S-20800]** **Its headline** (root [S-20793]) is the next meeting that is not over: its subject and when it starts, at the least the
  calendar's glyph.

Needs a live pass: a signed-in Microsoft and Google account with a Teams, Zoom and Meet meeting (Join opening the app), a
declined invitation, past meetings, and the hover link with a calendar on the view.
