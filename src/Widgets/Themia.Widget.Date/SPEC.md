# Date (date)

The module `date` ([S-6911]). Its tags are [S-10800]..[S-10899], [S-21476], [S-21477], [S-21479], [S-22980]..[S-23001] and [S-24376]; the root
`SPEC.md` holds the host's sections (the clock's date moved here, [S-12805]; a face's lines, [S-21472]).

Owning files: everything in this folder: `DateModule.cs` (descriptor, natural sizes, JSON context), `DateConfig.cs`
(`DateWidgetStyle`, the config), `DateWords.cs` (what it says of a day, pure), `DateView.cs`, `Samples/`, `Preview/`; in the SDK
`Faces/DatePlan.cs` (what a card holds of each face, pure), `Faces/DateArt*.cs` (the drawn styles' marks, pure) and `Faces/FaceArt.cs` with WinUI's `ArtPanel` (marks and their one panel). Tests: `Tests/DateTests.cs`, `Tests/DateArtTests.cs`, and `DatePlanTests` in `tests/Themia.Core.Tests`.

- **[S-10800]** Today's date, a widget of its own (owner, 2026-11-17: "the clock widget should not have a date
  style as this should be moved into its own widget"). A one-readout widget ([S-6737]) among the time's widgets
  on the add page, beside the clock. It turns over within a minute of midnight (one tick a minute on the shared
  ticker); its tooltip is the full date ("Tuesday, November 17, 2026"). No zone of its own: today on this PC.
- **[S-10801]** **Styles** ([S-6000], `DateWidgetStyle`, `"style": "written"`): **Written** (the weekday over the date in words),
  **Page** (a calendar page: the day of the month, large, with its weekday, month and year) and **Numbers** (the language's numeric date,
  "11/17/2026", "17.11.2026", its year quieter), and the nineteen drawn ones ([S-22982]). Words through `LocaleFormat` and the module's own strings, never culture data (`DateWords`).
- **[S-22980]** **A drawn face** (`ArtPlan`, in the SDK, pure): a style that is a picture is a list of marks (blocks, frames, arcs, lines, outlined digits, texts, flap
  leaves), each in the card's DIPs with a `ColourRole`; one panel (`ArtPanel`) draws them and decides nothing. A plan equal to the one drawn draws nothing again. A dial and lit
  digits stand the same way round in every language (`Fixed`); every other face is mirrored in one written from the right.
- **[S-22981]** The outlined digits are Themia's own shapes (`DrawnDigits`), western in every language, as lit digits are.
- **[S-22982]** **Nineteen drawn styles** (owner, 2026-12-25, picked from drawings: "Words and numbers: 1 Big day, 2 Stack, 4 Cropped, 6 One line, 7 Outline, 8 Three columns ·
  Real things: 9 Desk calendar, 10 Tear-off block, 11 Flip board, 12 Wheels, 13 Watch window, 14 Dot display, 15 Digital, 16 Stamp · Week month year: 17 Week pills, 18 Neighbours,
  20 Small month, 23 Year ring, 24 Three rings · Page style: Keep it"). Each is as large as the card holds, every text held to the language's widest so no day moves it
  ([S-15804]), no word under 12. Where a style has no room for its words the card shows Page's small date. A new card's size: `DateModule.Natural`. Aligned by
  the widget's alignment but where a style spans its card (Cropped, Outline, Three columns, Flip board, Wheels, Week pills, Neighbours). Tests `DateArtTests.S22982_`.
- **[S-22983]** **Big day**: the day with its weekday and month beside it, or under it where that lets the day stand larger. At the left when nothing was chosen.
- **[S-22984]** **Stack**: weekday, month and day one over the other in capitals (`DateWords.Capitals`: Turkish keeps its dotted i, Greek writes no accent), each drawn as wide as the block.
- **[S-22985]** **Cropped**: a faded accent day that runs a fifth off the right and the foot, cut by the card's corners; the words clear of it at the top.
- **[S-22986]** **One line**: the short date in the language's order, the day in the accent.
- **[S-22987]** **Outline**: the day as a line round its digits, the short weekday and month at the upper corners.
- **[S-22988]** **Three columns**: weekday, day and month, each over its week, day of the year and year; one under the other in a card higher than wide.
- **[S-22989]** **Desk calendar**: a page under a red head and two rings. Paper is white in either theme with a hairline round it (`ColourRole.Paper`, `PaperInk`, `PaperInkQuiet`, `PaperMark`, `PaperEdge`).
- **[S-22990]** **Tear-off block**: a page over the next two.
- **[S-22991]** **Flip board**: three split-flap leaves that turn at midnight; the day under the two names in a card not wide enough.
- **[S-22992]** **Wheels**: weekday, day and month on a band, each one's last over it and next under it; whole names, else the short ones.
- **[S-22993]** **Watch window**: a watch's rim, the weekday and the day in its window, the day alone where both have no room.
- **[S-22994]** **Dot display**: the day in dots of five by seven, the weekday and the month beside or under it.
- **[S-22995]** **Digital**: day and month in lit bars in the language's order, under the week with today lit (the weekday alone where seven have no room).
- **[S-22996]** **Stamp**: a postmark ten degrees askew, weekday and year on its band letter by letter; a script whose letters join is not bent; a month with no room is left out.
- **[S-22997]** **Week pills**: the week from the region's first day under the weekday and the date; five or three days round today in a narrow card. A pill is at most 2.2 times as high as wide.
- **[S-22998]** **Neighbours**: yesterday, today, tomorrow, with today's weekday and month under it.
- **[S-22999]** **Small month**: the day beside its month's grid, what is past quieter; the grid alone under the date in a narrow card.
- **[S-24284]** **An alignment the page offers is drawn** (owner, 2026-12-26: "alignment for the small month layout does not work. it is always centered"): the day and its
  grid beside each other stand together at the card's left, middle or right; until this day they were centred whatever was chosen. Test `DateArtTests.S24284_`: every style that is
  aligned begins left at Left and ends right at Right.
- **[S-23000]** **Year ring**: twelve arcs, the months past faded, this one filled up to today, round the day and its weekday, the day alone where that has no room.
- **[S-23001]** **Three rings**: how far the year, the month and the week are, named beside or under them; in a small card the day in their middle. A year is 100% on its last day alone.
- **[S-10802]** **No Size** (owner, 2026-11-20: "the size should not be settable, it is set by the size of the
  widget"; [S-2449] retired). A new card (`DateModule.Natural`): Written 300 x 60, Page 110 x 100, Numbers 200 x 60; the drawn ones between 120 x 120 and 300 x 130, One line 220 x 50, Week 300 x 100 (root [S-24631]). No menu lines of its own.
- **[S-21476]** **The date's plan** (`DateFace`, in the SDK, pure): each style's face for a card's width and height, every place a whole DIP and every size one
  of the family's steps, never scaled; the form that says most, and of those the one with the largest step. **Written** stands at the left, its lines from the top
  inset with bare room at the foot (one line, and the small weekday over the day, in the middle; Page and Numbers in the middle too): in a card under 60 high the
  weekday and the date on one line, the year and the week at the right inset, else the weekday on 14 to 68 over the date, the week at the end of the date's line where
  there is no third. **Page** has its words over and under the number or beside it,
  whichever draws it larger, up to 136. **Numbers** is one line, or the day over the year and the weekday in a narrow card, the weekday whole where it fits, up to 68. A small card shows the
  short weekday over the day, with its month where that fits (on 14 where the month is too long for 20), one under 30 the day alone. Page is one row only in a card under 60 high. A larger card never draws the date smaller and never says less ([S-21472]). On a Transparent ground no
  room is kept (WR-127). Aligned by the widget's alignment ([S-6581]): Written left, the others centred when nothing was chosen. Tests
  `DatePlanTests.S21476_` walk 20 to 800 on both axes in three languages on both grounds.
- **[S-21482]** **The shortest weekday tells the day** (`DateWords.Brief`): the language's narrow name where its seven differ, else the first letters of the short one,
  as many as tell all seven apart: "Tu" and "Th", never a "T" that is either. Tests `DateTests.S21482_`.
- **[S-21477]** **The week and the days left in the year** join last and leave first: "Week 52, 8 days left this year" under a written date from 130 high, "2026, week 52"
  under a low one. The week is counted by the region's rule, the one shared helper (`WeekOfYear`, root [S-21471]). Tests `DateTests.S21477_`.
- **[S-15804]** **The date never changes size with the day** (WR-15, owner 2026-11-20: "the clock right now changes its
  layout depending on the time that it shows"): every text comes with the language's widest of it (`DateText`, by `HeldTime`, root [S-22444]), and the plan
  chooses its form and step by that. Tests `DateTests.S15804_`; the Debug states `longest` and `short` beside `sample`.
- **[S-24376]** The shared **Start of week** (root [S-24372]) is on the page of every style that numbers the week or draws its days or the month's, and not on
  the others' (Big day, Stack, Cropped, One line, Outline, Flip board, Dot display, Neighbours, Year ring). Test `DateArtTests.S24376_`: each face laid with one first day and the other.
- **[S-21479]** **Cut styles**: a date saved as Numeric loads as Numbers, its successor (root [S-21330], `RetiredDateStyles`); one saved as Long, Short, Thin row, Row or
  Tile is Written, the default an unknown style is repaired to; both logged. Tests `DateTests.S21479_`.
- **[S-10804]** Its picture ([S-11850]) is the sample day ([S-2050]); the Debug state `longest` draws a long
  September Wednesday to see the face hold its widest.
- View links: the card is its day (`HoveredDate`): it publishes it, and stands in the links' mark while its day is pointed at or picked in another widget ([S-24530], [S-24533]).

Needs a manual pass: the drawn styles on the live desktop, their leaves turning; its sizes on the live desktop (showcase views, [S-1810]); the turn at midnight.
