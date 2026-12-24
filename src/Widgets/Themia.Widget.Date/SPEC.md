# Date (date)

The module `date` ([S-6911]). Its tags are [S-10800]..[S-10899] and [S-21476], [S-21477], [S-21479]; the root
`SPEC.md` holds the host's sections (the clock's date moved here, [S-12805]; a face's lines, [S-21472]).

Owning files: everything in this folder: `DateModule.cs` (descriptor, natural sizes, JSON context), `DateConfig.cs`
(`DateWidgetStyle`, the config), `DateWords.cs` (what it says of a day, pure), `DateView.cs`, `Samples/`, `Preview/`; in the SDK
`Faces/DatePlan.cs` (what a card holds of each face, pure). Tests: `Tests/DateTests.cs`, and `DatePlanTests` in `tests/Themia.Core.Tests`.

- **[S-10800]** Today's date, a widget of its own (owner, 2026-11-17: "the clock widget should not have a date
  style as this should be moved into its own widget"). A one-readout widget ([S-6737]) among the time's widgets
  on the add page, beside the clock. It turns over within a minute of midnight (one tick a minute on the shared
  ticker); its tooltip is the full date ("Tuesday, November 17, 2026"). No zone of its own: today on this PC.
- **[S-10801]** **Styles** ([S-6000], `DateWidgetStyle`, `"style": "written"`): **Written** (the weekday over the date in words),
  **Page** (a calendar page: the day of the month, large, with its weekday, month and year) and **Numbers** (the language's numeric date,
  "11/17/2026", "17.11.2026", its year quieter). Words through `LocaleFormat` and the module's own strings, never culture data (`DateWords`).
- **[S-10802]** **No Size** (owner, 2026-11-20: "the size should not be settable, it is set by the size of the
  widget"; [S-2449] retired). A new card (`DateModule.Natural`): Written 300 x 60, Page 110 x 100, Numbers 200 x 60. No menu lines of its own.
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
- **[S-21479]** **Cut styles**: a date saved as Numeric loads as Numbers, its successor (root [S-21330], `RetiredDateStyles`); one saved as Long, Short, Thin row, Row or
  Tile is Written, the default an unknown style is repaired to; both logged. Tests `DateTests.S21479_`.
- **[S-10804]** Its picture ([S-11850]) is the sample day ([S-2050]); the Debug state `longest` draws a long
  September Wednesday to see the face hold its widest.

Needs a manual pass: its sizes on the live desktop (showcase views, [S-1810]); the turn at midnight.
