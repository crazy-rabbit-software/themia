# Meeting and Meetings (MEETINGS)

The module family `meeting` and `meetings` ([S-6911], [S-6901]): the meetings of the synced calendars, one on a card of its own
(WR-170, WR-171) and a list of them (root SPEC ITEMS, [S-16940]), in the words every calendar widget uses (root SPEC SCHEDULE,
[S-21860]..[S-21874]), replacing Next meeting and After this (owner, 2026-11-23: "notifications and upcoming meetings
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
`MeetingCard.cs` and `MeetingWords.cs` (pure: the Meeting's arrangement in a box, and what it says), `MeetingFace.cs`,
`MeetingThenView.cs` and `MeetingView.cs` (their drawing), `MeetingsView.cs` and `.Links.cs` (the list, a kit view on `ItemKit`),
`Samples/`, `Preview/` (Debug renders: Meeting `--state sample|running|none|nolink`, Meetings `--state
sample|search|searching|searchClosed|running|none`), `Localization/Locales/` (its own `MeetingsStr`; Next meeting's and After this's strings moved here).
Tests: `Tests/MeetingsTests.cs`, `MeetingCardTests.cs`, `MeetingWordsTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-16960]** **Meeting** (`meeting`): one meeting on a card of its own: the next one (`Pick` Next: the one
  that matters now, [S-4821]) or one the user picked (`Pick` Chosen, its fingerprint in `Chosen`; once it is over, the next
  one again). Its page: the calendar accounts and calendars without colours ([S-4826]), **Meeting shown** (the next one, or one of the
  meetings coming up the meeting widgets read last, `MeetingsSeen`; a picked one no longer read is offered as "A meeting that is
  over") and the **Details** card (Place, Organiser, [S-19012]); it has no style. A new one is 300 x 60. Tests `MeetingsTests.S16960_`.
- **[S-21900]** **What the card says, and where** (`MeetingCard.For`): how long until the meeting is the figure ("In 18m", a Title at most),
  its name and time beside or under it; with the room its place, who with, what comes after it, the day's track and the meetings
  that follow. A larger card never says less nor smaller; every part stands whole on whole DIPs, nothing is scaled, faded or
  scrolled. Tests `MeetingCardTests.S21900_` walk 20 to 800 both ways.
- **[S-21901]** **The smallest**: under 100 wide one line in the middle, the longest way that fits ("in 18m", the timers' "18′", [S-21550]; a later day by its
  weekday, never a bare number), the meeting's glyph where none does (accent under way), from 40 high the start over it. From 100 wide and under 48 high one line: the figure, the
  name, at the end the time (with the place) where all stand whole. No Join.
- **[S-21902]** **A tile** (100 to 179 wide): the figure and the name; from 90 high the time between them and the name on up to three lines, from 128 Join
  under them, then the meetings after it.
- **[S-21903]** **A block** (180 to 259 wide): the figure with the time on its base line, the name, from 80 high the place under it beside Join (a long name on
  two lines from 100; what follows a name stands under its last line, bare room at the card's foot); tall enough (166) the time has its own line, Join stands under the name and the facts under that.
- **[S-21904]** **From 260 wide**: Join at the right in the middle of the first two lines; from 96 high the rows of facts (`FactRow`, 30 high: Where, With,
  After), then the day's track with its hours ([S-21866]). With one row the time still names the place and the row says who with.
  From 560 wide and 126 high two halves: this at the left (340 at most) with the days round it ([S-21915]), the meetings after it at the right.
- **[S-21905]** **The meetings after it** stand under the rest from 30 high, their heading ("Then", "3 more today") from 90; rows of 30, from a card 360 high 40.
- **[S-21910]** **Its words** (`MeetingWords.Of`): root [S-21864]'s one form; from the day after tomorrow on the time names its day. **Under way**: "Now", "25m left ·
  ends 11:45", a bar 4 high under the name (from 260 wide and 60 high) and Join in the accent, which it takes five minutes before the
  start ([S-21874]). Without a link there is no Join and the texts take its room; a place or an organiser the event does not
  hold, or the user left out, is not said and what is under it moves up. After a failed sync the caution glyph stands before the time, the reasons
  in the tooltip. Tests `MeetingWordsTests.S21910_`.
- **[S-21911]** **Then** (`MeetingWords.Then`): the meetings after the one shown ([S-2160]) as the calendar widgets' one event row ([S-21872]), a later day under its heading.
- **[S-21912]** Only rows that stand whole are drawn, and no day's heading over nothing.
- **[S-21913]** **Nothing coming**: "Nothing coming up" over "in the next 14 days", in the smallest cards "free", then "0"; while the first answer is out its word. An
  account to mend or a failed load with nothing held is the message base's ([S-18673]).
- **[S-21914]** **After**: free time of half an hour or more, then the next meeting of that day by its name, else its start ("45m free, then Lunch with
  Lena"); a meeting still running over the end takes the free time with it; none left today says so.
- **[S-21915]** **The days**: "Today: 3 more, done at 16:30", "Tomorrow: 3 events, from 09:00"; a day with none is not said.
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
- **[S-16963]** **A meeting as an item** (`MeetingItems.Item`): its title the subject ("No title"), its
  subtitle when (the time range, "Tomorrow · 9:30 – 10:00" on another day, "in 18m · 11:00 – 11:45" soon or under way,
  with a join link or without: WR-21, "An item's value stands at one place"), its end **Join** where it has a join link and
  is not over, else nothing, its note the place and the organiser as its details **Place** and
  **Organiser** show them (`MeetingDetail`, the Details card under its looks, [S-19012]); one under way strong, one over secondary; its short word when it starts (its minutes within the hour, else its start), all a card too
  small for its subject draws (`Item.Brief`, [S-20607]). Its parts: Meeting, When, Where, Join; it has no icon and no
  bar (a new list never showed them). Tests `MeetingsTests.S16963_`.
- **[S-19012]** **Meetings:** `MeetingDetail` Place and Organizer (shown on a new card; Details card) on
  the Meeting and the Meetings list alike. (SPEC PARTS, [S-19010], [S-19011].)
- **[S-16964]** **The old meeting widgets replaced in place** (owner: "Replace them"): a placed Next meeting becomes a Meeting
  showing the next meeting (`MergeFrom` `{ "pick": "Next" }`, its hidden details, accounts and calendars kept);
  a placed After this becomes a Meetings list coming up with the next one left out, a List in the Compact density (`{ "afterNext": true,
  "style": "list", "density": "Compact" }`, its accounts and calendars kept). The ready-made groups My day and Next meeting stand a
  Meeting over such a list. Tests `MeetingsTests.S16964_`.
- **[S-16965]** **The Table's least** (`MeetingItems.Sizing`, `TableLeast`; WR-14): the Meetings as a Table is never
  narrower than its row's insets and every column shown (in the user's order) as wide as its head, where the titles are on,
  and a sample cell ("Design review", "11:00 AM – 11:45 AM", "Room 4.12", Join's button), with the gaps between (the shared 260 had read "M…", "W…" over one letter each). Its natural and
  most never under it; the List (in every density) keeps the item base's. Tests `MeetingsTests.S16965_`.
- **[S-20000]** **The kinds of list** (owner, 2026-12-22, WR-117, WR-122: "now go ahead and apply this to all the other list
  widgets as well."): `MeetingsConfig` is an `IItemListLayout` (root [S-19925]); **List type** (root [S-19926]) offers
  **List** (a new one) and **Table**. Tests `MeetingsTests.S20000_`.
- **[S-21920]** **No Grid**: a meeting is a time and a name, which no icon cell holds (it stood there without its time); a stored Grid or Column
  list loads as a List, loudly, everything else of it kept ([S-6004]). Test `MeetingsTests.S20000_S21920_`.
- **[S-20001]** **A List's density** (WR-114): Regular on a new list (60 a meeting, the rows it always drew), Dense 40, Compact
  30 on one line; an unknown one is repaired to Regular. Tests `MeetingsTests.S20001_`.
- **[S-20002]** **Its page**: the Layout tab holds, under List type, a List's **Density** and **Each item shows**, a Table's **Columns** and **Column titles** (`ListLayoutLines.Add`, root [S-19927]), then the
  **Details** card ([S-19012]); the other tab **Show**, **Order**, **Time span**, **Leave out the next meeting** (not for the
  past), the accounts and calendars ([S-4826]). Tests `MeetingsTests.S20002_`.

What Next meeting and After this said that still holds, and what went:

- **[S-4825]** On a view ([S-3300]), pointing at a meeting publishes `HoveredEvent`: the same event lights in the calendar
  widgets there; when another widget points at a meeting, its parts on the Meeting's card, its row under Then or its item in the list take the
  item layer's hover fill, that meeting's alone ([S-11965]).
- **[S-4826]** First the calendar widgets' **Accounts** block, each account's **Calendars** under it (`OfficeMenuLines.CalendarAccounts`,
  [S-561], [S-20030]) without their colours (`colours: false`, [S-6070]); no birthdays line (never a meeting: `Repair` puts
  `showBirthdays` back to false).
- **[S-2041]** **A click on the card opens nothing** (owner, 2026-12-18, WR-113: "the others should only open the webpage or app when you click the item itself like an email or meeting entry, not just anywhere." Root [S-2005]):
  neither the Meeting nor the Meetings view is an `IWidgetOpens`. A meeting opens from its own click ([S-1268]) and Join
  joins it; a click on the Meeting's card with no meeting on it, or on the list's card beside its meetings, does nothing,
  and on the Meeting's card the part of it that is a meeting alone lights (WR-13, WR-92). Before, the Meeting's card with no
  meeting on it opened the account's calendar on the web. Tests `MeetingsOpenTests.S2041_`.
- **[S-11408]** After this's rule, kept as the list's **Leave out the next meeting** ([S-16962]): the meetings after the one a
  Meeting shows, those not under way that start after now and not before it (`NextMeetingRules.After`).
- **[S-14262]** *(Retired by [S-21913]: no meeting says so in words, no "--".)*
- **[S-4820]**, **[S-11407]**, **[S-2591]**, **[S-2592]**, **[S-14793]**, **[S-14792]**, **[S-5710]**, **[S-2160]**, **[S-2161]**:
  *(Retired by [S-16960]..[S-16964]: the meeting block, its lines giving way, its countdown over Join and its sizes went.)*

- **[S-20800]** **Its headline** (root [S-20793]) is the next meeting that is not over: its subject and when it starts, at the least the
  calendar's glyph.

Needs a live pass: a signed-in Microsoft and Google account with a Teams, Zoom and Meet meeting (Join opening the app), a
declined invitation, past meetings, and the hover link with a calendar on the view.
