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
config), `MonthCard.cs`, `YearCard.cs`, `StripCard.cs` over `CardDraft.cs` (where each part of the month, the year and the week strip
  stands in any box, pure), `MonthLines.cs`, `BookedMark.cs`, `DaySquare.cs`, `ComingRules.cs` (what they say and mark, pure), `MonthPlan.cs` (a month's weeks),
`CalendarFind.cs` (what the head's search finds, pure),
`CalendarMenu.cs` (its properties-menu lines: the SDK's calendar lines and the style's own), `Preview/` (Debug renders:
`--state sample|selected|linked|days|stale|empty|titles|search|searching|searchClosed|noAccount`), `Localization/Locales/` (its own `CalendarStr`, 30
languages). Tests: the rules' are Core's; the config's are the module host's (`CalendarHostTests`,
`OfficeConfigTests`); the agenda's items (and the narrow week's rows) are `Tests/AgendaSpecTests.cs`; the week's fit is Core's `CalendarFitTests`; the menu's `Tests/CalendarMenuTests.cs`; the sizes'
`Tests/CalendarSizingTests.cs`; the month's weeks `Tests/MonthPlanTests.cs`; the three cards'
`Tests/CalendarCardsTests.cs`, what comes `Tests/ComingRulesTests.cs`; the search `Tests/CalendarFindTests.cs`; the kinds' spans `Tests/CalendarKindsTests.cs`; what a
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
  a new card stands six, five and three, and its size decides how many are seen (the agenda an `IKitRows`, root [S-19929]).
  A stored `rows` or `weekRows` is an unknown key, dropped on load; the card keeps its size. Tests `CalendarMenuTests.S19200_S20045_`,
  `CalendarHostTests.S14502_`.
- **[S-11540]** *(Retired 2026-12-24: no Lines setting; the agenda's items have the lists' Item size, [S-21898].)*
- **[S-11542]** **Year**: a year of small months, each at its one size ([S-21835]): a square a day (a new one's), or with **Day numbers** on (its
  part `dayNumbers`, hidden on a new card, in the Details card, [S-19003]) the day numbers under the weekday letters. 330 × 330 new, 550 × 510 with
  numbers: all twelve, four a line. What else its card says is [S-21834]'s. Tests `CalendarSizingTests.S21820_`.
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
  **Agenda events** (1 to 100, asked for as text, [S-3726]), Item size ([S-21898]); the month's Events as
  ([S-11544]); the year's Day numbers ([S-11542]); the week and the week strip
  their **Starts on**. A day's and a week's hours, a week's days and a month day's events are the card's
  ([S-14410]): no line. Then the calendar widgets'
  **Accounts** block, each account's **Calendars** under it (`OfficeMenuLines.CalendarAccounts`, [S-561], [S-20030]) and, after a divider,
  **Show contact birthdays**, offered only while a chosen account has contacts to read them from
  (`OfficeMenuLines.OffersBirthdays`, [S-575], [S-6070]: a CalDAV calendar has no address book, and
  with no account there is nothing to read). A style laid out in weeks (month, week, year) follows
  ⚙ › Language & region's **Start of week**, no link row ([S-3590], [S-3749]).

- **[S-1265]** Week columns ≥64 px spell the weekday. *(Its chips' start–end retired with the per-column lists, [S-11546].)*
- **[S-2281]** The week's days are drawn by two kinds ([S-19200], [S-19201]; the column width no longer decides): the week ([S-21890]), or
  the week strip's columns of booked time over the chosen day's events ([S-21836]).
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
- **[S-2700]** *(Its layout is its kind's since [S-17683].)* A calendar widget draws its own span at every size. The month and the week strip have the chosen
  day's events with them where the card has the room, the year what comes ([S-21821], [S-21834], [S-21836]).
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
- **[S-17685]** **Week** (`calendarWeek`): always its seven days from the week start or today (**Starts on**), today marked:
  seven day columns sharing the width, from where a chip reads ([S-17794]) to 192 each, all-day bars over the hours with
  the timed events ([S-11546]); the hours its rows to the card's foot ([S-17793]); six hours new: 728 × 270, least
  620 × 210. No style ([S-19201]). Tests `CalendarKindsTests.S17685_`, `CalendarSizingTests.S11546_S17685_`.
- **[S-19200]** **Week strip** (`calendarStrip`; WR-85, owner 2026-12-12: "the style right now gives what it shows, but it should say how it shows it",
  "Yes, both"): the week at a glance as a widget of its own: its seven days as columns of booked time over the chosen day's events ([S-21836]). Its config
  (`CalendarStripConfig`) shares the week's days with the week (`CalendarWeekDaysConfig`: `weekFrom`, **Starts on**, the week's span, paging, keys and
  links, the selected date published and followed). 350 × 230 new. Add places it after the Week; the gallery's Calendar & mail tab under the Month. No
  style. Tests `CalendarKindsTests.S19200_`, `CalendarSizingTests.S21820_`, `CalendarMenuTests.S19200_`, `CalendarHostTests.S19200_`.
- **[S-19201]** *(Retired: the week has the styles Tracks and Hours, [S-21890].)* **The week has no style** (WR-85): its columns are the week; `CalendarWeekConfig` is not `IStyled` and
  stores `weekFrom` alone. No migration (unreleased, [S-1050]): a stored week's `style` and `weekRows` are unknown keys,
  dropped loudly at load, so a week stored in the strip style loads as the columns. Tests `CalendarKindsTests.S19201_`,
  `CalendarHostTests.S19201_`.
- **[S-19202]** *(Retired: the day has one look, [S-21884].)* **The day's two styles stay looks** (WR-85 checked 2026-12-12): **List** and **Timeline** ([S-17686]) show
  the same content, every event of the one day with its all-day ones, as rows in time order or on its hours; only how
  differs, so the day keeps them as styles.
- **[S-17686]** *(Its styles retired: one look, [S-21884].)* **Day** (`calendarDay`): one day, today until paged. Styles **List** (a new one's: the day's events as the
  agenda's one-line rows, all-day first then by start, "+n" on the last row when more, the first row on the head's
  foot (30 under the card's top, a grid line) so a new one's last row ends on the card's foot, and a day of nothing its
  sentence as that first row, one of the list's items, [S-14260]; five rows new, [S-20045]: 300 × 180) and **Timeline** (the all-day band over the hours, [S-11543]). Tests `CalendarKindsTests.S17686_`,
  `CalendarSizingTests.S17686_`.
- **[S-17687]** **Year** (`calendarYear`): its small months, the room at the right empty ([S-21835]), under how far off the next trip, holiday or birthday
  is ([S-21834]); **Day numbers** its one line. 330 × 330 new. Test `CalendarKindsTests.S17687_`.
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
- **[S-20822]** **The hours give way in whole units.** A timeline's hours are whole ones, 30 at least, sharing its room: none is cut by the foot
  ([S-15671], [S-17793] before). Tests `CalendarSizingTests.S15671_S20822_`, `S17793_S20822_`.
- **[S-20823]** **The head gives way by its widest title** of the year in the language, never by the month on screen, so nothing
  comes or goes as the calendar pages: the search leaves first, then back and forward, then the head. A card 200 wide has them
  all beside the longest month. Test `CalendarFormsTests.S20823_`.
- **[S-20824]** *(Retired for the week: [S-21890], [S-21893].)* **A week shows its seven days at every size.** Its hours stand from days of 52 (400 wide), their labels "07" where
  the long ones would cost a day; a narrower or lower card is the strip over the chosen day's rows, and from eight hours of
  room under it that day's hours. Test `CalendarFormsTests.S20824_`.
- **[S-20825]** *(Retired 2026-12-23 by [S-21835].)*
- **[S-20826]** *(Retired 2026-12-24: a small card's words are its board's ([S-21883], [S-21895]) or its card's ([S-21820]).)*
- **[S-20827]** **A failed sync has its glyph on every card** but one of 20 x 20 or 40 x 20, in a place of its own that covers no
  day: under a head there ([S-20230]), whose buttons leave before it does and whose title shortens by its words ("December 2026", "Dec 2026", "Dec"), never by an ellipsis; on bare rows at the first one's end; on a month, a year or a strip in the corner their parts stand clear of, else
  in room those leave it at their end or top (`CalendarForms.MarkAt`); on a board from 100 x 100 at the end of its headline's line (`BoardSheet.Mark`), where nothing drawn meets it. Tests `BoardTests.S20827_`; without a card ([S-20055]) a board under 100 high keeps the form of its real height, a higher one gives its top and foot back (`BoardSheet.Over`), and no letters stand past the card: `BoardTests.S20827_a_low_transparent_`, `CalendarFormsTests.S20827_`.
  day: under a head there ([S-20230]); on bare rows at the first one's end; on a month, a year or a strip in the corner their parts stand clear of, else
  in room those leave it at their end or top (`CalendarForms.MarkAt`); on a board from 100 x 100 at the end of its headline's line (`BoardSheet.Mark`), where nothing drawn meets it. On a smaller board it has room at the end, or on top under 100 wide, and the board is laid in the rest (`BoardSheet.MarkIn`). Tests `BoardTests.S20827_`; without a card ([S-20055]) a board under 100 high keeps the form of its real height, a higher one gives its top and foot back (`BoardSheet.Over`), and no letters stand past the card: `BoardTests.S20827_a_low_transparent_`, `CalendarFormsTests.S20827_`.
- **[S-20828]** *(Retired 2026-12-24 by [S-21836] and [S-21890]: no calendar is a column of seven small days.)*
- **[S-20829]** *(Retired 2026-12-24: what a row shows at its width is the event row's rule, [S-21872].)*
- **[S-20833]** *(Retired 2026-12-24 by [S-21836].)*
- **[S-20834]** *(Retired 2026-12-24: the agenda's list scrolls, [S-21898].)*
- **[S-20835]** *(Retired 2026-12-23 by [S-21821].)*
- **[S-20836]** **What a small face says is whole**: a list of fewer rows than a new card's leaves out the day's events that are over; a
  timed block narrower than five letters is its colour alone, its time the span, else the start, else none; an empty day's
  sentence stands between two hours' lines, off the line of now, and in a card under 200 wide in place of the hours. Needs a
  manual pass (the views' measuring).
- **[S-20839]** **Growing a card never takes away** an event still to come or a part, wider, taller or both. The head
  stands only where the body under it says no less than it did alone (`CalendarForms.Need`). What each card says is its board's or its card's rule. Tests `CalendarCardsTests`, `BoardTests`.
- **[S-20930]** **The mark of a failed sync has a room of its own** beside a list without a head: the list is laid in what is left. Needs a manual pass.
- **[S-20931]** *(Retired 2026-12-23 by [S-21823].)*
- **[S-20932]** *(Retired 2026-12-24 with [S-20826]'s cells.)*
- **[S-20933]** *(Retired 2026-12-24: the agenda's list is one column, [S-21898]; the year's and the strip's lists are [S-21828]'s and [S-21829]'s.)*
- **[S-20934]** **Overlapping events carry their names** in a week as wide as a new one, longer as its days widen; under that a block
  with no room for three letters at 9 is its colour. Needs a manual pass (the view's measuring).
- **[S-20935]** **The chosen day's ring** stands inside its cell and the card's inset. Needs a manual pass.

## The boards of the day, the week and the small agenda (CAL-BOARDS)

Owner, 2026-12-23 (the redesign of what stands in the widgets): a calendar card answers one question. The day: what is left of today, and when am I
free? The week: when is there room? The agenda: what comes next? The event row, the track and the words are the shared ones (root SPEC, SCHEDULE).

- **[S-21880]** **A board is data.** `DayBoard`, `WeekBoard` and `AgendaBoard` say every part (text, fill, track, event row, a day's room) and its box in
  whole DIPs for any card; the view draws them and decides nothing. No text stands over another, no part leaves the card, in any box. A card says all that every smaller one inside it says, its title bar counted, and
  cuts nothing but names. Text steps are Caption,
  Body and Title, the sides 12. On a transparent card the board stands 12 over its sides, so its words reach the edges. Tests `BoardTests.S21880_`.
- **[S-21881]** **A wording is whole or a shorter one is said.** `BoardWords.Pick` takes the first that fits; the smallest cards end at the bare figure.
  A card's one line is Body, Caption under 24 high (`BoardSheet.Lone`), with the same words in both.
- **[S-21882]** **Rows under a picture are whole rows.** A heading never ends a column; where today does not fit and a line is free, "2 more today".
  A wide day with nothing to come keeps its track over the whole width: there is nothing to stand beside it.
- **[S-21883]** **The title bar** comes where the body under it still says all the card said without it, and where its date stands whole: over the day
  from 180 wide and 200 high (180 from 260 wide), over the week from 210 high (190 from 260 wide, 170 from 280). Its figure stands from 280 wide where
  title, arrows and search have their room beside its widest wording.
- **[S-21884]** **The day has one look** (`calendarDay`, 300 by 340 new): the headline over its field. Its List went: the agenda says the same rows with
  more facts. In a smaller card the headline over the day's track, under it today's rows and the coming days; from 640 wide what comes stands beside the field.
- **[S-21885]** The headline is "4 left today", "Done for today" or "Nothing today", of another day "3 events", its entries of whole days counted; under it
  "Free until 11:00, done at 16:30", on two lines under 260 wide, when the day is done "Tomorrow from 09:15". Another day has no next event. The title bar says
  "2h 45m to come".
- **[S-21886]** **The field**, from 300 by 270 without the title bar and at least 200 high: from the full hour of the first event to the full hour after the
  last, an hour at most 80 high. Over it stands what the next event's block has no room for: "in 18m · Room 4.12 · Ana Silva" and Join. The coming days take
  their room under it first. A block is at least 16 high; its colour bar has the true length. An event that runs into another steps in by 12, two that start
  together stand a line apart. Free time of half an hour or more is written where it is. An event from the night before does not pull the field to midnight.
  A day with more events than lines is its rows.
  The line of now leaves out the words it would run through (`BoardSheet.NowLine`): a name with a line through it reads as called off.
- **[S-21887]** The day asks for the day after it too, and for the six after it where its card lists them (640 wide or 300 high).
- **[S-21890]** **The week has two styles**: **Tracks** (new, 300 by 230: each day a track over the same hours, its booked time at the right) and **Hours**
  (770 by 430). A week saved before is its tracks.
- **[S-21891]** The title bar says the span with its month once ("Dec 20 – 26") and "5h 15m to come", before it the first overlap still to come,
  "Overlap Thu 14:30", in the attention colour, where both fit. Where the title bar has no room for the figure the board says it.
- **[S-21889]** **Too narrow for the days' letters** the week says its figure and draws today's track under its name (100 to 199 wide, under 180 high). From
  200 by 90 the seven tracks stand beside the figure, a letter before each; from 100 wide and 180 high a day is a line with its hours, its track under it.
- **[S-21892]** Names under the tracks from 380 wide where a day has 34 (from 180 wide in a card of 406; beside them in a low card from 700 wide), none with its time, which the
  track tells: whole names; on a day too full what is there every day at the same time leaves first, then the last, counted "+2". In a taller card whole
  days stand as rows under the week, the next event among them; a listed day has no names under its track. A today with nothing timed to come is not listed and keeps its names. Test `S21880_a_card_says_…`.
  Where the days stand too close for it, today is strong without its pill, so the mark of now never meets it.
  In a card where a day's name stands over its track the mark of now keeps to the track: it never runs into a day's name, number, pill or hours.
- **[S-21893]** **The hours**, from 770 wide and 320 high without the title bar (in a smaller card the tracks): from the first event's hour, 32 to 80 high; today and
  a day with an overlap 1.4 wide, a past day 0.75. Each day's head says its booked time, the last line the next event, from 440 high on three lines with Join. What starts below the foot is counted: "+1 later".
  A whole day's name too long for its line takes a second one where the day has nothing booked.
- **[S-21895]** **The agenda** (300 by 230 new) is its list from 180 by 90. Smaller: "in 18m", its time, its name; at 20 by 20 "18′",
  on the least step (9) where a larger widget scale leaves it no room, never cut and never without its unit: where not even that fits, the event's colour stands alone.
  What a small card says of how long until and of the name, every larger one says: where one line has no room for both, they stand on two, from 40 high.
  With nothing in all its days it says so in every size as every widget does, in the message ("Nothing coming up", shorter "Nothing"), one wording and one look.
  In 20 by 20 an event that runs is "now", or "0′" where a language's word has no room. The one row from 180 wide takes a second line for its name.
- **[S-21898]** **The agenda's list** (`AgendaLines` on the item base, `ItemList`) scrolls, one column at every width, and every event is an item of the lists' (focus, menu,
  keys), in Compact, Dense (new) or Regular: 30, 40, 60 high, the next event too. Today has no heading, every later day has one (30 high); from 360 high the free
  time between today's events stands between them ("45m free", 20 high, no item). With nothing left today the first heading is "Nothing until Thu, Dec 24".
  Back and forward go to the first item of the day before and after (from the middle of a day back is its own first). A search's finds stand in the same list, today's under its
  heading too. Join, on the row and in its menu, opens the meeting; a double-click opens the event. A new one stands five items: 300 by 180, 230 or 330. A day selected on the view takes the list to its first item, or the first after it ([S-3622]).
- **[S-21896]** Its title bar says the day, "Today, Dec 23", and "**4 left** · 2h 45m".

## The month, the year and the week strip (CAL-CARDS)

Owner, 2026-12-23 (WR-171, WR-172): the layout and the contents inside the widgets are drawn anew. Each of the three is one card that says one thing at
every size; where its parts stand is one pure rule by the card's size (`MonthCard`, `YearCard`, `StripCard`), in whole DIPs, no two parts on each other.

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
  left", in the current year, "Week 52" where that is all there is room for), the strip's booked hours ("12h booked"). From 280 wide, where title, arrows and search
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
- **[S-21832]** **It asks for the days it speaks of**: the month and the year for 120 days from today besides those on view, the strip for 14; paged
  past those, or into the past, for the days on view alone. Tests `ComingRulesTests.S21832_`.
- **[S-21834]** **The year leads with the next trip, holiday or birthday**: how far off it is, its name and its days, over the small months. From 600 wide
  a list stands beside them: what comes after it, then what is over; it neither moves nor resizes the months. A narrower card has the next ones under them once all twelve stand. A year gone by
  leads with what it ended on. With nothing to come it says so, and the days left in the year where its
  title bar does not. A figure never stands without its unit ("1d"); a box too small for it says today's date. A card of one line says the name where it
  stands whole with its first day, else the day alone. Tests `CalendarCardsTests.S21834_`.
- **[S-21835]** **The year's months are blocks of one size**, whole ones, the room at the right empty (owner, 2026-11-23: "Fixed size, gap at right"): four a line
  at most, lines of equal length where all twelve stand. A card that holds fewer shows those up to today's month. The days are squares ([S-21824]) or, with Day numbers,
  numbers where one such month stands whole. Tests `CalendarCardsTests.S21835_`.
- **[S-21836]** **The week strip is seven columns as high as their days are booked**, the busiest filling its column, parted by the calendars in their colours, under their
  weekdays, numbers and hours ("3h", "free", "all day"; only today's where the seven do not stand). A day an event lasts whole is tinted in its colour. Under or, from 720 wide,
  beside them the chosen day's events ([S-21828]); a click on a day chooses it. Today's hours
  or "free" stand once: with nothing to list for today no line says so again. A smaller card says today's booked hours, with the columns as soon as
  they stand. Tests `CalendarCardsTests.S21836_`.
- **[S-21837]** **Every time and length in their sentences is the app's one wording** (`CardWords` over [S-21864]): "3h today", "12h booked", "Next at 11:00 AM".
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
