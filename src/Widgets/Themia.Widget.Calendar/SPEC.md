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
config), `MonthLayout.cs` (the month's cells, numbers and dots), `MonthPlan.cs` (the month with titles' weeks, lines and "+k more", pure),
`CalendarFind.cs` (what the head's search finds, pure),
`CalendarMenu.cs` (its properties-menu lines: the SDK's calendar lines and the style's own), `Preview/` (Debug renders:
`--state sample|selected|linked|days|stale|empty|titles|search|searching|searchClosed|noAccount`), `Localization/Locales/` (its own `CalendarStr`, 30
languages). Tests: the rules' are Core's; the config's are the module host's (`CalendarHostTests`,
`OfficeConfigTests`); the agenda's items (and the narrow week's rows) are `Tests/AgendaSpecTests.cs`; the week's fit is Core's `CalendarFitTests`; the menu's `Tests/CalendarMenuTests.cs`; the sizes'
`Tests/CalendarSizingTests.cs`; the month with titles' `Tests/MonthPlanTests.cs`; the month's cells
`Tests/MonthLayoutTests.cs`; the search `Tests/CalendarFindTests.cs`; the kinds' spans `Tests/CalendarKindsTests.cs`; what a
card shows at its size (`CalendarForms.cs`, `EventCells.cs`, `CalendarView.Small.cs`) `Tests/CalendarFormsTests.cs`.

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
  A stored `rows` or `weekRows` is an unknown key, dropped on load; the card keeps its size. Tests `CalendarMenuTests.S11545_S19200_S20045_`,
  `CalendarHostTests.S14502_`.
- **[S-11540]** **Agenda**: six rows new ([S-20045]) and `Lines` (1, a new one, or 2: the span,
  where and who on the second) on the kit's rows contract ([S-2440], `IKitRows`; the schedule look's
  rows, [S-11541]): its natural height is its rows at their optimal, 260..520 wide (a new one 300); the card shows the rows it reaches at their one size, and a resize stores none ([S-14500], [S-14502], [S-14810]);
  one column at every width, the pages holding the rows the card holds (a day's heading takes a row). Its Layout lines add Lines after the range and the count.
- **[S-11542]** **Year**: twelve months, a square a day (8; a new one's) or, with **Day numbers** on (its
  part `dayNumbers`, hidden on a new card, in the Details card, [S-19003]), the day numbers under the weekday letters (a Caption line a day): natural (and
  least) 4 × 3 months' cells, 320 × 240 and 520 × 450 (`CalendarSizing.Year`, `YearCell`, `YearSizing`). The card's size
  is the user's (owner, 2026-11-20: "the size should not be settable, it is set by the size of the widget"; the old Size
  line, [S-2449], is gone): a larger card draws the twelve months larger ([S-15672]). Tests `CalendarSizingTests.S11542_`.
- **[S-15672]** *(Replaced by [S-15780]: the year's months shared the card and grew with it, which WR-4 and WR-6 do not
  allow a repeated item; WR-9's "grid of the card" is the month's alone.)*
- **[S-15780]** **The year's months and the week strip's days keep their one size** (docs/WIDGET-RULES.md WR-4: "they
  should just keep their size and the last item will be cutoff to some extent then"; WR-6; WR-9: the month alone is a grid
  of the card). A year's month is a cell of one size at every size of the card: its small month and the 8 round it
  (`YearPad`) in whole grid cells (`CalendarSizing.YearCell`, 80 × 80 with squares, 130 × 150 with numbers), the small
  month at its own size centred in it; from the card's top edge (under a state's row, right under it) the cells touch
  from its left edge, as many a line as the width reaches (1..12, the last cut by its right edge, `YearCells` over
  `ItemSize.Cells`), the months in reading order on as many lines as they take, the last line the card reaches cut by
  its foot, the room past the twelfth empty. The week strip's days are columns of 40 in whole cells from the card's left
  edge, every day the width reaches (1..14, `WeekDaysIn`), the last cut by its right edge; a new strip is seven days,
  280. Before, the months shared the card (80 to 173 wide) and the strip's days shared its width (43 to 64). Tests
  `CalendarSizingTests.S15780_`, `S11545_`.
- **[S-11543]** *(Retired for the day: its field, [S-21886].)* **Day**: its **hours** (4..24, a new one 8; the card's height, no line, none stored: as many as the
  card reaches at an hour's optimal, `CalendarSizing.HoursIn`, [S-14502]), an hour a 28 row at its optimal, under one
  band line for the all-day items (its item's bar, or chips shared among several, "+N"; a day without
  gives that line to its hours): the band's row (12 + its line and 4) + the hours, 240..480 wide (a new one
  300). The hours are the wanted day (07-22 widened to its
  events) where it is no longer, else that many from just before the next event or now
  (`CalendarFit.HoursOf`).
- **[S-15671]** *(Retired: the day's field, [S-21886].)* *(The last hour is no longer cut by the foot: [S-20822].)* **The day's hours are its items** (docs/WIDGET-RULES.md WR-3..WR-6; owner, 2026-11-20: "they should just
  keep their size and the last item will be cutoff to some extent then"): from the card's top edge (under a state's row,
  right under it) the band's row when the day has all-day items (`CalendarSizing.DayBandRow`: the inset, its line and 4,
  from edge to edge, the line in the inset and the gutter as its padding), then the hours, each a row of the hour's one
  fixed size from the card's left edge to its right (`CalendarSizing.DayHours`), its label centred in it in the gutter
  and a hairline at its top across the timeline (none on the card's top edge), touching, every hour the card reaches,
  the last cut by its foot; a card taller than a day's 24 leaves the room under the last empty. The events stand over
  the rows on the timeline at their times. Tests `CalendarSizingTests.S15671_`.
- **[S-11544]** **Month**: six weeks always (the month's and the next days', dimmed), so every month is
  one height; **Events as** Dots (a new one's: a 28 cell, the number over its dots; the head, the weekday
  line and six weeks at their optimal, every cell between, the weeks and the columns stretched to fill the card, 280
  wide new, [S-14101], [S-14500]) or
  Titles ([S-11547]). The weeks fill the
  content edge to edge, the first week under the weekday line and the last week's marks on the foot's inset ([S-12400], [S-12807]): a box taller than their cells spaces the weeks evenly (the month is a grid of the card, not a list: it keeps filling it under [S-14810], WR-9).
  The day readout a narrow month fell back to is gone.
- **[S-11547]** **Month with titles** (owner request 2026-11-15: "a size where he actually shows the
  events", Outlook's and Windows' month view): each day cell its number over its **events a day** (1..6, a
  new one 3; the card's height, no line) chip lines, 20 each (`MonthPlan`, `CalendarFit.Bars`): a span
  (all-day, several days, an overnight train, a birthday) one bar on the chip fill across its days,
  its calendar's colour as the 2 px bar at its start, squared off where it runs on into the next week's
  row; a meeting a line on no fill, its calendar's dot, its start (from a 100 column) and its title,
  trimmed. A day with more items than lines says "+k more" on its number's line ("+k" under an 80
  column), the whole day on hover. The days around the month carry their events too (the month fetches
  all six weeks, [S-568]), dimmed as their numbers are: a chip wholly on them in tertiary text
  (`MonthPlan.Dimmed`), a span reaching into the month not. Today keeps its accent pill, the selected day its fill; a hairline
  parts the weeks. Seven columns from where a chip reads ([S-17794], 560 wide at least) to 180 (a new one 130);
  the height is the head, the weekday line and six times (4 + the number's 16 + the lines' 20
  each), every part whole grid cells ([S-14101]),
  the chip lines are what a week holds ([S-14502]). Debug render:
  `--style month --state titles` (the sample in this look, at its own min, natural and max).
- **[S-14101]** **The month fills its card and keeps its dots longer** (owner, 2026-11-20: "the calendar does not
  always stretch the contents to the top and bottom although it would be easily possible."; "the calendar shows the
  individual events too early, the items should stay small for a little longer."). The card takes every grid cell
  ([S-14500], `CalendarSizing.MonthSizing` over `MonthOver`: the head and the weekday
  line, each whole cells as `MonthLayouts.Plan` lays them); its seven columns share the width and its six weeks the
  height under `MonthOver` evenly on whole device pixels, so at every size the weeks fill the card from under the
  weekday line to its foot, alike, none left over;
  A dots month's cell shows its day's events as chips only once it holds two chip lines under its number in a column
  where a chip's title reads, 56 ([S-15782], `MonthChipRoom.Dots`; before, one chip line in a column of
  44 turned a 40-tall cell into chips of four letters); a month with titles, chosen, shows them from one chip line in its
  least column of 56 (`MonthChipRoom.Titles`).
  Tests `MonthLayoutTests.S14101_`.
- **[S-15782]** **Bigger numbers, chips once a cell clearly holds them** (WR-9: "Bigger numbers too"; "A day cell keeps
  its small marks until it clearly holds a readable chip line"): a day's number grows with its cell until what the chips
  or dots leave of its height or its two figures across the column inside the cell's 4 stop it
  (`MonthLayouts.NumberFits`: figures of 0.56 em; at most a line of 64), no longer at half the column's width (a 520 × 600
  month's '1' stood 19 DIP tall in a 97 DIP week); a dots month shows chips from two chip lines in a column of 56, where a
  month with titles reads them (one more line than a month with titles: the "little longer"), no longer from 80 (a 74 wide
  cell with room for four chip lines showed dots). Tests `MonthLayoutTests.S15782_`, `S14101_S15782_`.
- **[S-15789]** **The day's band is an hour's size; a list's least is one item** (WR-6, WR-14): the day's all-day band row is
  an hour row's one size (30 on the default grid, its line centred in it, `DayBandRow`), so the hours under it stand on
  the grid (before: 44, every hour at 44 + 30k); the day's least is its band and one hour (the hours every one the card
  reaches, at least one), the year's one month's cell (80 × 80; two cells across for its line, [S-17795]).
- **[S-15791]** **The event pointed at elsewhere is the one lit** (WR-13): every part of the calendar dims while an event it
  draws is pointed at in another widget, the parts drawn before that event's too (they had been drawn whole while it was
  not yet drawn: the 22nd's Standup, days 1..21), a birthday's chip with them (`LinkOther`); a dots month's dots are their
  events' marks (`LinkEvent`), the event's dot whole and every other dot dimmed, so the small month lights it too.
- **[S-15792]** *(Retired by [S-17681]: a dots month never turns to chips.)* **Chips only where they clearly read** (WR-9: "A day cell keeps its small marks until it clearly holds a
  readable chip line"; replaces [S-15782]'s 56, which a second audit read as too early, titles of three to six
  letters): a dots month shows chips from two chip lines in a column of 100 (`CalendarFit.ChipTimeFrom`: a chip's start
  and a title of words), a month with titles from one line in that column; narrower, both keep their dots. Tests
  `MonthLayoutTests.S14101_S15792_`.
- **[S-15794]** **A larger card never draws smaller numbers** (WR-9: "Bigger numbers too"; a regression of [S-15792] and
  [S-15782] the third audit measured: 300 × 220 drew 9 DIP numbers against 12 at 300 × 210, a month with titles 9 at
  700 × 510 against 13.5 at 392 × 270): a day's dots stand in its cell's foot padding under the number's line, so a cell
  with dots draws its number as large as one without; with chips the number takes what the chip lines the cell must
  show leave of its row, up to a line of 32 (`MonthLayouts.MostChipNumberLine`), and more chip lines only past that.
  Within a face the number line never shrinks as the card grows. Tests `MonthLayoutTests.S15794_`, `CalendarSizingTests.S11547_`.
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
  (`CalendarFit.ChipReadsFrom`: a start and about ten letters of a title in Caption; at 100 a chip read "09:00 Stand…"),
  its dots narrower; a new month with titles is 130 a column. Test `MonthLayoutTests.S16448_`.
- **[S-16449]** **A day's marks stand whole in its cell** (WR-9; the least month, 160 × 210, cut its dots in half at both
  edges of a 22.7 column and today's disc flat with "23" past it): as many dots a line as stand whole in the cell's padding,
  the "more" dot among them (`MonthLayouts.DotSlots`); today's pill may reach into the cell's side padding (a fill, never
  text), at most the column wide, so it holds its figures whole. Test `MonthLayoutTests.S16449_`.
- **[S-16443]** *(Retired by [S-20230]: the state stands in the head, over every face alike.)* **The period's line carries the state from the first draw** (WR-9, WR-10): whether the line or the kit's
  status shows a stale sync's problem glyph is decided before the face is laid, so the month's weekday heads never leave
  room for a glyph that stands on the line (on the first draw they did: at 330 × 210 "Sa" stood 13.7 off its column and
  the heads shortened to "S M"; at 160 × 210 the Saturday head was dropped).
- **[S-16444]** *(Retired by [S-20230]: the head is the card's top row; `ToolLine.InkOnTop` is gone with the line.)* **The period's line inks from the card's inset** (WR-1: "there should not be a space at the top"): the
  line is drawn raised by the room over its first ink (`ToolLine.InkOnTop`: the arrows' glyphs, or the period's capitals
  where the arrows gave way), so a week strip 40 wide no longer stood its title's capitals 18 down.
- **[S-15798]** **The month's least is where its numbers still read** (WR-14: "sized down to where its smallest text is
  still read"): a dots month goes down to a Caption number line of 16 in its cell's 4 over and under, six weeks under the
  weekday line (180 tall), in columns its two figures fit across (160 wide), no longer 260 × 210. Tests
  `MonthLayoutTests.S15798_`.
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
- **[S-11545]** **The week strip** (`calendarStrip`, [S-19200]; the week's day strip it was): a row of day items on the card's top edge (WR-1..WR-3,
  [S-12815]): the days stand from its left edge at their one column ([S-15780]), touching, each its
  head (its weekday, its number) at the card's inset over the room its marks take at most ([S-2282]: three, then "+n");
  the strip's band ends on a grid line (`CalendarSizing.StripBand`, 100 on the default grid) and the chosen day's
  rows (three in a new one, [S-20045]) stand right under it as the agenda's one-line rows ([S-2285]), the last cut
  by the card's foot: one height for the config, a 40 column a day at its optimal (a new one's seven days 280), as many
  days as the card's width reaches, the last cut by its right edge, and the rows its height reaches ([S-14410], [S-14502]: none stored by a
  resize). Under a state's row the strip starts right under it. Before, the strip stood in the inset with 8 under it,
  its first row 40 DIP under the last ink over it.
- **[S-11546]** *(Retired: the week's hours, [S-21893].)* *(Since [S-17685] this is the Week's Columns style, a new one's; no Titles switch.)* **Titles in the week** (a Style switch, off by default): the columns hold their events'
  titles, each 96 wide at least ([S-2281]), so a new card is the days × 96 + the hours' labels (44) + the inset wide;
  one band line of all-day bars over an hour grid of its **hours** (4..16, a new one 8); the days are what the card's
  width holds and the hours what its height holds, stretched to fill it ([S-14410], [S-14502]: no line sets either and
  a resize stores neither). The per-column chip lists the week drew between the two looks are gone.

- **[S-3650]** The agenda is the kit's paged list ([S-7035], [S-7036]): `AgendaSpec` gives its spec
  (the schedule look on the family's rows, two columns at most) and an agenda row as a kit item: its
  day group (the selected day's heading primary, [S-3622]), an
  event's part on the day ("All day" between a long event's first and last day, "Now" in the strong
  step while it is under way, start over end, the span for a narrow row), where and who, the
  calendar's colour (a 2 px bar) when colours show; a birthday its gift (neutral: not a state), its
  name and "Birthday". The view pages it with the head's back and forward ([S-20231]) and the keys and hooks each event's row for its
  tooltip, its links across widgets and the click that opens it.
- **[S-16457]** **The agenda's first line is its first day's heading at every height** (WR-4: the items stand from the top
  in one order, only the last cut; the fourth audit of 2026-11-23: "Today · Mon, Nov 23" headed the agenda at 300 × 140 and
  was gone at 300 × 130, "Mia Chen" first): the kit's paged list puts every page's first group's heading over its rows
  however short the card ([S-7035]; [S-1267]'s dropped "Today" retired). Test `CalendarFitTests.S16457_`.
- **[S-16458]** **An agenda with nothing in its whole range shows the message base** (WR-46: "A list with nothing to show shows that
  base design too"): "No upcoming events." stacked and centred under the head (`MessageView`, as an empty day's list and week strip), never
  a heading over a "No events" row (what it drew until 2026-12-23, by WR-10). The first load says "Loading…" there, not that nothing is coming. Render
  `--state empty`.
- **[S-3651]** The calendar's one stale rule ([S-7042]): each account whose last sync could not improve
  on the events held is a kit outcome (the office feed's, `OfficeScreens.Outcomes`, [S-7077]: its label, its problem in the kit's
  failure vocabulary, `SyncProblems.ToFetchStatus`, when its events are from); the problem
  glyph and the ring stand in the head before its search icon in every kind (`KitStatus`, [S-20230]); the card menu's Refresh line says the age of the oldest copy.
- **[S-3652]** The agenda's one open gesture ([S-7065]): a click focuses a row (the ring), a
  double-click or Enter opens its event where it lives ([S-1268]); a row's menu offers Open; a birthday
  or an event with nowhere to open offers nothing. Its cursor keys are its kit list's (Up, Down, End,
  Enter, the Menu key; with nothing focused a key lands on the page on screen, and the cursor turns
  the page with it); Left, Right, Page Up and Page Down page, Home goes to today, Escape lets the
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
  **Agenda events** (1 to 100, asked for as text, [S-3726]), Lines ([S-11540]); the month's Events as
  ([S-11544]); the year's Day numbers ([S-11542]); the week and the week strip
  their **Starts on**. A day's and a week's hours, a week's days and a month day's events are the card's
  ([S-14410]): no line. Then the calendar widgets'
  **Accounts** block, each account's **Calendars** under it (`OfficeMenuLines.CalendarAccounts`, [S-561], [S-20030]) and, after a divider,
  **Show contact birthdays**, offered only while a chosen account has contacts to read them from
  (`OfficeMenuLines.OffersBirthdays`, [S-575], [S-6070]: a CalDAV calendar has no address book, and
  with no account there is nothing to read). A style laid out in weeks (month, week, year) follows
  ⚙ › Language & region's **Start of week**, no link row ([S-3590], [S-3749]).

- **[S-1265]** Week columns ≥64 px spell the weekday. *(Its chips' start–end retired with the per-column lists, [S-11546].)*
- **[S-2281]** The week's days are drawn by two kinds ([S-19200], [S-19201]; the column width
  no longer decides): titles in the week, its columns at least 96 (`WeekTitlesFrom`), the band and the
  hour grid ([S-2704]), nothing chosen and no rows under it; or the day strip, its columns' marks
  ([S-2282]) and the chosen day's events as rows under the week ([S-2285]).
- **[S-2282]** A narrow column's marks (`CalendarFit.Marks`, `MarksHeight`): under the day's number,
  one per item of the day (birthdays, then all-day events, then timed ones by start, [S-570]), each a
  round bar a track (`FamilyShape.Track`) high, the column's width less the family's 4 either side, 4
  apart, in its calendar's colour (a birthday's tertiary, the accent with colours off); at most three,
  then "+n" in Caption, tertiary. The head and its marks take the click that chooses the day and list
  the day on hover. Today keeps the accent disc on its number.
- **[S-2283]** *(Retired by [S-11545]: the strip and the rows are the config's, one height.)*
- **[S-2284]** The chosen day (`CalendarFit.ChosenDay`) is the selected day ([S-3620]) while it is in
  the week, else today while the week holds it, else the week's first day; its column head stands on
  the selection fill (the item layer's selected chip). A click on a day's head or marks selects it (a
  click on the selection lets it go, back to today), Up and Down move it a week ([S-1269]), Escape lets
  it go, Enter opens its first event. The head's two arrows page the week.
- **[S-2285]** The chosen day's rows are the agenda's ([S-3650]: one row path, the view's one kit
  list, `AgendaSpec.DayRow`): the calendar's colour bar as the lead (a birthday's gift), the title,
  the start ("All day") as the value; one line a row; in no group, so no day heading ([S-2280]); the
  config's rows ([S-11545]), the rest on the day head's hover. A day with nothing says "No events today" (another day "No events") in the Status
  block's row ([S-6714]).
- **[S-1269]** Keys (classic S-31..34) reach `CalendarView.HandleKey(WidgetKey)` through the lease
  ([S-806]); the map is [S-2710]. Up/Down move the cursor day a week in the month (outlined) and the
  week (its column head underlined, or on the selection fill in a narrow week, [S-2284]); Escape lets it go. The cursor day is the selected day, shared
  with the view's other calendars and kept across pages ([S-3624]).
- **[S-2700]** *(Its layout is its kind's since [S-17683].)* A calendar widget draws only its own layout (month, week, day, year or agenda: its
  style, [S-3640]), at every size. No size swaps it for another layout, adds an agenda beside a
  month, or shows a single "next event" instead; what each layout shows is its config's
  ([S-11540]..[S-11546]).
- **[S-2706]** Day: the all-day band's shared line ([S-2718]) splits its width in chips of at least
  56 px, the rest "+N" (on hover); a day with nothing says "No events today".
- **[S-2708]** Month names in the year follow the small month's width: "September", "Sep", "S"
  (`LocaleFormat.MonthName`); the current month's in the accent.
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
  while it shows (`HeadLayout.Over` in `CalendarSizing.Sizing`, 30, the period's line took 40): the month is 160 × 230 at least and 300 × 230 new, the agenda
  90 at least and 210 new (it had no line: 60 and 180), every other kind 10 lower than it was. The head and the body are
  laid by the head base's container (`HeadFrame`, root [S-20290]), so it stands at the top, at the bottom or not at all as the user says; a state's panel stands beside the head (`HeadFrame.Message`). A card placed before
  keeps its size: its content gains the 10, an agenda's loses the head's 30. Tests `CalendarSizingTests.S20230_`.
- **[S-20298]** **Rolled up** (root [S-20160]) a calendar says how many events today has, a glyph and the number (its tip "3 events
  today"): events alone, birthdays not counted, the ones already over counted. Only today's events that are loaded can be counted, so a calendar
  paged to days without today says nothing. Back and forward go with the body. It keeps its period and its drawing while rolled up.
  With the title bar hidden there are no arrows: the keys and the card menu's Today page it.
- **[S-20231]** **Back and forward are the head's buttons**, before the search icon: a pair ([S-16232]), there in every
  kind and among a search's finds at every size of the card (WR-18: how many pages there are follows the card's size, so an arrow that came
  with a second page came and went with it). A period always steps both ways; on the agenda and among finds an arrow with no page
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
  where it lives); its keys and its pages are the agenda's. Nothing found says "Nothing matches."; ending the search brings the
  kind's own face back. Tests `CalendarFindTests.S20232_`; renders `--state search|searching|searchClosed`.

## The calendars by timespan (CAL-SPANS)

Owner, 2026-12-08 (docs/WIDGET-RULES.md, "Calendars by timespan; no week planner"): "there should be different calendar
widgets for the different timespans, one should be for the day, week, month, and also for the year."; "the week planner
should be removed"; WR-20: "calendar dots intersect the text, this should not be".

- **[S-17680]** **A day's dots never touch its number** (WR-20): a dots month's cell holds its number's line from its top
  padding and, under it, a gap of 2 and the dots' own room (`MonthLayouts.DotCellOf`, `DotGap`, `DotRoom`), on every day
  whether it has events or not, inside the cell's padding; the number takes what the row leaves of that (16..64). The
  month's least is six weeks of that cell (`LeastDotRow`, 30): 160 × 230. Test `MonthLayoutTests.S17680_` (the boxes
  apart at the least, natural, max and forty sizes between).
- **[S-17681]** *(From its least cell up: under it [S-20822].)* **A month keeps its face at every size** (WR-18): Dots always draws dots (the number alone on a day with
  nothing), Events always draws its lines; no size switches one for the other ([S-15792] and [S-16448]'s switch retired).
  Test `MonthLayoutTests.S17681_`.
- **[S-17683]** **Six kinds, one family** (`[assembly: ThemiaWidgetFamily]`, `CalendarKindModule`): each kind its config
  (`CalendarKindConfig`: accounts, calendars, colours, birthdays, the Set up row) with its own styles and settings, one
  view (`CalendarView`, by `Layout`), the same links, providers, opening and menu lines (`CalendarMenu`); the accounts are
  the shared `calendarAccounts` setting of every kind ([S-11750]). Add places Calendar & mail, row one: Month, Week, Week strip,
  Day, Year, Agenda. Stored shapes changed in place (no conversion: owner, 2026-12-08, "you dont have to keep backwards
  compatibility"); a `calendar` stored with another span's style loads as a month, its unknown keys dropped loudly.
  Test `OfficeConfigTests.S17683_`.
- **[S-17684]** **Month** (`calendar`, 300 × 230 new): styles **Dots** (stored `month`, a new one's) and **Events** (each
  day's events as lines: a span a bar, a meeting its colour mark, start and title cut with an ellipsis, "+k more" when
  more than its lines, [S-11547]; 910 × 530 new). No line of its own. Tests `CalendarMenuTests.S17684_`,
  `OfficeConfigTests.S17684_`, `CalendarKindsTests.S17684_`, `MonthPlanTests`.
- **[S-17685]** **Week** (`calendarWeek`): always its seven days from the week start or today (**Starts on**), today marked:
  seven day columns sharing the width, from where a chip reads ([S-17794]) to 192 each, all-day bars over the hours with
  the timed events ([S-11546]); the hours its rows to the card's foot ([S-17793]); six hours new: 728 × 270, least
  620 × 210. No style ([S-19201]). Tests `CalendarKindsTests.S17685_`, `CalendarSizingTests.S11546_S17685_`.
- **[S-19200]** **Week strip** (`calendarStrip`, "The week's days at a glance, the chosen day's events under them"; WR-85,
  owner 2026-12-12: "the style right now gives what it shows, but it should say how it shows it", "Yes, both"): the
  week's Strip style it was, a widget of its own because it shows other content than the columns (the chosen day's
  events, not the week's). Its config (`CalendarStripConfig`) shares the week's days with the week
  (`CalendarWeekDaysConfig`: `weekFrom`, **Starts on**, the week's span, paging, keys and links, the selected date
  published and followed); its face is [S-11545] unchanged (the seven
  days' heads and marks sharing the width, the chosen day's rows under them), 280 × 220 new, 40 a column least, 120 at
  its largest. Add places it after the Week; the gallery's Calendar & mail tab under the Month. No style. Tests
  `CalendarKindsTests.S19200_`, `CalendarSizingTests.S11545_S19200_`, `CalendarMenuTests.S11545_S19200_`,
  `CalendarHostTests.S19200_`.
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
- **[S-17687]** **Year** (`calendarYear`): its twelve months at their one cell size, the room at the right empty
  ([S-15780], [S-16438]); **Day numbers** its one line. 320 × 270 new. Test `CalendarKindsTests.S17687_`.
- **[S-17688]** **Agenda** (`calendarAgenda`): what is coming up by day ([S-3636], [S-3650], [S-11540]), a kind of its own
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
- **[S-17794]** **A chip line only where it reads** (WR-9: "A day cell keeps its small marks until it clearly holds a readable
  chip line"): readable is one rule, `CalendarSizing.ChipReadsColumn`: the widest chip's chrome (`ChipChrome`, 24: its 4 from
  the day's edges, its padding, a dot and its 4) and eight Caption letters of its title (`ChipReadsLetters`, a word:
  "Standup", "Brunch w"). The faces whose cells are chips at every size, the month with titles and the week with columns,
  keep their chips at every size (WR-18, [S-17681]: no size turns them into marks), so their least column is that width:
  the month with titles 560 wide at least (was 392, where chips read "Bru…", "Sta…"), the week 620 (was 410, "Spri…",
  "Desi…"). Tests `CalendarSizingTests.S17794_`, `S11547_S17794_`.
- **[S-17795]** **The year's head reads at its least; its days light** (WR-14, WR-13): the year's least width is never
  under what its head needs to hold the year's four figures, both arrows and the search icon (`YearHeadWidth`, 140: at
  one month's cell, 80, it read "2…" between the arrows): two squares' months, 160, to the card's right edge, or
  one numbers' month, 130 of the 140. What acts on a click
  in the year is a day (it selects it, [S-3620]): a plain day lights under the pointer, a number with the row's hover
  fill, a square with the item layer's chip hover ([S-11923]); today and a day in its event's colour keep their face; a
  month's cell, its
  name and the room round its small month do nothing on a click and light nothing. Test `CalendarSizingTests.S11542_S15672_`.
- **[S-17796]** **The agenda's least is its first item; its state's glyph stands in the heading row** (WR-14: "a list's least
  is one item"; WR-20): the agenda's least height is the first day's heading and one event's row (60 with one-line rows)
  under the head, 90; a stale sync's warning stands in the head ([S-20230]), the heading row whole. Test
  `CalendarSizingTests.S11540_S14500_S17796_`.

## Every size ([S-20600])

- **[S-20820]** **A calendar's forms** (WR-156, WR-157; `CalendarForms`, over `FormFit`): the kind's face under its head; the face
  alone from the card's top edge; the week as a row ([S-20821]) or a column ([S-20828]) of its seven days (the month, the
  week, the strip, the year); one day, or the next events ([S-20826]). A face is items of one size, never scaled, so a form's
  need is the least card that holds one unit of it whole: a month of its six weeks, one of the year's months (80 x 80), five
  hours, the strip's band; rows of events stand from a new card's height ([S-20839]). Every larger card holds a smaller one's form, so growing a card never takes
  anything away. Tests `CalendarFormsTests.S20820_`.
- **[S-20821]** **A day in a cell** (`CalendarForms.CellOf`): its weekday over its number over its dots; the three beside each other
  in a low wide cell; the weekday beside or over the number; the number alone. The seven cells of a week are alike, today's
  number in its pill, the selected day ringed; a day alone in its card grows to 24. A larger cell never loses a part or draws
  a smaller number, no text is under 9. A tap on a day selects it as in the month. Tests `CalendarFormsTests.S20821_`.
- **[S-20822]** **The month and the hours give way in whole units.** A dots month is its six weeks at every size: under rows of
  20 its dots leave, then its weekday letters; a number never shrinks as its card grows. An events month shows its six weeks
  of lines, in columns of 72 at least, about five letters of a title, their times from 120; a smaller one is the dots
  month. The dots stand right under their number and clear of the next day's. A dots month taller than its numbers can use
  (they fill their columns) gives the rest, at most half, to the chosen day's events (today's without one), three rows at
  least. A timeline's hours are whole ones, 30 at least, sharing its room: none is cut by the foot ([S-15671], [S-17793]
  before). Tests `MonthLayoutTests.S20822_`, `CalendarSizingTests.S15671_S20822_`, `S17793_S20822_`.
- **[S-20823]** **The head gives way by its widest title** of the year in the language, never by the month on screen, so nothing
  comes or goes as the calendar pages: the search leaves first, then back and forward, then the head. A card 200 wide has them
  all beside the longest month. Test `CalendarFormsTests.S20823_`.
- **[S-20824]** *(Retired for the week: [S-21890], [S-21893].)* **A week shows its seven days at every size.** Its hours stand from days of 52 (400 wide), their labels "07" where
  the long ones would cost a day; a narrower or lower card is the strip over the chosen day's rows, and from eight hours of
  room under it that day's hours. Test `CalendarFormsTests.S20824_`.
- **[S-20825]** **A small year** shows whole lines of its months, today's among them, never the first months of the year cut; its
  day numbers turn into the squares where one numbered month does not fit. The months keep their size, the gap at the right
  and under them ([S-16438]); a whole year stands in even lines (6 and 6, 4 and 4 and 4) where the card has the height. Tests
  `CalendarFormsTests.S20825_`.
- **[S-20826]** **The next events in a small card** (`EventCells`): of the day or the agenda those not over, a day's timed ones
  first, then what lasts it whole; under each other, beside each other in a strip, as many whole ones as fit. Each says its
  time (with the weekday on another day) and its name behind its calendar's bar, on two or three lines in a narrow card; where
  less than five letters of a name fit, the times alone. A tap opens the event. With no event the card says that; where not
  even that fits, the date. Tests `CalendarFormsTests.S20826_`.
- **[S-20827]** **A failed sync has its glyph on every card** but one of 20 x 20 or 40 x 20, in a place of its own that covers no
  day: under a head there ([S-20230]); on bare rows at the first one's end; at the end of a month's weekday line, over the
  hours' labels, over the strip's last day; in a row, a column or a headline in room those leave it at their end or top.
  Test `CalendarFormsTests.S20827_`.
- **[S-20828]** **The week as a column**: in a card too narrow for its row the seven days stand under each other, from 84 tall.
  Tests `CalendarFormsTests.S20820_S20828_`.
- **[S-20829]** *(For the day and the agenda: their boards, [S-21883], [S-21895].)* **Rows of events need 170, a day's hours 110**: a narrower card with room for the head has the cells of [S-20826]
  under it, so a time is never lost to a name. Test `CalendarFormsTests.S20820_growing_a_card_never_takes_a_form_a_face_or_a_button_back`.
- **[S-20833]** **The strip in a low card** (`CalendarSizing.StripIn`) gives up the room over its weekdays, then its "+3" counts. Under
  a row of room one line of the chosen day's next event stands below it; in a week of nothing the strip says so. Test
  `CalendarFormsTests.S20833_`.
- **[S-20834]** **No sliver of a row**: a list's last row of which a third or less would show is not drawn; the room stays free at the
  foot. Test `CalendarFormsTests.S20834_`.
- **[S-20835]** **A wide dots month** (760) has the chosen day's events beside it, 280 wide, in place of under it, so its numbers and dots
  keep a month's shape. Test `MonthLayoutTests.S20835_`.
- **[S-20836]** **What a small face says is whole**: a list of fewer rows than a new card's leaves out the day's events that are over; a
  timed block narrower than five letters is its colour alone, its time the span, else the start, else none; an empty day's
  sentence stands between two hours' lines, off the line of now, and in a card under 200 wide in place of the hours. Needs a
  manual pass (the views' measuring).
- **[S-20839]** **Growing a card never takes away** an event still to come, a month's dots or a part, wider, taller or both. The head
  stands only where the body under it says no less than it did alone (`CalendarForms.Need`): a list, a strip and a week from the
  height of a new one, a month from where its dots stand under it, a timeline from its five hours and its band. A smaller card's
  cells say events the new card's rows or hours show, never another (`CalendarShown.Words`), the next first; a list that would
  not reach the next event leaves out what is over (`EventCells.Rows`). The price: a small card may hold room for an event it
  does not say. Tests `CalendarFormsTests.S20839_`.
- **[S-20930]** **The mark of a failed sync has a room of its own** in every form (`CalendarForms.MarkBeside`): beside or over the
  face, which is laid in what is left, or the form gives way. Test `CalendarFormsTests.S20930_`.
- **[S-20931]** **A month's dots stand clear**: the last week's 4 over the card's foot, every week's clear of today's circle in the
  next; a month too low for that has no dots. Tests `MonthLayoutTests.S20822_`.
- **[S-20932]** **No name is cut while another has room to spare** (`ColumnShares`): cells beside each other take what their names
  need, as drawn; a next event joins a strip's one line only where the names before it stay whole. Test
  `CalendarFormsTests.S20932_`.
- **[S-20933]** **A wide list is columns**: rows of events stand in two from 560, in three from 840, a day going on under its name.
  Tests `CalendarFormsTests.S20839_`.
- **[S-20934]** **Overlapping events carry their names** in a week as wide as a new one, longer as its days widen; under that a block
  with no room for three letters at 9 is its colour. Needs a manual pass (the view's measuring).
- **[S-20935]** **The chosen day's ring** stands inside its cell and the card's inset. Needs a manual pass.

## The boards of the day, the week and the small agenda (CAL-BOARDS)

Owner, 2026-12-23 (the redesign of what stands in the widgets): a calendar card answers one question. The day: what is left of today, and when am I
free? The week: when is there room? The agenda: what comes next? The event row, the track and the words are the shared ones (root SPEC, SCHEDULE).

- **[S-21880]** **A board is data.** `DayBoard`, `WeekBoard` and `AgendaBoard` say every part (text, fill, track, event row, a day's room) and its box in
  whole DIPs for any card; the view draws them and decides nothing. No text stands over another, no part leaves the card, in any box. Text steps are Caption,
  Body and Title, the sides 12. On a transparent card the board stands 12 over its sides, so its words reach the edges. Tests `BoardTests.S21880_`.
- **[S-21881]** **A wording is whole or a shorter one is said.** `BoardWords.Pick` takes the first that fits; the smallest cards end at the bare figure.
- **[S-21882]** **Rows under a picture are whole rows.** A heading never ends a column; where today does not fit and a line is free, "2 more today".
- **[S-21883]** **The title bar** stands from 180 by 170; over the week and the agenda also in a column of 100 to 179 from 200 high (its name alone).
- **[S-21884]** **The day has one look** (`calendarDay`, 300 by 340 new): the headline over its field. Its List went: the agenda says the same rows with
  more facts. From 180 by 90 the headline over the day's track, under it today's rows and the coming days; from 560 wide what comes stands beside the field.
- **[S-21885]** The headline is "4 left today", "Done for today" or "Nothing today", of another day "3 events"; under it "Free until 11:00, done at 16:30",
  when the day is done "Tomorrow from 09:15". The title bar says "2h 45m to come".
- **[S-21886]** **The field**, from 260 by 300: from the full hour of the first event to the full hour after the last, an hour at most 80 high; from 540 high without a column beside it 44, and the coming days
  under it. A block is at
  least 16 high; its colour bar has the true length. An event that runs into another steps in by 12, two that start together stand a line apart. Free time of
  half an hour or more is written where it is. An event from the night before does not pull the field to midnight. A day with more events than lines is its rows.
- **[S-21887]** The day asks for the day after it too, and for the six after it where its card lists them (560 wide, 540 high, or under 260 wide from 400 high).
- **[S-21890]** **The week has two styles**: **Tracks** (new, 300 by 230: each day a track over the same hours, its booked time at the right) and **Hours**
  (770 by 430). A week saved before is its tracks.
- **[S-21891]** The title bar says the span with its month once ("Dec 20 – 26") and "5h 15m to come"; from 460 wide before it the first overlap still to come,
  "Overlap Thu 14:30", in the attention colour.
- **[S-21889]** **Too narrow for the days' letters** (under 200 wide, or under 90 high) the week draws today's track alone under its name; the seven
  stand from where their letters do.
- **[S-21892]** Names under the tracks from 380 by 290 (beside them in a low card from 700 wide): whole names; on a day too full what is there every day at the
  same time leaves first, then the last, counted "+2".
- **[S-21893]** **The hours**, from 770 by 300 (in a smaller card the tracks): from the first event's hour, 32 to 80 high; today and a day with an overlap
  1.4 wide, a past day 0.75. What starts below the foot is counted: "+1 later".
- **[S-21895]** **The agenda** (300 by 240 new) is its list from 180 by 90. Smaller: "in 18m", its time, its name; at 20 by 20 "18′".
- **[S-21896]** Its title bar says the day, "Today, Dec 23", and "**4 left** · 2h 45m".

## The calendar header (`calendarHeader`, retired)

- **[S-17797]** **A year's day squares are whole device pixels** (owner, 2026-12-09: "the year calendar also does not look pixel
  perfect, i mean the individual day cells"). A day's cell, its square and the gap after it are each a whole count of
  device pixels at the display's scale (`CalendarSizing.YearDayOn`: at 100 % 7 and 1 in a cell of 8, at 150 % 10 and 2 in
  12, at 200 % 14 and 2 in 16), the square from its cell's start; so no two squares differ in size and no two gaps in
  width. Today's and the selected day's ring and a numbered day's stripe are whole pixels too (`WholeLine`, never under one).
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
