# Next event (MEETING)

The module `meeting` ([S-6911]), **Next event** to the user (owner, 2026-12-25: "next meeting should be called next event"; the id, the folder and the types keep
their name, so a placed one is untouched): one event of the synced calendars on a card of its own (WR-170, WR-171), in the words every calendar widget uses
(root SPEC SCHEDULE, [S-21860]..[S-21874]). Its tags are this file's alone; the root `SPEC.md` holds the
SDK's rules it is drawn by, with their root tags: which meeting is next ([S-4821], `NextMeetingRules.Pick`), the join link
([S-4822], `MeetingLinks`), when in words ([S-4823]) and the feed it reads (`MeetingFeed`).

Owning files: everything in this folder: `MeetingModule.cs` (the descriptor, its menu, the meetings its
page offers, the JSON context), `MeetingConfig.cs`, `MeetingItems.cs` (pure: which meeting), `MeetingWords.cs` and `MeetingLayout.cs` (pure: what it says and
where that stands), `MeetingView.cs` (its drawing), `Samples/`, `Preview/` (Debug renders:
`--state sample|soon|running|far|tomorrow|later|long|untitled|overlap|none|nolink|nonotes|noplace|allday|longnotes|bare|stale|loading|failed`), `Localization/Locales/` (its own `MeetingStr`).
Tests: `Tests/MeetingTests.cs`, `MeetingWordsTests.cs`, `MeetingLayoutTests.cs`, `MeetingOpenTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-16960]** **Meeting** (`meeting`): one meeting: the next one (`Pick` Next: the one
  that matters now, [S-4821]) or one the user picked (`Pick` Chosen, its fingerprint in `Chosen`; once it is over, the next
  one again). Its page: the calendar accounts and calendars without colours ([S-4826]), **Event shown** (the next one, or one of the
  events coming up it read last, `MeetingsSeen`; a picked one no longer read is offered as "An event that is
  over") and the **Details** card (Place, Organizer, Notes, [S-19012]); it has no style. With no calendar account the line that picks among meetings is not there (root [S-20373]). Tests `MeetingTests.S16960_`.
- **[S-22940]** **What it says** (`MeetingWords.Of`): its name; when it is ("11:00–11:45 AM", from the day after tomorrow on with the day); how long until it ("in 18m"), how long is
  left of a running one ("25m left"), a later day by its name; where; who organised it; its notes; Join. What the event does not hold, or the user left out, is not said, and a place
  does not name the service beside a Join that opens it.
  How long is held at the widest it gets, the last hour apart, so nothing moves with the minutes. Join takes the accent from five minutes before the
  start until the end ([S-21874]). Tests `MeetingWordsTests.S22940_`.
- **[S-23351]** **The title bar** (owner, 2026-12-25: "the time should be moved to the header") says "Next event" and at its end when it is and how long until then, "11:00–11:45 AM · in 18m",
  narrower "11:00 AM · in 18m", then "in 18m", then "18m"; of a later day "Tomorrow, 9:15–9:30 AM"; of one the user picked "Event". Tests `MeetingWordsTests.S23351_`.
- **[S-23352]** **An event of whole days** is next where no event with a time comes before its first day is over; one that has begun only where nothing else is coming. It says its day or its days,
  "Tomorrow, all day", "Tomorrow · Dec 26 – Dec 27", and never a time. Tests `MeetingTests.S23352_`, `MeetingWordsTests.S23352_`.
- **[S-23353]** **The body** (owner: "its layout should be improved to show notes and stuff in the body as well and not just the time"; `MeetingLayout.Fit`): from the top the name (a second line
  for a long one), under it where it is and who organised it (one line, or a line each where that does not hold both whole), Join at their right, on a narrow card under them; then
  the notes, as many lines as the card holds, cut by an ellipsis. A larger card has more of the notes at the same text sizes, and nothing else. An event without notes, place or organiser
  leaves no hole. Tests `MeetingLayoutTests.S23353_`.
- **[S-22941]** **Smaller cards** (300 by 150 new). Without a title bar (hidden, or under 100 by 80) the name and how long until it are the body's first line and when it is the second; under
  about 65 high the name stands over its start and place, how long until it and Join at the right; under 120 wide, or under 80 and tall, it says how long until it over the
  name (a tall one on as many lines as it takes), or that alone, at 20 by 20 "18′", never cut. **No progress bar** (owner, 2026-12-25: "next meeting should not show the thick
  progress bar on the bottom"). After a failed sync the caution glyph stands in the title bar, else in the card's corner with the texts beside it; a card under 56 wide has none. Tests `MeetingLayoutTests.S22941_`.
- **[S-21913]** **Nothing coming** is the message base's quiet message, as every empty list's ([S-22520]): "Nothing coming up", shorter "Nothing"; so is an account to
  mend or a failed load with nothing held ([S-18673]). While the first answer is out the card says its word quietly in the middle.
- **[S-16963]** It has **Join** while it has a link and is not over. Test `MeetingWordsTests.S22940_join_`.
- **[S-19012]** `MeetingDetail` Place, Organizer and Notes (shown on a new card; Details card), stored as `hiddenDetails`. (SPEC PARTS, [S-19010], [S-19011].)
- **[S-16964]** **Next meeting replaced in place** (owner: "Replace them"): a placed Next meeting becomes a Meeting
  showing the next meeting (`MergeFrom` `{ "pick": "Next" }`, its hidden details, accounts and calendars kept). Test `MeetingTests.S16964_`.
- **[S-4825]** Pointing at the card publishes its event, with its day and its organiser ([S-24530]): the calendars keep it and dim the rest. The card is
  marked while its event, its day or its organiser is pointed at in another widget ([S-24533]); a list of several keeps its row.
- **[S-4826]** First the calendar widgets' **Accounts** block, each account's **Calendars** under it (`OfficeMenuLines.CalendarAccounts`,
  [S-561], [S-20030]) without their colours (`colours: false`, [S-6070]); no birthdays line (never the event shown: `Repair` puts
  `showBirthdays` back to false).
- **[S-2041]** **A click on the card opens nothing** (owner, 2026-12-18, WR-113: "the others should only open the webpage or app when you click the item itself like an email or meeting entry, not just anywhere." Root [S-2005]):
  the view is no `IWidgetOpens`. The meeting opens from its own click ([S-1268]) and Join
  joins it; with no meeting a click does nothing. Tests `MeetingOpenTests.S2041_`.

**The list of meetings (`meetings`) is gone** (owner, 2026-12-25: "meeting should be removed completely and its functionality should be put into the normal day
widget"): its job is the Day's Timeline (the Calendar's SPEC, [S-22915]).

- **[S-16961]**, **[S-16962]**, **[S-16965]**, **[S-20000]**, **[S-20001]**, **[S-20002]**, **[S-20383]**, **[S-20433]**, **[S-20434]**, **[S-21920]**..**[S-21924]**, **[S-11408]**:
  *(Retired 2026-12-25 with the list, [S-22915] in the Calendar's SPEC.)*
- **[S-21900]**..**[S-21907]**, **[S-21910]**..**[S-21912]**, **[S-21914]**, **[S-21915]**: *(Retired 2026-12-25 by [S-22940], [S-22941]: one meeting, no figure of its own, no meetings after it, no
  track, no progress bar.)*
- **[S-14262]**, **[S-4820]**, **[S-11407]**, **[S-2591]**, **[S-2592]**, **[S-14793]**, **[S-14792]**, **[S-5710]**, **[S-2160]**, **[S-2161]**, **[S-20800]**: *(Retired earlier with the
  meeting block and the first cards.)*

Needs a live pass: a signed-in Microsoft and Google account with a Teams, Zoom and Meet meeting (Join opening the app), a
declined invitation, the notes of real invitations, and the hover link with a calendar on the view.
