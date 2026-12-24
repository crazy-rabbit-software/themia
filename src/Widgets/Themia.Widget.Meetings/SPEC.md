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
`Samples/`, `Preview/` (Debug renders: Meeting `--state sample|soon|running|far|tomorrow|later|long|untitled|overlap|none|nolink|bare|stale|loading|failed`, Meetings `--state
sample|search|searching|searchClosed|running|none`), `Localization/Locales/` (its own `MeetingsStr`; Next meeting's and After this's strings moved here).
Tests: `Tests/MeetingsTests.cs`, `MeetingCardTests.cs`, `MeetingWordsTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-16960]** **Meeting** (`meeting`): one meeting on a card of its own: the next one (`Pick` Next: the one
  that matters now, [S-4821]) or one the user picked (`Pick` Chosen, its fingerprint in `Chosen`; once it is over, the next
  one again). Its page: the calendar accounts and calendars without colours ([S-4826]), **Meeting shown** (the next one, or one of the
  meetings coming up the meeting widgets read last, `MeetingsSeen`; a picked one no longer read is offered as "A meeting that is
  over") and the **Details** card (Place, Organiser, [S-19012]); it has no style. A new one is 300 x 60. Tests `MeetingsTests.S16960_`.
- **[S-21900]** **What the card says, and where** (`MeetingCard.For`): how long until the meeting is the figure ("In 18m", a Title at most), then in one order in
  every form its time, its name, its place, Join, who with, what comes after it, the day's track and the meetings that follow. **A larger card says all a
  smaller one did**, by the texts as drawn; nothing but a name is ever cut, every part stands whole on whole DIPs, nothing is scaled, faded or scrolled. **What
  decides is the box and the widest a figure gets** (`Held`: "In 23h 59m"), never today's minutes, the length of the name (it has its room by the form
  and ends in an ellipsis) or, from 300 wide, a failed sync (its mark takes room of a narrower card's words, [S-21910]). One card says one thing once. Tests `MeetingCardTests.S21900_` walk 20 to 800 both ways in every state on both clocks.
- **[S-21901]** **The smallest**: under 100 wide how long until it in the middle, the longest way that fits ("in 18m", "18m", the timers' "18′", [S-21550]; a later
  day by its name or weekday, never a bare number), under way how long is left, in the accent wherever it stands alone; the meeting's glyph only where none fits; from 40 high its start over
  it. From 100 wide and under 36 high one line: the figure and its time, the name between them from the width where all three stand.
- **[S-21902]** **One column** (from 100 wide, 36 high): the figure (Body, from the height where every part up to Join stands under it a Title), the time behind it or
  under it, the name, from 180 wide on also the day's track.
- **[S-21903]** The name has one line, then two, as wide as the card leaves it; what follows it stands under its last. A narrow column says who with and what comes after in lines of their own.
- **[S-21904]** **The wide card** (from 260 wide, where the figure, the time and Join stand on one line; at 300 at the latest, there with a shorter figure where a
  language needs one) from 70 high: Join at the right in the middle of the first two lines; the place in a line, then as the first of the rows of facts (`FactRow`, 30 high: Where, With, After),
  then the day's track with its hours ([S-21866]).
- **[S-21905]** **The meetings after it** stand under the rest in rows of 60 (they say the same in every width), from the second part of their room under their heading ("Then", "3 more
  today"). The card splits into two halves only where the left one is still the wide card and the right one holds a row with all its parts, the place in a
  column of its own (`EventRowLayout.Arrivals`) and one DIP to spare for rounding to pixels: in English on the 12 hour clock from between 940 and 1000 wide.
- **[S-21906]** **The heights** (`MeetingCard.Needs`): each part has the height it comes at, counted with every part before it and two lines of name; a narrower form
  never has one, nor more meetings after it, before the wider one of its height does. So the card only gains with its size.
- **[S-21907]** **Two lines** (`MeetingCard.Card.Two`): a card as wide and under 70 high (under way 78), so the natural one, reads as a list's item: the name with
  how long until it at the line's end, under it the time and the place, which stands whole or not at all, and from 60 high Join at that line's end. The figure is
  the longest way whose widest leaves the name the event rows' held measure (26 letters). Test `MeetingCardTests.S21907_`.
- **[S-21910]** **Its words** (`MeetingWords.Of`): root [S-21864]'s one form; from the day after tomorrow on the time names its day. **Under way**: "Now", "25m left ·
  ends 11:45", a bar under the name (from 260 wide and 60 high) and Join in the accent, which it takes five minutes before the
  start ([S-21874]). Without a link there is no Join and the texts take its room; a place or an organiser the event does not
  hold, or the user left out, is not said and what is under it moves up. After a failed sync the caution glyph stands on the card's first line, as in
  every kind: 4 behind the name where that leads the line (the card of two lines), else 4 behind the line's last text (the time, or the figure alone), before
  Join by 4 at least, never over it or on a later line. **Every card from 60 x 20 up has it**, the words giving it their room (a shorter way to say how long,
  the end of the time, the name); a narrower one only where the shortest way stands whole beside it. The reasons are in the tooltip. Tests `MeetingWordsTests.S21910_`, `MeetingCardTests.S21910_`.
- **[S-21911]** **Then** (`MeetingWords.Then`): the meetings after the one shown ([S-2160]) as the calendar widgets' one event row ([S-21872]), a later day under its heading.
- **[S-21912]** Only rows that stand whole are drawn, and no day's heading over nothing.
- **[S-21913]** **Nothing coming** is the message base's quiet message, as every empty list's ([S-22520]): "Nothing coming up", shorter "Nothing"; so is an account to
  mend or a failed load with nothing held ([S-18673]). While the first answer is out the card says its word quietly in the middle, the meeting's glyph where that does not fit. Test `MeetingCardTests.S21913_`.
- **[S-21914]** **After**: free time of half an hour or more, then the next meeting of that day by its name, else its start ("45m free, then Lunch with
  Lena"); a meeting still running over the end takes the free time with it; none left today says so. Beside the meetings after it only the free time.
- **[S-21915]** **Today**: "done at 16:30", in the left of two halves; how many are left the other half's heading says.
- **[S-16961]** **Meetings** (`meetings`): the meetings of the chosen accounts and calendars as an item list on the kit
  ([S-16958]): the office feed's screens (no account, loading, a problem) and the stale rule are the kit's, the items the
  item base's in the config's arrangement, its layout every item list's ([S-20000]..[S-20002]); every meeting of its time is
  listed and the card decides how many are seen (root [S-19929], WR-124: the Rows setting is gone); a click opens a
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
- **[S-16963]** **A meeting as an item** (`MeetingItems.Item`, from its `EventRow`, root [S-21870]): a List draws that row (`Item.Event`, root [S-21616]); its title
  the subject ("No title"), its subtitle when ("11:00–11:45"; its day stands over it and in its tooltip), its end **Join** where it can be joined, else nothing, its note the
  place and the organiser as its details **Place** and **Organiser** show them (`MeetingDetail`, [S-19012]); the next one strong, one over
  quiet. Its parts: When, Meeting, Where, Join; it has no icon and no bar. Test `MeetingsTests.S16963_`.
- **[S-21922]** **The lines of a list** (`MeetingItems.Lines`): the meetings of [S-16962] under their days (root [S-21871]), latest first the days
  and the meetings of each; today has a heading only where the list is not simply what is coming up; no entries of whole days, no birthdays;
  one still under way since yesterday stands under today. A day's heading stands over the first of its meetings that a search leaves
  (root [S-21615]), without its count then. One column at every width. Test `MeetingsTests.S21922_`.
- **[S-21923]** **The title bar's phrase** (`MeetingItems.Phrase`): a List says what is left today, "4 left · 2h 45m"; a Table how long until
  today's next one, "next in 18m", or what is left of the one under way, "Now, 25m left"; nothing where today holds nothing more. A narrow title bar keeps a List's count, a Table's length ("18m"). Test
  `MeetingsTests.S21923_`.
- **[S-19012]** **Meetings:** `MeetingDetail` Place and Organizer (shown on a new card; Details card) on
  the Meeting (on no item base, so its parts, stored as `hiddenDetails` all the same) and the Meetings list alike. (SPEC PARTS, [S-19010], [S-19011].)
- **[S-16964]** **The old meeting widgets replaced in place** (owner: "Replace them"): a placed Next meeting becomes a Meeting
  showing the next meeting (`MergeFrom` `{ "pick": "Next" }`, its hidden details, accounts and calendars kept);
  a placed After this becomes a Meetings list coming up with the next one left out, a List in the Compact density (`{ "afterNext": true,
  "style": "list", "density": "Compact" }`, its accounts and calendars kept). The ready-made groups My day and Next meeting stand a
  Meeting over such a list. Tests `MeetingsTests.S16964_`.
- **[S-16965]** **A new one's size** (`MeetingItems.Sizing`): a List four meetings in its density (root [S-17470]), 300 x 270 in Regular, on a transparent
  card with the blocks between them (root [S-20059]); a Table 580 x 250; the title bar counted. Test `MeetingsTests.S16961_S16965_`.
- **[S-21921]** **The Table's columns** (`MeetingItems.Fields`; root [S-21606]), in the order they matter: Meeting, When, Join (its button says it, no title), Where,
  Length (at its right), With; each stands only where its longest value fits whole beside
  a name of 204 (`MeetingItems.NameLeast`), some thirty letters, so none of that length is whole in a narrow table and cut in a wider one. One that runs into another says "Overlaps" where its place
  stands. With leaves with Where, Length with When. Test `MeetingsTests.S21921_`.
- **[S-21924]** **Too small for a list** (`MeetingItems.Face`, `ListFaceView`; roots [S-21610], [S-22110]): how many are left today ("2 left", "0 left" too; a list of
  the past says none), the next one with its start, under it its day where that is not today, else how long until it, else where; then the ones after it.
  Before the calendars have answered it shows only the calendar's glyph. Test `MeetingsTests.S21924_`.
- **[S-20000]** **The kinds of list** (owner, 2026-12-22, WR-117, WR-122: "now go ahead and apply this to all the other list
  widgets as well."): `MeetingsConfig` is an `IItemListLayout` (root [S-19925]); **List type** (root [S-19926]) offers
  **List** (a new one) and **Table**. Tests `MeetingsTests.S20000_`.
- **[S-21920]** **No Grid**: a meeting is a time and a name, which no icon cell holds (it stood there without its time); a stored Grid
  draws as a List and stays stored (root [S-21607]), a Column list is repaired to one, loudly ([S-6004]). Test `MeetingsTests.S20000_S21920_`.
- **[S-20001]** **A List's density** (WR-114): Regular on a new list (60 a meeting), Dense 40, Compact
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

- **[S-20800]** *(Retired by [S-21924]: its small forms say the next meeting.)*

Needs a live pass: a signed-in Microsoft and Google account with a Teams, Zoom and Meet meeting (Join opening the app), a
declined invitation, past meetings, and the hover link with a calendar on the view.
