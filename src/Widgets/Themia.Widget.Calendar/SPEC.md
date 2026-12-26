# Calendar

The module `calendar` ([S-6911]), a family of six kinds over the synced calendars ([S-17683]): the Month
(`calendar`), the Week (`calendarWeek`), the Week strip (`calendarStrip`, [S-19200]), the Day (`calendarDay`), the Year (`calendarYear`) and the Agenda
(`calendarAgenda`); where this file says a style of the calendar, read the kind that draws that span. Its tags are this file's alone; the root `SPEC.md` holds what it shares with the host
and the other calendar widgets, with their root tags: where events come from ([S-560]), the shared
source and seam ([S-588], [S-2701], [S-3602]), the shared menu lines ([S-3601], the SDK's
`OfficeMenuLines`), and every rule it is drawn by (`CalendarRules`, `CalendarFit`, `AgendaRules`,
`CalendarText`, `CalendarLinks`, `CalendarShare`, in the SDK, with their tests in Core).

Owning files: everything in this folder: `CalendarModule.cs` (descriptor, view factory, JSON
context, the six modules), `CalendarWidgetConfig.cs` (the six kinds' configs, their styles and own settings),
`CalendarView*.cs` (one partial per style, the links, over `IWidgetHost.Office`), `AgendaSpec.cs`
(the agenda on the kit's list), `CalendarSizing.cs` (each style's sizes and what it draws, from the
config), `DayTimeline.cs` (the day's items, pure), `Boards/` (the week, the week strip and the small cards of the agenda and the day as data, pure), `MonthCard.cs` over `CardDraft.cs` and `YearCard.cs` (where each part of the month and the year
  stands in any box, pure), `MonthLines.cs`, `BookedMark.cs`, `DaySquare.cs`, `ComingRules.cs` (what they say and mark, pure), `MonthPlan.cs` (a month's weeks),
`CalendarFind.cs` (what the head's search finds, pure),
`CalendarMenu.cs` (its properties-menu lines: the SDK's calendar lines and the style's own), `Preview/` (Debug renders:
`--state sample|selected|linked|days|stale|empty|titles|search|searching|searchClosed|noAccount`), `Localization/Locales/` (its own `CalendarStr`, 30
languages). Tests: the rules' are Core's; the config's are the module host's (`CalendarHostTests`,
`OfficeConfigTests`); the agenda's items (and the narrow week's rows) are `Tests/AgendaSpecTests.cs`; the week's fit is Core's `CalendarFitTests`; the menu's `Tests/CalendarMenuTests.cs`; the sizes'
`Tests/CalendarSizingTests.cs`; the month's weeks `Tests/MonthPlanTests.cs`; the two cards'
`Tests/CalendarCardsTests.cs`, the boards' `Tests/BoardTests.cs`, what comes `Tests/ComingRulesTests.cs`; the search `Tests/CalendarFindTests.cs`; the kinds' spans `Tests/CalendarKindsTests.cs`; what a
card shows at its size (`CalendarForms.cs`) `Tests/CalendarFormsTests.cs`.

**Sizes** (owner decision 2026-11-12, [S-2438]; *what a small card shows is [S-20820]'s since 2026-12-23*): each style's size follows its own settings and never
the box; no `Disclosure`, no tier, no width decides what a style shows (the weekday names and a
chip's times still shorten with the column, as text does). How many of the same item a style shows (a day's or a
week's hours, a week's days, the events a month day lists) is the card's (owner, 2026-11-20: "Anything that's just
'how many of the same item' (days, hours, weeks, processes) follows the card's size", [S-14410]): the card shows as
many as it holds at their optimal, stretched to fill it, every axis taking every grid cell ([S-14500]); no menu line
sets the count and a resize stores none ([S-14502]); a list's rows are its card's too ([S-20045]).

- **[S-20045]** **No calendar sets how many rows its list shows** (owner, 2026-12-22, WR-124: "the amount visible is always just
  dictated by the size of the container/widget."): the agenda's Rows, the day list's Rows and the week strip's Rows are gone;
  its size decides how many are seen (the agenda an `IKitRows`, root [S-19929]).
  A stored `rows` or `weekRows` is an unknown key, dropped on load; the card keeps its size. Tests `CalendarMenuTests.S19200_S20045_`,
  `CalendarHostTests.S14502_`.
- **[S-11540]** *(Retired 2026-12-24: no Lines setting; an event is one height, [S-22900].)*
- **[S-11542]** **Year**: a year of small months, each at its one size ([S-21835]): a square a day (a new one's), or with **Day numbers** on (its
  part `dayNumbers`, hidden on a new card, in the Details card, [S-19003]) the day numbers under the weekday letters. 330 × 330 new, 550 × 510 with
  numbers: all twelve, four a line. What else its card says is [S-22931]'s. Tests `CalendarSizingTests.S21820_`.
- **[S-15780]** *(Retired 2026-12-23 by [S-21835] and [S-21836]: the months still keep one size, in blocks of the design's; the strip's days are columns of booked time.)*
- **[S-11543]** *(Retired for the day: its field, [S-21886].)* **Day**: its **hours** (4..24, a new one 8; the card's height, no line, none stored: as many as the
  card reaches at an hour's optimal, `CalendarSizing.HoursIn`, [S-14502]), an hour a 28 row at its optimal, under one
  band line for the all-day items (its item's bar, or chips shared among several, "+N"; a day without
  gives that line to its hours): the band's row (12 + its line and 4) + the hours, 240..480 wide (a new one
  300). The hours are the wanted day (07-22 widened to its
  events) where it is no longer, else that many from just before the next event or now.
- **[S-15671]** *(Retired: the day's field, [S-21886].)* *(The last hour is no longer cut by the foot: [S-20822].)* **The day's hours are its items** (docs/WIDGET-RULES.md WR-3..WR-6; owner, 2026-11-20: "they should just
  keep their size and the last item will be cutoff to some extent then"): from the card's top edge (under a state's row,
  right under it) the band's row when the day has all-day items (`CalendarSizing.DayBandRow`: the inset, its line and 4,
  from edge to edge, the line in the inset and the gutter as its padding), then the hours, each a row of the hour's one
  fixed size from the card's left edge to its right (`CalendarSizing.DayHours`), its label centred in it in the gutter
  and a hairline at its top across the timeline (none on the card's top edge), touching, every hour the card reaches,
  the last cut by its foot; a card taller than a day's 24 leaves the room under the last empty. The events stand over
  the rows on the timeline at their times. Tests `CalendarSizingTests.S15671_`.
- **[S-11544]** **Month**: the weeks it has a day in, four to six (`MonthPlan.Shown`), in a room that is the same whatever month is on view ([S-21822]);
  300 × 230 new. The neighbours' days in its first and last week stand quiet. The events of all six weeks from the first are loaded ([S-568]).
- **[S-11547]** **A month that names its events** (owner request 2026-11-15: "a size where he actually shows the events"): the **Events** style; what a cell
  holds is [S-21825]'s. A span is one bar over its days. The week's band draws its bars with the same chip (`MonthPlan.Look`). Tests `MonthPlanTests`.
- **[S-14101]** *(Retired 2026-12-23 by [S-21822]: the month grows with its card up to its largest numbers, the rest is the events'.)*
- **[S-15782]** *(Retired 2026-12-23 by [S-21822]: the numbers grow on three steps.)*
- **[S-15789]** **The day's band is an hour's size; a list's least is one item** (WR-6, WR-14): the day's all-day band row is
  an hour row's one size (30 on the default grid, its line centred in it, `DayBandRow`), so the hours under it stand on
  the grid (before: 44, every hour at 44 + 30k); the day's least is its band and one hour (the hours every one the card
  reaches, at least one).
- **[S-15791]** **The event pointed at elsewhere is the one lit** (WR-13): every part of the calendar dims while an event it
  draws is pointed at in another widget, the parts drawn before that event's too (they had been drawn whole while it was
  not yet drawn: the 22nd's Standup, days 1..21), a birthday's chip with them (`LinkOther`); a day of
  the month that an event lasts whole has that event's line (`LinkEvent`); a mark of booked time is no one event's and dims.
- **[S-15792]** *(Retired by [S-17681]: a dots month never turns to chips.)* **Chips only where they clearly read** (WR-9: "A day cell keeps its small marks until it clearly holds a
  readable chip line"; replaces [S-15782]'s 56, which a second audit read as too early, titles of three to six
  letters): a dots month shows chips from two chip lines in a column of 100 (a chip's start
  and a title of words), a month with titles from one line in that column; narrower, both keep their dots. Tests
  `MonthLayoutTests.S14101_S15792_`.
- **[S-15794]** *(Retired 2026-12-23 by [S-21822], which holds the same of its steps.)*
- **[S-15795]** **Edges in the week and the day** (WR-1, WR-3): the week strip's day head carries the inset over its words
  as its own padding, so the chosen day's fill starts on the card's top edge with its item (it stood 12.7 under it); the
  day's timeline, its events and its hours' rules run to the card's right edge (12 short of it before), the hours' labels
  holding the gutter at its left.  (The status's glyph beside the weekday letters is gone: it stands in the head, [S-20230].)
- **[S-16442]** *(Replaced by [S-17680]: the dots have their own room under the number, never sinking.)* **A day's dots keep its cell's padding under them** (WR-3: "the inset is padding inside the item, never a
  margin round the items"): the dots stand under the number's figures, sinking into the cell's foot padding only as far
  as the room under the figures is short of a dot and its 2 (`MonthLayouts.DotSink`, `DotGap`), so a last week's dots no
  longer stand on the card's foot and its border (they stood in the padding's whole 4, at 596..600 of a 600 card). Test
  `MonthLayoutTests.S16442_`.
- **[S-16446]** *(Retired 2026-11-23, the same day: the owner chose for the year's months, as for the forecast's grid,
  "Fixed size, gap at right" (docs/WIDGET-RULES.md, exemptions). The months keep their own cell at every card size in the
  wrapped cells of [S-15780] and [S-16438], the room past the last whole column and under the last line empty; they no
  longer share the card nor scale up with it.)*
- **[S-16448]** *(Retired by [S-17681] for the dots month; the Events style's least column is where a chip reads, [S-17794].)* **Chips only where they read** (WR-9, owner 2026-11-20: "the calendar shows the individual events too early,
  the items should stay small for a little longer"): a month shows its events as chips only in columns of 130 or more
  (a start and about ten letters of a title in Caption; at 100 a chip read "09:00 Stand…"),
  its dots narrower; a new month with titles is 130 a column. Test `MonthLayoutTests.S16448_`.
- **[S-16449]** *(Retired 2026-12-24: no calendar draws dots; a day's mark is [S-21823]'s, a week's day its track, [S-21890].)*
- **[S-16443]** *(Retired by [S-20230]: the state stands in the head, over every face alike.)* **The period's line carries the state from the first draw** (WR-9, WR-10): whether the line or the kit's
  status shows a stale sync's problem glyph is decided before the face is laid, so the month's weekday heads never leave
  room for a glyph that stands on the line (on the first draw they did: at 330 × 210 "Sa" stood 13.7 off its column and
  the heads shortened to "S M"; at 160 × 210 the Saturday head was dropped).
- **[S-16444]** *(Retired by [S-20230]: the head is the card's top row; `ToolLine.InkOnTop` is gone with the line.)* **The period's line inks from the card's inset** (WR-1: "there should not be a space at the top"): the
  line is drawn raised by the room over its first ink (`ToolLine.InkOnTop`: the arrows' glyphs, or the period's capitals
  where the arrows gave way), so a week strip 40 wide no longer stood its title's capitals 18 down.
- **[S-15798]** *(Retired 2026-12-23 by [S-21821]: a small card says the day.)*
- **[S-16459]** *(Replaced by [S-17685]: the strip is the week's seven days sharing the card's width, from 280.)* **The day strip is never narrower than its rows read** (WR-14: a face scaled down stays read; the fourth
  audit of 2026-11-23: at its least, 40 × 170, one column stood over a row whose title was cut to 4 DIP): the chosen day's
  rows are the agenda's ([S-2285]), so the strip's least width is the agenda's (`CalendarSizing.StripLeast`, 260), its
  days the 40 columns that width reaches, the last cut by the edge. Test `CalendarSizingTests.S11545_S14410_`.
- **[S-16452]** *(Retired by [S-17685]: a week is its seven days at every width.)* **The day strip's days never run out** (WR-4, WR-5, [S-14410]: "Anything that's just 'how many of the same
  item' (days, hours, weeks, processes) follows the card's size"; the third audit of 2026-11-23: the strip stopped at 14
  days and left 340 DIP empty at a 900 × 300 card's right): the strip shows every 40 column the card reaches, the last cut
  by its right edge, up to `CalendarPeriod.StripMostDays` (128, more than any screen holds); the days loaded are the days
  shown (the range the strip draws). The week with titles keeps its 1..14. Tests `CalendarSizingTests.S11545_S14410_`,
  `CalendarDaysTests`.
- **[S-11545]** *(Retired 2026-12-23 by [S-21836]: the week strip is columns of booked time.)*
- **[S-11546]** *(Retired: the week's hours, [S-21893].)* *(Since [S-17685] this is the Week's Columns style, a new one's; no Titles switch.)* **Titles in the week** (a Style switch, off by default): the columns hold their events'
  titles, each 96 wide at least ([S-2281]), so a new card is the days × 96 + the hours' labels (44) + the inset wide;
  one band line of all-day bars over an hour grid of its **hours** (4..16, a new one 8); the days are what the card's
  width holds and the hours what its height holds, stretched to fill it ([S-14410], [S-14502]: no line sets either and
  a resize stores neither). The per-column chip lists the week drew between the two looks are gone.

- **[S-3650]** *(Retired 2026-12-24: the agenda's rows are the item base's, [S-21898].)*
- **[S-16457]** *(Retired 2026-12-24: today has no heading, [S-21898].)*
- **[S-16458]** **An agenda with nothing in its whole range shows the message base** (WR-46: "A list with nothing to show shows that
  base design too"): "No upcoming events." stacked and centred under the head (`MessageView`, as an empty day's list and week strip), never
  a heading over a "No events" row (what it drew until 2026-12-23, by WR-10). The first load says "Loading…" there, not that nothing is coming. Render
  `--state empty`.
- **[S-3651]** The calendar's one stale rule ([S-7042]): each account whose last sync could not improve
  on the events held is a kit outcome (the office feed's, `OfficeScreens.Outcomes`, [S-7077]: its label, its problem in the kit's
  failure vocabulary, `SyncProblems.ToFetchStatus`, when its events are from); the problem
  glyph and the ring stand in the head before its search icon in every kind (`KitStatus`, [S-20230]); the card menu's Refresh line says the age of the oldest copy.
- **[S-3652]** The agenda's one open gesture ([S-7065]): a click focuses a row (the ring), a
  double-click or Enter opens its event where it lives ([S-1268]); a row's menu offers Open, and Join where its meeting has a link; a birthday
  offers nothing (`AgendaSpec.Actions`). Its cursor keys are its list's; Left, Right, Page Up and Page Down turn it by its days, Home goes to today, Escape lets the
  cursor and the selected day go. The other styles keep their click and Enter ([S-2710]).
- **[S-3653]** The calendar is drawn from the family's tokens only (G2, 2026-10-29): every grid inside
  the card's 12 inset, Caption and Body texts at their own lines, today's accent pill or disc, the
  marks as 2 px bars, 4 dots or fills in the calendar's data colour (`Family.Data`), the accent never
  on a text, the one radius, spacings and paddings on the 4 scale; the states are the kit's state row
  (a problem's warning, the Accounts button); with no account the Set up row says "Add an account to
  show your calendar" ([S-1862]).
- **[S-7513]** Its options are on the properties menu ([S-3719], user request 2026-10-19; the
  settings page is gone). Under Style only what the style uses ([S-3601]): the week's **Starts on**
  (the first day of the week, named, or Today); the agenda's
  **Date range** ([S-20387]) and
  **Agenda events** (1 to 100, asked for as text, [S-3726]); the day's **Only online meetings** ([S-22914]); the month's Events as
  ([S-11544]); the year's Day numbers ([S-11542]); the week and the week strip
  their **Starts on**, the week its **Days of the week** ([S-22926]) and **Day starts at**, **Day ends at** ([S-22925]). A day's hours and a month day's
  events are the card's ([S-14410]): no line. Then the calendar widgets'
  **Accounts** block, each account's **Calendars** under it (`OfficeMenuLines.CalendarAccounts`, [S-561], [S-20030]) and, after a divider,
  **Show contact birthdays**, offered only while a chosen account has contacts to read them from
  (`OfficeMenuLines.OffersBirthdays`, [S-575], [S-6070]: a CalDAV calendar has no address book, and
  with no account there is nothing to read). A style laid out in weeks (month, week, year) follows
  ⚙ › Language & region's **Start of week**, no link row ([S-3590], [S-3749]).

- **[S-1265]** Week columns ≥64 px spell the weekday. *(Its chips' start–end retired with the per-column lists, [S-11546].)*
- **[S-2281]** The week's days are drawn by two kinds ([S-19200], [S-19201]; the column width no longer decides): the week ([S-22920]), or
  the week strip's bars of booked time ([S-22922]).
- **[S-2282]** *(Retired 2026-12-24 by [S-21836] and [S-21890]: no day is a stack of bars and a "+n".)*
- **[S-2283]** *(Retired by [S-11545]: the strip and the rows are the config's, one height.)*
- **[S-2284]** The strip's chosen day (`CalendarFit.ChosenDay`) is the selected day ([S-3620]) while it is in
  the week, else today while the week holds it, else the week's first day. A click on a day's column selects it (a
  click on the selection lets it go, back to today), Up and Down move it a week ([S-1269]), Escape lets
  it go, Enter opens its first event. The head's two arrows page the week.
- **[S-2285]** *(Retired 2026-12-24 by [S-21828]: the chosen day's events are the shared event rows; the agenda's list and what a search found keep the
  kit's list, [S-3650].)*
- **[S-1269]** Keys (classic S-31..34) reach `CalendarView.HandleKey(WidgetKey)` through the lease
  ([S-806]); the map is [S-2710]. Up/Down move the cursor day a week in the month (outlined) and the
  week (its column head underlined, or on the selection fill in a narrow week, [S-2284]); Escape lets it go. The cursor day is the selected day, shared
  with the view's other calendars and kept across pages ([S-3624]).
- **[S-2700]** *(Its layout is its kind's since [S-17683].)* A calendar widget draws its own span at every size. The month has the chosen
  day's events with it where the card has the room ([S-21821]).
- **[S-2706]** *(Retired 2026-12-24 with the all-day band: [S-21886].)*
- **[S-2708]** Month names in the year are short ("Sep", `LocaleFormat.MonthName`); the current month's strong.
- **[S-3606]** Debug renders: `--render widget Calendar <out> --style month|week|day|year|agenda
  --state sample|selected|linked|days` for each style: the fixed sample (two calendars, a one-day and a four-day all-day event, a trip across a
  week's end, an overnight event, overlaps, a long title, birthdays, a year of meetings) through a
  fixture `ICalendarData`; `selected` selects the day after tomorrow as another widget would ([S-3620]);
  `linked` puts another widget's pointer on one event ([S-3623]); `days` sets the style's own range
  (the week: the next four days from today; the agenda: today and tomorrow). A card that needs
  setting up runs its view for the preview (`WidgetCard.RunForPreview`).
- **[S-3625]** Paging (back, forward, today) publishes the days now on screen (`VisibleRange`) and moves
  no other widget: two months on a view can show two months, and only a selection is followed.
- **[S-2040]** **A click on the card opens nothing** (owner, 2026-12-18, WR-113: "the others should only open the webpage or app when you click the item itself like an email or meeting entry, not just anywhere." Root [S-2005]): the
  view is no `IWidgetOpens`. An event opens from its own click ([S-1268]); the day cells and the week's day headers keep
  their clicks ([S-2004]). Before, a click on the card that none of them took opened the account's calendar on the web.
  Tests `CalendarOpenTests.S2040_`.

Needs a live pass: a signed-in Microsoft, Google and CalDAV calendar in every style (paging, opening
an event in Outlook or the browser, the hover link with Next meeting and the week planner on the
view), and the showcase views on the live desktop.
- View links: publishes and follows the day under the pointer in every style without moving ([S-11923]), besides the selected day, the range and the event ([S-3620]..[S-3625]).
- View links: an agenda row is its event alone, never its organiser or its day: one item, one light ([S-11965]).
- *(Replaced by [S-20230]: every kind has the head.)* No card header ([S-12481]): the period's title and back and forward are the calendar's own first line, a
  tool line (`ToolLine`: the title as its label, the problem glyph, the ring, the two buttons) at the side
  inset with 4 under it, in every style but the agenda; each of those styles' sizing counts it
  (`CalendarSizing.NavLine`, 20 + 4, `CalendarSizing.ContentTop`). The agenda has no line: its pages are the
  card menu's back and forward where there is a page that way, and its state the kit's status over its
  rows' top end. The year's months, the day's band and hours and the week's day strip stand from the line's band foot
  as from a card's top edge (`CalendarSizing.LineBand`, `Lined`: their own sizing that band taller; owner, 2026-11-22:
  "basically reset them to what they were a few days ago"). Tests `CalendarSizingTests`.
- **[S-16231]** *(Replaced by [S-20230]: the head stands in the line's place, 30 tall for its 40, on the agenda too.)* **The period's line is back over every style but the agenda** (owner, 2026-11-22: "basically reset them
  to what they were a few days ago"; "before 19th"): its band (`CalendarSizing.LineBand`, the card's inset, the tool
  line and its gap in whole grid cells, 40 on the default grid) stands on the card's top edge; the month's weekday line
  right under it (`MonthOver`), the year's months, the day's band row and hours and the week's day strip from its foot as
  they stood from the card's top edge ([S-15780], [S-15671], [S-11545]: each its own sizing that band taller,
  `CalendarSizing.Lined`); a state's row stands in the band's place. The least of a month is 160 by 210 ([S-15798] under
  the line), a year one month's cell under it (as wide as its line, [S-17795]). The line's problem glyph and ring are the state over a style with a
  line; the agenda keeps the kit's status. Back and forward on the line, the keys and the card menu page the calendar
  alone: no wheel ([S-3629] retired). Tests `CalendarSizingTests.S16231_`.

## The head (CAL-HEAD)

- **[S-20230]** **The calendar's head** (owner, 2026-12-22: "notes and calendar should get the same header as the list
  widgets."): all six kinds draw the head base (root [S-18800]) on the card's top edge in place of the period's line,
  the agenda with them. Its title is the period on screen (`CalendarRules.Title`: "December 2026", "Dec 20 – Dec 26", "2026");
  the agenda shows a run of days from today, not a period, so its title is its name, "Agenda". The title is not renamed.
  The problem glyph and the ring stand before the search icon ([S-3651]). It is counted in every kind's sizing
  while it shows (`HeadLayout.Over` in `CalendarSizing.Sizing`, 30, the period's line took 40): the agenda
  90 at least and 210 new (it had no line: 60 and 180), every other kind 10 lower than it was. The head and the body are
  laid by the head base's container (`HeadFrame`, root [S-20290]), so it stands at the top, at the bottom or not at all as the user says; a state's panel stands beside the head (`HeadFrame.Message`). A card placed before
  keeps its size: its content gains the 10, an agenda's loses the head's 30. Tests `CalendarSizingTests.S20230_`.
- **[S-20298]** **Rolled up** (root [S-20160]) a calendar says how many events today has, a glyph and the number (its tip "3 events
  today"): events alone, birthdays not counted, the ones already over counted. Only today's events that are loaded can be counted, so a calendar
  paged to days without today says nothing. Back and forward go with the body. It keeps its period and its drawing while rolled up.
  With the title bar hidden there are no arrows: the keys and the card menu's Today page it.
- **[S-20231]** **Back and forward are the head's buttons**, before the search icon: a pair ([S-16232]), there in every
  kind and among a search's finds at every size of the card (WR-18: how far a list goes follows the card's size, so an arrow that came
  with it would come and go with that). A period always steps both ways; the agenda and a search's finds turn by their days ([S-21898]), and an arrow with nothing
  that way stays in its place, disabled ([S-20513]; `CalendarPaging`). Only a state's message (no account, a problem with nothing held) and the
  first load have none. Tests `CalendarPagingTests.S20231_`. Today has no button (a
  head holds two at most, [S-6710]): it is the card menu's and the Home key's. On a narrow card the title is cut first, then
  the arrows go together; the state's glyph and the search icon always stay.
- **[S-20232]** **The head's search** finds an event by its subject and its place, a birthday by its name (every word typed,
  root [S-18804]), and shows what it found as the agenda's own rows by day in the body of every kind, today's and the
  days after it first, nearest first, then the past days, latest first (`CalendarFind.Of`). **It searches the days on screen,
  no others**: the month's six weeks (42 days, the neighbours' days drawn in them too), the week's and the strip's seven
  days, the day's one, the year's twelve months, the agenda's whole date range (also past the number of events it lists). Nothing is
  fetched for a search and nothing says it looked further: page to another period to search that one. An event over several days is found once,
  on its day nearest today. A find acts as an agenda's row does ([S-3652]: a click chooses it, a double-click or Enter opens it
  where it lives); its keys and its scrolling are the agenda's. Nothing found says "Nothing matches."; ending the search brings the
  kind's own face back. Tests `CalendarFindTests.S20232_`; renders `--state search|searching|searchClosed`.

## The calendars by timespan (CAL-SPANS)

Owner, 2026-12-08 (docs/WIDGET-RULES.md, "Calendars by timespan; no week planner"): "there should be different calendar
widgets for the different timespans, one should be for the day, week, month, and also for the year."; "the week planner
should be removed"; WR-20: "calendar dots intersect the text, this should not be".

- **[S-17680]** *(Retired 2026-12-23 by [S-21823]: a day has no dots; its mark stands under its number.)*
- **[S-17681]** *(Retired 2026-12-23 by [S-21825]: an events month too small for names draws the month.)*
- **[S-17683]** **Six kinds, one family** (`[assembly: ThemiaWidgetFamily]`, `CalendarKindModule`): each kind its config
  (`CalendarKindConfig`: accounts, calendars, colours, birthdays, the Set up row) with its own styles and settings, one
  view (`CalendarView`, by `Layout`), the same links, providers, opening and menu lines (`CalendarMenu`); the accounts are
  the shared `calendarAccounts` setting of every kind ([S-11750]). Add places Calendar & mail, row one: Month, Week, Week strip,
  Day, Year, Agenda. Stored shapes changed in place (no conversion: owner, 2026-12-08, "you dont have to keep backwards
  compatibility"); a `calendar` stored with another span's style loads as a month, its unknown keys dropped loudly.
  Test `OfficeConfigTests.S17683_`.
- **[S-17684]** **Month** (`calendar`, 300 × 230 new): styles **Month** (a new one's) and **Events** ([S-21825]; 910 × 530 new).
  No line of its own. Tests `CalendarMenuTests.S17684_`, `OfficeConfigTests.S17684_`, `CalendarKindsTests.S17684_`, `CalendarCardsTests`.
- **[S-17685]** **Week** (`calendarWeek`): its seven days from the week start or today (**Starts on**), those chosen of them ([S-22926]), today marked; styles **With names** and **Blocks**
  ([S-22920], [S-22921]). Tests `CalendarKindsTests.S17685_`.
- **[S-19200]** **Week strip** (`calendarStrip`; WR-85, owner 2026-12-12: "the style right now gives what it shows, but it should say how it shows it",
  "Yes, both"): the week at a glance as a widget of its own: how long each of its seven days is booked ([S-22922]). Its config
  (`CalendarStripConfig`) shares the week's days with the week (`CalendarWeekDaysConfig`: `weekFrom`, **Starts on**, the week's span, paging, keys and
  links, the selected date published and followed). 300 × 130 new. Add places it after the Week; the gallery's Calendar & mail tab under the Month. No
  style. Tests `CalendarKindsTests.S19200_`, `CalendarSizingTests.S21820_`, `CalendarMenuTests.S19200_`, `CalendarHostTests.S19200_`.
- **[S-19201]** *(Retired: the week has two styles, [S-22920], [S-22921].)*
- **[S-19202]** *(Retired: the day is a timeline, [S-23340].)*
- **[S-17686]** **Day** (`calendarDay`): one day, today until paged, as a timeline ([S-23340]), its whole days first, then by start. Test `CalendarKindsTests.S17686_`.
- **[S-17687]** **Year** (`calendarYear`): its twelve small months ([S-22930]); **Day numbers** its one line. 330 × 330 new. Test `CalendarKindsTests.S17687_`.
- **[S-17688]** **Agenda** (`calendarAgenda`): what is coming up by day ([S-3636], [S-21898]), a kind of its own
  beside the four (no timespan); not on the gallery's Calendar & mail tab. Test `CalendarKindsTests.S17688_`.
- **[S-20387]** **How far the agenda looks** ([S-3636]) is one slider with the steps (root [S-20122]): Today, Today and tomorrow, 3, 7, 14, 30, 90,
  180 and 365 days (`CalendarPeriod.AgendaDayPresets`); no Custom… question. A stored number between two stops is kept and
  stands at the one below. Test `CalendarMenuTests.S20387_`.
- **[S-17689]** **No week planner**: the kind `weekPlanner` and its module are removed; its days are the Week's columns. Its
  tasks under today are gone (the Tasks widget lists them). Test `CalendarKindsTests.S17689_`.
- **[S-17793]** *(Retired: the week's hours, [S-21893].)* *(The last hour is no longer cut by the foot: [S-20822].)* **The week's hours are its rows, edge to edge, to the foot** (WR-3, WR-4; the audit of 2026-12-09: the day grid
  stopped 12 short of the card's right edge, and the last hour ended 8.7 over the foot with a blank band under it): the
  Columns week's hours are rows as the day's are ([S-15671], `HourRow`): each an item (`ItemMark`, so the layout dump and the
  gap check read them as a list's rows, not a centred reading) at an hour's one size from the card's left edge to its
  right, its label in the hour labels' column on the row's inset (`WeekGutter`: the inset and 44), its rule across the days,
  touching from under the band, every one the room reaches and the last cut by the card's foot (`DayHours`); the day columns
  and their events share the rest of the width to the right edge, the band's bars reaching it. The heads' 4 stands over
  their words and a bar stands on its line's foot, so the first hour starts right under the last ink over it (WR-1). No
  inset under the hours
  (`WeekHoursOver`: 90, a grid line). Tests `CalendarSizingTests.S11546_S17685_S17793_`, `S17793_`.
- **[S-17794]** **A chip line only where it reads** (WR-9: "A day cell keeps its small marks until it clearly holds a readable chip line"): the week's
  columns keep their chips at every size they stand in ([S-20824]).
- **[S-17795]** **The year's days light** (WR-13): what acts on a click in the year is a day (it selects it, [S-3620]). A plain numbered day lights under
  the pointer; a square, today and a day in its event's colour keep their face; a month's name and the room round it do nothing on a click and light nothing.
- **[S-17796]** *(Retired by [S-21895], [S-21896], [S-21898].)* **The agenda's least is its first item; its state's glyph stands in the heading row** (WR-14: "a list's least
  is one item"; WR-20): the agenda's least height is the first day's heading and one event's row (60 with one-line rows)
  under the head, 90; a stale sync's warning stands in the head ([S-20230]), the heading row whole.

## Every size ([S-20600])

- **[S-20820]** **A calendar's forms** (WR-156, WR-157; `CalendarForms`): the kind's face under its head, or the face
  alone from the card's top edge, where the head would cost it something. What a face shows at its size is its board's ([S-21880]) or its card's ([S-21820]).
  Growing a card never takes the head or a button away. Tests `CalendarFormsTests.S20820_`.
- **[S-20821]** *(Retired 2026-12-24 by [S-21836] and [S-21890]: no calendar is a row or a column of seven small days.)*
- **[S-20822]** *(Retired 2026-12-25 by [S-23340]: the timeline has no hour rows.)*
- **[S-20823]** **The head gives way by its widest title** of the year in the language, never by the month on screen, so nothing
  comes or goes as the calendar pages: the search leaves first, then back and forward, then the head. A card 200 wide has them
  all beside the longest month. Test `CalendarFormsTests.S20823_`.
- **[S-20824]** *(Retired for the week: [S-21890], [S-21893].)* **A week shows its seven days at every size.** Its hours stand from days of 52 (400 wide), their labels "07" where
  the long ones would cost a day; a narrower or lower card is the strip over the chosen day's rows, and from eight hours of
  room under it that day's hours. Test `CalendarFormsTests.S20824_`.
- **[S-20825]** *(Retired 2026-12-23 by [S-21835].)*
- **[S-20826]** *(Retired 2026-12-24: a small card's words are its board's ([S-21883], [S-21895]) or its card's ([S-21820]).)*
- **[S-20827]** **A failed sync has its glyph on every card** but one of 20 x 20 or 40 x 20, in a place of its own that covers no
  day: under a head there ([S-20230]), whose buttons leave before it does and whose title shortens by its words ("December 2026", "Dec 2026", "Dec"), never by an ellipsis; on a month in the corner its parts stand clear of, else
  in room they leave it at their end or top (`CalendarForms.MarkAt`); on a board without a head in a room beside it. Tests `CalendarFormsTests.S20827_`.
- **[S-20828]** *(Retired 2026-12-24 by [S-21836] and [S-21890]: no calendar is a column of seven small days.)*
- **[S-20829]** *(Retired 2026-12-24: what a row shows at its width is the event row's rule, [S-21872].)*
- **[S-20833]** *(Retired 2026-12-24 by [S-21836].)*
- **[S-20834]** *(Retired 2026-12-24: the agenda's list scrolls, [S-21898].)*
- **[S-20835]** *(Retired 2026-12-23 by [S-21821].)*
- **[S-20836]** *(Retired 2026-12-25 by [S-23340].)*
- **[S-20839]** **Growing a card never takes away** an event still to come or a part, wider, taller or both. The head
  stands only where the body under it says no less than it did alone (`CalendarForms.Need`). What each card says is its board's or its card's rule. Tests `CalendarCardsTests`, `BoardTests`.
- **[S-20930]** **The mark of a failed sync has a room of its own** beside a list without a head: the list is laid in what is left. Needs a manual pass.
- **[S-20931]** *(Retired 2026-12-23 by [S-21823].)*
- **[S-20932]** *(Retired 2026-12-24 with [S-20826]'s cells.)*
- **[S-20933]** *(Retired 2026-12-24: the agenda's list is one column, [S-21898]; the year's and the strip's lists are [S-21828]'s and [S-21829]'s.)*
- **[S-20934]** *(Retired 2026-12-25 by [S-22911].)*
- **[S-20935]** **The chosen day's ring** stands inside its cell and the card's inset. Needs a manual pass.

## The boards of the day, the week, the week strip and the agenda (CAL-BOARDS)

Owner, 2026-12-25, on the pictures of the calendars by the system widgets' rules (docs/WIDGET-RULES.md): "the year one should be kept more like it is now.
meeting should be removed completely and its functionality should be put into the normal day widget next meeting should not show the thick progress bar on
the bottom other than that build as recommended". Each kind is one graph or one list that is the same at every size: a larger card is the same, bigger;
the title bar says the period and one short figure at its right end, and the body says neither again.

- **[S-22900]** **An event of the agenda** (`EventEntryLayout`, `EventEntryView`; the item list draws it for `Item.Event`): its calendar's colour as a bar at the left, its
  name, and under it when it starts and where it is, "11:00 AM · Room 4.12", the longest wording that stands whole. 50 high in every card, which has
  more of them, never more in one; an event that is over is quiet. The agenda (300 by 230 new: four) scrolls, one column at every width, and so do a search's finds
  in every calendar; there is no density to choose. Tests `BoardTests.S22900_`, `CalendarSizingTests.S22900_`.
- **[S-22901]** **The agenda's title bar** says the day its list starts with and how long until the next event ("in 18m", "25m left"). A body under 100 by 50 is no list: how
  long until the next event, its start, its name (`AgendaBoard`); at 20 by 20 "18′", never without its unit. Test `BoardTests.S22901_`.
- **[S-22902]** **A board's title bar** stands from 100 by 90 on (`CalendarForms.Need`); under that, or hidden, the graph has the whole card. Its figure stands before
  its buttons do: the search leaves first, then the arrows. Tests `CalendarFormsTests`.
- **[S-22910]** *(Retired 2026-12-25: "the day Widgets Bar layout should be removed." The day has one look, [S-23340], and no Style.)*
- **[S-22911]** Events that overlap stand in lanes beside each other (`BoardLanes`), the next one has the whole height again. Test `BoardTests.S22911_`.
- **[S-22912]** *(Retired 2026-12-25 by [S-23340]: the timeline is a list as the others are.)*
- **[S-23340]** **The day is a list** (`DayTimeline` on the item base, `ItemList`; owner, 2026-12-25: "it does not fit the other list style widgets that well at the moment. it should
  be more closely designed to those ones"; 300 by 330 new: six events): the agenda's rows, 50 high with the name in Body and "45m · Room 4.12" under it, on the lists' insets, with their hover,
  selection, keys, menu, scrolling and double-click. Whole days first, then by start; a declined one is left out. The day has no style; a card stored with one keeps everything else.
  Tests `DayTimelineTests.S23340_`, `CalendarHostTests`.
- **[S-23341]** **Free time and now.** Half an hour or more between two events is a quiet line, "45m free". Where the day stands now is a thin line with its time over the next event; while
  an event runs it is a mark on that event's bar instead. In a card too low for both the line gives way to the event. Tests `DayTimelineTests.S23341_`, `ItemStackTests.S23341_`.
- **[S-23342]** **A column of times** leads each row: the start over the end, right-aligned on the bar, "11:00 AM", then "11:00", then none and the start is the second line's, as the name needs the
  room; a whole day says "all day" there or under its name. Events that overlap have their bars in lanes beside each other ([S-22911]), and the bar of one that goes on runs through the
  rows it covers. An event with a link has Join at its right where the name keeps its room, in the accent from five minutes before its start. Tests `DayTimelineTests.S23342_`.
- **[S-23343]** **It opens at its start**, or at what is next where that would be out of sight there; another day, or the next event over, takes it there again. In between the
  list stays where the user scrolled it.
- **[S-23344]** A card with no room for a list says one event as the agenda's small cards do ([S-22901]): the next of its day.
- **[S-22913]** The title bar says the day and "4 left", "Done", "Free", of another day "3 events" (`DayTimeline.Phrase`). Test `BoardTests.S22913_`.
- **[S-22914]** **Only online meetings** (a switch on the day's page, off): the day is the events with a link to join, no birthdays. Test `CalendarMenuTests.S19200_S20045_S22914_`.
- **[S-22915]** **The list of meetings is the day** (owner: "meeting should be removed completely and its functionality should be put into the normal day widget"): the kind
  `meetings` is gone; a placed one, and After this before it (`upNext`), becomes a Day, its accounts and calendars kept. In the add page a search for meetings
  finds the Day. The ready-made groups My day and Next meeting stand the Day under the next meeting. Tests `CalendarKindsTests.S22915_`, `HeadedBoxesTests.S22915_`.
- **[S-22920]** **The week as blocks** (`calendarWeek`, style **Blocks**, 300 by 230): a column a day, its events blocks down hours all days share, their weekdays' letters under them,
  today's strong with the line of now in its column. No ground behind a day and nothing written on a block; a whole-day event fills its day, quieter. Tests `BoardTests.S22920_`.
- **[S-22921]** **The week with names** (style `hours`, a new one's, 770 by 430; owner, 2026-12-25: "the week calendar got a little bit too simplistic, i would still like it to show
  the time and the name of the events"): every event has its start over its name beside its bar, today's column wider. A day with too many for two lines each says both on one. The
  times are "11:00" in the whole week where "11:00 AM" does not fit a day. Where a day is under 56 wide or the body under 150 high it is the week of blocks. Tests `BoardTests.S22921_`,
  `CalendarKindsTests.S22910_S22921_`.
- **[S-22922]** **The week strip** (`calendarStrip`, 300 by 130 new): how long each day is booked as a bar chart, a column a day in its calendars' colours, the busiest as high as the card;
  a whole-day event is a thin line at its foot. Its list of the chosen day went: that is the Day's. Test `BoardTests.S22922_`.
- **[S-22923]** The week's title bar says how long is still to come of it, another week's how long it is booked, as the strip's does. Test `BoardTests.S22923_`.
- **[S-22924]** **A week with nothing in it** is a quiet dash a day, as blocks and as the strip, in every size: no card is blank. Test `BoardTests.S22924_`.
- **[S-22925]** **The week's hours are set** (owner: "the week should show a define day time range that you can configure", "like from 8 to 12 in the evening"): **Day starts at** and
  **Day ends at**, 8 to midnight in a new one (`DayHours`, `dayStarts`, `dayEnds`), the same for every event and card, both looks. Each is a time on the clock dial ([S-24012]). The full hours
  stand at the left where the days beside them keep their names. An event outside them is not lost: it stands at their edge with its own time; what is left of the night before is not
  said again. Tests `BoardTests.S22925_`, `CalendarMenuTests.S22925_`, `CalendarHostTests.S22910_S22921_`.
- **[S-24012]** **When the week's day starts and ends is picked as a time** (owner, 2026-12-26: "times or ranges like that should never be selectable by just having a full list of them", WR-233): two
  rows, each the box and the clock dial every time is picked with, by the quarter of an hour; a typed time goes to the nearest quarter. Midnight is the day's start at one end and its end at the
  other, so midnight to midnight is the whole day; there is no switch for it. A day is **an hour long at the least and never goes past midnight**: an end set nearer takes the other along, a start
  after 11 PM is 11 PM. Stored as "08:30"; what is no such day is the default one, said in the log. The hours at the left are the full ones, whatever quarter the day starts at.
  Tests `BoardTests.S24012_`, `CalendarMenuTests.S22925_S24012_`, `CalendarMenuTests.S24012_`.
- **[S-22926]** **The week's days are chosen** (owner: "you should be able to set the days that are shown"): **Days of the week**, a switch a day of the week, all seven in a new one (`days`,
  absent for all); the last one stays on. The title bar says and counts those days alone, and fewer days have their names in a smaller card. Tests `BoardTests.S22926_`,
  `CalendarMenuTests.S22926_`.
- **[S-22927]** **A day of the week does not light** (owner: "the days should [not] light up when hovering over, this looks bad in this case"): neither under the pointer nor when another
  calendar's day is pointed at. It still says its events on hover, lights its day in the other calendars and is chosen by a click; an event of it lights as before.
- **[S-21880]** **A board is data.** `WeekBoard` and `AgendaBoard` say every part (text, fill, a day's room) and its box in
  whole DIPs for any room; the view draws them and decides nothing. No text stands over another, no part leaves the room. Tests `BoardTests.S22920_every_part_`.
- **[S-21881]** **A wording is whole or a shorter one is said.** `BoardWords.Pick` takes the first that fits; the smallest cards end at the bare figure.
- **[S-21882]**..**[S-21887]**, **[S-21889]**..**[S-21893]**: *(Retired 2026-12-25 by [S-22910]..[S-22923]: no headline, no rows under a picture, no free time, no names on a track.)*
- **[S-21895]**, **[S-21896]**: *(Retired 2026-12-25 by [S-22900], [S-22901].)*
- **[S-21898]** **The agenda's list by days** (`AgendaLines` on the item base, `ItemList`): every event is an item of the lists' (focus, menu, keys). Today has no heading, every later day has one
  (30 high); with nothing left today the title bar says the first day, or without one its heading does.
  Back and forward go to the first item of the day before and after (from the middle of a day back is its own first). A search's finds stand in the same list, today's under its
  heading too. Join is in its menu; a double-click opens the event. A day selected on the view takes the list to its first item, or the first after it ([S-3622]). Tests `BoardTests.S21898_`.

## The month and the year (CAL-CARDS)

Owner, 2026-12-23 (WR-171, WR-172): the layout and the contents inside the widgets are drawn anew. Each is one card that says one thing at
every size; where its parts stand is one pure rule by the card's size (`MonthCard`, `YearCard`), in whole DIPs, no two parts on each other.

- **[S-21820]** **One card at every size.** From 180 × 170 (the month 180 × 200, where its next event still has a row) the card has the title bar of every calendar ([S-20230]): the period, a figure, back and
  forward, the search. At the card's foot it is the same bar over the same card: every part has the box it has under a bar at the top. A smaller one has none and says the same thing shorter. With the title bar hidden the card is laid as under one, 12 from its top
  edge; a month says its month and year on its first line, in the bar's place, since its days alone do not. Every length that holds words grows with the user's text size (`CardForms.Grown`), and so do the sizes the forms change at. A failed sync's mark on a card without a bar
  has its own room at the end or the top ([S-20827]), the card laid in the rest. **A card that contains another never says less than it**, with the bar or without: what a small
  one says as words a larger one says there, in its bar or as its rows; what a larger one cannot hold a smaller one does not say. The names of events are
  held within a form: among the months, among the columns under 180 wide, and among the Events style's months with names in their days, a containing card
  never names fewer events. A column may name events the month
  that contains it does not, since the month is the card's subject (owner, WR-9), and a month with a list beside it names days of the next month that the names in the
  days of one month do not; no card ever shows fewer days, weeks or months. Lines of words begin at
  the inset, bare room is at the foot; only a figure in a box under 60 wide and the day's page stand in the middle. Tests `CalendarCardsTests.S21820_`, `CalendarSizingTests.S21820_`.
  On Transparent the smallest forms reach the edges of the card that is not drawn, and stand nowhere past them (root [S-20611], `CardBar.OnNoCard`).
- **[S-21821]** **The month.** From a day to a month: the day's number; the date; the date and when the next event starts; the day in the largest step under its weekday and month,
  with the month as squares beside it, its weeks where they stand; the month over the chosen day's events (today's without one) and the days after it; from
  690 wide, where their names, lengths and Join have room, the events beside the month and under it, from 980 beside those, what comes that lasts whole days. A larger card never says less. Tests
  `CalendarCardsTests.S21821_`.
- **[S-21822]** **The days fill their room and their numbers grow with their cells** (WR-9: "Bigger numbers too"): Caption, Body and at most Title
  (20), the largest whose line and mark stand in the cell whole (`MonthCard.StepOf`); the letters and the weeks' numbers stay Caption. The room and
  the step are those of six weeks, so paging changes neither. Over the events the weeks have three fifths of what a card is taller than a new one, at most what
  their largest numbers fill. Today is in the accent's round at every step; days over secondary, the neighbour months' tertiary, days to come strong. From 380 wide the
  weeks have their numbers ([S-21471]'s rule). Tests `CalendarCardsTests.S21822_`, `MonthPlanTests.S21822_`.
- **[S-21823]** **A day's mark is how booked it is**: a line 3 high under its number, whole at six hours, parted by the calendars whose time it is
  in their colours (`BookedMark`, [S-21860]'s booked time). It grows in length with the cell, never in thickness. What lasts whole days is a line on through its days in
  its event's colour. A birthday is a dot beside the number, in columns of 36 and more. Marks of days that are over, or another month's, are
  quiet. A declined event marks nothing. Tests `CalendarCardsTests.S21823_`.
- **[S-21824]** **The month as squares** (10 wide, 2 apart, on whole pixels, [S-17797]) in a card too small for its numbers: what lasts whole days in its colour,
  a birthday to come quiet, today in the accent within a ring.
- **[S-21825]** **The Events style** names a day's events in its cell from 800 × 530; a smaller card of it is the month of [S-21821]. A name has two
  lines where it needs them. In columns of 136 and more the starts stand before the names once every event of the month stands whole with its own: a start
  never costs a name its room. A span is one bar over its days. What stands at one time on
  four days of a week or more (a daily standup) is the first to leave; the rest a day has is "+2" beside its number. The last
  that stands has the lines left, its name cut; none behind it takes them, so a larger cell never names an entry less. Today leaves out what is over; a declined event is
  struck. Tests `CalendarCardsTests.S21825_`.
- **[S-21826]** **Dots went**: what the dots counted the mark says as time. The month's styles are **Month**, a new one's, and **Events**.
- **[S-21827]** **The bar's phrase** (`Head.Phrase`, root [S-21603]), before its buttons: the week of the chosen day or today ("Week 52"), the year's ("Week 52 · 8 days
  left", in the current year, "Week 52" where that is all there is room for). From 280 wide, where title, arrows and search
  have their room beside it (`CalendarForms.Figured`, as a board's, [S-21883]). The title is a date: the phrase never outlasts its letters (`HeadPhrase.NoFigure`, root
  [S-22488]). It says nothing on a month or a year without today.
- **[S-21828]** **The chosen day's events, then the days after it**, are the calendars' one row of an event ([S-21870]) under a heading a day: rows of 40, 30 where one
  line has the room, 60 in a card under 180 wide. From 180 to 259 wide the next event is a row of 60 whose name takes a second line, where one would cut it and the list is as high. Beside the month or the columns the day itself has a heading and its free time stands between its events. An
  event opens where it lives ([S-2040]); Join joins its meeting.
- **[S-21829]** **What lasts whole days as a row**: its first and last day, its calendar's colour, its name, how far off it is and how long it lasts. The rows of a list have one column of days.
- **[S-21830]** **What comes** (`ComingRules.Of`): the whole-day events and birthdays from today on. One under way leads, else the next; an event before a birthday
  of its day. What is over stands latest first. A declined one is none of them. Tests `ComingRulesTests.S21830_`.
- **[S-21831]** **How far off in words**: "In 3 days", "Tomorrow", in weeks from 28 days on; "11 days ago", in months from 30 days back. Its days: "Dec 26 – 27", the
  month said once where the language writes it first. Tests `ComingRulesTests.S21831_`.
- **[S-21832]** **It asks for the days it speaks of**: the month and the year for 120 days from today besides those on view; paged
  past those, or into the past, for the days on view alone. Tests `ComingRulesTests.S21832_`.
- **[S-21834]** *(Retired 2026-12-25 by [S-22930], [S-22931]: the year is its months, no list beside them.)*
- **[S-22930]** **The year is its small months at every size** (owner, 2026-12-25: "the year one should be kept more like it is now"; `YearCard.Of`): as many as stand at their least size, never fewer in a
  larger card, the first at the left edge and the last ending at the right one, the days growing with the card up to 26. The title bar says the year and how many days are left of it.
  The days are squares ([S-21824]) or, with Day numbers, numbers where one such month stands whole. Under about 80 by 60 one month without its name, smaller how far off the
  next trip, holiday or birthday is. Tests `CalendarCardsTests.S22930_`.
- **[S-22931]** **What comes next has one line** over the months, "Tomorrow  Weekend in the mountains, Dec 26 – 27", only where it costs no month. Test `CalendarCardsTests.S22931_`.
- **[S-21835]** A card that holds fewer months than twelve shows those up to today's. Tests `CalendarCardsTests.S21835_`.
- **[S-21836]** *(Retired 2026-12-25 by [S-22922].)*
- **[S-21837]** **Every time and length in their sentences is the app's one wording** (`CardWords` over [S-21864]): "Next at 11:00 AM".
  A date or a range is said whole or not at all: a range that does not stand falls back to its first day. A name alone may be cut,
  as an event's row cuts it (`EventRowLayout.Cut`, [S-21872]): never right after a space or a hyphen, and more room never says fewer letters. Tests
  `CardWordsTests.S21837_`.

## The calendar header (`calendarHeader`, retired)

- **[S-17797]** **A year's day squares are whole device pixels** (owner, 2026-12-09: "the year calendar also does not look pixel perfect, i mean the
  individual day cells"). A day's square and the gap after it are each a whole count of device pixels at the display's scale (`DaySquare.On`: at 100 % 7
  and 2, at 150 % 10 and 3, at 200 % 14 and 4), a month's first square on a whole pixel; so no two squares differ in size and no two gaps in width. Today's
  and the selected day's ring and a numbered day's stripe are whole pixels too (`WholeLine`, never under one). Tests `CalendarCardsTests.S17797_`,
  `CalendarSizingTests.S17797_`.
- **[S-14900]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* The calendar split into a header widget (`calendarHeader`) and its body. The calendar is one widget
  again with its period's line; a placed header folds into the calendar under it on load ([S-16230]).
- **[S-14901]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* The header's one line.
- **[S-14902]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* The header's style, the period it paged by.
- **[S-14903]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* The calendar without a period's line.
- **[S-14904]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* The ready-made group Calendar (the header, a month and an agenda): it only put the split calendar
  back together.
- **[S-19326]** *(Retired 2026-12-16: nothing is stretched, [S-19602]; the month, the week and the day count on the card's one grid, a part under the line through `LineRules.Under`.)* **The month counts its header and its least week down the card** (`MonthLayout.Plan`, its header counted
  back onto the cells as a part under the line, `LineRules.Under`; the week's heads and band the same way, so its hours
  are the same rows): the same weeks show
  on cells stretched down, the month filling its card as before; the day's hours, its band row and the week strip's band
  are cells down (`CalendarSizing.HoursIn`, `DayHours`, `DayBandRow`, `StripBand`); a week's and a day's rows and the
  agenda keep the card's grid and its stretch (`_area with { … }`, never a new area).
