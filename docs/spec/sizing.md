# Sizes and items

How a card is sized and its items are laid out. How the tags work: [SPEC.md](../../SPEC.md).

## Rows and the card edge

- **[S-190]** The card applies **no** content padding. Each view insets its own parts, and a list row
  applies the inset as its own *padding*, so the row — and the highlight it draws under the pointer —
  reaches both edges of the widget while its text stays exactly where it was. A row inset from the
  card edge reads as a box inside a box, and a highlight that stops short of the edge reads as a
  button rather than as a row.
- **[S-190a]** A full-bleed row therefore has no corner radius and no negative margin. The negative
  margins that used to cancel the card's padding are gone rather than adjusted: something pulling
  itself back out of a padding that no longer exists would now hang over the edge.
- **[S-190b]** A list has **no separators at all**. Windows 11 separates rows with space and with
  the fill under the pointer — Settings, Explorer and the Widgets board all do — and a rule between
  every row is the single clearest tell of a web table.
- **[S-191]** Headers, footers, empty states and readouts keep the inset — they are labels, not rows.
  A day heading in the calendar is a label and lines up with the header above it.

## The answer frame (ANSWER)

One frame for the cards that answer a question from data over time (the weather, the rain, the air, the sun, the moon): `Themia.Sdk/Kit/Answer`
(pure) and `Themia.Sdk.WinUI/Answer` (drawing). It is no item base, no style and no setting.

- **[S-21180]** A kind fills an `AnswerSheet` from its data: per form its wordings, longest first, its figure, its facts, whether it has a graph.
  A text is an `AnswerText`: whole translated words whose parts may differ in colour and weight (`Marked`, `Figure`), never words glued together.
- **[S-21181]** `AnswerPlan.Lay` alone says which parts a box shows, where and on which step: Dot under 40 wide; under 56 high Tag, Pair (from 80),
  Strip (from 160); under 100 wide Stack; under 160 wide Two lines, from 90 high Tile; from 160 wide Row, Block (from 100 high), Panel (from 130).
  The limits grow with the user's text size. Every length is a whole DIP; no piece stands over another; a box that grows, wider or taller, never loses a part
  it had: the sentence, its end, the figure, the line, the picture, the old reading's mark, a row of facts (`AnswerPlanTests`' walk over every box).
  So a strip gives its room to the sentence, its line, then the figure (one the card keeps before the line), judged by their shortest wordings
  (each wording of a line says the same thing), and has the sentence at its shortest (`AnswerElse`) before the line goes. A stack and a tile add their last
  lines (`StackMore`) from 130 high, and what a wider card has in its rows (`Rowed`, `AnswerLine.Row`: which) from where a panel as high has that row,
  its line of marks counted.
  A line that says something of the one over it (`AnswerLine.Refers`: "Until tonight" of "Hazardous") never stands without it: that one is written down
  to the legible floor first, then both go; lines that refer go down as far, and those of one row stand together;
  a row that goes on from the lines over it (`AnswerLine.Continues`: "Then very poor") goes with them. A stack stands 8 from its sides, and 4 only where one of its words is not whole on 8 (under the reading down to that floor) and is on 4. A small form's reading is said whatever its room, a word over it only where it stands whole; a Pair with no room
  for that word has the kind's picture before the reading, where it has one, and a value that outranks the card's name (`PairValueFirst`: the band
  and its index) is whole before that name stands, down to the legible floor. What stands under a small form's reading goes down to the legible floor before it goes.
  A Dot that is a picture has it 4 from every edge, 16 at most.
  A reading too wide for the Dot, the Tag or the Pair at Caption goes down one step to the legible floor (9). In a Dot, a Tag, a Pair or a Strip too low
  for its line (larger text in a box 20 high) every text is written smaller by what the box lacks, so nothing is cut at the foot. A figure alone stands in the middle of its box.
  A kind whose figure is half of its reading (`KeepsFigure`, the air's index) has it in every form from the Strip on, before the longer words: a box
  that contains another never loses it. A tile's foot that holds it stays over the graph; a panel without room for a row has it in the block.
  A strip writes the figure bare until its name ("25 EU index") stands beside the sentence and one of the line's two longest wordings; the longest never
  stands without that name, so a wider strip loses neither.
- **[S-21182]** The answer block is 56 high: 8, the sentence (Title), its line (Caption), 4; the picture before it, 32 from 200 wide and 16 under that, the figure over
  its line at its right end from 260, the one limit of a strip, a row and a block. A wording is chosen by its measured width, and words and units outrank the step: the longest one Strong has room for, on Title only where
  that holds it whole, so no wider box says less; the figure is as large as the sentence beside it (a quiet one stays on Caption), and its line as the line beside that; the same with the figure gone, then the whole one a step under Strong,
  then the kind's last resort (`AnswerElse` on Strong, a line's `Else` on the line's steps). A line's `LineWhole` goes down to the legible floor before a wording that says less; a
  strip's sentence gives a word for its line unless the kind keeps it (`StripKeepsAnswer`), and its figure waits for that whole line: no fact goes for it. Nothing ends in an ellipsis. A sentence steps down
  in a box that contains one where it stood on a higher step only for its whole words beside the figure that comes there: a short form stands on Title only where the line under it says all it leaves out, else on Strong, and a
  sentence that has no wording on Title beside its figure where that first comes has Strong before it, too. Whether a wording fits is asked of the
  widest that could stand in its place (`AnswerText.Holding`: the seven weekdays, every band, the coldest reading), so a card never changes its form
  with today's value; the wording is drawn as it is. The end of the sentence never goes while the
  figure stays: where it gives way to its short form beside a kept figure (with no bar `NarrowAnswer`, then `AnswerElse`), the line under it is `NarrowLine`
  ("Air is poor  72 / Until tonight"). Under or beside a short sentence stands that line or none, for the usual one would hang on nothing. The whole sentence is tried first at every width;
  a strip whose sentence would be a bare word beside a kept figure stands as the Pair where that has the card's name too; a strip has the short one until the whole one's longest line and the figure's name fit too, a block until its line fits beside that name, for the two together say more. A row writes the figure's name into it only where a block that wide has room for the name, and then no second one under it: an end one
  line high leaves the line under the sentence the whole width. An old reading's glyph never costs the short form its subject: it goes to the end of the line under it. Wherever the figure does not stand (a strip, a row or a block under 260 or with no room beside the sentence, a
  panel with no room for a row) the line is `NarrowLine` first, which may say it, then the usual one. The figure's own line (`FigureLines`) is said shorter
  before the line beside it is; it goes only for another line, never for none. The name of a kept figure is
  never said shorter and never costs that line or the sentence a word: a row and a block have it from where the longest line stands beside it.
  A kind may draw a line of marks (`MarkLine`, 12 high in the air card) right under the answer: in a block and a panel, and in a row whose end has no
  room for its `RowMark`, which never costs the line beside it a figure. It stands before the graph, which comes from a body as high as a panel's least (130) on. So no box loses the marks a smaller one shows.
- **[S-21183]** Every graph ends in the axis of `AnswerAxis`: a hairline over one Caption line, 21 high at the natural text size, "Now" secondary, the
  others tertiary; a word keeps 12 from the card's sides and one nearer than 8 to its neighbour is left out. Time runs from the left in every language.
- **[S-21184]** The graph follows what stands over it (the block, its rows, a tile's lines) at once and takes all the room to the card's foot, however
  high: no hole between its parts, no bare foot under it. One with no height to show (`GraphMost`, a dry hour's dashes) stays right under the words, one block with them. A figure in it
  stands clear of its line over its whole width (`AnswerLineReach`). A tile's small graph follows the words too, its bare room under it, unless it has the tile's edge. It reaches from edge to edge, on a card (clipped by its corners) and
  Transparent alike, while the words keep the inset on a card and stand at the edge Transparent. Test `AnswerPlanTests.S21184_`.
- **[S-21185]** Between the block and the graph stand rows of facts of 30, as many as leave the graph its least (74); one column, two from 560 wide,
  three from 760, 24 between them, and fewer groups of facts share the whole width; a row is the shared one ([S-21003]). Under 260 wide the figure is the first row. The line
  over them never says what one of them says: a kind whose line would is asked for it with the rows that stand (`LineOver`). What the rows leave is the graph's.
- **[S-21186]** An old reading stays and is marked once: in the title bar "From 8:12 AM" and the warning glyph, in a row at its end
  the glyph and the figure a fresh reading shows there, secondary, over the age. Too narrow for all of it the figure stays before the age, where there is
  none the age before the glyph alone; in a tile, a block or a panel without its bar the glyph alone at the top right (in the place of a tile's picture), before the figure where one stands,
  which is secondary in every form, its number and its unit (`AnswerText.Quiet`), and so is a kind's reading in a stack, two lines and a tile (`AnswerLine.Aged`): it takes its room from the sentence and never moves the figure from its end; in a pair and a strip at the right end, in a stack and two lines at the end of
  the first line that leaves it room, else in a band under them. A Dot and a Tag, the bare figure, and a pair whose value
  leaves the glyph no room say it by the secondary colour, and in their tooltip.
- **[S-21187]** With nothing held a card says what it is about over why ("Air quality / Loading"; the short name and the shortest reason in a small
  form, "--" only where no reason fits); under its title bar "--", secondary, over why. No figure, fact or graph. A real error is
  the message base in place of the face ([S-18672]).
- **[S-21188]** The title bar is the lists' (`HeadFrame`), from 160 x 130; hidden by its setting the body moves up and the sentence names its subject.
  A message in the face's place has the bar from the same box on ([S-22528]). It is centred in what the card leaves it, the whole card
  without a bar: the frame's owner says it owns the card's top edge (`IWidgetTopEdge`), so no inset stands over it, and only a state panel, which lifts itself, stands the
  inset lower (`HeadLayout.MessageTop`). The frame lights the
  whole card as one while it opens something ([S-15745]); a kind has items (`HasItems`) and lights them itself only where equal rows stand under
  its bar, and says then that the card is not one (`LightsWhole`). In a bar too narrow for its title
  the shortest name of its subject stands ([S-22484]); a name the user gave is never replaced. Tests `HeadGuardTests.S21188_`.
- **[S-21189]** What the weather widgets say in the same way is one rule file (`WeatherWords`): a day is wet from 1 mm
  or a chance of 50 %, an hour from 0.2 mm with at least 50 %; a high strong, then its low quiet ("13° 6°"); "Today",
  "Tomorrow", the weekday, from the seventh day on with its date. A time read from hourly data is the app's full hour
  (`LocaleFormat.Hour` on an axis, `HourSaid` in a sentence, [S-21878]), any other its clock time. The nowcast keeps
  its own quarter hour ([S-5123]). A sentence, a line and a figure keep the room of the longest weekday, the widest
  hour and "-88°" (`OnAnyDay`, `Coldest`; [S-21182]). Tests `WeatherWordsTests.S21189_`.

## Layout pass over the ported widgets

Sizing rules live in Core and the SDK, with tests (`S64x_`/`S65x_`).

- **[S-643]** *(Superseded by [S-2501]: the hub is the only reader, once per tick.)* CPU load and network throughput are deltas against a process-wide baseline, so a read
  within 250ms of the last real one is answered from that one. Two CPU tiles used to show 31% and
  0% side by side: the first moved the baseline and the second measured a millisecond.
- [S-644]: moved with the Pomodoro widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Pomodoro/`).
- [S-645]: moved with the Clock widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Clock/`).
- **[S-648]** A process row shows both numbers only from 232px of content; below that only the
  ranked one, and on a narrow tile the columns stop holding open their widest value. The "by CPU"
  label leaves a tile too narrow for it and the title both.
- [S-649]: moved with the Sun widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Sun/`).
- [S-650]: moved with the Music widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Music/`).
- [S-651]: moved with the Scratchpad widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Scratchpad/`).
- **[S-652]** Glyph code points are checked against the font's cmap. The weather set, Quote and
  Wrap were not in Segoe Fluent Icons (or MDL2) and drew as boxes; the forecast folded rain, snow
  and thunder into its own thermometer icon because of it. Weather now and the forecast share one
  condition→glyph map.
- [S-653]: moved with the Quote widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Quote/`).
- **[S-658]** A forecast row on a content narrower than 120 (the smallest tile) is the day and its high, and no
  row leads (they all lead or none do, [S-6711]); the sky's glyph and the low come back from 120 ([S-725]).

Known and left: sparklines grow in from the right for their first minute by design (`SparkSlots`);
the scrolling lists (feed, folder) show a partial last row at
the bottom edge as any scrolling list does.

## Widget sizing (SIZE)

Every widget is resized by its user, on each axis on its own, to any whole cells from one shared least up (owner,
2026-12-23, WR-156: "make every widgets by rule resizable in every direction"; "the layout does not set the size now,
the layout just gives a few different options of how a widget can look like"). A kind states one size, the one a new
card gets; what a card shows in a box is its base's forms, few and data ([S-20602], WR-157). Owning files:
`Themia.Sdk/Modules/WidgetSizing.cs` (the contract), `WidgetDescriptor.Sizing` (each kind's),
`Themia.Sdk/Widgets/FormFit.cs` (the forms), `Themia.Core/Geometry/SizeFit.cs` (the host's side); tests
`WidgetSizingTests` (Core: the rules; module host: every kind), `SizeFitTests`, `FormFitTests`. How a kind is
converted: docs/WIDGET-KIT.md 17. Where a kind's own section, here or in its module, still names a least, a most or a
range from before 2026-12-23, only its natural stands: [S-20600] wins.

- **[S-20600]** **Every widget is resized freely in every direction** (WR-156; WR-158: "(except for the desktop icon
  ones, they still have their fixed size)"). Its width and its height are the user's, each on its own, one grid cell at
  a time ([S-14500]): no kind holds an axis, keeps a shape, follows one axis with the other or has a least or a most of
  its own. Only a desktop icon (`IDesktopItemConfig`, a trait, never a name) is one size, the desktop's cell
  (`WidgetSizing.Fixed`). Gone with what held cards before, on 2026-12-23: ranges per kind and their relaxing
  ([S-12411]), kept heights and widths ([S-17101]), a face's shape and the height that followed it ([S-17100],
  [S-19408]), the message's least ([S-18674], [S-19682]), the refit after a changed setting and the joined cards it
  moved ([S-20069], [S-14104]). Tests `WidgetSizingTests.S20600_`, `SizeFitTests.S20600_`.
- **[S-20601]** **One least and one ceiling for every kind** (`WidgetSizing.Least`, 20 DIP, two cells, on each axis;
  `WidgetSizing.Ceiling`, 3840 DIP, a 4K display's width, so the work area is the bound). At 20 x 20 a number of three figures is
  read at the least type size (9, `ScaleFloor.Text`) inside the least inset, so nothing larger is needed; one cell holds no
  readable number. It is the host's floor too (`GridGeometry.MinWidgetDip`), so a stored card of any size at or over it loads and
  draws as stored. Tests `WidgetSizingTests.S20601_`, `TenDipCellTests.S19621_S20601_`.
- **[S-20602]** **What a widget shows at a size is a list of forms, data in the SDK** (WR-157: "you may add / remove details
  depending on size, but try to keep it to a minimum"). A base or a view states its forms (`FormNeed`: how much it says, the room
  its parts need at scale 1, its smallest text and glyph), the richest first, and one function picks (`FormFit.Fit`): the richest
  whose smallest text is 9 or more and whose smallest glyph is 12 or more (`ScaleFloor`) at the scale the box holds; of two
  that say the same (a row and a stack), the one that draws what the widget is about larger; where none is legible, the last, so
  a card is never empty. The scale is the largest that fits, with no upper stop: a block stops growing only where it reaches the
  inset on one axis, and what is left on the other is shared evenly round it. A long text is cut before its form is drawn under
  its natural size (`FormNeed.Cut`). No view compares its size with a number of its own to choose what it shows. A form depends on
  the widest value its kind states (WR-15), never on the reading of the moment. Tests `FormFitTests.S20602_`.
- **[S-20603]** **One inset at every size** (`FamilySpace.InsetAt`): the family's 12 on an axis of 54 and more, less on a smaller
  one (5 on a thin row's 30), never under 2. A form of a few parts in the middle of its card keeps a tenth of the side, between the
  same limits (`FamilySpace.CentredInsetAt`, `FormNeed.Centred`): it lines up with no neighbour. Tests `FormFitTests.S20603_`.
- **[S-20604]** **A row and a thin row alone in a card take these forms** (`RowForms`, drawn by `ItemView.FitRow`; every single
  metric in both styles and every kind of one item on the base): the whole item; without its second line, bar and
  slider (its trend arrow goes with these); for an item with buttons, or an end that is no reading (a phone number, a track's times),
  name and value without them (a button's glyph under 12 is too small to press); its icon and its value; its value; the figure
  without its unit; the start of it ([S-20607]); for an item without a reading its icon. The first four also stand up (the icon, the value at 20, the name, the second line, the buttons),
  taken where the card's shape asks for it ([S-20613]). An item without a reading has its name in the value's place; an end button (Join) is never what an item
  is about, nor are its buttons while its name can be read. At its natural size it is the row a list draws, at scale 1; a
  list's rows keep their one size ([S-14810]). The item is the whole card ([S-20520]), its parts centred down it. The status mark
  has its own rule ([S-20612]). Tests `RowFormsTests.S20604_`.
- **[S-20607]** **The last form is the one thing the item is about**: a reading's figure in the room it takes now, not the kind's
  widest, so "52" stands in 20 x 20 where "100" would not; this form and the column ([S-20608]) may therefore change as the digits do,
  every other one holds the widest (WR-15). An item without a reading may state a short word (`Item.Brief`): a meeting's is
  when it starts ("18" minutes within the hour, else "11:00"), drawn before a name too short to know it by; a person's icon already is
  that, and a toggle's, which tells whether it is on: neither is a cut name. The
  icon is last, for an item without one its first button. A reading ends in its own start, never in its kind's icon (`RowForms.Least`):
  a time's first two parts under each other, the days of "3d 5h", an amount rounded ("419" of 418.62) and in thousands from 1000 on
  ("4k"). Where neither icon nor bar is drawn the figure takes the critical or caution colour they told. Tests `RowFormsTests.S20607_`.
- **[S-20608]** **A card at least twice as tall as wide stands a figure's parts under each other** (`RowForm.Column`): the icon, the
  figure (a time a line for each part, "9" over "24"), its unit no wider than the figure, as large as the width allows up to the size a larger card draws it at ([S-20613]), the height left
  shared evenly over, between and under the icon and the figure. A stack in a card more than twice its own height puts the rest between its
  parts the same way, from nothing on, so no size makes it jump. Tests `RowFormsTests.S20608_`.
- **[S-20609]** **A lone row's text is cut only at its natural size** (WR-157): larger, the block is drawn as large as its whole texts
  fit, or they run over more than one line (wrapped at 96, 144, 192 or the longest word, whichever is drawn larger), under the value or beside it;
  a text too long even so takes the lines the height leaves, the name first (two at most, `RowFit.Lines`);
  smaller, a second line that has no room at its natural size leaves with its form; a name alone in a card too small for all of it is cut to its start. Tests `RowFormsTests.S20609_`.
- **[S-20610]** **A single item holds its reading's room to its kind's widest value** (`ItemDraw.Held`) where it
  states one and the view passes none: 99 to 100 is no other form. A reading that is not there ("--") holds none. A countdown
  and a price hold the figures they have at the moment, at their widest. A second line of figures holds the widest it was while its
  words stay the same.
- **[S-20611]** **A transparent card takes back exactly the padding its view keeps**, at every size: `FamilySpace.TakenAt` is
  `FamilySpace.InsetAt` solved for the card (the family's 12 from a side of 30 on, less under it; `CardContent.Margins`, laid again as the
  card is resized), so the content's edge lies on the card's, neither short of it nor past it. There is one inset to take back: a form in
  the middle of its card keeps that one too on a transparent card (`WidgetArea.Bare`, `FormNeed.On`), and its smaller one ([S-20603]) on
  a card. A row's room over and under its line stays, which is its height ([S-20055]). Tests `RowFormsTests.S20611_`.
- **[S-20612]** **The status mark (stale, failed) is one of the parts a single row's form is picked with** (`RowForms.Fit`'s `mark`):
  before the value on the row's line, in the card's top end corner over a stack. A card that has no room for it beside its icon and
  value, or under whose corner a part stands, does not draw it (`KitStatus.Holds`). A second line under a name is cut to no less
  than 80; with less room it leaves with its form. Tests `RowFormsTests.S20612_`.
- **[S-20613]** **A bigger card never shows less of a single row and never draws what it is about smaller, and the card's shape says how
  it stands** (`RowPlan`). Both hold by how a card's form is found, not by a limit: it shows the richest form legible in it, and draws
  the reading (the name of an item without one) at the least size that any card as wide and as tall or larger would by itself, so where
  a wider card has to draw it smaller to show more, the smaller ones already do. Held for every cell from 20 to 610 in both
  directions. A card at least twice as wide as tall stands the parts beside each other, any other under each other, whatever the texts: a
  stack says no more than a line does in a card of its height and twice as wide. Tests `RowFormsTests.S20613_`.
- **[S-20606]** **One set of boxes to review a kind at** (`--sizes matrix`, `SizeFit.CheckedMatrix`): 21 boxes from 20 x 20 to
  800 x 800, strips, columns, squares and the kind's natural, on one labelled sheet that wraps (`--sizes wrap,WxH,..`: any boxes on
  such a sheet). Test `RowFormsTests.S20606_`. The layout dump ([S-12831]) says of each text and glyph its words or code, the size it is
  drawn at with every scale round it, how much of its letters is hidden and by what, the letters left before its ellipsis
  (`CutLetters`) and a width it needs and has not. `scripts/size-check.py` judges a kind on that and on the pixels, at the
  matrix and at boxes between, by [S-20602] and [S-20603]: nothing drawn; letters or glyphs cut, ink on the card's edge, a mark or a text
  over a text, a sliver of an item; content inside the design's inset for that box (`sizing.least_inset`; graphs run edge to edge); a text under
  9 or a glyph under 12; a text cut to fewer than 5 letters; a card that says less than a smaller one, by its facts and not its wording
  (`scripts/wordings.py`, tests `scripts/tests/test_wordings.py`; the same line in fewer words is a warning, another fact in its place a
  fault). One fact in other words is so by a table there, each entry with the app's words it stands for: the day the air changes, a
  device's type for its name, the span in its short words, a share for its amounts; in music's least forms the cover and the title
  ([S-21092]). Where the title bar arrives the body pays its height once: a line or a message one rung shorter there is no finding,
  a mark alone in the place of words always one. An item its list fades at the edge (the dump's `op`, [S-21608]) is a sliver by its
  share alone. It lists the empty share of the large boxes, never as a finding. Tests
  `CutLettersTests.S20606_`, `scripts/tests/test_size_check.py`. `scripts/design-check.py` holds the same pictures and facts
  (`scripts/cardfacts.py`, the one way to read a card) to the design rules that can be measured (WR-170..WR-174, docs/WIDGET-KIT.md 17.6): type and
  glyphs on their steps, no glyph the largest or the part that grows most, a large box that adds instead of inflating, equal
  sides on the title's edge, one alignment, no word of the title bar twice. For it the dump also gives the title bar with its words
  (`head`), each item's picture (`leads`), an item's own ground (`fill`), a card that is one button (`button`), a text or glyph in a
  button (`btn`) and the size it is set at under a scale (`set`). Tests `scripts/tests/test_design_check.py`.
- **[S-20840]** **Forms of parts that keep one size** (`OneSize`, for a folder, a fence, a note, a scratchpad): items,
  lines and tools are never scaled, a larger card shows more of them. Such a form states the card it needs, insets
  included (`OneSize.Need`), and `FormFit.Fit` picks among them as among any others ([S-20602]). A title bar needs 96
  across (`OneSize.BarLeast`: the insets, the start of its title, one button). Tests `FolderFormsTests`,
  `FenceFormsTests`, `NoteFormsTests`. They tell the title bar's frame so (`OneSize.FormsDecide`): the bar stands where
  the form has it, never by the frame's own count of the room.
- **[S-20841]** **A title bar that gives way to a small card's content stays while the card is rolled up into it and glides open again**
  (`BarHold`): the glide passes every height between, whose forms are not the card's. Tests `BarHoldTests.S20841_`.
- **[S-20846]** **The bottom fade reaches a third of a short list** (`ListFade.DepthIn`, 48 from a viewport of 144 up as before): the one
  or two rows a small card shows are not dimmed as if they were off. Tests `MailDriveLayoutTests.S20846_`.
- **[S-21608]** **Only a row the edge cuts is faded, and every one that is** (`ListFade.Opacity`, `Reach`, `Cut`): the last row that stands whole is drawn plain,
  whether or not more follow; the title bar's count says that they do. A cut one fades by what is hidden of it and at least as if that were a line of Caption
  (16), so a tall cell that loses two pixels of its last line does not look chopped; the first row in sight, which does
  not fade by its place ([S-20794]), fades by that least. A Horizontal list's items fade so at the card's right edge. Test `MailDriveLayoutTests.S21608_`.
- **[S-22720]** **A small list** (`HeadForms.IsSmallList`): the clipboard and the notifications are their title bar and their items from 110 x 100, not a face of their own ([S-22110] under that). Every other
  list keeps [S-22110]'s sizes.
- **[S-22722]** Under 160 wide (`HeadForms.HasSearch`) such a list's bar has no search button: it says how many there are.
- **[S-22110]** **One face for every list's small forms** (`ListFaces`, `ListFace`): from 160 x 100, or 110 x 200, a list is its title bar and
  items; a Horizontal list, whose items stand beside one another, from 160 wide alone (`ListFace.Across`);
  under that its kind hands over words and the box picks the form. Word (under 60 wide, or under 200 x 54): the answer, or its
  figure alone, in the middle. Line (under 54 high): the answer, the first item, its end. Stamp (under 110 wide): the figure over its word,
  or a picture over a name. Strip (under 100 high) and Tile (110 to 159 wide): the answer, the first item, its second line, in a tile the
  items after it, no more than the list of that height shows, as the equals of the first: its step and its colour, as far apart as rows of one line where the tile has the room; a
  Strip names one of them where a long first name keeps its lines over it. A sentence is Caption in a Stamp, a Tile and a Strip under 200 wide, Body from there as
  in a Line: a taller card never sets it smaller. The foot of a Strip and a Tile keeps the 12 of its top: a line that does not stand whole over it is not
  drawn, but the answer and the first item, which stand in the middle of the lowest Strip. The first item's end stands on its own line, never beside the
  count. Under 240 wide the first item's end stands at the end of its
  second line where it has one, as in the list there, so it cuts no name; a Strip without an answer (files, people, a copied text) stands in its card's middle. Beside the mark of a failed refresh the answer of a Strip or a Tile is a Caption where that keeps
  it on one line, else its figure alone: the mark never gives way to a type size. A Stamp's words keep the card's 12 from 100 wide; under that they have the room they have at 100, down to 4 at each side, so a wider card
  cuts no letter more. A list of files alone is, up to 160 wide, its first one's picture over its name in the middle of the card, the name on two lines where one
  is too short (the picture gives way to them in a low card), then its folder and the files after it; no larger card says less of the name. A Stamp from 80 wide and 100 high names what it counts under its word, or the items after the first, no more of them than the tile or the list of that height. In a card of one line the first item's
  second line stands behind its name, from where 120 of a name and 96 of the words fit (a sentence keeps the line). A list with no answer (people, copied texts) says its first item. Tests `ListFaceTests.S22110_`.
- **[S-22111]** **A box that contains another says all it says**, across the forms and into the list. A part comes at a
  box and stays; no length of a text takes it away: an answer keeps room for two digits, the end of an item stands only from the width its
  list says it too, only a name or a text may end in an ellipsis, a name never under 40; a second line that is never cut (`ItemFact.Uncut`: a phone
  number, a figure) stands whole or not at all. Words start on the inset of 12; the mark of a failed refresh stands at the end of the first line
  (`ListFaces.Mark`), over nothing: a name or a text ends sooner for it, and where a figure, a time or a text would go for it, it is left out and the
  card's menu alone says it; a lone object stands in the middle, on a transparent card the whole inset in from its
  view's edges, so none of it is cut. Tests `ListFaceTests.S22111_`.
- **[S-22113]** **A list whose answer is a reading** (`ListReading`: devices, drives, adapters, programs) hands over the first item's name, figure, level (a share
  and its colour) and word ("Low"). Under 60 wide the figure, bare where its unit does not fit; under 54 high the name and the figure at the end; a Stamp the
  name over the figure, then the word and the bar as far as the height holds them; a Strip the bar and the word under the line; a Tile the name, the figure
  at Title, the bar, the word, the items after it. The figure is measured at the widest it can become (`Hold`), so no part comes or goes as it runs. Tests
  `ListFaceTests.S22113_`.
- **[S-22112]** Its view (`ListFaceView`, a `PlacedPanel`) draws those parts and decides nothing; a text is written on new words only, a lead is made
  once for its item. The title bar's frame shows it in place of its headline.
- **[S-20849]** **A fence with no room for a named icon shows its icons alone** (`MarkForms`, `MarksView`), 16 in
  cells of a row's side: a line or more of them under the title bar; alone, at least four, in a narrow tall card (and, where the user
  has hidden the title bar, in a low or a small one); from 200 across in a card too low for a title bar, in one line between the list's name and its
  count. In a fence the last cell says how many more there are ("+4"). An icon's tooltip is its name, a double click opens it.
  Tests `FenceFormsTests`.
- **[S-20852]** **A sliver of a row is not drawn** (`ListFade.Opacity`, every list that fades at its foot, by the one rule of [S-20795], `ItemSize.IsSliver`): where a third or less of the last row
  shows, its few DIPs stay free. More of it stays, faded as before (WR-4). Tests `MailDriveLayoutTests.S20852_`.
- **[S-2438]** A kind states its size as a pure function of its config (`WidgetDescriptor.Sizing`, a `WidgetSizing`): `Natural`
  (`SizeDip`, a width and a height), what a new card gets, in DIPs of the card's box at widget scale 1 (`WidgetSizing.Of`). `Min`
  and `Max` are the shared ones ([S-20601]), a desktop icon's its natural. A size is fitted axis by axis (`WidgetSizing.Fit`);
  no axis has steps, every one takes every grid cell ([S-14500]).
- **[S-2440]** **A list of rows** (`IKitRows` on its config: `Rows`, how many a new card stands, the kind's own number and never
  a setting, [S-19929]; `Lines` per row, 1 or 2): its natural height is its rows at their optimal (each row's 28 or 40, [S-6704], grown to whole grid
  cells, [S-14500]) from the card's top edge to its foot edge, a table's titles over them and the add footer under
  them where it adds in place; a new one is 300 wide (`KitSizing`). The card resizes
  by one grid cell ([S-14500]); its rows, the add row and the titles keep their size, the last row the card reaches cut
  by its foot or the add row ([S-14810], [S-14811]); no rows are stored ([S-14502]); more items than the rows shown scroll inside
  them (the wheel as before). Its plan is the same
  at every size in its range (`KitChoices.Rows`: one column, its lines, every field it has on, the text cut with its
  ellipsis; a check list's add row and done heading always, its due in the short words). Its menu has no Rows line
  ([S-20070]) and, since the item sizes ([S-17470]), none for its lines. Tests `KitRowsTests`, `FixedItemTests.S14500_`.
- **[S-11580]** **The kit has one path**: every kit plan is the rows, lines and fields a list states, in every look
  (rich, lined, check); no width or height drops or adds one. Tests `KitRowsTests`.
- **[S-11400]** **Three lines, as a setting.** A kit list whose rows have a preview may
  have three lines a row (the title, the subtitle, the preview; 56 a row, `KitSizing.ClampLines(lines, most)`; none offers the
  third as a line today). Tests `KitRowsTests.S11400_`.
- **[S-2441]** Every kind's sizing holds, for its defaults and every style: its natural positive, finite and a size it takes
  (`WidgetSizing.Problems`, checked over the registry).
- **[S-11800]** **One path.** A kind states its natural ([S-2438]) and its content; how large a face is drawn and how
  many of the same item stand in a row or a column follow the card ([S-14410]; [S-2449] retired); what a box too small
  for everything leaves out, and brings back when it is large, is its base's forms ([S-20602]), a list of data in the
  SDK with tests, never a width or a height a view compares. Which facts, lines and items a widget has stays its
  config's.
- **[S-14410]** **Size and item counts follow the card** (owner, 2026-11-20: "the size should not be settable, it is
  set by the size of the widget. do this for the other widgets too"; "Anything that's just 'how many of the same
  item' (days, hours, weeks, processes) follows the card's size. What the items are (which facts, which span of time a
  chart covers) stays a setting."). No widget has a Size line ([S-2449] retired: a face is planned on the family's
  default step, its natural and least size are its content's, and it scales with its card). A count of identical
  items (a forecast's days, a calendar's hours, days and event lines, a week planner's days, a habit's history
  days, a stopwatch's laps, a gallery's columns and pictures, a contacts grid's columns, a list's columns) has no
  menu line and no stored count: the card shows every one it reaches at their one size along the axis they repeat,
  the last cut ([S-14810], [S-14812], [S-14502]; a free picture layout counts its box too). Nor has a list its Rows since
  2026-12-22 ([S-19929], [S-20070]; until then the owner's follow-up kept them). What stays a setting: lines per row, which facts or fields, what the items are, a
  chart's span, sort orders, sources, and a mode a count also chose (hours or days stays, its count goes). How many
  items a widget loads or keeps (an agenda's events, the clipboard's entries, a gallery's
  pictures taken from a folder, a search's results) is not a count of what the card shows and stays. Tests
  `SizeFollowsCardTests.S14410_` (no count line for identical items in any menu).
- **[S-2444]** **On a display** a sizing is DIPs times the card's content scale ([S-6532]: the display's
  and the widget's own) plus the gap, as fractions of that screen's cell (`SizeFit.Limits`,
  `SizeLimits`, `AxisLimits`). It is the kind's own: no card has a header to add or take away
  ([S-12480]); the inset over the view is counted once ([S-5700]). A fixed axis
  has no handle: its two side handles lose their grip and bar, a corner resizes the free axis alone
  with that axis's cursor, and on a widget fixed both ways the corners keep their brackets as marks
  but take no press (`EditMarkers.Moves`, `WidgetCard.ApplyResizable`).
- **[S-2445]** **Resizing** ([S-31a]): the moved edge also stops at the sizing's Min
  and Max and lands on the grid's nearest line between, one cell at a time on every axis ([S-14500])
  (`GridGeometry.Settle(…, limits)`); a fixed axis does not move. Shift+arrows obey the same, a press
  one cell (`KeyboardNudge.Resize(…, limits)`).
- **[S-2446]** **Layout on any display.** Geometry is fractions of the screen of the arrangement a display shows
  ([S-01], [S-02]): the view's own, or it scaled to the display ([S-20891]), at zoom 1 ([S-19602]), so the sizing is counted in the display's own DIPs. Where the stored rect comes out outside
  the sizing there (a changed config, a hand-edited file), the card is painted in the stored rect fitted into the sizing, anchored at
  its top-left, then kept in reach as any rect
  ([S-09]) (`SizeFit.Shown`, in `PositionCard`; the card's `LiveRect` is that box, so
  the markers, a move and a resize start from what is seen). Being shown never rewrites the stored
  rect; a gesture (a move, a resize) or a config change does.
- **[S-2447]** **Only a card under the shared least is refitted** (`SizeFit.Refit`, where a card is made in a drawn
  area, `LassoArea`): it grows to the least at its top-left, shifted back into reach where it would leave the work
  area, and clear of a taskbar it was clear of ([S-855]). A resize stores the rect alone, no config with it ([S-14502];
  the keyboard's run of resizes lands the same way).
- **[S-20068]** **A changed setting keeps the card's size** (WR-144, owner, 2026-12-22: *"when changing settings the size of the
  widget should generally be kept the same. right now it changes and relayouts."*): whatever setting changes (a style or list type,
  a density, an item size, the parts shown, the ground, the app-wide look, a graph, the shares owned), the card stands as it stood;
  its content is laid out in the size it has. Every kind takes every size ([S-20600]), so no change of the state looks at a card's
  size at all. Natural is what a new widget gets ([S-10]) and nothing else.
- **[S-20191]** **No height is forced** (WR-153, owner, 2026-12-22, of the Horizontal list: *"yeah it should keep the size and just
  have the empty space beneath it. you should not try to force the widget height, worst case you have empty space which is fine."*).
  A list of 300 x 400 made a Horizontal list stays 300 x 400, its line at the top; so does a fence's. What fills the room a large
  card leaves is its base's forms ([S-20602]), never the card's size.
- **[S-11807]** **On the grid, whole cells** (owner's report 2026-11-15: "the widgets should always perfectly align to
  the grid in width and height"). The grid is always on ([S-06]): every widget's cell is whole grid cells on both axes,
  a desktop icon's too ([S-11875]). A kind's sizing stays its content's ([S-2438]); the host fits it to the grid
  (`GridFit.Axis`, through `SizeFit.Limits`): Min rounds up (never under one cell), a free Max down but never under the
  rounded Min (a range inside one cell becomes one fixed size), and every whole cell between is a size the axis takes
  ([S-14500]). The gap and the content scale are inside the cells. The content gets the spare room under a cell and
  lays it out as it lays out any size in its range. So the painted box ([S-2446]), a resize, a Shift+arrow, a refit
  ([S-2447]), a new widget (its Natural rounded up) and a display, DPI or scale change all give whole cells; a widget
  standing on a grid line ends on one. Positions stay the gesture's (the grid, the work-area magnet [S-6609]), so the
  size is what being shown changes; a card's edge stored off its line is put on the nearest ([S-11892], [S-19624]). A
  scene and the add page's pictures paint whole cells too (one path, no off-grid layout). The overlay draws each line
  on the whole DIP a card edge there is put on (`GridGeometry.WholeDip`, [S-11872]), so edge and line share their
  pixels at any scale. With the grid off the sizing is content's alone, as before. Tests `GridFitTests.S11807_`,
  `GridPlacementTests.S11807_`.
- **[S-11808]** **A ready-made group on the grid** (`GridFit.Layout`, in `PlacementPayload`): its boxes
  are laid out as one block of whole cells: each edge they share stays shared, so touching cards still
  touch ([S-2240]) and none overlaps; each box gets at least the whole cells its sizing gives it (a longest
  path over the edges in order); space between boxes keeps its nearest whole cells; a box held to its
  sizing where the block would stretch it further. The ghost shows exactly that; off the grid the recipe
  is fitted as one block all the same, without whole cells ([S-11809]). Scenes paint whole cells only where their edit block draws the grid; the add
  page's pictures are the content's own size. Tests `GridFitTests.S11808_`, `GridPlacementTests.S11808_`.
- **[S-11809]** **A ready-made group always lands connected** (owner, 2026-11-15: "the groups that get
  placed as combinations they dont actually touch / connect to each other anymore"). The cause: off the grid
  a recipe landed at its own DIP boxes and each member was then painted fitted to its sizing on its own
  ([S-2446]: the display's content scale and the gap added per card), so members grew or shrank apart; on
  the grid the block was fitted to each box's range but painted at its pinned size; and at any gap above
  none the touching cells were painted the gap apart. Now the placement fits the recipe to the display's
  sizes (`PlacementSizes`: content scale, gap, grid on or off) as **one block**
  (`ReadyMadeGroups.Laid`, `GridFit.Layout`): each box asks for its card's DIPs × the content scale + the
  gap, held to its sizing as the desktop paints it (`AxisLimits.Hold`, a pinned axis included), every
  shared edge one edge (a longest path over the edges), so the members land where the desktop then paints
  them and meet as the recipe says; the gap between them is closed ([S-2249]). The scenes paint a group's
  members as one block too (`SizeFit.ShownAll`), the add page's pictures as the placement lays them out.
  Tests `ReadyMadePlacementTests.S11809_` (every offered recipe on three displays, five scale/gap pairs,
  snap on and off, four raster scales: every neighbour pair of the recipe meets and is joined, none
  overlaps, each painted where it landed; a recipe taller or wider than the work area at that content scale, as
  This PC's one column at 2x on a 960-DIP display, cannot stand whole and lands each card in reach, [S-09]),
  `GridFitTests.S11809_`.
- **[S-11873]** **A block keeps its spacing while it moves** (owner, 2026-11-15: "when moving a group around freely the
  spacing of the widgets inside the group changes slightly when moving"). Each card's cell was rounded on its own from
  the drag's fractional offset, and rounding to even put 4.5 px on 4 and 7.5 px on 8, so cards moved by the same amount
  came out a pixel apart. A block (a selection, a selection of icons on the locked desktop, [S-11879]) is snapped as a
  block ([S-06]): one offset for every card, whole cells (`BlockGeometry.Move`, [S-11892]), so every card stays on the
  grid's lines; every edge rounds half up (`GridGeometry.WholeDip`, `DevicePixel` and `CrispLine` alike), so each line
  is one whole device pixel and two cards that share a line share its pixel wherever the block goes: touching stays
  touching, aligned stays aligned. Where the pitch is whole pixels (10 DIPs at 100 % and 200 %, 1280 × 720 DIPs at 150
  %) every card's pixels keep their places to the others exactly; elsewhere a gap or a size may take the pixel the
  grid's own cell takes there. Tests `BlockMoveTests.S11873_`.
- **[S-11892]** **Every card on its display's grid lines** (owner, 2026-11-20: "there is a problem with the layouting
  in this configuraiton. the borders dont nicely connect."; on Home a 2 × 2 block of 30-pixel quick toggles against a
  row of four 60-pixel ones at 2560 × 1440, 100 %: the block's top stood at 9.43 pixels, the row's at 9.67, so the
  block's edges rounded to pixel 9 and the row's to 10; the block's top right corner was round against the row's
  square top left, the row's bottom left round against the block's square bottom right, and the block read as a
  shape of its own). Two causes, both off the lines: the surface measured its display on its window, a pixel short at
  the foot ([S-840]), so the rows' pitch was 1439 / 144 = 9.993 DIPs; and a block's move was put on whole device
  pixels after the snap ([S-11873] as it was), so on any pitch that is no whole number of pixels (that window at 100 %,
  every 125 % display, 150 % at 2560) a block landed up to half a step off its line, and two blocks moved on their own
  met a pixel or more apart. Now: (1) `Metrics` is the display's bounds in DIPs (`GridGeometry.DisplayScreen`, [S-05]);
  (2) a block's move is the snap's whole cells at any scale (`BlockGeometry.Move`, no raster scale), so blocks laid side by side meet on one line and paint one body
  ([S-2249]); (3) a card whose edges are off the lines is put on them (`GridSettle`, in every mutation on settled
  metrics, [S-854], before the work-area settle keeps everything in reach, [S-855]; one warning line in the log naming
  each card, before and after): every edge goes to its nearest line, every edge that is one value (a join, an
  alignment) to one line with the others, the size kept at least the card's least (its kind's minimum there, one cell
  at the least: an end its nearest line would bring under it goes on the first line past it), a fence stays (its own
  rule) and holds what it shares, the desktop's icons are `DesktopGrid`'s ([S-11887]); since 2026-12-16 ([S-19624]) with
  no exemption for an edge flush on the work area (its edges on the grid are lines) or one a DIP or more off (until then
  both stayed, and a card whose whole cells would change); a card on its lines never moves, so one on the grid stays
  when a dock or taskbar hides or returns; (4) every caller of `GridGeometry.PaintedCell` names its
  raster scale (the placement ghost rounded at 100 % on a 150 % display, unlike the card it becomes). The owner's
  state of 2026-11-20 has 63 of its 77 cards a fraction of a DIP off (32 of 33 on Home, the y axis only); they land on
  the lines at the first start. A quick toggle's tile then takes the joined card's corners ([S-11883]): square at the
  seam, round at the body's outer corners. Tests `OnTheLinesTests.S11892_`.
- **[S-11810]** **Insets on the cards' pixels** (owner, 2026-11-15: "the group borders dont align with the widget
  borders inside … everything should align on the given grid"). Every inset is whole device pixels (the gap rounded to
  whole pixels once, the start side the lower half, the end side the rest, so neighbours still show exactly the gap),
  so a card's edge and the grid's line share their pixels at gap 0. The box round touching cards (`CardJoins.Frame`) is
  what Liquid glass draws their one shape from ([S-2123]). Tests
  `CardPaintTests.S11810_the_box_round_several_cards_is_round_their_cells_on_the_grids_lines`.
- **[S-14500]** **A widget steps by one cell** *(amended 2026-11-20 by [S-14810]: the items no longer stretch; each
  keeps its optimal, its one fixed size, and the last one the card reaches is cut by its foot. What this entry says of
  the stretch is replaced; the one-cell steps, the optimal and the counts that follow the card stay)* (owner,
  2026-11-20: "actually, the multiple of its children size should be relaxed, also that the size of the items can only
  be a defined block size, in general they should try to have a fixed block size but dont have to. for you to
  understand why i am changing this back again, if the widgets only have steps in increments of four or six for
  example, you cannot properly align them. lets not limit the user in the alignment. the items should have an optimal
  size and then they may stretch a little to fill up the remaining space. the widgets should not have the size
  increments anymore but should be incrementable in steps of one. does this make sense?" docs/WIDGET-RULES.md WR-6,
  which it replaced; [S-14100], [S-14269], [S-14103], [S-2439] and [S-2442] retired). Every axis of every kind resizes
  by one grid cell between its Min and its Max: a sizing is its Min, Natural and Max, no steps (`WidgetSizing`). A
  repeated item (a list's row, a fact row, a forecast's day, a month's week or day, an hour, a tile, a lap) has an
  **optimal size**: its natural length grown to whole cells of the card's grid (`ItemSize.Optimal`: a row of 28 is 30
  on the default grid, one of 40 is 40). Was, until [S-14810]: along the axis it repeats the card showed as many items
  as held their optimal and they shared the room evenly to its foot, an add row and column titles stretching with them,
  a list's empty rows at the foot. A check list whose last line in the room would be a heading (the done group's, more
  under it) ends over it ([S-639], [S-14810]); a state stands inside the first of the rows its panel holds, at their
  size ([S-12835], [S-16959]). A kind's natural is its stated count at the optimal (a list's rows times its row), its
  least one item. A view tells the item check each family row's optimal (`ItemDump`'s `o`). Tests
  `FixedItemTests.S14500_`, `WidgetSizingTests.S14500_` (Core: every size in range is its own; module host:
  `S14500_every_kind_resizes_by_one_grid_cell_on_both_axes`), `FixedItemKindsTests.S14500_` (a ready-made group),
  `GridFitTests.S14500_`, `SizeFitTests.S14500_`; renders judged by `scripts/item-check.py` ([S-14813]; its `steps`
  size set walks one to five cells either side of the natural on each axis and odd heights of 11, 13 and 17 cells,
  `SizeFit.CheckedCells`).
- **[S-14501]** **A fence steps by one cell** ([S-14500]): its box takes any whole cells ([S-20845]; rolled up, its title bar alone: `FenceCells.Standing`); its
  boxes stand on the desktop icon grid from the body's start (`FenceGrid.Layout`, `DesktopFences.Lay`, [S-13040]), and
  the room past the last whole box at the far edge and at the foot stays empty, a desktop icon keeping Windows' look
  (the owner's exemption in docs/WIDGET-RULES.md). `FenceGrid.Steps` is gone. Tests
  `FenceGridTests.S14501_a_fence_takes_every_cell_its_title_bar_rows_and_its_boxes_from_the_bodys_start`.
- **[S-14502]** **A count of identical items follows the card as it is laid out, nothing stored** ([S-14410],
  [S-14500]). How many days, hours, weeks, laps, columns or tiles stand is read from the card's box while it is laid
  out (the forecast's days, the week planner's days, the calendar's week days and hours, the stopwatch's laps, the
  gallery's and contacts grid's cells, RSS's columns, the month's weeks), never stored by a resize: the config fields
  that only held such a count are gone (the forecast's `Days`, the week planner's `Days`, the calendar's `WeekDays`,
  `DayHours`, `MonthLines` and `WeekHours`, the contacts' `GridColumns`, the gallery's `Columns`, the stopwatch's lap
  rows, the video stream's `Span`, RSS's `Columns`), and a state file that still has one loads with the key dropped
  loudly (`StateDocument.DropUnknownKeys`); no migration. Tests
  `CalendarHostTests.S11146_S14502_a_stored_count_the_card_now_holds_is_dropped_loudly`, the fixture tests.
- **[S-14810]** **Items have one fixed size; the last one is cut** *(a cell of a grid, a horizontal list and a table's
  row since 2026-12-23 stand whole, [S-20795])* (owner, 2026-11-20: "the widget items should actually have a fixed
  size. then when you change the height of a widget the items should not grow or shrink to fit all the way from the top
  to the bottom, they should just keep their size and the last item will be cutoff to some extent then."
  docs/WIDGET-RULES.md WR-4, WR-5 and WR-6, which it replaced; [S-14500]'s stretch, [S-12807]'s and [S-12410]'s fill
  amended). Every repeated item (a list's row, a kit row, a check list's row and its headings, a fact row, a forecast's
  day as a row or a column, an hour, a week planner's day and line, a contact, a habit, a mixer channel, a process, a
  lap, a top list's row, a notification) has **one size**: its optimal, its natural length in whole grid cells
  (`ItemSize.Optimal`), at every size of its card. Along the axis it repeats the items stand from the content's top
  (the card's top edge, or right under what stands over them; for items side by side the card's left edge), touching,
  each at that size; as many stand as the card reaches (`ItemSize.Count`, `Reach`, `Rows`: the room over the item,
  rounded up), and the last one the card does not hold whole is cut by its foot (its right edge for columns): nothing
  grows or shrinks to meet the card's end. A list with fewer items than room leaves the room under its last item empty;
  no empty rows are drawn for it (the face of a list with nothing in it keeps its "--" rows, [S-12835], at the same
  size, the last cut alike). A list that scrolls has its viewport the room (`RowReach.Span`: its rows' length, at most
  the room), so the cut item is part of the scroll and comes whole into sight by the wheel. One rule, one path:
  `ItemSize` (`Themia.Sdk/Widgets/ItemSize.cs`: `Optimal`, `Count`, `Reach`, `Rows`, `Natural`, `Lay`), `RowReach` (the
  pitch, the room, the rows the room shows), the views' viewports through `Span`. A paged list (the schedule's pages)
  shows whole lines a page, the room under its last empty. What keeps filling its card: the calendar's month, a grid of
  the card and not a list (WR-9: "the calendar cells and numbers fill the card", `ItemSize.Columns`, [S-12832]); a
  one-readout face ([S-12804]); a graph's plot (owner, "Plot edge to edge"); a fence's icon boxes stay the desktop's
  ([S-14501]). Tests `ItemSizeTests.S14810_`, `FixedItemTests.S14810_`, `FixedItemKindsTests.S14810_` (a feed's rows at
  every cell on several displays), `KitTests.S12807_S14810_`, `TaskLayoutTests.S781_S14810_`, the modules'
  (`FolderPitchTests`, `ForecastPlanTests`, `CalendarSizingTests`).
- **[S-14811]** **An add row keeps its size under rows that keep theirs** ([S-14810], [S-3850]). A list that adds in
  place (Tasks, Habits) stands its rows from the card's top edge and its add row on the card's foot, each at its
  optimal (the rows' room the card less the add row's, `RowReach.Foot` the add row's own): a list longer than its card
  has its last row in sight cut by the add row's top; a shorter one has the room between its last row and the add row
  empty (WR-110). A state's first row standing in the add row's place is that row's size. Tests
  `ItemSizeTests.S14811_`, `FixedItemTests.S14811_`, `FixedItemKindsTests.S14811_`.
- **[S-15786]** **An empty list with an add row keeps its rows** (WR-10): the state over a list that adds in place takes
  the rows' room (the card's less the add row's, `RowReach.Room`), its line standing between the list's top (a head's
  foot) and the add row on the card's foot (WR-110); before, the line and the add row stood alone over an empty card (an
  empty habit list at 520 × 600: 540 DIP of nothing).
- **[S-14812]** **Counts that follow the card are every item it reaches** ([S-14410], [S-14502], [S-14810]). How many
  days, hours, laps, lines or columns a card shows is every one its box reaches at the item's one size
  (`ItemSize.Count`), the last cut: the forecast's days (rows down to the card's foot, whole columns of them from 600
  wide, [S-21213]; the curve's days share its width, [S-21215]), the week planner's days (200 each, from the card's
  left edge) and lines, the stopwatch's laps, screen time's apps, the contacts grid's lines (its cells their own size,
  every column the width reaches, the last cut, [S-14816]). The month's seven columns share the card's width
  (`ItemSize.Columns`, [S-12832]). Tests `ForecastPlanTests`, `CalendarSizingTests`.
- **[S-14813]** **The item check judges the fixed size** (docs/WIDGET-RULES.md WR-1..WR-6 as of 2026-11-20).
  `scripts/item-check.py` holds the items of a group alike and at their fixed size (a family row's `o` in the dump, to
  a device pixel: never stretched, never shrunk; a cut item by its whole box, the dump's `fw`/`fh`), touching, edge to
  edge across, the first from the top; along the axis they repeat only the last item may be cut, by the card's foot
  (its right edge for columns) or its list's viewport, and the first by a list scrolled to bring a later item into
  sight; the band under the last item is the card's, empty room or a cut item, never judged as leftover (the stretch's
  "nothing left over" rule is gone). A cut item of which less than a third shows is a finding ([S-14810]). An item that is alone in its
  card, or over or beside a graph, takes its form from the card ([S-20604]) and is asked none of it. `scripts/gap-check.py` leaves the foot band of a card with items to it, as before,
  and a text in an item over a cut last item has that item under it, not the inset. Tests: the checks' own cases
  (`python scripts/item-check.py --self-test`, `python scripts/gap-check.py --self-test`).
  *Amended 2026-12-24 (WR-171, the redesign's lists):* a list beside its picture or in one half of a wide card runs to what stands beside it;
  it may keep 4 under the words over it; rows, headings and the lines between rows (free time) are each alike among themselves; a day's
  blocks on its hours are as high as they last; a line of words between two rows (a day's name, a free hour) is no gap; a month's days are
  a scale on the card's inset, each a seventh wide in the same columns, not items from edge to edge.
- **[S-14814]** **The checks draw every style** (owner, 2026-11-21: "the weather forecast widget grid view items do not
  go from edge to edge, they have space everywhere. same for the columns view and maybe also other styles."). The shared
  render pass (`scripts/renders.py`, `Renders.looks`) gives the item check, the gap check and the widget audit every
  state of a kind in its default style and every other style the build's catalog lists (`styles`) in its first state
  (`--style`; pictures named `<state>@<style>`): the checks had drawn the default style alone, so the forecast's grid,
  columns and curve were never judged. A style's repeated parts are items like the default's (`ItemMark`: a forecast's
  column or cell, a CPU core's tile), so the item check sees them.
- **[S-14816]** **A grid's cells stand from the card's edges at one size** (owner, 2026-11-21: "the weather forecast widget
  grid view items do not go from edge to edge, they have space everywhere. same for the columns view and maybe also other
  styles. fix this, also for other widgets if applicable."; docs/WIDGET-RULES.md WR-2, WR-3, WR-4). The one rule for a grid
  of cells (`ItemSize.Cells`, its `CellReach`): each cell its natural box (its content and the padding inside it) in
  whole grid cells, at every size of its card; the cells touch, from the card's left edge and the items' top (the card's
  top edge where nothing stands over them); both ways as a list's rows (WR-4, owner 2026-11-20: "they should just keep
  their size and the last item will be cutoff to some extent then"): across, every column the width reaches, the last cut
  by the card's right edge (never the room past the last whole column left empty, WR-3), down every line the height
  reaches, the last cut by the card's foot. Every edge on a whole device pixel. On it: the folder's grid
  (`CellGrid`; its columns wrapped, [S-16438]), the contacts' grid ([S-14817]) and the forecast's grid ([S-21214]). Tests
  `ItemSizeTests.S14816_`.
- **[S-16438]** **A list wrapped into lines takes whole columns of fixed cells, a gap at the right** (docs/WIDGET-RULES.md
  WR-4, owner 2026-11-20: "they should just keep their size and the last item will be cutoff to some extent then"; the
  owner's exemption of 2026-11-23, of the forecast's Grid style and the calendar's year view wrapping onto a second line:
  "Fixed size, gap at right"; the audit of 2026-11-23: the forecast's grid cut a day in a line's middle at 520 × 600, its
  next days under it, the year a month to 10 of its 80 DIP at 330 × 140). Where the cells are a list of items that runs
  on line after line (the forecast's days, the year's months), the grid is `ItemSize.Wrapped`: every cell its one size at
  every card width, touching from the card's left and top edges; across only the whole columns the width holds, so the
  last item the card reaches is the last line's, cut by the foot, and the room past the last whole column (less than a
  cell) stays empty at the right edge. The gap check takes exactly that right band as no WR-3 finding (`wrapped`, its
  self-test), for the forecast, the calendar, every widget on the item base in its Grid (owner, 2026-11-23, of the item
  grids: "Fixed, gap at right") and the folder's Grid (a folder's
  entries run into lines; the audit of 2026-12-09: at 300 wide its fourth column was 60 of 80 on every line). A grid of
  cells that is no list run into lines keeps [S-14816]. Tests `ItemSizeTests.S16438_`, `ItemBaseTests.S16944_`,
  `CalendarCardsTests.S21834_`.
- **[S-2448]** **A kind is checked at the shared least, its Natural and a large size**, twice its Natural (`WidgetSizing.Large`;
  `SizeFit.CheckedAt`, `CheckedSize` named `min`, `natural`, `max`). `--render widget <Kind>` draws a kind at these by default, side
  by side; `--sizes range|matrix|WxH,..` picks ([S-20606]). The showcase views ([S-1810]) hold a kind at min, natural and max; the
  family render walk (`--check family`) walks them, its page sized for the largest. A store scene ([S-1074]) paints a kind fitted
  into its sizing as the desktop does ([S-2446]).
- **[S-11601]** **A render draws a box as a resize to it leaves the widget**: the box fitted into its sizing as a
  resize on the desktop leaves it (`SizeFit.Of(config).Fit`), the config unchanged ([S-14502]: no size means a
  config). So a kind's min, natural and max are drawn as the desktop draws them, in `--render widget`, the showcase and
  the family walk alike. Tests `ShowcaseViewsTests.S11601_`.
- **[S-11602]** A preview state fills in sample data over the card's own config (its counts, its style),
  never a fresh default one, so it draws what the box was sized for.
- **[S-11603]** A preview state that swaps in items of its own whose size differs (as the retired Shortcuts
  list's states of seven items did) says so (`IWidgetPreviewState.DrawnConfig`), and the render draws that card at
  that config's min, natural or max, the page laid out again. The card lays its edges again for that config
  ([S-5700]: it may own the top edge where the card's own does not), as the desktop does on a config change: now
  playing's cover alone in the Side and Strip styles was drawn 12 under the card's top in the render alone, which the
  gap check read as a picture short of the top edge. A drawn config that is a rolled-up fence is drawn in its box's
  title rows, where the desktop stands it ([S-13012]): its sizing is its open box's since the roll-up keeps no height,
  and the render drew the title bar over an empty open box.

## The controls' cards (CARDS)

What the toggles, the power buttons, brightness, volume, the mixer and the music share (WR-170, WR-171: rules in place of a base). Owning
files: `Themia.Sdk/Cards/` (the rules, pure) and `Themia.Sdk.WinUI/Cards/` (their drawing); tests `CardPartsTests`.

- **[S-21000]** **One table picks a card's form from its box** (`CardForms.For`): under 30 high a strip (one Caption line or one mark),
  under 60 one Body line, under 100 wide a stack in the middle, then a tile or block on the inset (a pressed card's under 160 wide from 90
  high, a level's under 260 from 100, `BlockReach`), else the 60 high line with rows under it, from 600 wide in two halves with an inset
  each, the right one's first row 7 down. Larger text (`CardForms.Grown`) grows every length that holds a line and moves the table's steps
  with it. On a transparent card the sides have no inset (WR-127); two halves keep the room of theirs between them.
- **[S-21001]** **The 60 high line** (`TopLine`): a mark at the inset, the name (Body) over its context (Caption), centred on the 60, a part
  at the end. Every larger card keeps it at its top unmoved.
- **[S-21002]** **The running line** (`RunningLine`, `RunningLineView`): 2 high, in by the inset (6 under 30 high), 8 over the card's foot (4
  under 60 high, 2 under 30); a share, or a time that runs out, moved by the compositor.
- **[S-21003]** **A row of facts** (`FactRow`, `FactRows`, `FactRowsView`): 30 high, the name secondary at the start (primary where the row is
  about it), the value at the end, its figures primary, its unit and the words round it secondary; it says the longest way that fits beside
  its whole name. A name may have shorter ways too (`Shorter`): it is said shorter before the value is, for the value is the news.
  What is read may carry a role's colour that means something (`FactValue.In`), its unit never. A bar before the value is 60 wide from 260 on, 32 under that and only without a figure. Rows stand whole or not at all;
  they are no list: no fade, no scrolling.
- **[S-21004]** **What plays, in words** (`PlayingApps`): the apps sounding and not muted, by name, one at 0 % after the others, Windows' own sounds never: "Microsoft Edge
  and 2 more", "Edge and 2 more", "3 apps", the first that fits; a narrow card says the count.
- **[S-21005]** **A part stands where the rule says** (`PlacedPanel`, `TextRuler`): the rule gives boxes in whole DIPs, a part without one is not
  drawn, and every "if it fits" measures the translated text. A text stands on whole pixels of the display with the edge
  it is read from held (`CardPixels`): one at the end of its line never passes the inset at 125 or 150 %, and none loses room.
  The rule is asked on a new size, a new type or text size or new data, never for a pass that only measures again: a card says new
  data through `PlacedPanel.Again`, and none on it invalidates its measure itself. Tests `PlacedPanelGuardTests.S21005_`.
  The ruler counts every space of a text, those at its end too (`RuledText`), which a text block leaves out of its width.
- **[S-21006]** **Two marks, two meanings**: a slider with a thumb (`LevelSlider`) and the thick bar (`SeekBar`) are dragged, a thin bar without a thumb is only read (`ChartBar`). A
  reading never moves a held thumb. It moves by a percent, or by the `Step` its card states (a track's 0.1).
- **[S-22840]** **A level that is set by hand** (`LevelLayout`, `LevelBar`; Brightness and Volume, WR-195): the title bar says its name and how far it is, with the room of the
  widest it can say held, so nothing moves with the level; the body is the system widgets' one thick bar (`SeekBar`) within their margins, dragged from anywhere on it. A button (a volume's mute)
  stands before it: on a plate as high as the bar and at most 44 wide where the bar is 22 high or more, else its glyph alone, and none where the bar would be shorter than 40. A silenced level's bar is grey. A larger
  card is the same one larger, nothing more is said in it. Nothing to set is the message base ([S-18670]) in place of the bar. A reading never moves a held bar. Tests `LevelLayoutTests`,
  `VolumeCardTests`, `BrightnessCardTests`.
- **[S-22965]** **A level shows the icon of what it changes** (WR-195, `LevelTold.Glyph`): the sun before Brightness's bar, the speaker before Volume's, at every size, on the title bar's inset and centred on
  the bar. Where pressing it does something (`LevelTold.Press`: the mute) it is the button of [S-22840], else an icon without a plate, the volume's too when changes are not allowed. New cards of
  both have their icons and bars under each other. A plate that would leave the bar shorter than 40 gives way to the glyph alone; only where the bar would still be shorter is there none. Tests `LevelLayoutTests.S22965_`, `BrightnessCardTests`, `VolumeCardTests`.
- **[S-21008]** **It is drawn as planned** (`CardTexts`): a view stands the texts in the plan's boxes and reads nothing.
- **[S-21581]** A table that scrolls holds every row, draws those in sight and fades the last one while there is more below, as the lists do.
- **[S-21838]** **A list that is a part of a card** (`CardLinesView`): lines of the kind's own, each as high as it says, from the top of its box; it scrolls and fades its
  last line in sight as the lists do. No view builds a scrolled list itself ([S-7069]). A widget whose whole face is a list has the item list.

## The frame of the alarm and the timers (TIME)

What the alarm, the countdown, the stopwatch, the pomodoro and the focus session share (WR-171, WR-197: the system widgets' design). Owning files:
`Themia.Sdk/Timers/` (the rules, pure) and `Themia.Sdk.WinUI/Timers/` (their drawing), on the meters' and the controls' shared parts; tests
`TimeFrameTests` and, over every kind's real words, `TimerWalk`.

- **[S-21510]** **One card, the system widgets' own** (`TimeFrameLayout`; WR-197, [S-22601]): the lists' title bar says the name and, at its right end, the
  time; the body has the meters' margins (12, 8 in a card under 100 wide) and one thick bar fills it. Over the bar one line 28 high says what the time
  means, the buttons at its right; a larger card is the same one larger, and nothing joins. Too low for the line and a bar of 8 under it the bar stands
  alone. With the title bar hidden the line says the time too, and stands only where the bar keeps 16: the bar goes first (WR-187). Under 100
  wide the time stands in the middle, the main button under it where there is room, the bar under both; a card one line high says the name and the time.
  With nothing to draw yet a low card says its line. A kind hands it words, buttons and a bar (`TimeShown`) and places nothing itself.
- **[S-21511]** **The time is one translated sentence** (`TimeFigure`): what holds a digit is semibold at the body's size, the words round it its unit,
  small and secondary, a narrow space after the digits. It holds the room of its widest (`TimeShown.Widest`), so a tick moves nothing (WR-189). It is quiet while it does not
  run and in the caution colour while an alarm rings. Where it would cut the name its shorter wording stands ("6:45").
- **[S-21512]** **Nothing is cut**: of the line's wordings the longest that is whole stands, else none; of the names the longest that is whole beside the
  time, and only one the user typed may end in an ellipsis. Every size and place is the box's: a card of the same form one step wider or higher never
  says less. No card is empty: one too small for any word or button has the kind's glyph. Tests `TimeFrameTests.S21512_` and each kind's walk.
- **[S-21513]** **Its buttons** (`TimeAction`) are 28 square, 4 apart, at the line's right: the main one in the accent, the others their glyph alone until the
  pointer is on them; greyed in their place where they do nothing. All of them stand where the words keep 100, else the main one alone; every one is a
  line of the card's menu. A switch keeps its one size. What must be answered now (`Answers`) takes the line's and the bar's place as two large
  buttons that fill the body, in words where they fit, else as glyphs; in a card under 100 wide one under the other.
- **[S-23301]** **What turns the whole timer on or off stands in the title bar** (`TimeAction.InBar`; WR-230): at the bar's right end after the time, before
  the roll-up chevron, an alarm's switch or a session's Start and End, the button the title bars' own (`ToolLine.Button`). The body's line then holds
  its words alone and the bar gets the room. The bar holds it only beside the whole time in its long wording and 96 of the name (so a wider card never says less), beside the whole name in a bar with a
  chevron (`TimeFrameLayout.InBar`); narrower, with the title bar hidden or in a card too small for one, it stands on the body's line as every
  button does. Whatever the size it is a line of the card's menu. Tests `TimeFrameTests.S23301_`.
- **[S-23302]** **Rolled up it stays** (`HeadView.TrailStays`): it acts on the widget itself, where a list's tools go with their list.
- **[S-21514]** **The bar** (`TimeBar`, `TimeBars`) is the meters' thick bar ([S-22612]), its corners half its height, 12 at most: one share filled in the accent over
  its track; or sections 2 apart, each in its own colour and strength, round only at the bar's two ends; or a chart of equal columns from the foot. Nothing is
  written on it. Names of its sections stand under them where the bar keeps 12, in the longest wording whose names all stay apart. A tick
  writes only the stretch that changed.
- **[S-21515]** **A title bar's aside** (`HeadView.Aside`): regular secondary words after the title ("2 of 4"), no part of the name. It stands only where the
  whole title, it and the time fit (`TimeFrameLayout.Aside`), so it is the first to leave.
- **[S-21517]** **The frame's words** (`TimeWords`): the time until a moment is `Formatting.Duration`'s in two units ([S-22030]), a begun minute counted whole; "in 20h 3m";
  "Today", "Tomorrow", else the weekday; two letters of a weekday. Tests `TimeWordsTests`.
- **[S-21518]** **What warns has a ground** (`TimeShown.Plate`): on a Transparent card an alarm that rings lies on the plate of [S-20969], the
  level's own ground under the whole card at every size, on which everything stands as on a card. Test `TimeFrameTests.S21518_`.
- **[S-21549]** **The box alone decides what stands, never the phase**: running, paused, past an hour or refused, the bar, its names and the buttons keep their
  boxes. Walked for every kind by `TimerWalk.Moves`.
- **[S-21550]** **A timer's time in the smallest boxes** (`ShortSpan`): alone in a box 20 wide "5′" (whole minutes begun), "1h" from an hour, "42″" under a
  minute; in one 40 wide "5:47", from an hour "1:02h", the seconds gone. Tests `ShortSpanTests`.

## What the calendar and meeting cards share (SCHEDULE)

What every widget about the user's time says and draws alike (WR-170, WR-171). Owning files: `Themia.Sdk/Schedule/` (the rules, pure) and
`Themia.Sdk.WinUI/Schedule/` (their drawing); tests `ScheduleTests`, `EventRowTests`.

- **[S-21860]** **Booked time** (`BusyTime.Booked`): the timed events of a day (or of any stretch), cut to it, an overlap counted once. Every
  timed event is busy, no provider's free/busy being read; a declined one is not, an all-day one is no booked time. By calendar
  (`BookedBySource`) the overlap goes to the event that began first, so the parts add up to the whole.
- **[S-21861]** **Free time**: the gaps between a day's events of 30 min or more (`Gaps`), of today only those still to come; `FreeUntil` is the
  next start while nothing runs; `DoneAt` the end of the day's last event.
- **[S-21862]** **What is left** (`BusyTime.Left`): the events not over with the time still booked ("4 left · 2h 45m"), of a running one what is
  left of it; `First` a day's first event.
- **[S-21863]** **An overlap is said once** (`Overlaps`), by the event that starts later, naming the one that runs; events that touch do not
  overlap.
- **[S-21864]** **One form of words** (`ScheduleWords`): times by the region's clock (`LocaleFormat`), "45m", "1h 30m" (`Formatting.Duration`), "in 18m" by the
  clock's minutes, "now", "ended", a range "11:00–11:45 AM" (the half of the day once where both are in it), another day "Tomorrow", "in 3 days", from 28 days "in 6 weeks"; a birthday "Mia Chen turns 32", without a year
  "Jonas Weber's birthday".
- **[S-21865]** **A day's hours** (`DaySpan.Of`): 08 to 20 (no working day is known to the app), widened round the earliest and
  latest event of all the days one card shows, so no event is held at an edge; widened, it starts and ends on every fourth hour.
- **[S-21866]**, **[S-21867]** *(Retired 2026-12-25: no widget draws a day on a rail; a day is a list with a column of times, the Calendar's SPEC [S-23340].)*
- **[S-21870]** **An event is said one way** (`EventRow`): start, end, length, name, place (shorter by whole parts from its end), organiser, else
  "Home calendar"; the next event (`NextMeetingRules.Pick`) strong with "in 18m", a running one "Now, 25m left"; a declined one struck and
  quiet, never next.
- **[S-21871]** **Lines of a list of events** (`EventRows.Lines`): a day's heading ("Tomorrow", its date, "3 events · 1h 15m"), its events by start,
  today's free time between them as quiet lines that are no items, then its entries of whole days and birthdays; an event over several days
  stands once, on the first of its days shown; a day with nothing has no heading.
- **[S-21872]** **Where a row's facts stand** (`EventRowLayout`, `EventRowView`): 12, the time column, the calendar's colour 2 wide, the text, 12. 30
  high one line, 40 also the end and where, 60 also the length and who. The state never changes the height. **What a row shows is decided by its width and height**,
  so every row of a list with a link and a name of the held measure has its Join, at the same place, and every name starts at one x. **Only for its name does a row give something up**: before the name is cut the place leaves its
  column (the line under the name says it, where there is one), then the length or how long until at the right, and Join: in a row of 60 it goes under the name, beside the facts where those stand whole there, else it leaves (the row and its menu still open the
  event). There the service's name ("Microsoft Teams", `EventRow.Service`) is the first of the facts to leave for it: the button says the same; when and the room stay. **A list decides once**, by its first
  row with a link, the running or the next meeting's (`EventRow.Lead`, `EventRows.Led`): where that one has no Join no row has, and where it stands under that one's name it stands there in every row or not at all (beside that one's, a longer name still has it under it), so a later meeting never
  has a button the next one lacks (tests `EventRowTests.S21872_the_next_meeting_has_join_wherever_any_row_of_its_list_has`, `S21872_the_services_name_leaves_first_for_join`); what it runs into stays, and "in 18m" on a card's one line. Each part comes to the right of the name at the
  width where a name of the held measure (`EventRowLayout.HeldName`, 26 characters: the longest with which Join stands in a row of 60 that is 300 wide on the 24-hour clock) stands whole beside it (`Arrivals`): the
  time column, Join, "in 18m", what it runs into or the length, then the place in a column of its own, where the held one (`HeldPlace`) stands whole; a longer place stays under the name.
  **Before the time column a row of 40 or 60 has its time over the name** ("in 18m · 11:00–11:45 · Room 4.12"), of 60 where and who under it; a row of 30 has the column from 180, the one step that may cut its name.
  The time takes its column where a name of 29 characters (`HeldAlone`) is whole beside it; a row of 30 under that says its start without the half of the day ("11:00" of "11:00 AM", `EventRow.Brief`) in a
  column of 40, on a card's one line until "in 18m" has its room as well. A small line of a whole day (20 high) among rows with their time over the name starts where they do, "all day" behind its name. A line's time shortens so too: "11:00–11:45 AM · Room 4.12", "11:00–11:45 AM", "11:00 AM", "11:00": the place goes before the end does. Under 180 wide the colour bar is as long as the text beside it.
  In a row of 60 Join stands beside the name and the facts have both lines under it. In a row of 40, and of 30 with it, it comes where the place and who
  stand whole beside it as well: a button never takes the room of a fact. **A wider or a higher row says all that a smaller one says.** Test `EventRowTests.S21872_a_wider_or_a_higher_row_never_says_less`.
  In a list's item, which has the insets itself, a row says what it says in the card (`Bare`). **A name is one line**, of a timed event and of an
  entry of whole days alike, and the only text that may end in an ellipsis, never right after a space or a hyphen ("Budget check…", not "Budget check-…"); a
  line of facts leaves its last part out until the rest fits ("in 18m · Room 4.12"). Only the one event a card is about, or a narrow card's rows (`Folds`,
  never a list's), take a second line for the name in a row of 60 where one line does not hold it, with Join from its arrival on, under a name that one line holds where the facts stand whole beside it, and under 260 with the time over the name; in a row of 30 they say how long until from 260; under 180 the time stands over the name: its range where it fits, else its start, never cut. An entry of whole days says "all day" in the time
  column or over its name; a trip's "until Sun" stands whole behind the name, on the second line or behind "all day", or goes.
- **[S-21873]** **The time column** is one width in every row: 40, on the 12-hour clock 60, more only where the language's times need it. A time that fills its
  column has 3 more before the colour bar as soon as a name of the held measure is whole beside it too: 8 on both sides of the bar.
- **[S-21874]** **Join** is 24 high and plain; it takes the accent from 5 minutes before the start until the end.

## The system meters' card (METERCARD)

What CPU, GPU, memory, the disk trio, the network trio, ping, battery and drive share (WR-176..WR-188): one card, three styles, and with them
the one-fact widgets ([S-22611], [S-22958]) and the weather group's own ([S-22957]). Pure `Themia.Sdk/Readings/`, drawing `Themia.Sdk.WinUI/Readings/`; tests `MeterSpanTests`,
`MeterLayoutTests`.

- **[S-22600]** **Three styles** (`MeterStyle`, `IMeterStyle`): Bars, Gauge and Bar, the same three for every meter and for the one-fact widgets
  that are a share of a whole (`IMetricStyle`: battery health, a drive's used and free space).
- **[S-22601]** **The title bar** has the form of Mail's and Contacts', rolls up and hides as theirs, and stands on every card from 100 wide and 60
  high on, since it is where the values are said. A lower card says name and figure in one line, without a graph; so does a fact with nothing to draw
  on any card, over at most one line more. Beside the figure stands the longest name that is whole.
- **[S-22602]** **The size alone decides** (`MeterSize`): the type steps, the places, the sides. A kind only says the words, so two kinds in boxes of
  one size are the same card. Only a word or an address wider than its card goes down a step; it is never cut. The chart, the gauge and the bar keep
  one margin all round (`MeterLayout.Edge`: 12, under 100 wide 8; over and under
  the graph 8 in a body under 48 high).
- **[S-22603]** **One line** under the figure at most, only on a card without a graph.
- **[S-22604]** **The bar chart** (`MeterBars`): one update, one bar (`MeterSpan.Readings`): a reading comes in as a bar of its own at the right and
  pushes the others on; no bar is an average and none changes once it stands. Bars of one width, at least 6 with 2 between them, whole from side to
  side, as many as the width has room for (300 wide: 37, so 37 seconds of a value read each second), filling up from the right; nothing stands
  behind them. A share stands against 100 %, a rate against the highest bar shown. A battery's charge, whole percents minutes apart, has a bar a
  minute. It never stands behind or under a text of the body, nor in the title bar.
- **[S-22605]** **A share without a history** (a drive): bars of the field's height, as many as the share fills of the width.
- **[S-22606]** **The gauge** (`MeterArch`, `MeterArches`): a band up the left side, along the top and down the right, round at the corners, a fifth
  of the shorter side thick (8 to 24), so it fills a card of any shape. A rate fills it up to its highest in the span. Two directions are one band, the
  second going on where the first ends, against the most both moved together (`MeterLayout.Combined`); so in the bar.
- **[S-22607]** **A larger card says no more** (WR-180), its graph is larger. The span's peak and what else is known are on hover.
- **[S-22608]** **No body holds both a text and a graph**, at any size, in any style (WR-187). The title bar says the figures at its right end
  (`MeterLayout.Overview`), in the longest wording that is whole beside the name. Hidden by the user, or under 100 wide, nothing is said and the graph
  has the whole card; hover says it. Why there is no reading is said in the graph's place.
- **[S-22609]** **Regions** (`MeterFacts.Regions`): usage from 70 % Caution, from 90 % Critical; a battery's last fifth Critical, only while the
  charge is in it and it is not charging. The gauge's and the bar's empty track is divided where a region begins but is plain: a region has its colour only where the
  value fills it (WR-186); of a chart's bar only the part inside a region has its colour. A picture that is a scale (the UV index, pollen;
  `MeterArch.Scale`) keeps its colours on the track; the air's is not filled but has a point ([S-23390]). Tests `MeterLayoutTests`.
- **[S-22966]** **Every graph is bars, an area or a line** (WR-198, `IGraphLook`, `ChartLooks.Graphs`, `MeterTraces`): the shared setting **Graph type**
  ([S-6752], `chartType`) on every system widget's graph style, the single values with a history, the weather, rain, the network adapters, the battery and the
  stock, whose bars have open and close and so have **Candles** first. It is offered only while a graph is drawn (not for the gauge, the bar, the
  processors side by side). The area and the line have the bars' place and scale, a point an update; a gap stays a gap; two directions are stacked in an
  area and cross as lines; only what stands in a region has its colour; an hour ahead keeps its bar's colour. Tests `MeterTracesTests`, `ChartLooksTests`.
- **[S-22967]** **A graph in a frame** (`MeterFramed`): words and icons round a graph, in lines of their own or free over its bars, never on what is drawn (WR-187); the kind says
  for a field and a graph type which steps there is room for, the graph's box and what stands round it, and the graph is drawn as every other is. Tests `WeatherNowTests.S21195_`, `S23380_`.
- The processors, a bar each in place of the hour, are the CPU's own setting (its `SPEC.md`).
- **[S-22611]** **One-fact system widgets** (`FactMeter` over `FactCard`, WR-181): a family of the processor, graphics, memory, battery, drives, network
  and ping stands on this card with its name, its figure and one line, and a graph only of the fact itself. No rows, no causes, nothing asked of
  the hub for them. A share of a whole is said in percent, the amount its line.
- **[S-22612]** **The bar** (`MeterArch.Straight`): one thick bar in its regions over all of the body. A body too low for the gauge's band has it too.
- **[S-22709]** **The bar that fills from below** (`MeterStyle.Rise`, `MeterArch.Upright`): the bar style's box, filled from its foot. One Bluetooth device offers it
  (WR-193), the system widgets do not. A card too small for the reason there is no reading says "--", never nothing (WR-10). Test `ItemSharesTests.S22709_`,
  `DeviceCardTests.S21670_`.
- **[S-22613]** **A value that changes moves nothing beside it** (WR-189, `MeterLayout.Slack`): each figure and each unit in the title bar has the room of its
  widest ("888", " MB/s"), the figure ending at its unit, so the marks, the other direction and the name stay where they are.
- **[S-22690]** **A graph a kind lays itself** (`MeterFacts.Picture`, `MeterMarks`, `MeterMarksView`): in place of the bars, the gauge or the bar a kind may give marks (filled boxes,
  stretches of the gauge's band, icons, names beside a row, targets for the pointer) for a field so wide and so high; the title bar, the margins, the small and the transparent card are the meters' own. The marks share one
  set of sizes (`MeterMarkLayout`: 4 between a few bars, 2 between many, corners of 2, of 5 on a thick bar), stand on whole DIPs from end to end of the field, and where there is no room for the gap it leaves. A mark's
  target may be larger than it and answers hover, a click and the menu by the kind's key. Screen time, Screen time apps and Habit history draw through it. Tests `MeterMarksTests.S22690_`, `PictureWalk`.
- **[S-22691]** **An app in a graph has its icon's colour** (`AppColours`, `ScreenTimeColours`; a mark's `Colour`, WR-210): the hue most of the icon's coloured part has; white, black and grey count
  only in an icon with nothing else, and an app without an icon starts from the glyph's grey. It is made light enough for a dark card or dark enough for a light one, and an app that would look like a busier one
  in the same graph is a shade lighter or darker, else the next hue, so no two are alike. The apps that share one part are the track's grey. Read once an app and theme from the icon the widgets ask for anyway;
  until then the app is grey. Screen time apps and Screen time by app draw so; a sample's apps, which have no icon here, bring their colours (`IScreenTimeSource.ColourOf`). Tests `AppColoursTests.S22691_`.
- **[S-22620]** **Laying out never asks for itself again**: the mark over a widget is moved before the end it stands before (`KitStatus`, a
  transform), never by a margin set after a pass, and an item's gap before its controls follows by whole DIPs: rounded to the screen's
  pixels it never settled. WinUI gives such a loop up after 250 rounds, the desktop frozen meanwhile ("Layout cycle detected").
- **[S-23860]** **One box for the measure and the arrange** (`LaidRoom`). Windows measures a panel in whole pixels and arranges it up to a pixel a panel
  larger. A panel that decides by both what it shows writes one answer in each, every write asks for another pass, and Windows gives the window up
  ("Layout cycle detected"), at every layout from then on. So a panel that measures its parts in its arrange measures them before in the box the last
  arrange gave for the same question; what it asks of its parent follows the question alone. Tests `LaidRoomTests.S23860_`, one a guard over every such panel.
- **[S-23861]** **`--check layout-cycle`** lays the real cards and the real gallery until something has no end: the cards that had none, every kind and
  style over the grid, settings, states, scales and sizes dealt by a seed, and the gallery used at random widths. A cycle, a throw in a layout or a card
  nothing comes back from fails it; a cycle is named with the elements that go round.
- **[S-23862]** **A layout that throws costs one widget, never the desktop** (`LayoutRescue`, `DesktopWindow.Rescue`). A part that goes round
  without end, or throws while it is measured, throws again at every layout after it, for the whole display. So where Themia itself changes
  what is laid (a pass over the cards, a slice of them, the gallery's cards, a tick) the surface is laid at once: where that throws its widgets
  are tried one by one, the one it is shows its error card with Retry ([S-891]), and where it is none of them the open gallery closes. The
  log says the display, its scale, where the gallery stood and the widget's kind, look and size; never a search or a widget's content.
- **[S-23863]** **A Themia that draws no more starts again** (`FrozenRestart`, `AppHost.Frozen`). A layout without end that reaches the UI
  framework's own frame (0x802B0014, logged and "handled") ends its drawing: the process lives, no frame comes again, on any window, whatever is
  taken down or opened after it. That was the frozen desktop. So after an unhandled throw of the UI thread, 3 s without a frame mean that:
  Themia saves, goes and starts again (`--restarted <process> <times>`; the new copy waits for the old one). Frozen again within 10 min it
  starts with its widgets paused ([S-890]), and after that it ends. Both held by `--check layout-cycle --part rescue`, short of the restart itself.
- **[S-22621]** **A list is drawn again only when it changed**: a refresh that brought the same people, its ring, and a resize draw nothing of
  the contacts again; the room the mark takes is told when it changed, and a list's own items are never walked for it.
- **[S-22622]** **The network is read off the UI thread** (`ThisPc.NetworkSource`): Windows walks every adapter for it. The points of a whole
  hour are copied for the one kind that reads them (`MeterTold.Held`).
- **[S-22623]** **A reading writes what stands, it builds nothing** (`MeterArchView`, `DrawnPath`, `HeadView`): the band's stretches, the bars' shapes and the
  title bar's runs are kept and written again where they changed, a name's width and the mark over the bar are remembered. Built anew each second they
  were most of the garbage, and each collection stopped the desktop for about 60 ms. `--check meter-draw` judges it. The tasks too are drawn again only when changed ([S-22621]).
- **[S-22950]** **A picture in the graph's place** (`MeterFacts.Picture`, `MeterPictures`, drawn by `MeterPiecesView`): what is no history of a load (the hours ahead, a
  place on a scale, a day, a month) stands where a meter's bars, gauge or bar do, in their margins and on every size as they do, whatever the style; so
  WR-176..WR-190 hold for it. An answer in words ("Stops in 45m") says its least one ("45m") before it goes a step down. Tests `MeterPicturesTests.S22950_`.
- **[S-22951]** **Bars ahead** (`MeterColumns`): a bar a step of time, now the first, over the whole width; where they would be under 5.5 wide with their gap, the nearer half of them.
  Nothing there is a quiet stub, an unknown one a gap. Values that are never near nothing (a temperature, the air's pressure) stand on their own lowest, which keeps
  three tenths of the height, over at least 3 units, so the bars tell them apart and a steady day is level. One that is awaited keeps its place empty
  under a title bar; a card without one says the value until it comes, never nothing. Tests `MeterPicturesTests.S22951_`.
- **[S-22952]** **A place on a scale** (`MeterLevel`: the UV index, pollen; without regions how far along, the sun's day and the moon's way): the thick bar of [S-22612] in the scale's
  bands, or the gauge's band, filled up to the value, each band in its own colour (WR-43); what is ahead is faint.
- **[S-23390]** **The air quality's place is a point** (WR-220; that widget alone, owner, 2026-12-25: "Only air quality"; `MeterLevel.Held`, `MeterArch.Held`, `MeterArches.Point`): nothing is filled.
  Every step of the scale always has its colour, muted, and the one the value is in, the one its word names, stands at full strength. The point
  is a disc on the gauge's band, a ring parting it from the step under it, and on the bar a slider's mark from edge to edge with the track free round it, the one the day's bar has ([S-22953]).
  Every other bar and gauge is filled as ever. Tests `MeterLayoutTests.S23390_`, `AirQualityTests.S23390_`.
- **[S-22953]** **A day** (`MeterStrip`): one thick bar from midnight to midnight, its stretches in their colours, a mark at now that stands free of them. Tests `MeterPicturesTests.S22953_`.
- **[S-22954]** **The moons** (`MeterMoons`): discs from tonight to the next full or new moon in equal steps of time, as large as the card lets them be, side by side, on a high card
  under each other; never two for one day, and where one has room, tonight's. Tests `MeterPicturesTests.S22954_`.
- **[S-22955]** **A single value is words on a low or small card** (`MeterFacts.Worded`): its graph and title bar begin at 80 high and 100 wide; under that it is name, figure and one line, as
  every one-fact system widget is. A widget of its own (the weather now, the rain) is its graph there. The bar is asked for again when the reading comes. Tests `MeterPicturesTests.S22955_`.
- **[S-22956]** **The sky's and the scales' colours** are tokens (`ColourRole`, App.xaml): the sun, the moon and the six bands of a scale, light and dark.
- **[S-22957]** **A widget on the meters' card that is no meter** (`MeterFrameView`): it hands over its title, its facts, or why there are none; the frame, the message, the pointer's
  light, the title bar's settings and the roll-up are the base's. The weather summary, rain, air quality, the sun and the moon stand on it.
- **[S-22958]** **The one-fact widgets of the sky** (`FactMeter`) are on the same card as the system's ([S-22611]): the weather, the air, the sun's and the moon's times. The graph is only of
  the fact itself: its bands, its place in the day or the month, or its coming hours; one without any (cloud cover, high and low) is words at every size. The hours fill the
  card, scaled to their highest; a share of a whole stands on the whole, and next to nothing never fills more than its part of a quarter of the kind's scale. Tests `MeterPicturesTests.S22958_`.
- **[S-22630]** **A change after the figure** (`MeterFacts.Change`, a stock's) stands in its own colour after it, and a smaller fact before it
  (`Detail`, one share's price before the worth); all in the room of their widest ([S-22613]). In a narrow title bar the detail goes first, then
  the figure is rounded, then the change goes. A lead (a logo) stands before the name. Tests `StockFactsTests.S21108_`.
- **[S-22724]** **A second quiet fact, and one button** (the Recycle Bin's "37 items" and Empty): without a change `Detail` stands before the figure and leaves the title bar first; a kind's one
  button (`MeterFrame.Button`) stands at the bar's end, and an old reading's sign takes its place. Tests `BinFactsTests.S21692_`.
- **[S-22631]** **A history that is over** (`MeterFacts.Trend`, `MeterTrends`, drawn by `MeterTrendView`) fills a meter's bars' field, to the same margins:
  bars (as wide as the field gives them, the last the last value), the area under its line, or candles. It is scaled from its lowest, which keeps a fifth of the
  height, to its highest. Tests `MeterTrendTests.S22631_`.
- **[S-22632]** **A span not over yet** (`MeterTrend.Ahead`): the periods still to come keep their room, empty, at the end, and the moment under the
  pointer is read over what is drawn; a candle's wick stands on whole DIPs. Test `MeterTrendTests.S22632_`.

- **[S-20950]** **The span** (`MeterSpan`, `MeterSpanTrack`): a series over the config's span ([S-20965]) in 120 parts, each its mean and
  its peak, by absolute position, a part without a reading a gap; with it the average, highest (and when), lowest, what was moved (a rate's
  sum over time), how long it has been at rest and how much of the span is filled. A reading is folded once, as it comes in.
- **[S-20951]** **The line graph** (`MeterPlot`, `MeterPlots`), which the weather and sky facts' cards draw: a line of
  the means, its last point the live value, over a wash up to the peaks, 2 of air at the top and foot; parts are joined
  until a line point is 4 wide and a wash point 2; a single reading is 4 wide in both. A share stands against 100 %, a
  rate against its own peak. The meters draw bars ([S-22604]).
- **[S-20952]** **Facts, not layout** (`MeterFacts`): a kind maps what it read onto a figure, what it means, its peak,
  its rows, its programs. A text has wordings from long to short and is drawn whole in the longest that fits at its
  widest value (`MeterWording.Held`), so a changing figure never changes the wording. So is a live figure
  (`MeterWord.Held`, `HeldUnit`: a rate "888 MB/s", a share three digits): what a card says, where and on which step
  never follows the value; what is said while nothing goes on ("Quiet for 3m", `MeterFacts.Instead`) stands in the
  context's place. Only a program's, drive's or connection's name may end in an ellipsis.
- **[S-20954]** **Two directions are never added up** (`MeterDirection`): each has its figure, its meaning, its rows, its graph and its scale.
  A mark keeps 4 from its figure: the figure's unit goes first. The second's line and dot are a step of the accent of their own
  (`ColourRole.AccentSecond`: the accent itself in dark theme, its first lighter shade in light), opaque like the first's, so both are seen
  over a picture too; only a wash is see-through. On a card at least 3 : 1 in Windows' blue. Tests `DesignEngineTests.S20954_`.
- **[S-20955]** **The figure warns, nothing else** (`MeterWarning`): Caution or Critical at the pressure rule's levels ([S-1123]), at every
  size, and the track that shows the same share. Unit, share, words and graph never.
- **[S-20956]** **The words of the span** (`MeterWords`): said once in a card (`MeterWording.Span`): by the legend over
  the graph where one stands, else by the headline's line, "in the last hour", in less room "in 1h" (`MeterWords.In`),
  never by a row; another span or one still filling says its length ("Last 12m", "in 12m"). What is counted over the
  span never stands without it (`MeterWording.Timeless`): an amount only with those words or under the legend, in the
  least room without its verb ("11.3 GB in 1h"), and a larger card never says it in fewer words: beside a peak it is
  said in short until both are whole with the long wording, and the peak waits until the verb is whole beside it; a
  peak also beside its graph; a peak says when it was, or "now". A length of time, a clock time, a percent and a size
  are the app's own formatter's (`Formatting`, `LocaleFormat`), never worded here.
- **[S-20957]** **Numbers**: a rate has three digits at most (under 10 with one decimal, 1000 KB/s is "1.0 MB/s"); an amount moved keeps one
  decimal from a gigabyte on. Under half a kilobyte a second is nothing: written "0 MB/s" and at rest (`MeterWords.AtRest`).
- **[S-20958]** **The card** (`MeterFrame`, `MeterPanel`): the lists' title bar, without search, over the body one rule lays (`MeterLayout.Fit`), every part on
  the family's steps and on whole DIPs, none on another at any size.
- **[S-20959]** **Names and figures.** Natural 300 x 130. A figure stands whole wherever words stand; a name is said whole, else in a shorter wording
  (`MeterNames`), cut only before the short one it ends in, with three letters left; more room never says less of it.
- **[S-20960]** **The figure beside the title**: in the longest wording that is whole, held at its widest, so neither follows the value; the brief unit
  ("3.4 M") stands only where the whole one has no room even without the chevron, and a shorter name where the figure has none beside the longer one
  (`MeterLayout.RolledTitle`).
- **[S-20967]** **A card without a reading says why once** (`MeterFacts.Bare`): the reason in its longest whole wording in the figure's place, at 14 in a card, 12 under
  its name in a smaller one, beside it in a line; the "--" stands only where no wording is whole, so no size is blank.
- **[S-20964]** **A kind writes its source and its config** (`MeterCard` over `MeterFeed`; a kind of another source
  holds a `MeterFrame`, which lights the card where a click opens something, [S-15745]): `MeterSource.Say` maps the
  reading, the spans (`SpanCount`, `SpanValue`) onto facts. The process list is read on its own cadence ([S-2503]) and
  only while a row of it stands; Windows' own programs have names that say what they do (`MeterPrograms`).
- **[S-20968]** **An old reading** (`MeterStale`, `MeterFacts.Stale`): where a source answered and then fails without saying why, the last
  reading goes on standing in the tertiary level, its unit with it, the graph ends where the readings end, and the title bar says since when with the warning
  mark ([S-21186]); the name outlasts the words: without room for both the mark stands alone and says it on hover (`MeterStale.Bar`). Without a bar a line, a row and a narrow card say it in words,
  or by the time alone ("10:42 AM") where those have no room; where neither has, the dimmed figure and the hover do. A reason (a drive gone, no connection, no answer) is said
  instead of it, with a capital. Tests `MeterLayoutTests.S20968_`.
- **[S-20969]** **A figure that warns has a ground** (`MeterFacts.Plate`): on a Transparent card a Critical or Caution figure brings a plate of its
  colour's own ground under the whole card (`ColourRole.CriticalGround`, [S-21058], `CautionGround`), with the card's own corners
  (`IWidgetCorners`, [S-11883]) and sides; never
  coloured text on a bare wallpaper. Tests `MeterLayoutTests.S20969_`.
- **[S-20965]** **Time span** (`ITimeSpan`, `MeterConfig`, `MeterMenuLines.Span`, `SharedSettings.TimeSpan`): 1, 5, 15, 30 or 60 minutes, an
  hour by default: what the peak, the average, the amount moved and a rate's gauge are of; the bar chart shows the newest updates ([S-22604]). A stored span none of these becomes the nearest, said. Tests `MeterConfigTests.S20965_`.
- **[S-21387]** **No answer stands at the chart's foot** (`MeterPlot.Missed`, `MeterSpan.Missed`): an update asked in vain is a Critical bar 2 high
  at the foot; a moment nobody asked in is a gap alone. Tests `MeterSpanTests.S21387_`, `MeterLayoutTests.S21387_`.
- **[S-21388]** **A state in the narrow form** (`MeterFacts.State`): where the figure says nothing, one word stands under it from 60 x 60
  on ("--" over "Offline"). Tests `MeterLayoutTests.S21388_`.
- **[S-21389]** **The points themselves** (`MeterTold.Held`, `MeterPoints`): the series' points as they were read, up to the longest span,
  for what a mean over parts of the span no longer says (a ping's losses, its jitter, a silence); in a debug render a made-up state's own
  points. Tests `MeterPointsTests.S21389_`.

## Responsive layout (shared foundation)

*Retired by [S-11800] (2026-11-12): content decides a widget's size ([S-2438]..[S-2449]); no size decides
its content. What is left of this section is how a view measures the fixed parts its config states.*

- **[S-662]** Lines and rows are counted whole, one arithmetic and one 0.5 DIP rounding tolerance for
  all of them (`LayoutMath.WholeLines`, `LayoutMath.Tolerance`; a family row's `RowRules.Fit`).
- **[S-663]** The card tells a view that implements `IWidgetSizeAware` its slot (`WidgetArea`, the card
  less its header), once per layout pass that changed it, never unmeasured; the view measures its fixed
  parts on it (a graph's length, where a text wraps, a grid's cells), never chooses them by it. A view
  that lays out by its own measure does not implement it.
- **[S-12400]** **Items fill the content** *(amended 2026-11-20 by [S-14810]: repeated items keep their one size and
  the last is cut; nothing shares the room)* (owner's rule, 2026-11-15: "the items stretch from side to side … and also
  from top to bottom"). A widget's items (rows, columns, cells, a bar's track) together fill its content area edge to
  edge at every box in its range, a box rounded up to whole grid cells ([S-11807]) included: no empty band at the end
  or the foot, nothing huddled in a corner. The room the items do not need is shared evenly among them (whole device
  pixels at the display's scale, the rest to the first items); text stays the family's tokens and the items stay the
  config's ([S-11800]), their order and alignment kept, the header at the top. Rolled out kind by kind, the weather
  widgets first ([S-12401]..[S-12403] in their modules). Since [S-14810] a list's rows stand at their one size from the
  card's top edge (`ItemSize.Reach`). Tests `ItemSizeTests.S12807_`.
- **[S-12410]** **Items fill the box, no spacing between them** *(amended 2026-11-20 by [S-14810]: a row, a list's rows
  and every repeated item keep their one size, the last cut by the card; what grows with the box is a one-readout
  block, a graph's plot and the month's cells)* (owner, 2026-11-15: "they should try to fill up the space better … not
  by adding content but just by stretching their contents to some extent"; "the items should try to take up all the
  space inside the widget, without having any padding to the widget border"; 2026-11-19: "in terms of design i want the
  widgets all to have the same design philosopy, the items have no spacing between them and they try to take up the
  whole space from top to bottom and left to right"; "go over all the widgets and design them in the way i said"). One
  pure rule (`ItemSize`, `Themia.Sdk/Widgets/ItemSize.cs`): along an axis the items touch one another from the room's
  start, each at its size (a row its optimal, [S-14810]); a text, a readout, a status line, a button keep their length
  (the family's type steps); with no row among them the items stand together, centred ([S-11800]: no item is ever added
  or dropped). Rows: [S-12807]. Across, rows, bars and charts span the content's width. **No inset to the card's
  border**: rows, list rows and their fills run edge to edge (the 12 side inset is the row's own padding, so text stays
  off the border) and from the content's top to the foot's inset line ([S-12807]); charts and tiles run edge to edge;
  the header keeps its inset. A fill at a card corner takes the card's corners (the card's clip; a tile's own round
  fill through `IWidgetCorners`, [S-11883]). docs/WIDGET-KIT.md 17.4. Tests `ItemSizeTests.S12807_`,
  `KitTests.S12807_S14810_`.
- [S-665]: moved with the Clock widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Clock/`).
- **[S-666]** **Concise first** (user rule, replaces "empty space at L/XL means a missing rung"; since
  [S-11800] nothing grows with the card, and the rule holds for what a config may add): a widget shows
  its own content. A setting may show more of its own items (more rows or columns, a larger number, a
  meter's history) or one closely related detail of them, never a new feature: no control that belongs to another widget or to Windows (the mixer's output-device
  picker), no secondary panel (detail, reading or Today panes, a note list), no counts or stats
  footer, nothing "because there is room". Room the core content cannot use stays empty. The
  rungs retired under this rule are marked *(Retired …)* in their sections ([S-1222], [S-1229],
  [S-1231], [S-1306], [S-1363], [S-1384], [S-1427], [S-1443], [S-1496], [S-1497], [S-1569],
  [S-1624], [S-763], [S-767], [S-768], [S-783], [S-1213], [S-1274], [S-1285],
  [S-665], [S-1571], [S-1323], [S-1284], [S-1469], [S-1475]; the stock
  facts and range chips, [S-2770]; the mixer's percent, [S-2771]).
- **[S-3860]** *(Its hero ladder retired: no widget's number grows with its tile; the meters, the GPU,
  the detail widgets, the price and the rate are on the family's Readout, [S-6702].)* A formatted reading is split for a
  readout by `ReadoutRules.Split`: the leading figure (digits of any script, `.` `,` and the Arabic
  separators) and the unit after it with the space that stood between ("42" + "%", "1.2" + " MB/s");
  a text that does not start with a figure and a unit ("--", "%42", a direction mark, "1 234 ms")
  is drawn whole, never reordered. The fit measures a worst-case reading as it is drawn (the number
  at the step, the unit at the unit's step), never all of it at the number's size.
- **[S-3850]** **The add footer** (every widget that adds an item in place: Habits [S-1427], Tasks [S-780]). One Row
  block of 32 ([S-6711]), built only by `AddFooterRow`: the + glyph as its lead and its name the secondary Body line
  ("Add a habit", "Add a task"), the card's side inset, the row hover; a tap swaps the line for the widget's text box,
  the one inline box standing in the line's words with the row's ring on ([S-13950]: the row keeps its height) (Enter
  adds and keeps it open, leaving it adds and closes, Escape cancels). It stands **on the card's foot** at every size
  and with any number of rows (owner, 2026-12-17, WR-110: "add task should be sticked to the bottom"; until then it
  stood right under the list's last row, WR-5): the list sits at the top and scrolls above it, the last row the card
  reaches cut by the add row's top, and the room a short list leaves stands between its last row and the add row; a
  list's state (the empty message) stands in that room, between the head and the add row. The inline check judges it in
  every state it draws (`InlineFit.Footed`; the rest states `few`, `empty` and `done` too); tests
  `InlineFitTests.S3850_`. It shows wherever an add is possible, always, and the list's height counts it (Tasks
  [S-2440], Habits [S-11530]). It takes no keys of its own; the editor in it keeps the widget's lease ([S-809]) while
  it is open.

## Widget polish 1 (POLISH-1)

Keyboard lease in the remaining lists, Accounts links, and four layout gaps.

- **[S-1560]** One key vocabulary: `ListKeys.Decide` takes the lease's `WidgetKey`. Keys a list has no use for
  (Left/Right, Tab, Space) decide `None` and go on to the surface; the Menu key (or Shift+F10) is `ListCommand.Menu`,
  the focused row's menu. Mail implements `IWidgetKeys` (no view `KeyDown`): Up/Down, Page Up/Down, Home/End, Enter
  opens, Delete deletes (Mail, where the account allows), Menu, Escape (also every lease end) clears the row focus.
- [S-1561]: moved with the Clipboard widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Clipboard/`).
- **[S-1564]** `IWidgetKeys.WantsKeys` (default true): a view whose keys belong to a part shown only
  at some sizes says no while it is off screen, so the click does not take the keyboard. The card's
  `TakesKeys` honours it.
- **[S-1568]** RSS: the Menu key opens the focused item's menu.
- [S-1569], [S-1988]: moved with the Bluetooth widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Bluetooth/`).
- [S-1380], [S-6401], [S-1381], [S-1382], [S-1383], [S-1384], [S-1385], [S-1386], [S-1387], [S-1388], [S-1389], [S-1390], [S-1995], [S-1391], [S-1392], [S-1393]: the Shortcuts widget's (a list of many), retired with it on 2026-11-13; what is still true of one shortcut is an own desktop icon's, in the Desktop icon module's `SPEC.md` (`src/Widgets/Themia.Widget.DesktopItem/`, [S-9500]..[S-9514]; the kind `shortcut` was merged into `desktopItem` on 2026-11-14).

## Single metrics (METRICS)

Owner, 2026-11-20: "the individual weather facts like pressure have a way to high height. the contents should also fit to
the height so that the top and bottom spacing is the same as on other widgets." / "split the air facts into individual
widgets too." / "add premade groups for the air facts and weather facts." / "split all the other widgets that are alike to
the weather and air facts into individual metrics too. use the same base component for all of them. you should also have
the option to show trendlines as well or just the trend with arrows." Every one-reading widget is a **single metric** on
one base, since 2026-12-23 **one record a kind** ([S-21960]..[S-21979]), since 2026-12-25 drawn on the meters' card ([S-22611], [S-22958]). Owning files: `Themia.Sdk/Facts/`: `FactCard.cs` (the record a
kind gives), `FactSizes.cs` (the natural sizes, and `FactReach`, what a card may ask its feeds for),
`FactPictures.cs` (the pictures as data), `FactGraph.cs` (the graph), `FactLevels.cs` (the one table of levels), their words in
`Localization/Locales/facts/`; `Themia.Sdk/Widgets/Metrics.cs` (the styles, the natural size, the span, the plainest record),
`Themia.Sdk/Modules/MetricKind.cs` (a kind as data), `Themia.Sdk/Model/Configs/MetricConfig.cs`; `Themia.Sdk.WinUI/Facts/` (`FactRowsView.cs`), `Themia.Sdk.WinUI/Widgets/MetricView.cs` (+ `.Preview.cs`: the one view),
`Widgets/Details/SystemMetric.cs` (the system families' half over the hub), `Modules/MetricModule.cs`, `Shell/MetricMenuLines.cs`,
`Themia.Core/Storage/KindMerges.cs` (the one in-place replacement: the graph kinds); the families are their projects: Weather facts, Air
facts, CPU, GPU, Memory, Network, Ping, Battery and Drive facts, Sun times and Moon times (`src/Widgets/Themia.Widget.<Family>`, each a
`ThemiaWidgetFamily`, [S-6901], with its own `SPEC.md`). `Themia.Sdk/Readings/FactMeter.cs` puts a record on the meters' card. Tests: `FactCardTests`, `FactLevelsTests`,
`MetricRulesTests` (Core), `MetricFitTests` (every kind), each family's, `GraphMergeTests.S14713_`, `ReadyMadeGroupsTests`.

- **[S-21960]** **One record, three classes.** Every one-fact kind gives a record (`FactCard`), and `FactMeter.Of` puts
  it on the meters' card, which alone says what of it stands in a box and where ([S-22611], [S-22958]). No glyph before
  the name. A kind is **Live** (a reading that moves: natural 300 x 60), **Moment** (fixed for the day: a time, a date,
  a single pollen: 300 x 30) or **Constant** (a count, a size, a maker: 300 x 30, never a picture, a graph or a
  colour); the sizes are `FactSizes.Natural`. Tests `FactCardTests.S21960_`, `MetricFitTests.S21960_`.
- **[S-21961]** **The record** holds what the card and the pointer's words read, nothing else. Names, figures, tags and the context's pieces are each given
  in every wording they have, the longest first; the card takes the longest that fits **whole**.
  What the card can word itself it takes as a value and words through the app's one formatter: a length of time, a clock time and a share
  (`FactFigure.Of`, `FactFigure.Percent`, `FactSay.In`/`Until`), and since when an old reading holds (`FactCard.Stale`).
- **[S-21963]** **The figure** is its numbers and their units; a formatted text is split by `FactFigure.Read`, and two figures written alike are one. The card
  shows the first; an amount of a whole ("419 of 931 GB") stands as its share, or without the whole, which its line says ([S-22611]). Its short
  form (`FactCard.ShortFigure`) stands where the whole has no room. Tests `FactCardTests.S21963_`.
- **[S-21964]** **The one line** under the figure is the card's own (`FactCard.Says`), else the level's word, else the note, the limit, or the first
  piece of the context (another one where the record names it, `FactCard.Line`: the page file's "memory moved to disk"). A word the figure holds already ("Fair 25") is not said again, nor in the pointer's words. Test `FactCardTests.S21964_`.
- **[S-21965]** **The pictures are data** (`FactPictures.cs`): the steps, the day's track and the moon's cycle; a kind has one, or none, and the meters' card
  draws it ([S-22958]). A share of a whole is no picture but `FactCard.Share`, the gauge's ([S-21970]).
- **[S-22400]** **The level segments** (`FactSegments`): one a band of an index (five of the UV, six of the air on either scale, three of a pollen, at whose
  foot none in the air stands), each in its own colour, and where the value stands among them ([S-22952]).
  Bands and which one holds are the table's ([S-21968]), so segment, word and colour never disagree. The weather's UV and the air's share them. Test
  `FactSegmentsTests.S22400_`.
- **[S-21966]** **The busiest program** is the process count's one piece of context (`FactPrograms`), called what it calls itself. No other program, partner
  fact or cause is in a record, for no card draws one (WR-181, [S-22611]). Test `MeterProgramsTests.S21966_`.
- **[S-21967]** **One graph a card, of the fact itself**: its history (`FactHistory`), or what is expected (`FactCourse`, on a fixed or stepped scale). There is
  none of anything else than the fact. A service's hours start an hour before now. Tests `FactCardTests.S21967_`.
- **[S-21968]** **One table of levels** (`FactLevels`): every judging word and colour of the one-fact cards, with where it begins and why, in one
  file, a long one with a shorter one. A colour is only ever past a level, and its word goes before the note and the limit. The worst air is "Hazardous" on both indexes. Tests `FactLevelsTests.S21968_`.
- **[S-21969]** **States.** Not read yet, not here, offline: "--" and the reason as the only line, no picture or graph. An old reading
  kept (`FactCard.Stale`) stands in tertiary text, in no level's colour, with the meters' card's own sign of an old reading. The time it was read is the pointer's
  words'. A real error with nothing held is the message base ([S-18673]). The pointer's words say everything the record does. Test `FactCardTests.S21969_`.
- **[S-21976]** **A card is laid by its widest value, never by the present one**, so it stays while the value moves. A figure and a phrase say how wide
  they can get (`Held`), a level's word has every word its reading can get (`FactLevels`); the meters'
  card gives the figure and the line that room ([S-22613]). Without it a text is as wide as it is. Tests `FactCardTests.S21976_`, each family's
  over `MeterWalk.Same`.
- **[S-21970]** **Two styles**: **Card** and, on a drive's used and free and a battery's health only (a share of a whole that does not change),
  **Gauge** (natural 160 x 130, `FactSizes.Gauge`): the meters' gauge of the record's share ([S-22612]).
  Only those three configs have a style (`IMetricStyle`); every other card has none, in its config or on its page. Tests `MetricRulesTests.S21970_`, `MetricFitTests.S21970_`.
- **[S-21971]** **A card asks for what it shows.** `FactReach.Card` is that at every size: the fact's neighbours in words and its own graph (WR-181). The view hands it to the family, which holds those feeds alone, never faster than before. A place's hours are asked by the
  card as soon as it says a sentence ("up to 13° at 3 PM"): one cached request a place, never by the background sync. Test `FactCardTests.S21971_`.
- **[S-22240]** **A part of a whole in bytes** is said one way everywhere on a card (`FactBytes`): the figure "2.2 of 8 GB", its short form "2.2 GB", its
  limit "of 8 GB" and what is left of it. Beside its whole the part is in the whole's unit, with one decimal under 10 and two under
  0.95: "0.87 of 931 GB", "0.04 of 1.8 TB", so the whole beside itself is as wide as the pair gets, and its form never follows the digits. Alone,
  as the rest is, it has its own unit: "38 GB", "888 MB". Tests `FactBytesTests.S22240_`.
- **[S-22246]** **A family's live values are held at the card's own widest** (`FactHolds.With`, over [S-21976]): the record built once more from the widest
  reads lends every figure and phrase its room; the widest part standing alone is `FactBytes.WidestAlone` ("888 MB" of 8 GB). Test
  `FactBytesTests.S22246_`, and each family's own.
- **[S-21972]** **The styles that went** (thin row, row, tile, graph behind, graph below) load as Card in the box they
  were saved with, logged ([S-21330]); on a kind without a style the key itself, a stored trend and chart type are
  unknown keys, dropped loudly. Tests `MetricFitTests.S21972_`.
- **[S-21973]** **The hours are a setting** where the service sends a fact by the hour (`MetricKind.Hours`): the weather's Automatic (24 at every size,
  WR-180), 12, 24 or 48; the air's Automatic (24), 24 or 48. One not offered is the nearest, loudly. A shared setting
  (`SharedSettings.MetricSpan`). Tests `MetricRulesTests.S21973_`, `MetricFitTests.S21973_`.
- **[S-21974]** **What every record must hold in every box** is one shared check (`tests/Shared/MeterWalk.cs`): the record on the meters' card, from 20 to 800
  both ways, with and without the title bar: every part inside, none on another, whole DIPs (`Holds` at every ten, `Sweep` at the forms' turns for a kind
  of many states, `Same` for two states of one form). A word or a figure that has no shorter form ("Akkubetrieb", an address) is cut in a card
  narrower than itself, so its sweep begins where it fits. Tests `MetricFitTests.S21974_`, each family's.
- **[S-21977]** **What is still to be read has its place** (`FactCard.AwaitsGraph`): the graph of a sky's fact whose hours are asked for and not yet here keeps
  its place while they come, so the card does not move. *(The figure that took a large card's spare room is retired 2026-12-25 with the plan: the meters' card types its figure.)*
- **[S-21978]** **A figure that warns has a ground** on a Transparent one-fact card too (`MeterFacts.Plate`, `MetricView`): the plate of [S-20969], the
  level's own ground under the whole card, on which everything stands as on a card. Tests `FactCardTests.S21978_`.
- **[S-22440]** **The day's track**, the picture of every card about the sun (`SunTrack` in `Themia.Sdk/Facts/SunTrack.cs`): the day from midnight to midnight, on the clock the card writes, as one line. Sunrise to sunset is the sun's
  yellow, first to last light its fainter step under it; now stands on it. A day whose light ends past midnight, or whose rise is after its set on that clock, is light at both ends of the line; a day
  without a rise and a set is light from end to end or not at all; one end alone reaches midnight. No word stands on it. Tests
  `SunTrackTests.S22440_`.
- **[S-22441]** **What a card about a moment of the sun's day says** (`SunCards.Of` over `SunDays`, `Themia.Sdk/Facts/`): one pure rule for the
  sun times and the weather's sunrise and sunset; a family gives the kind's names, its clock's zone and its days (the sky's, or the service's
  own times). The figure is the next time it comes, tomorrow's once today's is over, "tomorrow" its line: the time alone would read as today's.
  The reason is "in 5h 56m": whole minutes, rounded down, the last one 1m. The
  context is what it means: first or last light, how long that is from sunrise or sunset, how high the sun stands at noon. The picture is [S-22440]'s of the moment's own day. Where the sun does not do it the figure is
  "--" and the reason "Light all day", "Dark all day" or, for a dusk that never gets dark, "Light all night". Tests `SunCardsTests.S22441_`.
- **[S-22442]** **What the daylight's card says** (`SunCards.Daylight`): the day's length, short in its hours; "5h 56m left" while the sun is up, before
  sunrise from when, after sunset when it is light again (not the next day's length, mostly the same to the minute); "light until 4:38 PM" for the
  pointer. Where there is no next light to name (the last day before a polar night) the line is "longer" or "shorter", against yesterday from a whole
  minute on, else over two weeks. A polar day is 24h, "Light all day"; a polar night "--" with "Dark all day". Tests `SunCardsTests.S22442_`.
- **[S-22443]** **A sun's or a moon's card keeps its form while the time runs** ([S-21976]): its times, dates and lengths have
  the room of the widest there is ([S-22444]): a length that of one under a day, a twilight's under two hours, a
  share the whole's (`FactHeld`). Tests `SunCardsTests.S22443_`, `MoonMetricTests.S22450_every_live_wording_…`,
  `MoonMetricTests.S22451_a_phase_card_…`.
- **[S-22360]** **What hours ahead say in one phrase** is one rule (`Themia.Core.Widgets.HourCourse`): the first highest and the first lowest hour, the
  first hour a level is reached or left, and where the course goes next: the end of its first stretch that moves by at least the caller's step,
  a wobble under it turning nothing, and whether it turns there or the hours held end first (then nobody may say how far it goes). A gap is
  passed over. Tests `HourCourseTests`.
- **[S-19842]** **A kind's description may write figures** (`MetricKind.DescriptionFacts`, the module's
  `WidgetDescriptor.DescriptionFacts`): "in 15-minute steps".

- **[S-14602]** **Defaults, never hidden** (WR-10): without a reading the figure is "--" and why the card's one context ([S-21969]); a
  reading kept through a failed refresh stays and says since when.
- **[S-14604]** **A family a project, a kind a metric.** A family's kinds are data (`MetricKind`: id, the metric's key,
  glyph, class, the name, the add page's name, description and search words, the config); each kind is a sealed module
  (`MetricModule`) and config of its own, all at home in the family's add-page folder (each one home, in the family's
  order) under the subject: Weather facts, Air facts, Sun times and Moon times under Weather; CPU, Memory, GPU, Network
  and Ping facts under System; Battery and Drive facts under Devices. A system family's facts come from the SDK's
  detail rules (the sheet, each fact with its key and its number) through its part (`SystemMetricPart`) on
  `SystemMetricView`; the weather's, the air's, the sky's and the drive's through their own views. The multi-row facts
  kinds (`airFacts`, `cpuFacts`, `gpuFacts`, `memoryFacts`, `networkFacts`, `pingFacts`, `batteryFacts`, `driveFacts`,
  `sunTimes`, `moonTimes`) are gone.
- **[S-14605]** Debug renders: every family's own states (sample, stale, failed, unavailable, ...); a system family names its own with the read each
  shows beside its part (`SystemMetricPart.PreviewReads`), the shared view lists and shows them. `--style gauge` draws the gauge, `--span h` the hours.
- **[S-14607]** **The groups** (owner, 2026-11-20: "add premade groups for the air facts and weather facts"): **Weather
  facts** (every weather reading, a metric each, in the facts' order) and **Air quality** (the index over UV, PM2.5,
  PM10, ozone and the worst pollen); the old cards' groups are their reading over the old card's four metrics (**CPU
  details**, **Memory details**, **GPU details**, **Network details** with its adapters, **Ping details**, **Battery
  details**, **Drive**), **Sun** and **Moon** the graphic or reading over its three times, **Weather** and **Weather
  station** the reading over its metrics; each starts with its Header ([S-12485]), every metric a thin row (30 tall), touching;
  a group's graphs are metrics in Graph below, each box its base's ([S-19403]).
- **[S-17690]** **No widget of a picked metric** (owner, 2026-12-08: "the metric concept i want gone. this should be put into
  individual widgets again."): the Metric widget (`metrics`, one widget whose metric the user picked from a catalog of 33) is
  gone with its project, its gallery box and its tags ([S-16300]..[S-16341], [S-16900]..[S-16903]); every reading it offered
  is an individual widget's (the meters, the single metrics here, the stock and rate widgets), or none (the readings no widget
  shows: snowfall, sunshine, nitrogen dioxide, the hourly chance of rain, the pollen forecast as a graph, a drive's reads and
  writes apart, the daily graphs of a week's lows to highs, rain, wind and UV; the host data it alone read went with it: the
  hourly snowfall, cloud cover and sunshine, the daily snowfall, the hourly pollen, the `rw|` disk series, a graph's look at a
  point under `--hover`, the kit status's compact line, and the day back the hourly requests asked, `past_hours=1` again as
  [S-12700]). Nothing placed converts: the app keeps no backwards compatibility.
- **[S-14705]** **The metric lights under the pointer** (owner, 2026-11-20: "the metrics should also have a hover effect. they
  should open the datasource when clicked / page that shows that metric"): the whole metric is one item, the card edge to
  edge (its base's item, its graph inside it, `ItemMark`), in the card's corners (`IWidgetCorners`); where it opens
  something it takes the item layer's row fill at rest, hover and pressed (`ItemFill`, as every row that opens; WR-13:
  exactly the item under the pointer; WR-12: only its fill changes). A metric that opens nothing (its kind has no source,
  a place not set yet) lights nothing. A drive's card lights through the same item while its drive is pointed at
  elsewhere on the view ([S-11903]): one fill, never two. `--hover`/`--pressed` renders show it.
- **[S-14706]** **A click opens its source**, declared on its kind (`MetricKind.Opens`, a `MetricOpen`: the target for the
  card's config), one path for every metric, the page its family's own widgets open
  (`MetricOpens`): the processor's, the memory's and the graphics' facts Task Manager ([S-2011]); the network's and the
  ping's Settings' network status ([S-2019]); the battery's Settings' Power & battery ([S-2023]); the weather's and the
  air's MSN Weather's forecast for the card's place ([S-2006], as the weather and air graphs; no place, nothing); a drive's
  its drive in File Explorer ([S-2032]). The sun's and the moon's times open nothing (the Sun and Moon widgets open
  nothing). Opened through `IWidgetHost.Launcher` only; a click is the release without a move ([S-13060]: a drag never
  opens, [S-2000]). Tests `MetricFitTests.S14706_` (every kind declares one or is listed with none).
- **[S-14707]** **Enter opens it too**: a metric that opens something takes the keyboard on a click and
  opens its source on Enter (`IWidgetKeys`). Its card menu has no line for it (until 2026-12-25 "Open Task Manager" and the like, [S-23694]).

- **[S-14713]** **The graph kinds are their metrics' graphs** (owner, 2026-11-21, above): the weather graphs and the system
  histories are gone as kinds, each the metric it drew with its graph shown: `temperatureGraph` the temperature
  (`weatherTemperature`), `humidityGraph` the humidity, `windGraph` the wind, `pressureGraph` the pressure, `uvGraph` the
  UV index, `rainGraph` the precipitation (its Next 2 hours style too: those are the rain widget's, `rainNextHour`), `airQualityGraph` the
  pollutant it drew (PM2.5, PM10, ozone) or the air quality index (`airIndex`, also for NO₂, which has no metric);
  `pingHistory` the ping's average. `cpuHistory`, `memoryHistory`, `gpuHistory`, `diskHistory` and `batteryHistory` stood
  in for the CPU load, memory in use, GPU load, drive activity and battery charge metrics until those retired (2026-12-11,
  WR-58: owner, "Drop them"): a placed one now drops loudly as an unknown kind, as `networkHistory` does (removed
  2026-12-08 with the download's metric: `networkDownload` is the Download widget now, [S-1194], and takes no history's
  place). A placed one is
  replaced in place on load (owner, 2026-11-20, of the facts cards: "Replace in place"; `KindMerges`, the load's one kind-replacement pass, before the typed
  read): the metric its config names (`MergeFrom.When`: the air graph's measure) or the one that takes the rest, the same
  id, spot, look and settings (the place, the drive, the adapter, the host, its chart look), its style Graph below, its window or
  span its `span`; what the metric does not have (the gusts' and the chance's second line, the wind's arrows, a scope of
  every drive, the index's scale) is dropped by the load, loudly ([S-1050]). One logged line a replaced widget. Which
  metric stands in for which graph the kinds declare (`MetricKind.Merges`, `WidgetDescriptor.Merges`). The ready-made
  groups that held them hold the metrics in Graph below; the add page lists the metrics alone (a reading left alone in its
  family stands in its subject). The stock's and the exchange rate's histories are not single metrics yet and stay.
- **[S-16230]** **The parts of a widget that is back fold into it in place** (owner, 2026-11-22: "basically reset them to
  what they were a few days ago"; "before 19th. but the single metric widgets stay"). A kind split into parts 19-22 Nov
  and restored states the part kinds it takes back (`MergeFrom.Fold`); the load's first pass (`KindFolds`, before
  [S-15022]'s replacement) folds a placed part of a removed kind into it. **Touching** (`MergeFold.Touching`: the
  now-playing texts and buttons, the cover, the progress and its times into `music`, [S-16513]): every group
  of touching parts and cards of the kind (an edge shared, a corner alone is no touch) that holds a part becomes one card
  of the kind at the union of their boxes: the group's first card of the kind in the drawing order keeps its id, settings
  and look, else its first part becomes the kind with its settings; the rest go. A card of the kind no part touches is
  left alone, and a part touching a card of another kind (the bar under the buttons) is not that card's. **Under**
  (`MergeFold.Under`: a calendar's header into the calendar): each card of the kind standing right under the part (its
  top on the part's foot, sharing a stretch of it) grows up over the part's height, its own width kept; a part with none
  under it becomes the kind in its own box. The card is then painted fitted to its kind's sizing ([S-2438]). One logged
  line a fold. Tests `KindMergesTests.S16230_` (Core), `ResetFoldTests.S16230_` (the owner's desktop, Modules).
- **[S-16690]** **A kind merged into a kind of presets becomes it alone, in place** (owner, 2026-11-23: "they should
  actually be merged into one widget and not be multiple ones"; earlier "Toggles should stay apart"). A kind that is now
  a preset of another states the removed kind it takes over and the preset it is (`MergeFrom` with `Fold =
  MergeFold.Alone` and `Sets`, the config's key and value: the quick setting's `target`); the load's first pass
  (`KindFolds`) turns each placed one into the kind in its own box with its id, style and settings, the key written, one
  logged line each ("folded wifiToggle 'w1' in view 'Home' into the widget quickToggle with target wifi in its own box"),
  never joined with a neighbour, and never while the old kind is still installed. Tests `KindMergesTests.S16690_`.
- **[S-16511]** **A folded part keeps what it showed** (owner, 2026-11-23, of the now-playing parts folding into the one
  widget: "with the elements they showed", as he asked it built). A kind whose config holds a set of what it shows states,
  for each part it takes back, the set's key and the values the part adds (`MergeFrom.Shows`), and for its own card from
  before the set what such a card showed (an entry naming the kind itself). The card a touching group becomes
  ([S-16230]) shows the union of its members' sets in the drawing order: a card of the kind its stored set, or what its
  kind says one without it showed; each part its own. A lone part becomes the kind showing just its own; a card of the
  kind no part touches keeps its config as it is. Nothing is written where no member says what it showed; the load's
  repair puts the set in its kind's order. Tests `KindMergesTests.S16511_` (Core).
- **[S-14714]** **The metrics the graphs brought**: `weatherTemperature` (the temperature now, its hours) and
  `airIndex` (the index and its band, "25 · Fair", on the place's scale, European in Europe, else the US index,
  [S-5103]; its hours). `cpuLoad`, `batteryCharge` and `driveActivity` retired 2026-12-11 (owner, WR-58: "cpu load,
  memory in use, these "old" widgets are not needed anymore as they dont match the design properly anymore"); their
  readings are `cpu`, `battery` and `disk`.

## Widgets of words (TEXTS)

Own text (`text`), the quote (`quote`), the header (`header`) and the icon with its name (`icon`): widgets whose face is words the
person chose. Each has one pure rule that says which words stand where in a box, and one shared view draws what it says. Type stands on
the family's steps alone (12, 14, 20, 28, 40, 68, 96, 136, 192; root WR-172): a card's size picks a step, nothing is ever scaled between
two. Owning files: `Themia.Sdk/Widgets/Words/` (`WordPlan.cs`: the parts, the shared measures; `WordFill.cs`: own text
and the quote, `HeaderArrangement.cs`, `IconArrangement.cs`), `Themia.Sdk.WinUI/Widgets/WordsView.cs` (+ `.Preview.cs`; the one
view and `WordRuler`, its measuring). Tests: `WordArrangementTests` (Core), each widget's.

- **[S-21280]** **One view draws a plan** (`WordsView`): a kind's rule gives a `WordPlan` for the card's box (parts with their step,
  tone, whole DIPs and alignment, a glyph, a hairline), the view places it and decides nothing. Measuring is the cards' one ruler
  (`TextRuler`) for a line and the text engine's own wrapping for a paragraph, so a word never overruns the box it was given. The walk
  tests hold every rule over 20 to 800 on both axes: every size a step, every part inside the box, none over another, the padding left as
  right, and a larger box never says less nor says it smaller (smaller only where the smaller box had cut the words).
- **[S-21281]** **Insets and what is left out.** The words begin at the family's inset, 12, less in a small box (`WordRules.Side`), and at the
  smaller one a narrow box may take where more is said there: a text cut in its line or broken inside a word is not said (`WordRules.Stands`); on a
  Transparent ground at the box's own edge (WR-127). The card edge to edge is the one item; it lights only where a click does something.
  Where a box leaves words out they are the item's tooltip, whole.

What each says, and where, is in its own `SPEC.md`: own text [S-21282]..[S-21289], the quote [S-21290]..[S-21297], the header
[S-21300]..[S-21304], the icon [S-21310]..[S-21312].

### A sentence that fills its card

- **[S-20760]** **A sentence fills its card** (the word clock's) (WR-156..WR-158; `TextFill`, the pure rule; `Wrapped`, its measuring): a text that wraps is set at
  the width at which the whole of it, drawn as one block, is largest in its room, between its longest word and one line. A word is never
  broken, a hyphenated one only after its hyphen; a script without spaces breaks at any character. The lines its own card gives it are kept in
  that card and within a cell of it, so a new card is drawn as it always was; elsewhere while the text is about as large on them
  (`TextFill.Hold`). Tests `TextFillTests.S20760_`.
- **[S-20767]** **Growing takes nothing away** (WR-157): a part joins where it is legible and stays in every larger card, and the main value never
  gets smaller for it. The faces state theirs in [S-21472], the sun and the moon in the weather group's frame ([S-21181]), the widgets of
  words in [S-21280].
- **[S-20768]** **A Transparent face fills its box** (WR-127): the clock, the date and the widgets of words ([S-21281]) keep no inset of their own on a
  Transparent ground (`FaceRules.SideOf`, `WordRules.Fitted`, `IWidgetInset`, `IWidgetGroundAware`): nothing overhangs the box and nothing is cut by it.

### A reading that is not there

- **[S-15710]** **Without a reading the card says why under its face** (WR-10: "keeps its face ... and says why in a
  compact line"): a single metric says it as its context ([S-21969]). Render `--render widget weatherTemperature --state failed`.
- **[S-15711]** **A failure is never quieter than a stale reading**: the status's problem glyph ([S-7042], [S-12813]) shows
  a read's problems whatever its state, so a single metric left without a reading by a failure (the
  service out of reach, timed out, refused: `FetchState.Look` a problem, `OnlineParts.Failure`) shows the glyph in its
  corner, its tooltip the failure, at every size, as one kept through a failed refresh does. Not set up (the card's Set up
  row says it), loading, offline, empty and an idle player are not failures: no glyph. The weather now's parts and the
  weather facts. Tests `WeatherNowTests.S15021_a_sky_that_failed_...`, `S15021_only_a_failure_...` (the family's tags).
- **[S-15712]** **A sample lights where it opens**: a preview's sample stands where the card's config does not say (the
  sample place), so the face opens for the sample's config (`OpenFor` on the metric base; the card's own
  config keeps its trend and look) and lights under the pointer and pressed as a placed card does (WR-13; the audit's
  hover renders of the weather now found no light). A changed config ends it. Renders `--render widget
  weatherTemperature --state sample --hover 0.5,0.3`.

## Icon widgets (ICONS)

Owner, 2026-11-21: "there should be a shared widget backend for widgets that show just an icon. you should also create a
new widget that just shows a selectable icon." Every widget whose face is one icon is an **icon kind** on one base, drawn as TEXTS says
([S-21310]..[S-21312]). Owning files: `Themia.Sdk/Widgets/Icons.cs` (`IconShown`, `IconOpen`),
`Themia.Sdk/Modules/IconKind.cs` (a kind as data), `Themia.Sdk.WinUI/Widgets/IconView.cs` (the one face, on `WordsView`),
`Modules/IconModule.cs`; the kind on it: the Icon widget (`Themia.Widget.Icon`, [S-15010]). Tests: `WordArrangementTests` (Core),
`IconKindsTests` (Modules), the widget's.

- **[S-15000]** **Its size** is `IconArrangement.NaturalSide` square when new, 80, any size after.
- **[S-15001]** **One face** (`IconView`): one glyph in the item's text role, so the widget's Item text colour colours it ([S-6540]), and
  its name where it has one (`IconShown`). The card edge to edge is its one item.
- **[S-15003]** **A kind an icon.** Kinds are data (`IconKind`: id, glyph, the add page's name, description and search words, its config, what
  it opens); each is a sealed module (`IconModule`) with a config of its own.
- **[S-15004]** **An icon lights and opens its source** where its kind declares one (`IconKind.Opens`, an `IconOpen`: the target for the
  card's config and what it shows): lit under the pointer, opened by a click (the card's, [S-2000]) and Enter, through the host's launcher. One that opens nothing (the Icon widget) lights nothing; an icon that opens a thing on the
  desktop is the desktop's own icon ([S-5600]).
- **[S-15006]** Debug renders: the widget's own states.

## Widget polish 2: leftover parity and layout gaps (POLISH-2)

Items earlier packages left "not done", each checked against the original on `main` first: what
the original had is ported, what it never had is recorded here and not built.

- [S-1620]: moved with the Gallery widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Gallery/`).
- [S-1621]: moved with the Habit tracker widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.HabitTracker/`).
- **[S-1624]** A mixer app's tooltip (its second line until [S-19760] made the lines its Style) says
  what the app is doing (`MixerFill.Detail`: "Playing", "Silent", "Muted", "Windows sounds"). The rows
  no longer share an expanded card's height (G5): what a short list leaves stays empty, and no hint
  or link to Windows' mixer fills it (user decision: a widget shows its own content, not filler).
- **[S-1625]** Checked against the original and **not built, because the original never had it**:
  Sun & moon 7-day table (original: sunrise/sunset + phase only; moonrise/moonset came later with
  the Moon widget, [S-3104]); Scratchpad
  export as PNG (the original only persisted its canvas as a PNG data URL); Clock world-clock rows
  (one zone per clock); Video stream save-frame button and fps for MP4/HLS (the original was an
  `<img>` over MJPEG/snapshot URLs, no such controls); Tasks Overdue/Today group headings (the
  original's Today list was one list, oldest first); Clipboard pin (the original had no pin).
- **[S-1626]** Item menus: the original's menu kept itself open for `keepOpen` items (Countdown's
  format choices, C-61; Folder's and Shortcuts' item-size choices), so formats could be tried in a row.
  WinUI's `MenuFlyout` closes on every pick; this stays a known difference (the choice is still one
  right-click away and the checked item shows the current one).

## The item base and device items (ITEMS, DEVICES)

The owner, 2026-11-23, after the device items' design: "notifications and upcoming meetings should get the same base
widget as the bluetooth and drive devices for example. they have to share the base but they dont neccesarily need to have
an icon as well. it is just so that they look as similar as possible. the meetings should get a join button on the right
side for example instead of the percent thingy ... same should be done for email and contacts too, although contacts has
the search box that should be kept. there should also be a base style where this data is shown as a table and not the
list. the weather should be integrated into the same component too, the current weather forecast row view will be the new
table view for this widget. (maybe you have to extend the shared widget too to support all of those because weather should
not loose any features, be sure to implement this for all the other widgets too: row list, column list, grid view, list
view (current bluetooth))". The device items below became the item base; their rules stand for every kind on it.

- **[S-16940]** **One item base.** The device widgets, the meetings, the notifications, mail, contacts and the weather
  forecast draw their items on one base: the SDK's `Themia.Sdk/Items` (`Item`, `ItemLayout`, `ItemTable`, `ItemOrder`,
  `ItemScroll`, `ItemStyles`) and WinUI `Themia.Sdk.WinUI/Items` (`ItemView`, `ItemList`, `ItemFace`, `ItemLeadSlot`,
  `ItemMenuLines`). An item has slots: a lead (an icon, a drive's picture, a monogram, an app's icon; optional), a title, a
  subtitle under it, an end (a reading "55 %", an action button "Join", or a time or value), a bar under all and a small
  note; a slot it has none of takes no room. A widget maps its own data onto it and keeps its own data, actions and samples.
  Its styles are the base's arrangements (`ItemStyle`, the style picker's, [S-6001]): **List** (the device list's), **Column
  list**, **Grid** and **Table**; a list widget offers them as the kinds of list ([S-19926], `ItemStyles.Kinds`). The **Row list** is a kind's
  own columns alone (the forecast's days, [S-16942]): no base's arrangement since the column item went (2026-12-09, WR-40).
  Tests `ItemBaseTests`.
- **[S-16941]** **List**: each item its own block stacked from the card's top edge ([S-16631], [S-16633]).
- **[S-16942]** **Row list**: the items side by side from the card's left edge, each a column of its one width from the
  card's top edge. Only a kind with its own column offers it (the forecast's 60, `ItemCells.AcrossWidth`; the owner,
  2026-12-09, of the column items: "remove the column design as they dont look good. both narrow and normal", WR-40: the
  device lists, the meetings, mail, contacts and the notifications no longer offer it, and a row list without its kind's
  column width is refused, `ItemLayout.Size`; since 2026-12-22 the same arrangement over icon cells is the user's
  Horizontal list, [S-19926], [S-19940]). Its column is the stack of its parts: its title, its 32 lead, its end's slot (the value
  block, [S-17740]), a bar under the row standing up in the room the parts leave, its subtitle (Body, secondary) and its note
  (Caption), 4 apart from the column's top, each centred across it ([S-17742]), its parts' height and the insets (the
  forecast's 184 with the rain); the last column cut by the card's right edge. Tests `ItemBaseTests.S16942_`.
- **[S-16943]** **Column list** (the style picker's "Compact list"): the items in one column of the Compact row ([S-17331]);
  the bar's track 4 under the row where it has one. Tests `ItemBaseTests.S16946_`.
- **[S-17330]** **One row, two densities** (owner, 2026-12-08, asked which row the list widgets should share: "Both, as a
  density": "One row component with two densities: Regular (two lines, big lead, exactly the device item) and Compact (one
  line, small lead). Each list picks a sensible default; user can switch."). `ItemDensity`: **Regular** is the List item
  ([S-16941]; 60 on the default grid, `ItemLayout.RowNatural`), **Compact** the Column list's row ([S-17331]). Every list widget draws its rows as one of the two
  through the item base's `ItemView`, the kit's lists too ([S-17332]): one row, never a second. A list holds its density as one
  shared setting, **Density** (`IListDensity`, `SharedSettings.ListDensity`, the page of several sets it once), its line
  (Compact, Dense, Regular, `KitMenuLines.Density`) on its Layout tab ([S-19927]), in place of the Lines per row a kit list had.
  On the item base the arrangement drawn follows from it (Regular is the List, Compact the Column list, `ItemDensities`). A row without a second line stands its title
  centred. Column list was a compact row of one line or two (28 or 40); it became the Compact row. A third density, **Dense**
  ([S-17470]), came on the owner's word of the renders: a list has three row heights, 60, 40 and 30, one per density, whatever
  the widget. Tests `ItemBaseTests.S17330_`.
- **[S-17331]** **The Compact row**: one line, 30 on the default grid whatever its item has: the name (Body) and one fact after it, the end
  at the right, all on one base line ([S-21592], [S-21593]). Tests `ItemBaseTests.S16946_`, `ListItemTests`.
- **[S-17332]** **The kit draws the item row** (a kit view builds no row of its own): a kit list in a density
  (`KitRowsChoice.Density`, `KitRowsChoice.Of`; the plan's `KitPlan.Density`, its lines following it: Regular two, Compact one,
  its rows `ItemLayout.RowNatural`'s 60 or 30, the add row 30 under them) draws each item as the item base's `ItemView` in that
  density, standing as its `RowBlock`'s face (`RowBlock.Face`, `KitItemFace`): the kit's lead (its glyph; the site's icon) or
  the widget's own (`KitRichLook.LeadAt`, the check) in the item's lead slot at its class's side ([S-21591]: `KitRichLook.Leads`), what
  its look says on its lines (`KitRichLook.Lines`, `KitCheckLook.Lines`, [S-21592]; else the subtitle and the preview the plainest way), the time or a reading in the item's end, an age rewritten on the ticker; the check
  look's done struck through. The row keeps the kit's keyboard ring, divider, pointer, menu and keys; a rename's box stands in
  the face's title (`RowBlock.Words`). A list without a density keeps the family's rows of its lines (the agenda, the
  mixer, screen time). Tests `KitRowsTests.S17332_`. The status glyph's room at the list's top end corner ([S-12813]) is the face's own (`ItemView.Room`), never its block's: taken from its texts before its end, the glyph standing there ([S-12834]), so the first row's end stands where every row's does in every state (WR-21).
- **[S-17333]** **The lists on the one row** and where each starts (the user switches, [S-17330]): Mail (the sender's
  monogram, the mail glyph where the slot holds no two initials; sender over subject, the age at the end), Notifications (the
  app's icon), Contacts (the person's monogram or picture), Recent files (the file's own icon; name over folder), Feed (the
  site's icon, the feed glyph without one; headline over source) and Top processes (the program's own icon; the program over
  its other figure, the reading at the end; *retired 2026-12-11*, owner, 2026-12-11, WR-57: "the top processes dont have our standardized looks yet. they just have a density selector which does not do anything. they should also have the different styles as well. possibly not even a density selector": it is on the item base in its styles, List
  first, no density, [S-9701]) start **Dense** ([S-17470]; they started Regular before it); Clipboard (its kind's marker), Tasks (the check circle; the
  add row under the rows) and Folder's List style (the file's own icon; the date modified at the end, the type under the name
  in Regular) start **Compact**. Folder's Details, Grid and Icons keep their own rows and cells (no density there). Tests `SharedSettingsTests` (the carriers), each kind's menu and sizing tests.
- **[S-17470]** **The Dense row** (owner, 2026-12-08, of the renders: "the feed widget is too spacious, i want you to create a
  dense version for it that you can also use for other widgets"; "the notifications are too spacious, try to use the same dense
  design as the rss feed there as well"; "mail is too spacious as well"; "contacts are too spacious"): the Regular row at
  another density, the same parts in the same places, tighter. 40 tall (the family's two-line row, `FamilyShape.Row2`: a Body
  line over a Caption line with 2 over and under; four cells on the default grid) whatever its item has: the card's inset either
  side, the lead of its class ([S-21591]), the title (Body, one line, cut with its ellipsis) over a line of facts (Caption, [S-21592]), a bar at that
  line's right ([S-21595]). Its numbers stand with the other densities' in `ItemLayout`
  (`RowNatural`, `DenseNatural`) and `ItemLeads`. On the item base it is the
  **Dense list** arrangement (`ItemStyle.DenseList`, the style picker's "Dense list"; `ItemDensities`); a kit list's Density
  line offers Compact, Dense and Regular, tightest first. What each list's second line holds is its Regular row's (Feed the site
  and, with Show preview, the summary after it; Mail the subject; Notifications the text; Contacts the role, company or address;
  Recent files the folder). **Defaults**: Feed, Mail, Notifications, Contacts and Recent files start Dense (Top processes
  too until 2026-12-11, retired by [S-9701]); Clipboard, Tasks and Folder's List style start Compact; Regular stays selectable and is no list's
  default. A list that stored no density takes its kind's; a stored Regular or Compact stays. A kit list asked for two lines
  from Compact steps to Dense (`ItemDensities.WithLines`). WR-19: at one density every list's row has one height,
  whatever the widget. Tests `ItemBaseTests.S17470_`, `ListDensityKindsTests.S17470_`.
- **[S-16944]** **Grid**: the items as tiles of one size (the base's tile, 110 × 100, [S-18646]; a kind with its own cell,
  the forecast's day, the column's stack in it, [S-17742]), from the card's left and top edges, the
  whole columns the width holds (the room past them empty, WR-4), lines down as the items fill, each whole ([S-20795]); Transparent,
  one block between them both ways ([S-20054]). A new one three across. Tests `ItemBaseTests.S16944_`.
- **[S-19900]** **A grid of desktop icon cells** (owner, 2026-12-22, WR-116: "the grid items should be redesigned, the should
  have the same size as the desktop icons (including the size selector that the ones on the desktop have as well)"): a kind
  states its grid's cell as the desktop's icon cell at an icon size and an icon layout (`ItemCells.Icons`, `ItemIconCell`:
  `DesktopCell.Grid`, in whole grid cells as every item's one size; text below 80 × 100 at Medium, 60 × 90 at Small,
  130 × 150 at Large; text beside 200 × 60, 160 × 40, 280 × 110; icon only 70, 50 square, a Large one Medium's), and its items are laid
  by [S-21604]; the item's tooltip (else its title) says the rest. The status mark takes no room in a
  cell. It is at least as many across as a fence's body (two; one of text beside's wide cells, `FenceGrid.MinAcross`), a
  new one its Rows in lines of three (of one for the wide cell). The tile ([S-18646]) stays every other grid's. Tests
  `ItemIconCellTests.S19900_`.
- **[S-19940]** **Horizontal list** (owner, 2026-12-22: the kinds of list are List, Grid, Table and "i meant horizontal
  list."): the row list ([S-16942]) of a kind that states the desktop's icon cells for it (`ItemStyle.RowList` with
  `ItemCells.Icons`). One line of the grid's own cells ([S-19900]: the same sizes, layouts and face) from the card's left
  and top edges, left to right, never a second line; the last is cut by the card's right edge as a list's is by its foot,
  and the wheel and the keys walk to the rest ([S-16955]). Transparent, one block stands between two cells, each a card of
  its own ([S-20054]). The card is one cell tall (under a head, the head's band more) when new; in a
  taller box, the user's or one left from a List ([S-20191]), the line stays at the top, one cell high, the room under it empty. At its least it is as many across as the grid (two; one of text
  beside's wide cells), a new one its natural count of items across as far as whole cells fit 480 (`ItemLayout.HorizontalNatural`,
  two List items side by side), never fewer than its least; the user drags it wider. A row list without icon cells stays the kind's own columns (the
  forecast's). Tests `HorizontalListTests.S19940_`.
- **[S-19941]** **A value in an icon cell**: a kind whose items carry a value (a drive's share, a battery, a process's) asks
  its icon cells for it (`ItemCells.Icons(size, layout, value: true)`, `ItemIconCell.Value`; off by default: Contacts has
  none), in the grid and the horizontal list alike. The item's end, a reading's figure and unit or a text and its second,
  then stands under the name ([S-21604]); the cell keeps its size. A warning keeps its colour: the value is
  drawn in Caution or Critical where the item's end is, or where its bar is (a full drive's, a low battery's: the row face
  colours the bar, which the cell does not draw), unless the bar is left out; in the secondary role otherwise. An item without a value, with a button at its
  end or with its value left out ([S-16946]) has none. Icon only draws no value. The tooltip says it on a
  line after the item's words wherever those do not already. A list on the shared layout ([S-19925]) asks for it with
  `IListIcons.ShowsValue`. Tests `ItemIconCellTests.S19941_`, `ListLayoutTests.S19941_`.
- **[S-19901]** **A grid's item size** (`ItemMenuLines.IconSize`, the line "Item size": owner, 2026-12-22, WR-119: "Icon size
  should be Item Size"): the desktop's choice as a kind's own setting, Small, Medium, Large, smallest first; a value that is
  none of them is Medium. Tests `ContactsMenuTests.S19914_`.
- **[S-19902]** **A grid's item style and a table's columns** (owner, 2026-12-22, WR-117: "then you should be able to select
  the item style, like Icon only, etc... (or the columns that are shown for example)"): `ItemMenuLines.IconLayout`, the
  line "Item style" with the desktop's three icon layouts under the kind's words (Icon and name, Name beside icon, Icon
  only); `ItemMenuLines.Columns`, the parts' checklist ([S-16950]) under the table's word, "Columns". Tests
  `ContactsMenuTests.S19914_`.
- **[S-19903]** **Density under the kind of list** (owner, 2026-12-22, WR-114: "how compact a style is should be its own menu
  under the style if applicable"): a list whose styles are the kinds of list has the shared Density line
  (`KitMenuLines.Density`, [S-17330]) on its Layout tab ([S-19927]) and none among its other lines: one setting in one place ([S-3590]). Tests `ContactsMenuTests.S19914_`.
- **[S-19925]** **Every list's layout, one contract** (owner, 2026-12-22, WR-122: "now go ahead and apply this to all the other
  list widgets as well."; the SDK's `Items/ListLayout.cs`): a config that lists items is an `IListLayout` and says which kind of
  list it draws now (`ListKind`: List, `RowList` the Horizontal list, Grid, Table; none for a style that is no list, the
  forecast's curve). What a list can be set to it says by the contract it holds: `IListDensity`, `IListIcons` (item style
  and item size), `IItemParts`, `IListTitles`. A list on the item base is an `IItemListLayout`, which holds them all, with
  its `Style` one of `Kinds`: its arrangement (a List's its density's), its cells (`ListLayouts.Cells`: a Grid's and a
  Horizontal list's the desktop's icon cells, [S-19900]; its own `BaseCells` where it offers no icons) and the style
  registry's members follow from what it stores. Contacts is the first ([S-19910]). Tests `ListLayoutTests.S19925_`.
- **[S-19926]** **List type** (WR-117, WR-120: "the list type should also be in a dropdown selectable."): the kinds of list
  are List, Horizontal list ("i meant horizontal list."), Grid and Table (`ItemStyles.Kinds`; a widget offers the ones it
  can draw). On a list widget's Layout tab the first line is the dropdown "List type" (`SelectionPage.ListType`,
  `QuickSetOffer.IsList`) in place of the pictures of [S-2378]; a pick is written as a picture's is
  (`SelectionCommands.SetStyle`, one undo step, the same refit), on several of one kind too, Mixed while they differ. A list
  of one kind has no such line, but its layout lines stand on the Layout tab all the same. The kinds stay the widget's
  styles everywhere else ([S-6001]: the gallery, `--style`, the repair of [S-6004]). Renders
  `select-<theme>-style-contacts-*`. Tests `ListLayoutTests.S19926_`.
- **[S-19927]** **The Layout tab's lines, the same for every list** (`ListLayoutLines.Add`): under List type a List's Density
  and Each item shows; a Horizontal list's and a Grid's Item style and Item size (Each item shows where the kind stands no
  icon cells); a Table's Columns and Column titles; each only where the config holds its contract. A widget adds its own
  layout lines after them. Tests `ListLayoutTests.S19927_`, `ContactsMenuTests.S19914_`.
- **[S-19928]** **A stored layout repaired** (`ListLayouts.Repair`): a density, item style or item size this build does not
  know is a new widget's, a note each; on the item base its shared keys with it (`ItemOrder.Repair`). Tests
  `ListLayoutTests.S19928_`.
- **[S-22482]** **A kind says which item styles it offers** (`IListIcons.IconLayouts`; all three unless it says fewer): one whose icon alone says
  nothing leaves Icon only out, and Item style has no such option; with one style there is no line. A stored style the kind no longer
  offers is repaired on load with one note, as a retired style is ([S-21330]): the name below, or the kind's first where it has none
  (`ListLayouts.Repair`). Test `ListLayoutTests.S22482_`.

**The list item.** The owner, 2026-12-23, of the lists: "for the contact ones for example there is just not enough information density in them. also the paddings on
the sides are not equal everywhere as well so it look off to some extent"; "also the icons are just very large when you have large items, the
icon is basically the thing that scales the most, which i dont like"; and "i love how the fences and list widgets look like". One item for
every list, one height a size: a larger size buys lines, never size. What stands where is pure (`ItemRows`, `ItemLines`, `ItemTable`,
`ItemLayout`), drawn by the one `ItemView`; what an item says is its widget's (`Item.Lines`, `.Facts`, `.Cells`). Tests `ListItemTests`.

- **[S-21591]** **The lead by its class** (`ItemLeadKind`, `ItemLeads`), one class for the whole list, so every text starts at one place, also beside
  a lead that is missing: a **mark** (an outline glyph, a task's ring, a swatch) 16 in every size, on line 1; a **picture** (a file's or a program's
  icon, a drive's) 16, and 32 in Regular; a **person** (a photo, initials) 32, absent in Compact. 32 stands centred in the item. The text starts
  at 12, 36 or 52. A picture missing beside others is its glyph, in Regular in a disc of 32; **where no item of a list has a picture there is no
  lead**: "icons should not just be used as fillers". Marks and people always lead. The lead's box is never rounded but as a disc, so nothing in it is clipped.
  A picture is scaled when its lead's side changes, and made again when that goes over 16 (`ItemLeads.MadeAgain`): what stands in for one has a disc above it and none at it.
- **[S-22721]** **`ItemLines.EndFirst`**: an item whose second line is a sentence keeps its end (a time) on the name's line, never at the sentence's; under 160 wide it leaves. Tests `NotificationsTests.S22060_`.
- **[S-21592]** **What an item says on its lines** (`ItemLines`): Compact the name and one fact 8 behind it, where the list's widest end leaves two times 96: **the name
  stands whole first**, the text behind it takes what the name leaves and ends in an ellipsis (under 40 it is not drawn; a figure stands whole by the width alone, where the name keeps 96, and the name is cut before it); Dense the name and a line of facts; Regular two lines of facts, or a bar 4 high between the name and
  its line, or a sentence on two lines over its line. The lines touch and stand in the item's middle by their letters, not by their line boxes (in Dense a name
  starts 1 from the top, in Regular with two facts 3); a line nobody has something to say on
  leaves none behind. **A word is never broken inside** (`ItemMeasure.Breaks`): a text whose
  longest word is wider than its line stands on one line and is cut. **No item has an empty line**: the lines that are there stand together in the middle of the item's height, the lead with them (a message or a clip of
  one line in Regular, a person without a company). A line says one kind of fact for everybody: no word of another kind stands in for one that is missing. `ItemLine.LeftFrom` is the width from which the line's left part stands beside its
  right one, for all of the list alike; under it the right part stands alone, at the left. **An item's parts follow its width, never how long its name is** (but a headline, an item that is its words, `ItemLines.Sentence`: in Regular
  its second line stands in place of line 2's facts, whole). A headline's lines are
  18 apart (`ItemRows.HeadlinePitch`), so two of them are as tall as a name and its fact and the first line stands at one height in both; a long name ends in
  an ellipsis, and items with the same facts show the same parts. An item that states none is mapped the plainest way: its subtitle and its note.
- **[S-21593]** **Every line has two ends.** The end stands on line 1 at the right inset, never cut, 12 after the name: a reading's figure Body Strong
  (in its warning's colour) with its unit secondary ("95%", "13°", "13 MB/s", by `ReadoutRules.Behind` alone), an age or a time in Caption on the name's base line. A line of facts shows the longest of its
  left part's wordings that stands whole beside its right part, else the shortest, cut; the right part is never cut, 8 after the left, and keeps the right edge in every row; a running figure is laid by the widest it can become
  (`ItemFact.Hold`, an end's `ItemEnd.Hold`; a share holds
  "100%", an age the widest it gets in the language, `KitText.CompactWidest`), so nothing beside it flips. The hold decides whether a part stands and the room kept free; what stands beside a text
  (a context, the next fact) is placed by the words drawn. 12 left and 12 right at every size and width. An age, a
  length of time and a share are worded by the app's one formatter (`ItemEnd.Age`, `.Length`, `.Percent`).
- **[S-21594]** **Whole DIPs, and the display's own pixels** (`ItemRows.Lay`, `ItemRowPanel`): nothing overlaps from 20 to 800 wide; what stands at the right
  holds its right edge on a pixel at or before the inset (`CardPixels.On`, [S-21005]), so no text ends past it at 125 or 150 %.
- **[S-21595]** **An item's bar** is 4 high, quiet: the accent at 45 % on its rail (`ChartBar.Quiet`), or its warning's colour. Compact: 48 before the end where the
  kind asks. Dense: at the right of line 2, 60 long, from 400 wide 120. Regular: from the text's start to the right inset.
- **[S-21596]** **A narrow card.** Under 240 wide the lead leaves (a ring, a file's and a program's icon stay, at 16), the bar and every other right part
  leave, and the end moves to the right of the last line; in Compact it stays where 96 are left for the name. A sentence item (a mail, a
  notification) says its age on its first line instead, from 160 wide where the name keeps 96 before it: it cuts none of the words under the name and hangs on no line alone. Under 160: the name and the left of
  its second line, and still a task's ring, for it is what ticks the task (the words are cut instead); a reading stays, as on the card's tile: in Compact where 32 are left for the name, then a Caption 8 before it until Body has 96 (so "100%" from 110; judged by the list's
  widest reading, never by a status word beside it), else on the last line, before what
  stands there if that does not fit whole beside it. The heights stay. A kind may say other facts there (`ItemLines.Slim`): it keeps that form past 240 as long
  as the list's widest end beside the name would leave less than 96 for it (`ItemRows.IsNarrow`), so a wider card never cuts a name.
  A kind whose narrow lines say the end themselves states it (`ItemLines.SaysEnd`: a phone number under the name, at the left).
- **[S-21597]** **A button** (a meeting's Join) stands at the right inset in the item's middle; the lines end 12 before it.
- **[S-21600]** **Columns** (`ItemLayout.Columns`, `ItemFlow`): a List of short items stands in as many equal columns as the card holds of the kind's least
  (`ItemShape.ColumnLeast`, `KitSpec.ColumnLeast`: 300, so from 600; more where an item says more in a wider row, so no column says less than one
  column did just before; `--check list-columns` compares every list kind's items on both sides, and at 750 and 760 ([S-21601]),), across and then
  down, no gap and no line between them; one line of items is one step of the wheel and of the fade; a heading spans them. How many items there
  are never counts. The kit's lists (`KitSpec.Flow`) and the file lists the same. A sentence (a mail, a notification, a headline) keeps one
  column.
- **[S-21601]** **A sentence in a wide card** (`ItemWide`): from 760 its name stands in a column of its own, 200 wide, its text 16 after it: only
  where 480 are left for the text (`ItemRows.WideText`), so what a line under the name said whole at 750 is whole beside it. A text on two
  lines keeps them there: a larger card never says less.
- **[S-21602]** **A list may run down its columns** (`ItemFlow.Down`, per kind): down the first, then on in the next, as many in each but for one more in the
  first ones; it scrolls by lines as any list, no item left out. Left and Right go to the item beside. Under headings it runs across.
- **[S-21603]** **A phrase in the title bar** (`Head.Phrase`): one Caption line at its right ("3 of 8 done"), 8 before the first button (the parts' own gap counted in it) and 12 after the
  title, saying less in a narrower bar ([S-22485]), gone while the bar searches, waits or is rolled up. **A block over the list**
  (`HeadFrame.Block`): an answer that is none of its items (the bin's size), under the title bar, never scrolled, while one item stands whole
  under it (`HeadLayout.Block`). It stands beside the frame's body: the body's rows are the kind's own (the file lists' path, titles and items).
  Check `--check list-draw` (a folder's rows end on the card's foot).
- **[S-22480]** **A phrase of several parts** (`HeadPhrase.Of`, an `ItemFact`): "1 late · 1 today", each part in its own role, so only the part that is
  wrong is coloured; the separator is always quiet, a part that is nothing is left out with it. A plain
  text is one quiet run (`ItemFact.Of`). Test `ListItemTests.S22480_`.
- **[S-22485]** **The phrase leaves before any button** (`HeadForms.Say`, `HeadPhrase.Wordings`): as the bar gets narrower the words after the title
  leave ([S-21130]), then the kind's labels and count, then the phrase says less (the whole of it, its first part, its figure alone: "1 late · 1 today",
  "1 late", "1"), then it is gone, then the kind's own buttons leave, then the search, then the chevron, then the mark before the title, then the
  title's shorter word stands ([S-22484]), then the title's type goes down and it is cut. (Where the name gives way first, [S-22486], the kind's own
  buttons stay beside a cut title.) So while a phrase stands every button does, a wider bar never has fewer buttons and never says less. Only a bar
  with no button at all keeps the figure while the title gives its letters, as long as two of them fit beside it. The figure is only what the kind
  says it is: the count its phrase opens with, a percent sign or a "+" with it (`HeadView.CountPhrase`), or another (`HeadView.PhraseFigure`: a length
  of time, a day). A phrase whose kind says none is said whole, or its first part is: "23" of "Rate of Dec 23" is no answer. Tests
  `ListItemTests.S22485_`, `HeadPhraseKindsTests` (every kind with a phrase, and what its least words are).
- **[S-22489]** **A problem's mark in the title bar stands at every width** (`HeadForms.Beside`): its room is taken before the line is laid ([S-22485]), so the
  phrase, the buttons and then the title give way to it in their order; the title takes its kind's shorter word ([S-22484]) and a smaller type before it is
  cut. A fetch's ring alone still moves nothing and is not drawn where it has no room. Rolled up, a bar with no letters of its title has no mark.
  Test `ListItemTests.S22489_`.
- **[S-22490]** **Rolled up, the title bar is there for its overview's figure** (`HeadForms.Up`): the search leaves first, then the chevron, then the
  overview's longer wordings, then the mark before the title; then the title gives way, its shorter word ([S-22484]), a smaller type, its letters behind an
  ellipsis, and where its first four letters do not fit it is gone ([S-22493]). The figure (or one icon, or the glyph and its number) stands to the least width. An open bar keeps
  the title and lets its phrase leave ([S-22485]). Test `ListItemTests.S22490_`.
- **[S-22493]** **Every kind's rolled-up bar says its figure at every width** (`HeadForms.Up`, `Letters`): there is one rule for all kinds with a title bar, and none
  has its own. The overview keeps its room before the full title does; the title is cut behind an ellipsis down to its first four letters (or the whole of a
  shorter one), and never to fewer. A wider bar never says less. Tests `HeadPhraseKindsTests.S22493_` (every kind with a title bar, 60 to 400 wide).
- **[S-22494]** **Rolled up, a timer keeps its time** (`TimeFrameView`): the overview of the pomodoro, the focus session, the stopwatch, the alarm and the countdown
  is the time left, run or due, and stays as every figure does ([S-22490]). What stands after the title ("2 of 4") stands only where the whole
  title, it, the time and the chevron fit; it is the first to leave. Test `HeadPhraseKindsTests.S22494_`.
- **[S-22495]** **An overview that warns has a ground on no card** (`HeadPhrase.PlateOf`, `HeadView`): rolled up on Transparent an overview in words with a critical or a
  caution part ("1 almost full") lies on a plate of its colour's own ground, radius 4, in the gaps it keeps, as a phrase does ([S-22491]). A plain overview,
  icons, and a glyph with its number bring none, and on a card none does. Test `ListItemTests.S22495_`.
- **[S-22496]** **One baseline for all that is said in a title bar** ([S-22483]): a phrase, a kind's own figure handed over as one text, and rolled up the overview's
  words stand on the title's baseline.
- **[S-22491]** **A phrase that warns has a ground on no card** (`HeadPhrase.Plate`): on Transparent a phrase with a critical or a caution part ("1 low", "1 late",
  "Not saved, trying again") lies on a plate of its colour's own ground, 4 wider than its words on either side, as a coloured figure does ([S-20969]). A quiet
  phrase brings none, and on a card none does. The plate takes no room of a button: it lies in the gaps the phrase keeps. Test `ListItemTests.S22491_`.
- **[S-22492]** **An open search always has its cross** (`HeadForms.Searches`, `Searching`): the box (36 at least) and the whole of the cross come before all
  else in the bar, whatever its width and whether or not the kind offers a search there; then the status' mark, the chevron and the kind's own parts, each
  where it has room. A bar too narrow for both offers no search button and opens none, and one made that narrow ends its search. Test `ListItemTests.S22492_`.
- **[S-22488]** **A phrase without a figure** (`HeadPhrase.NoFigure`, given as `HeadView.PhraseFigure`): where a number in the phrase is no answer
  ("Week 52" beside the title "December 2026"), the kind says so, and the phrase leaves before the title gives anything up. Test
  `ListItemTests.S22488_`.
- **[S-21130]** **A mark and more words in the title bar**: a kind may stand a 16 mark before the title (`HeadView.Lead`, a company's logo)
  and, after it in the secondary text, what the title is short for (`HeadView.More`, the company of a symbol). The words stand only whole, beside
  all else the bar has with a button's room to spare for the status, so nothing gives way for them; the mark leaves before the title gives
  anything up ([S-22485]). An open search shows neither, a rename box the mark alone ([S-23702]), a rolled-up bar no words. Test `ListItemTests.S21130_`.
- **[S-22483]** **One baseline in the title bar** (`HeadForms.OntoBaseline`): the phrase and a text among the bar's parts (the calendar's "2h 45m to
  come") are of a smaller step than the title and stand on its baseline, as the fonts measure both, by whole device pixels. The title's aside is
  a run of the title's own text and shares its baseline. Test `ListItemTests.S22483_`.
- **[S-22486]** **A part of the title bar never takes a button's place** (`HeadForms.Folds`, `LineRules.Shown`): the kind's parts stand only where the
  search and the chevron stand beside them, so what a narrower bar shows a wider one does too. Where the name gives way before the buttons
  (`LineParts.NameGivesWayFirst`, the calendar) the buttons stand first and its label is the first to go; once a button has left, all that
  leaves before it stays gone. Test `ListItemTests.S22486_`, every
  width from 110 to 700.
- **[S-22487]** **The last glyph on a card's edge** (`ToolLine.Flush`): where the bar runs edge to edge ([S-19904]) the title's first letter and the last
  glyph stand on the card's edges alike; a button's box ends there, its glyph at the box's end, since a card cuts what is past it.
  A line button shows its fill under a render's `--hover` and `--pressed` too ([S-12831]).
- **[S-22484]** **A title's shorter word** (`HeadView.ShortTitle`, `HeadForms.Shortens`): a kind may say one for its own title ("Air" for "Air
  quality"); it stands where the title does not fit whole, after the search and the chevron have left and before the type goes down
  ([S-20792]). A name the user gave has none. In a rolled-up bar (`HeadForms.Up`) what left stays gone: neither the shorter word nor the
  mark's room ([S-21130]) brings the overview or a button back. Tests `ListItemTests.S22484_`.
- **[S-21604]** **A cell of a Grid or a Horizontal list** (`ItemRows.Cell`): the desktop icon's cell, its picture 32, 32 and 48, never more. Below: the
  name in Caption (Body in Large) on up to two lines, then a figure or facts as its size has room. Beside: the name with one, two or four facts.
  A fact that stands whole goes before one that would be cut, and one is cut only where its first word stands whole; a figure, an address or a number to call
  (`ItemFact.Uncut`) is never cut, in a line either. A cell is never wider than its card: its words end in the cell. Where the card is lower than its one line of
  cells, the cells are as low as the card: the facts leave, a figure's bar, a name's second line; then the picture is 16, then it leaves. The name and the
  figure stay. Beside, in a card narrower than its cells, the picture is 32, then 16 (a person's leaves), where the words would keep less than 96. Tests `ListItemTests.S21604_`, `RowNarrowTests.S21604_`.
  Icon only is offered where the picture says enough (people, files). A glyph stands as itself, no disc.
- **[S-22700]** **The list types that draw what an item measures** (owner, 2026-12-25, WR-193; `ItemShares`, pure): Cells with bar, One line, Standing
  bar first and Columns draw an item's share, Chart beside the name and Charts side by side its last minute. A kind offers those that suit it
  (`IItemListLayout.Kinds`). No item has a ground of its own on a card.
- **[S-22701]** **Their heights**: a cell 70, a line 30, a row with a standing bar or a graph 46; columns and side-by-side graphs are as high as the card.
- **[S-22702]** **Side by side** (`Fit`, `Slot`): as many as keep their least (a cell or graph 82 with 12 between, a column 36 with 8 between), never more
  places than there are items; all equally wide, the outer ones one inset from the card's edges, their boxes touching to the
  pixel at every scale. The layout checks compare what each draws (`dw`), as the outer boxes run on to the card's edge.
- **[S-22716]** **Measured where it was arranged** (`Settled`): a box whose measured and arranged width differ by Windows' rounding alone is laid in the arranged one. A name
  that fitted only the wider one had the two passes undo each other until the layout failed (a card 399 wide at 150 %).
- **[S-22703]** **Where the parts stand** (`Lay`). Cell: the icon and the figure on one line, the name, the bar. Line: icon, name, the bar in the middle, the figure;
  the bars of all lines begin at one place, none under 240 wide. Standing: the bar, the icon, the name over one detail, the figure large. Column: the bar, under it
  the icon and the number without its percent sign (the icon gives way first). A graph's row: the name over the rates, the graph at the right; its column: the graph, the name, the rates.
  A figure changing moves neither the name nor the bar. An item without a share says why in the bar's place, a column its icon alone.
- **[S-22704]** **Thick bars** (`ChartBar.Thick`): 10 in a cell and a device table, 12 in a line, 14 standing, a column its whole width; the accent at full strength.
- **[S-22705]** **An item's course** (`Item.Course`): the shared item graph as bars, both directions stacked, from side to side of its box; at rest a line at its foot.
- **[S-22706]** **A new list** is 300 wide and stands its rows, those in lines of three cells, or 100 of columns. Tests `ItemSharesTests`.
- **[S-21606]** **A table's columns** (`ItemTable.Choose`, `ItemField`): in the kind's order of importance each stands only where its longest value and its
  title fit whole beside those before it; the first too wide ends them, so a column that stands stands in every wider table; only the name is cut, and what
  [S-21614] names, down to its title at the narrowest: a title is a fixed word and is whole. No people's initials lead: 16 cannot hold them. The room left is shared between the columns,
  the last on the right inset. Its last row is cut by the foot as a list's is. Numbers, dates and phone numbers stand right with their titles. The name is Body, every other cell Caption on
  its base line, a reading Body with its bar 40 before it. Where both have no room the figure stands alone (`ItemField.Bare`); the bar comes back before the next
  column does. A name longer than 120 keeps 120 before another column stands, or what its kind says (`ItemField.Least` on the name's field);
  beside a reading alone it keeps 60, so a narrow table says its readings.
- **[S-21609]** **A heading in a list is 30 tall** in every item size (`KitPlanner.Heading`, `KitHeights`), whole cells, the items after it touching it.
- **[S-21610]** **From where a card is a list** (`HeadForms.IsList`): 160 wide and 100 tall, or 110 wide and 200 tall. A smaller one is the kind's own
  small face over the whole card (`HeadFrame.SmallFace`) in place of the title bar and the items; a message, a rolled-up widget, an open search and
  a rename win over it. The frame tells it what the card stands on (`HeadFrame.Ground`), a kind does not. Test
  `HeadGuardTests.S21610_`.
- **[S-21615]** **Groups** (`Item.Heading`, `Item.After`, `ItemStack`): a List or a Table draws a heading (30, across the card, its words strong, behind them a
  quieter unit, at its right what is under it: "Tomorrow", "Thu, Dec 24", "3 events") over the item that starts a group and a quiet line (20, Caption,
  tertiary, from the items' text start: "45m free") under an item. Where all its items have the one lead (an app's icon) the heading can carry it
  (`ItemHeading.Lead`), 16 before its words from 160 wide, and they carry none. Neither is an item: the keys pass over them, nothing lights. A turn of the wheel
  is one line, the last turn stands the last item whole at the foot, an item walked to from below comes with its heading, no heading stands alone at the
  foot, and no divider stands right under one. A heading's unit and its end stand whole or not at all, the end leaving first (`ItemHeading.Says`): a date is
  never cut, only the words are. A Grid and a Horizontal list draw neither. **The line of now** (`Item.Now`, 20 high, the time and a thin line in the primary text; the
  Calendar's [S-23341]) stands over its item under its heading, and is no item either.
- **[S-21619]** **A control row** (`Item.ControlRow`: "1 more"): an item to the pointer, the keys and the light, opened as its kind opens any, but 30 tall in every
  item size, one line, across the card, its words secondary from the items' text start.
- **[S-21616]** **An event's row** (`Item.Event`): in a List the calendar's and the meetings' one event row ([S-21872]) stands in the item's box; the list keeps the
  click, the hover, the keys, the fade and the heights.
- **[S-21617]** **Stepping through a list** (`ItemList.Top`, `CanGoBack`, `CanGoOn`, `GoTo`, `Scrolled`): a kind with a page control scrolls the list to an item, its heading
  at the card's top.
- **[S-21618]** **An item with a slider** (the mixer): on one line (Compact) the name in a column as wide as the longest name shown, at most 40 % of the row, in Body where that holds it and
  else in Caption, the slider in the rest, 12 between them, so every row's slider starts and ends at one place; under
  260 the name in Caption over a bar with the level, no slider. In Regular the slider stands under the name. Its button is 22
  square. A slider's colour is a role (`ItemSlider.Role`): a muted app's is quiet.
- **[S-22841]** **A list's slider is the thick bar** (WR-195; `SeekBar`, `ItemSliders.Bar`): 16 high, as the glyphs on its line, without a thumb, dragged from anywhere on it; no word says what the
  item's bar and its name's colour show. Tests `ListItemTests.S21618_`, `MixerItemsTests.S21021_`.
- **[S-21612]** **A context before the end** (`ItemLines.Before`: "Contoso Chat · 3m"): on line 1, whole or not at all, by the width alone
  and in every row of a list or in none: from where a name of 32 letters stands whole beside the list's widest context and end (`ItemRows.NameWhole`, 224), so a longer
  name may be cut for it and a shorter one never is. One measure for every kind and item size: with "Contoso Chat · 59m" from about 370 without a lead,
  410 beside a picture. Not in a card of 760 and more where the item says it under its name. The end is never cut for it. Tests `ListItemTests.S21612_`.
- **[S-21613]** **A reading's arrow** (`ItemEnd.Arrow`) stands before its figure, secondary; one whose way is not known yet takes no room.
- **[S-21614]** **A table's column that may be cut** (`ItemField.Least`: a mail's subject from 120, words from 160) stands from that width and grows to twice
  it before the name grows past what it keeps and before another column comes; then the name grows, then the text to its whole, then the gaps share the rest. **A held column** (`ItemField.Hold`) is as wide as its wording whether or not a value stands in it, so none
  comes and goes with a tick.
- **[S-21607]** **A stored item size or list type a kind no longer offers** draws the nearest it does (`ItemDensities.Nearest`, `ListLayouts.Nearest`) and stays in the
  file until the user picks. A kind of one item size has no line for it.
- **[S-22167]** **A device item without its subtitle** (`DeviceItems.Without`) says none of the facts a kind's own lines carry: its name, its end and its bar
  are left. Tests `ItemBaseTests.S22167_`.

- **[S-20071]** **Every line of a list's layout has its icon** as List type, Item style and Item size have: Density is
  `Glyphs.Density`, set where the line is built (`KitMenuLines.Density`), so for every list and on the page of several. Tests
  `ListLayoutTests.S20071_`.
- **[S-19929]** **The card decides how many are seen** (owner, 2026-12-22, WR-124: "people should always all be shown, the
  amount visible is always just dictated by the size of the container/widget."): a list stores no rows and
  offers no Rows line, shared or its own ([S-20070]); a new card stands its `IKitRows.Rows`, the kind's own number (five on
  the item base unless the kind says otherwise). It holds every item: the last the card reaches is cut by its edge
  ([S-16633]) and the rest scroll in as before. Every list is one. Tests `ListLayoutTests.S19929_`.
- **[S-20070]** **No list sets how many it shows** (WR-124: "the settings like Rows and People in contacts > settings, should
  be removed."): the shared Rows setting, its line and its contract's setter are gone. No list's page has a number line for
  how many of its items are seen, and no list's config stores one; the numbers left are how many events the agenda loads
  ([S-571]) and how many entries the clipboard keeps ([S-1440]). Tests `SizeFollowsCardTests.S20070_`.
- **[S-20190]** **No widget has a Rows setting** (WR-124; WR-136: a setting never does nothing): the gallery's grid of pictures and
  the habit history's grid per habit had one, which set the card's natural height alone and put the card there. Since a changed
  setting keeps the card's size ([S-20068]) it did nothing on a placed card, so the lines and the stored numbers are gone: a new one stands two rows of
  pictures, three habits, then as many as its card holds. A stored `rows` is a key no longer known and is dropped. Tests
  `SizeFollowsCardTests.S20070_`, `GalleryMenuTests.S20190_`.
- **[S-16945]** **Table** (owner: "a base style where this data is shown as a table"; the forecast's Rows view is its model):
  the items as rows of 28 (30 on the default grid) from the card's top edge, their parts as columns ([S-16956]), under the
  column titles (Caption, secondary, a band one row tall) where **Column titles** is on (the default); a table's rows touch
  on either ground ([S-20054]). 260..720 wide, a new one 320. Tests `ItemBaseTests.S16945_`.
- **[S-16946]** **A part left out is no part** ([S-16670] for every kind): which parts a list draws (`ItemShape`: the kind's
  parts less the ones left out) decides its items' one size: a List item without a bar (or with its bar under its lead) is 60, without a lead or a reading its
  title over its subtitle (Body, Caption), never under an action's 28 button. Tests `ItemBaseTests.S16946_`.
- **[S-16947]** **The lead** (`ItemLeadSlot`): a glyph in its role, a drive's own picture ([S-16631]), a person's monogram
  (their initials on the subtle fill, round, [S-586]) or a picture only its widget draws (an app's icon); 36 in a List item,
  16 in a compact row and a table, 32 in a column and a card.
- **[S-16948]** **The end** (`ItemEnd`): a reading (its figure and unit; in a List item one line over its bar,
  [S-17730]), a text in its role with an optional second value (a day's low after its high), or an action's button
  ("Join": plain in every item of a list, a table and a grid, the accent's for one item alone): the button acts, never
  in edit mode or a render, and a click elsewhere on the item opens it.
- **[S-16949]** **The bar** (`ItemBar`): the share from..to of its track in its role (a drive's load, a battery, a day's
  range); an item with a bar and nothing read keeps its empty track (WR-10). Where it stands is the kind's ([S-17180]).
- **[S-17180]** **Where an item's bar stands** is one place a kind states (`ItemShape.BarAt`): under the item across it
  (`ItemBarAt.Under`: the meetings' running meeting, the forecast's ranges, a range from..to reads along a row), or
  under its value (`ItemBarAt.Value`, [S-17730]: the devices). A grid's card draws the bar as its track under its parts
  (the 4 and the track added to the card, `ItemLayout.CellBar`). A row list's bar already stands in its column and a
  table's is its column: both keep theirs wherever the kind puts it.
- **[S-17730]** **The value block: one line, its bar under it, square** (owner, 2026-12-09, of the item and the item
  with its graph: "16 MB/s <- this text should be centered above the progress bar / progress bar here, should have a
  fixed width / the whole block is then right aligned as it is now as well. possibly have it be squared (the block)";
  "one line but with the progress bar should basically have the width of the height, therfore square"; "and when no bar
  is shown it should just align to the right. additionally the unit should be shown in the same font size as the value
  itself."): a List item's reading at its end is one line, its number (`ItemLayout.ValueType`, 16 on 24, semibold,
  primary, tabular figures), a space and its unit at the same size (regular, secondary); a reading with no unit its
  number alone. An item with a bar at its value (`ItemBarAt.Value`, `ItemShape.AtValue`: the devices, the readings, air
  quality, the moon) draws the family's 4 track under that line, 8 under it (`ItemLayout.BarGap`): line, gap and track
  are the 36 band, and the bar is as wide as that block is tall (36, `ItemLayout.BlockSide`), so the block is square;
  the block's right edge stands one inset (12) from the item's right edge, the bar fills from its left in its role, and
  the value's line is centred over the bar (a line wider than the bar, "25 EAQI", makes the block as wide as itself,
  the bar centred under it: the line never leaves the item). An item that shows no bar (a rate, a price, a ping, a
  device without a level) ends its line on that same inset, right-aligned. A Dense or Compact row's end is the same
  block at its own size ([S-17740]): a Compact line of 20 (Body), 4, the track, the bar 28 wide; a Dense line of 16
  (Caption), 4, the track, 24 wide. The bar adds no height and no width of its own; a kind's least width counts the
  number and its unit on the one line. Where a list's columns are even ([S-17181]) its end column is the widest block
  of its items and every block fills it, the bar centred in it, so every bar stands at one place ("100 %" no longer
  pushes its bar 4 off the others'). A grid's card and a row list's column draw the same block ([S-17740]); a table's
  bar stays its column, and the meetings' running meeting and the forecast's ranges keep theirs under the row
  (`ItemBarAt.Under`). Tests `ItemBaseTests.S17730_`.
- **[S-18680]** **A row's value block is 60 wide, value and bar ending on the item's edge** (WR-55, owner, 2026-12-10:
  "could we increase the width of the text area and the progress bar? (for all widgets in that matter) and additionally
  allow the value to grow to the left side as well. it should not move the progress bar though."; asked which part:
  "Row item's value block"; of 36, 48, 60 and 72 as renders: "B: 60 wide"; where a value narrower than its bar stands:
  "Right edge"). This changes [S-17730]'s square and its centring for a row: the bar under a row's value is
  `ItemLayout.BlockWide` wide (Regular 60, five insets; Compact 48; Dense 36), its right end on the item's right inset
  whatever the value's width; the value's line ends on that inset too, with a bar or without, so the values of a view
  line up, and a line wider than its bar grows to the left. The block stays 36 tall (`BlockSide`, the row 60); a card's
  and a column's block keeps the square, centred. Tests `ItemBasesTests.S18680_`.
- **[S-18681]** **The stock tile shows its price without the currency** (WR-56, owner, 2026-12-10, shown the tile cutting
  "418.62 USD" under [S-18649]: "Price without currency"): a kind whose widest tile value states no unit
  (`TileValues.Price`) draws the number alone in its tiles, the unit in the value's tooltip; the row and the thin row keep
  the unit. Tests `ItemBasesTests.S18649_S18681_`.
- **[S-17740]** **One value block in every arrangement** (WR-21, WR-11; owner, 2026-12-09: "the unit should be shown in the
  same font size as the value itself"; 2026-11-19: "they should reuse the same base"): a reading at an item's end is the value
  block of [S-17730] in the List, the Row list, the Column list, the Dense list, the Grid and the Table alike: its number, a
  space and its unit at the number's size (regular, secondary) on one line, semibold, at the arrangement's density
  (`ItemLayout.ValueDensity`, `ValueTypeOf`: a List item, a grid's card and a row list's column the Regular 16 on 24; a Column
  list row and a table row the Compact 14 on 20; a Dense row 12 on 16), and a bar at the value under that line as wide as the
  block is tall (`ItemLayout.BlockSide`: 36, 28, 24). In a card and a column the block stands centred across it as one block,
  the line at the top of the end's slot and the bar under it; a table's line ends on its end column's end (its bar is its own
  column). No arrangement writes "46%" or draws the vertical bar of [S-17180] for a value any more. Tests
  `ItemBaseTests.S17740_`.
- **[S-17741]** **A card is one size on the base, a column one width** (WR-19, owner, 2026-12-08: "a lot of the widgets that
  have the same underlying kind have a different size in the preview you just gave me, this should not be"; WR-6): every kind
  on the base's cells whose grid stands tiles lays them 110 × 100 (`TileLayout`, [S-18646]) whatever parts it draws (a Grid of
  desktop icon cells stands the icon's cell instead, [S-19900], WR-116: the contacts, mail, the meetings and the notifications among them): every item of one list the same size (its row
  list's 80 × 240 columns went with the column item, 2026-12-09, WR-40). A kind with its own column or card (`ItemCells`,
  the forecast's 60 and 96) keeps its parts' measures. A grid keeps its whole cells with the room past them at the right, never stretched (owner, 2026-11-23,
  of the item base's Grid: "Fixed, gap at right"). Tests `ItemBaseTests.S17741_`.
- **[S-17742]** **The parts of a card or a column stand at one place in every cell** (WR-11; the audit: a Bluetooth phone
  without a battery, a contact without a role, a meeting with a Join button re-centred their cells): the stack runs from the
  cell's top (the inset in a column, 8 in a card), each part centred across the cell; a part the list draws (its `ItemShape`)
  keeps its slot in every cell, empty on an item that has none of it (its lead, its subtitle's line, its note's line, a bar
  under the row undrawn), and the end's slot is as tall as the tallest end the list draws (`ItemLayout.EndSlot`: a Body text,
  the reading's line and its bar, an action's 28 button), its end at the slot's top; a part the user left out or the kind
  has none of takes no room ([S-16670]). An end's text too wide for its card is cut with its ellipsis (`ItemEndsPanel`),
  never clipped mid-glyph. Tests `ItemBaseTests.S17742_`. A row list's column whose list draws no bar under the row keeps no standing room for one: the subtitle and the note follow the end, the room the cell leaves at its foot (WR-5).
- **[S-17601]** **An item's graph** (owner, 2026-12-08: "i want a graph there as well. one design should be the graph
  behind the widget and one design should be the graph underneath."; "same graph design should be done for the stocks
  and exchange rates widget."): a part of the item base any reading with a history reuses. Its data is plain
  (`ItemGraph`: a series of values oldest first, where each is two readings together the second's part of it
  ([S-20103]), its scale `ItemGraphScale` (Fixed Low..High, a rate's Peak never under High, a price's own Values
  range), its colour role, the span's slots and how many values the series ever had); its chart is the one chart's
  ([S-6750]) area line, Simple, no words (`ItemGraphs.Model`): the newest at the right edge, a history still filling
  growing in from the right, a span longer than the plot's slots folded (a rate's peak, else the mean, [S-1121]), a gap
  left out, under two values the plot at its baseline (WR-10); columns (the bars chart) stand on their slots from side
  to side, clear of the card's round corners ([S-20741]), each whole (`ChartPlot.BarX`; the chart stands a column
  against the edge rather than cut it). Where it stands is `ItemGraphAt`: **Behind** the item, the card's box edge to
  edge, drawn at `ItemGraphs.BehindStrength` (0.3 of the chart's own line and wash) so every word and number in front
  reads in both themes (owner, 2026-12-09, asked "Graph behind: may the line run under the item's text?": "Yes, keep
  it"; not read against WR-20); **Under** the item, a plot from its foot to the card's foot and both edges (owner,
  2026-11-19: "Plot edge to edge"). It is drawn by `ItemGraphView`; nothing of the item moves, grows or goes for the
  graph (WR-18). Tests `ItemGraphTests.S17601_`.
- **[S-20741]** **An item's columns are slim** (owner, 2026-12-22: "the bars are way to wide"; `ItemGraphs.Model`):
  never wider than 8 on any card (`ItemGraphs.ColumnMost`), so a week's seven days or two hours' eight quarters are no
  slabs; their slots are 4 at least, twice a line's, more neighbours folded into one where the plot is narrower, so a
  gap stays between two and a tall narrow plot is no block. They stand on the plot's foot, 8 in from its sides (a fifth
  of the width on the narrowest), clear of the card's round corners. Tests `ItemGraphTests.S20741_`.
- **[S-20744]** **Candles keep a body** (`ItemGraphs.Model`): periods that opened, closed and stood at one price are points and are made
  into candles as any values are, four a candle at least, so a wide card draws no specks; a plot with room for fewer than six
  candles draws the line. Tests `ItemGraphTests.S20744_`.
- **[S-20747]** **A graph with nothing to read is an empty plot** (`Unavailable.History`): a thing not on this machine is
  a disabled line along the plot's foot; a level at the middle read as a steady load. The preview state `critical` draws
  a history that rose to it. Tests `UnavailableTests.S20747_`.
- **[S-20749]** **A short sentence for a narrow card** (`MeterFacts.ShortTitles`): a read with a short title
  ([S-19846]) draws it where the whole one would be cut.
- **[S-17720]** **A graph's type** (owner, 2026-12-08: "there should also be different graph types for the graph
  versions of the base widget. like bar graph, candlestick, filled area and the line one."): every graphed item (the
  readings) draws its graph as the filled **Area** (the default, the graph until now), the **Line** alone, **Bars** (a
  column per slot) or **Candles** (`ItemGraph.Type`, one of `ChartLooks.Graphs`, on the one chart, [S-6750]). A price's
  candles are its periods' real open, high, low and close (the Stocks widget's Bars, Area or Candles, Stock SPEC
  [S-17702]); a reading's are made of its values (`ChartPlot.Bucket`). The type is the shared chart setting `chartType`
  ([S-6752], [S-11750]), stored `chart`, a line under the Style picker while the style draws the graph
  (`IGraphLook.DrawsGraph`, `ChartMenuLines`; the config offers it only then, `IOffersShared`); no Detailed (an item's
  graph writes nothing on itself). It changes no size and nothing of the item. A type that is none of them is the Area
  again, said. Tests `ItemGraphTests.S17720_`, `ChartLooksTests.S17720_`.
- **[S-20100]** **A graph's bars keep their width from the first sample** (WR-135, owner, 2026-12-22: "the disk graph for
  example when it is empty at the beginning the bars are way to wide and overlap."): the chart's model says how many slots
  its plot stands for (`ChartModel.Slots`, the item graph's span), and a column is as wide as its slot asks
  (`ChartPlot.ColumnWidth`) however few samples there are or however many of them are gaps. A bar stands where a full span
  has it, the newest at the right edge, the history growing in from the right ([S-6331]); one sample is one bar already (a
  line needs two). No bar is wider than its cell, so none overlap at any count or width. Until then the width was the
  plot's over the samples so far. Tests `ItemGraphTests.S20100_`; `--state filling` draws Disk and Network with six samples.
- **[S-20101]** **Candles fill in the same way**: the periods divide the whole span (`ChartPlot.Periods`, `ChartPlot.Bucket`'s
  slots), the samples there are fill the last of them, so a filling history's candles have a full one's cells and grow in
  from the right. Until then a few candles were spread over the whole plot and moved closer as it filled. Tests
  `ItemGraphTests.S20101_`.
- **[S-17721]** **One series a reading**: a reading takes what its kind reads of each point of its hub series
  (`MeterSource.GraphValue`: the first value by default), so a reading of a point's other value (an upload) or of both
  together (a total) draws that, on the meter's own scale.
- **[S-20103]** **Two readings in one graph have two shades** (WR-134, owner, 2026-12-22: "the disk graph should show the
  read and write in differnet shades for example so that you can actually see them. same for other graphs that show two
  values combined."): the reading named first in the item's line (the disk's read, the network's download) is the graph's
  own colour in full and stands on the foot; the second (write, upload) is the accent's other, opaque step ([S-20954]; beside another colour that colour at `FamilyShape.SecondShade`)
  (`ItemGraph.Second`, `ChartModel.Pair`). **Bars** stack the two in one column and an **Area** the two areas, each with its
  line (the washes add up under the first), so the top stays the total the item says. A **Line** has no fill to read a
  stack by: two lines, each at its own value, on the total's scale. **Candles** draw the total: a candle is one value's
  open, high, low and close, and its two colours already say rise and fall. No legend and no label (no context in a
  widget). A second reading not read is the first alone; a slot of several samples keeps the total's peak. The hub's points
  carried both values already. Tests `ItemGraphTests.S20103_`.
- **[S-16950]** **Each item shows, its parts in order** (owner, 2026-11-23: "Table columns: You pick and order"): the parts
  section on every item widget's page is one checklist of the kind's parts in their order (`ItemMenuLines.Parts`; ticked
  shown; a table's dragged or Ctrl+Up/Down to order them, `IItemParts.PartOrder`, [S-20371]), then the kind's own lines; in the table each part
  shown is a column in that order (`ItemOrder.Shown`; never none: with every part left out, the title). Tests
  `ItemBaseTests.S16950_`.
- **[S-16951]** **One list config shape** (`IItemList`): its style, rows, parts and their order and its column titles,
  repaired by one rule (`ItemOrder.Repair`); items the user picks one by one (drives, devices) add `IItemChoice` (hidden,
  order, [S-16636]); data lists (mail, meetings, notifications) are their kinds' filters and order instead.
- **[S-16952]** **Column titles** (a table's, on by default): a part's words over its column, the base's ("Icon", "Name",
  "Details", "Value", "Bar", "Note") or the kind's own ("Percentage", "From", "Subject"). The page shows **Column titles** for a
  table only.
- **[S-16953]** A kind's own measures (`ItemCells`): a row list's column width and a grid's card where the base's do not fit
  its data (the forecast's 60 columns and 80 × 100 cells).
- **[S-16954]** **One lay** (`ItemLayout.Lay`): each arrangement lays its items at their one size from the card's edges,
  every edge on a whole device pixel, the boxes the card reaches only (`ItemPlace`); a list's sizing in each arrangement
  is `ItemLayout.Sizing` (its Rows of items, the block between them when Transparent; a row list's side by side at one height, a grid's in lines
  of three, a table's under its titles). Tests `ItemBaseTests.S16634_S16954_`.
- **[S-16955]** **Scrolled by whole items** (first the forecast's, for every item list): the items past the card are
  scrolled to by whole lines (a row list's columns across, the others' lines down; `ItemScroll`): the wheel and the
  touchpad a line a notch (a touchpad's small turns add up), the keys move the cursor and the list follows it (a grid's Up
  and Down a line, Page Up/Down a page, Home/End); the first line shown is whole at the card's edge, the last turn stands
  the last at the far edge; the rows fade at the foot while more are below ([S-1281]). Tests `ItemBaseTests.S16955_`.
- **[S-16956]** **A table's columns line up** ([S-16590] for every table): every row's columns are the same (`ItemTable.Choose`, [S-21606]).
  Tests `ListItemTests.S21606_`.
- **[S-16976]** **A table row's cells** (`Item.Cells`, `ItemCell`, `ItemTable.Cells`): a table whose columns past the title are
  the kind's own facts, more than the base's parts (a folder's details: size, date, type, item count, git, cloud), draws them
  as the item's cells, each a text in Body in its role or a 16 glyph, at the start or (a number) the end of its column; the
  lead its 16 and its glyph gap, every cell its fixed width (its worst-case text) a column's gap apart, the last on the row's
  end, the title what the row leaves (nothing in a row narrower than its cells). The row is the item base's table row
  (`ItemView`, Table): no row of the kind's own. Tests `ItemBaseTests.S16976_`.
- **[S-16957]** **One item's face** (`ItemFace`): a kind that shows one item (Drive)
  draws one List item from the card's top edge, its card one item tall, so an item looks the
  same alone as in its list ([S-16637]).

- **[S-16958]** **A kit widget on the item base** (`ItemKit`, `KitBinding.Arranged`): a kit list (Notifications,
  Email) keeps its source, its screens, its state (drawn inside the list's own first item, `ItemKit.ShowState`, [S-16959]), its status and its actions ([S-7061]); its items are mapped onto the
  base's and drawn by one `ItemList` in the config's arrangement in place of the kit's rows: a click or Enter runs an item's
  primary action, a right click or the Menu key the kit's menu of it, Delete its delete action, the end's button the
  widget's (Join).
- **[S-16959]** **Nothing to list keeps the face, its reason inside its first item** *(retired 2026-12-10)*: owner,
  2026-12-10, WR-44 and WR-46: a list with nothing to show is the quiet message in place of its items ([S-18670]).
- **[S-20522]** **A read keeps the light under the pointer** (WR-13): a list draws its items again on every read (the network
  adapters and the processes every second or few); the item the pointer is on is drawn as it was lit, hover or pressed, until the pointer
  leaves it (`ItemList`, `ItemPointer.Drawn`). Before, the first read after the pointer came drew it at rest and it stayed dark
  until the pointer left and came back. Tests `ItemBaseTests.S20522_`.
- **[S-16939]** **An item a click acts on lights under the pointer** (WR-13, WR-92; owner, 2026-12-14, asked whether hover
  should light only items that do something on click: "Only where a click acts"): the list's item lights edge to edge with
  the item layer's row fill under the pointer, and pressed, where a click on it acts: the list opens it (`Opened`), or the
  click the list does not take falls through to the card, which opens its source (`CardOpens`, the view's `IWidgetOpens`: the
  Bluetooth list's settings, the forecast's source). An item no click acts on stays at rest (the air index's and the moon's
  one item, which open nothing), as does a list in a state, and nothing lights where the widget says a click opens nothing now
  (edit mode, a preview: `CanOpen`). The rule is `ItemPointer`'s. A view link's part on the same item never stands in for the
  list's light (a device without an address is no linked thing, yet still an item a click acts on); the renders' `--hover` and
  `--pressed` show the list's own look, registered after the widget decorated the item, where the item would light. Tests
  `ItemBaseTests.S16939_`.

Device items (the device family, on the item base):

The owner, 2026-11-23: "in terms of design, the devices like the bluetooth devices or drives or network drives or usb
sticks all have a very different design although they are actually very similar (usb drives, network drives, and drives
can actually share almost 100% of their design). i want you to create a base design that all of those widgets can use. it
should look very similar to how todays drive widget looks like. the usb sticks should actually not be a widget anymore, it
should be called list of drives or similar and should show all of the drives. you should be able to filter them out or
rearrange to your liking, it should use the same base design. optionally it should be possible to add a block gap into the
widget so that they are dymanic but it looks like different widgets." And, refining it the same day: "actually there
should be individual widgets for the drive, bluetooth device, usb stick, network drive and then for all of those there
should also be the list version of it that basically shows the list of them. this is a little different from how i
originally said it. they should still try to share the same structure in the backen." (A day earlier he had kept every
widget's individuality, WR-16 retired; this shared design is the device family's alone, asked for in words.)

- **[S-16630]** **One device design.** The device widgets are one family on one item: Drive, USB stick and Network drive
  (one device each; the Bluetooth device's card is its own, its module's [S-21671]), the lists of drives, USB sticks, network drives and Bluetooth devices, and Device
  batteries. The item is the item base's ([S-16940]; `DeviceItems` maps a drive, its parts and glyphs); a widget maps its
  own data onto it and keeps its own actions. Network adapters are no device here (an adapter, not a drive).
- **[S-16631]** **The item** (owner, 2026-11-23: "the subtext like x free of y space should be directly under the name
  of the drive, the name should be left aligned. from left to right: icon, then title and subtitle, then right aligned
  percentage, under all of them the progress bar."): in the card's inset the device's icon (36: a drive's own picture,
  else its kind's glyph at 28 in its role) centred down the item, 8, its name (Body, primary, left-aligned, cut with
  its ellipsis) with its details right under it (Caption, secondary: "419 GB free of 931 GB", "Headphones ·
  Connected"), 12, its percentage right-aligned at the inset, its number and unit on one line ([S-17730]), and its bar
  standing up at the item's right side in the end inset ([S-17180]; the bar was under the row, then at the item's far
  end, then under the icon, until 2026-12-08: "i want the bar on the right side actually vertically"). The one-device
  face ([S-16637]) is the same row. A network drive not connected (or connecting) shows its icon, its name and its
  "why" line ("Disconnected network drive") and nothing at its end: no percentage and no bar, in the row, the thin row,
  the tile (its bar's place along the foot left empty, the tile its one size) and the lists (owner, 2026-12-10, WR-50,
  asked whether it keeps its empty bar now that the bar is a short one at the item's end: "No bar". This decides over
  his words of 2026-11-23: "the network drives should show the progress bar even if they are not connected. otherwise
  they have empty looking space.", which kept an empty bar under the why line until then). Tests
  `ItemBaseTests.S16631_`.
- **[S-16632]** The shared mappings (`DeviceItems`): a drive (its root, its name as This PC names it, the used share, the
  space line or why, the bar in the load's role, Caution from 70 %, Critical from 90 %, [S-4653]); a peripheral's glyph by
  its kind; a battery's bar Critical at or below its low, never Caution for being full. Tests `ItemBaseTests.S16632_`.
- **[S-22120]** **A device and its battery in a list** (`BatteryItems` over `BatteryFacts`; the Bluetooth list and Device batteries
  alike): the type's glyph a mark of 16 at every size, the name, the battery the figure and the bar, Critical while low, and one word of
  its state ("Low", else what the kind has to say). Not connected: the name secondary, the glyph tertiary, "Not connected" in Caption in
  the figure's place, no figure and no bar; with the percentage left out it stands on the line of facts (in Compact behind the name, [S-22121]).
  An icon's cell of every size says "Offline" there, a table says the words in its Status column; where they have no room the quiet name and glyph say it.
  Connected without a battery: "Connected" in the figure's place, no bar. An unknown type and a type that repeats the name are not said.
- **[S-22121]** Its lines: Compact name, state else type | battery; Dense name | battery, then "Pen · Low" | the bar; Regular name | battery,
  the bar, then type | state in its longer wording. Compact says its fact from 380 wide, behind a name that stands whole ([S-21592]): beside one of up to 32 letters it is there, and splits into columns only where
  each has that ([S-21600]). Under 240 wide the battery stands
  at the right of the last line ([S-21596]) with the facts together at its left: Dense the state, else the type, Regular "Pen · Low". "Not connected" stands on that line at the left ("Phone · Not connected", too narrow for both without the type). The narrowest list says
  what the small forms do. A larger card never says less of a device.
- **[S-22122]** Its order (`BatteryItems.Order`): connected ones by their battery, the emptiest first, then those that tell none, last
  those not connected.
- **[S-22123]** Its table: Device, Battery with its bar, Status, Type, given room in that order, a battery by the
  width of "100 %" ([S-21593]); they stand Device, Status, Type, Battery, the figure at the right end as in a list's item. A narrow table keeps the battery and
  shortens the name; the bar, Status and Type come only beside a name that stands whole (32 letters, `ItemRows.NameWhole`). "Not connected" is a Status; a
  battery nobody told is "--".
- **[S-22124]** Its small forms (`BatteryFaces`, root [S-22110]): the first device's battery with its bar and "Low", named by its type where the name has
  no room; the width is that of "100 %", never today's. A first device that shows no battery: the kind's count over its name, never a count of none.
  Of a Grid and a Horizontal list they say the name and the battery alone, as a cell does: neither "Low" nor the next device; in Compact and a table not the next device, which would stand where "Low" does.
- **[S-22125]** A Grid and a Horizontal list offer the name below the glyph or beside it, never the glyph alone; a stored Icon only is the name below
  ([S-22482]). Tests `BatteryItemsTests`, `BatteryFacesTests`.
- **[S-22126]** Its title bar's phrase stands whole or not at all: "1" without its word says nothing. Rolled up the bar says the same phrase in the same
  colour (`BatteryItems.Rolled`), and one too narrow for the title has the short one ("Bluetooth", "Batteries"). Test `BatteryItemsTests.S22126_`.
- **[S-16633]** **One size, the last cut** (WR-4, WR-6): an item is 60 (the inset, 36, the inset; its bar between its lines, [S-21592]), at every size of its card. A list lays them down (each the card's whole width from its top edge,
  touching, WR-1..WR-3, as many as the card reaches, the last cut by its foot; in columns from 600, [S-21600]) (`ItemLayout.Lay`).
  Items past the card are scrolled to ([S-16955]). Tests `ItemBaseTests.S16633_`.
- **[S-16634]** **A list's sizing**: the
  rows a new card stands ([S-19929]; three by default), the block between them when Transparent ([S-20059]), one item at its least, 220..520 wide, a new one 300
  (`ItemLayout.Sizing`). Tests `ItemBaseTests.S16634_S16954_`.
- **[S-16635]** **The list shell** (`ItemList`): an item lights under the pointer and pressed (the item layer's row fill,
  edge to edge, WR-13; only its fill changes, WR-12); a click opens what the item opens (a drive in File Explorer,
  Bluetooth & devices), never in edit mode or a render; a right click shows its menu; the keys walk the items (Up/Down,
  Left/Right, Home/End), Enter opens, the Menu key shows its menu, Delete is the list's own step (a drive's Eject), Escape
  lets go. A list with nothing to show keeps the face: why as its first item, its items as "--" placeholders under it to the
  card's foot (WR-10, [S-16959]).
- **[S-16639]** **A list draws the items its card holds, no other** (`ItemDue`; found 2026-12-17 by sampling the installed
  app at rest: the process list hands its list every process of the PC, 338 that evening, and each read showed, inked and
  measured an item view for every one of them for the handful its card held, 62 % of the UI thread's busy time). A read
  makes every item due and draws the ones the card holds at once; an item past the card is drawn when a scroll or a resize
  brings its place in (the measure and the arrange ask for it), and takes its lead's picture, its place on the view's
  links and its pointer look then. What the list shows, scrolls to and opens is as before (every item is still scrolled
  to, [S-14810]). Still per item of the read: its item view stands, collapsed, past the card, and a table's columns are
  its widest texts on any row ([S-16956]). Tests `ItemDueTests.S16639_`; `--check list-draw` holds 300 processes in a
  process list card (its render state `many`) and fails when a read draws more items than the card holds, or shows an
  item that is not its place's.
- **[S-16636]** **One list config shape** (`IItemList`, `IItemChoice`): the devices hidden (by id: a drive's root, a device's
  endpoint id), the user's order, the style; the same lines on every list's page (`ItemMenuLines`, [S-19927]):
  **Shown and order** ([S-16671]), **Each item shows** ([S-16672]), a table's **Column
  titles**. Hidden devices are left out, the ordered ones first, the rest in the kind's own order (`ItemOrder`).
  Tests `ItemBaseTests.S16636_`.
- **[S-16637]** **One device's face** (`ItemFace`): Drive (its Bar style), USB stick and Network drive
  show one device item ([S-16631]) of the list's one size from the card's top edge, a new card one item tall (60) and 300 wide, so a
  device looks the same alone as in its list (owner, 2026-11-23: "from left to right: icon, then title and subtitle, then
  right aligned percentage, under all of them the progress bar"). The card lights as the one item (its `OpensLight`).
  Tests `DriveTests.S4672_`.
- **[S-16638]** A removed kind replaced in place takes the keys its merge sets (`MergeFrom.Sets`, a JSON object; a single
  metric's `{"trend":"Line"}`, its graph shown, [S-14713]); none for one that sets none (Removable drives as the USB sticks'
  list). Test `KindMergesTests.S16638_`.
- **[S-16670]** **A part not shown is no part** (owner, 2026-11-23: "if elements are not shown like the battery percentage
  for example, it should also not show them in the design, not just grey them out."): a device without a reading (a
  Bluetooth device that reports no battery, a drive without figures) has no percentage and no bar, and a part the user
  left out is not drawn either; it takes no room and the others close up (never "--", never an empty track). The details
  say why a device has no reading ("Disconnected network drive", "Not connected", "Bluetooth is off"). Tests
  `ItemBaseTests.S16670_S16632_`, `BluetoothLadderTests.S16660_`.
- **[S-16671]** **Shown and order, one list** (owner, 2026-11-23: "order and which items are shown should be combined."):
  the devices of the kind in the list's order, each its name with its box at its end (ticked shown, empty left out,
  `Glyphs.Checked`/`Unchecked`), dragged up and down or Ctrl+Up/Down to order them (`ItemMenuLines.Checklist`); a device
  not there keeps its place in the order.
- **[S-16672]** **What an item shows, one section** (owner, 2026-11-23: "settings of elements that are shown should be all
  grouped together under a section."): **Each item shows** holds a switch a part (Icon, Details, Percentage, Bar;
  `ItemPart`, `IItemParts.HiddenParts`, in their order, [S-16950]) and the kind's own (a Bluetooth item's connection word and signal), on every
  device widget's page, the one-device ones too. A Bluetooth widget reads no battery while both its percentage and bar are
  off ([S-3252]).
- **[S-20370]** **A part is offered where it is drawn** (WR-136): the one-line row (a list's Compact density, a single item's Thin
  row) draws no bar ([S-18642]), so Each item shows has no Bar there (`ItemParts.Drawn`); what is stored of it stays for the
  looks that draw it. Tests `ListLayoutTests.S20370_`.
- **[S-20371]** **Only a table's columns have an order** (WR-136): Columns is dragged ([S-16950]); Each item shows, whose arrangement
  places the parts itself, stands in the kind's own order with a box a row and no grip. Tests `ListLayoutTests.S20370_S20371_`.
- **[S-20372]** **Open items with** (`ItemMenuLines.OpenWith`: Double click, Single click) is one line and one wording for every widget
  that asks: the file lists ([S-1327]) and a desktop icon ([S-9505]).
- **[S-20054]** **A Transparent list's items stand apart** (owner, 2026-12-22, WR-126: *"it should replace the block gap setting, when it is
  shown as transparent or however we want to call it it should be the same as when we show it with a 1 block gap today"*): on a
  Transparent widget ([S-20050]) the shared card is gone and each item of a List, Horizontal list or Grid is a small card of its own,
  one block from the next (`ItemLayout.Apart`, `GapOf`), painted as the widget's card would be (its fill, opacity, frost and
  border; the app-wide card's where the widget keeps no colour, [S-16640]). On its Card the items touch. A Table has no item
  cards: Transparent it is its rows with no card. A list asks what the widget stands on and keeps no setting of its own: a
  `gap` in a stored config is a key no longer known and is dropped. Tests `ItemBaseTests.S20054_`, `HorizontalListTests.S19940_S20054_`.
- **[S-20059]** **The ground in a list's sizing**: a kind whose size depends on it states a second sizing
  (`WidgetDescriptor.TransparentSizing`, read by `SizingOn`), the blocks between its items counted; the ten kinds on the item
  base whose items stand apart and the fence ([S-20212]) do, no other. A table's and the forecast curve's are the same on both. Tests `WidgetGroundTests.S20059_`.
- **[S-20060]** **Changing the ground is a change of a setting** like any other ([S-20068]): from the Background line, a page of
  several, or the app-wide fill (`WidgetGrounds.Apply`, in force before the sizings are read), the list keeps its
  size, its blocks between the items taken from the room they had.
- **[S-20062]** **Items standing apart keep their padding**, each inside its own card: the widget takes no inset back
  ([S-20055]), and its clip keeps the card's corners. A Transparent Table takes it back like any other widget.
- **[S-16640]** **Grounds** (`IWidgetGrounds`): a view drawn as several cards on one (a Transparent list, [S-20054]) names its
  items' boxes; the card's own ground (frost, fill, image, glass, grain, border) steps back and each box is painted as the
  card was (its fill and opacity, the frost of what lies behind it, its border at its weight, the card's corners), nothing
  between them; the card stays one widget to select, move and resize. The boxes are the items as last arranged, moved by
  the view's place in the card; an item's hover, press and cursor fill its own box alone, never the gap (owner,
  2026-11-23: "when hovering over an item like the bluetooth one and there is a gap to the next the gap is highlighted
  too. fix this."). Liquid glass's sheen and lens and a broken border's
  dashes are not drawn on the grounds (their fill and border are). Needs a manual pass: a Transparent list on the live desktop, frosted
  and in Liquid glass.

### The item bases (BASES)

The owner, 2026-12-09 (WR-25, WR-26, WR-27, WR-31): "a base for me should be just the basic layout of an individual item
designed in a way that individual components can be used or left out but that it still looks very similar"; "the list
version of a base is mostly just multiple of the individual bases together, except for maybe a special case like a table
view"; "also as an item base add column item which is aranged in column form. also add a thinner version of the "row
item/normal item""; shown the column item and the narrow column (WR-40): "remove the column design as they dont look good.
both narrow and normal". The item bases are the row item, the thin row item and the tile (and the gauge, [S-17860]). The
item base's machinery above draws them; what each base is stands in one place, the SDK's `Themia.Sdk/Bases/Items` (`ItemBases`, pure), its view the item base's `ItemView` in that base's face.

- **[S-18640]** **An item base is one item's layout.** Its parts are the `Item`'s: the lead, the title, the subtitle (the note
  after it on its line), the end (the value block: a reading, a text or a button) and the bar; each is drawn or left out
  ([S-16670]) and the others close up, so an item looks alike whatever it has. A widget maps its data onto the `Item` and names the base; it builds no layout. Tests `ItemBasesTests`.
- **[S-18641]** **The row item** (the normal item, the device item): in the inset its 36 lead, 8, the title (Body) over the
  subtitle (Caption), 12, the value block ending one inset from the right edge (WR-21, [S-17730]); a bar under the value in
  the block, or under the row across it. 60 tall on the default grid ([S-16633]); its card 220..520 wide, a new one 300.
- **[S-18650]** **A row item may hold its line's room** (`ItemDraw.HoldsLine`, drawn by `ItemView`): its line of parts keeps
  the room its shape states (`ItemLayout.ListLine`: 36 where the shape has a lead, a reading or a subtitle) whatever the item
  draws, every part centred down that line, so a single item whose parts are each an option stands its 60 with what is left
  centred (the bands over and under it alike), never at the top over an empty band (WR-11, WR-19). Off by default: every
  other row is drawn as before. Its user: now playing ([S-16525]).
- **[S-18642]** **The thin row item** (WR-32, owner, 2026-12-09: "the thin row should not show the text in two rows"): the row
  item on one line, the Compact row of the lists ([S-17331]): a 16 lead, the title (Body), the subtitle after it on the same
  line in Body secondary, the first thing cut (with its ellipsis, dropped where its room would not show a word's start), the
  value at the end in Body's size; 30 tall. **No bar** (owner, 2026-12-10, WR-42: "the narrow base item should not have
  the progress bar."; `ItemLayout.DrawsBar`): a thin row draws none and keeps no room for one, whatever its kind gives it
  (until then its bar lay 28 wide under the value, or under the row at 40 tall). One design, alone
  and in the Column list: one path. Tests `ItemBasesTests.S18642_`. The two-line Dense row (40, [S-17470]) stays a list density of the kit lists and of the
  item lists' Dense list, no base.
- **[S-18656]** **A thin row whose words give way.** Its least is only its lead and its end in the inset, the title
  (and a line after it) cut by its ellipsis and then gone as the card narrows. Once the name is gone the 12 before a
  row's controls gives way with it (`BaseStyles.BeforeControls`, drawn by `ItemView`: the 12 while the name has room,
  what is left of it, then none), the control standing the glyph gap (8) after the lead: a switch row's least is 12 +
  16 + 8 + 40 + 12 = 88. A slider keeps its least travel (80) and the 12 before the value block: Volume's and
  Brightness's thin row is down to 12 + 16 + 8 + 80 + 12 + 41 ("100 %" as the fit holds it) + 12 = 181 ([S-19750],
  [S-19755]). Tests `ItemBasesTests.S18656_`.
- **[S-20706]** *(Superseded the same day by [S-20707]: the glyph is the button's main size.)* A tall button's glyph took the height left.
- **[S-18648]** **The thin row's button has its own size** (owner, 2026-12-10, WR-45, shown a thin row whose button filled its
  30 height: "in the thin row the button should have a different size."): the action at a thin row's end (a meeting's Join,
  a state's Retry) is 22 tall (`FamilyShape.SmallButton`), its words Caption, 8 either side, centred on the row's line with 4
  over and under it; the row item and every other arrangement keep the family's text button (28, Body, 12 either side;
  `ItemLayout.ActionButton`). Its words are never cut: the end's column takes them whole and the title gives way at the
  row's least width. Chosen from 24 Body, 22 Caption and 20 Caption drawn side by side. Tests `ItemBasesTests.S18648_`.
- **[S-18644]** **A list is one base several times** (WR-26): the List repeats the row item down, the Column list the thin row
  item down, the Grid the tile in whole cells (`ItemBases.Style`, `ItemBases.Of`); the Dense list's two-line row is a
  density, the Row list a kind's own columns (the forecast's days, [S-16942]) and the Table the special case (each part a
  column across every row). An item of a list and the same item alone are one size and one look (WR-19).
- **[S-18686]** **A page never holds two lines called Style** (owner, 2026-12-11, WR-60: "it should be called the same way it is called
  everywhere else"): a kind's looks are its one Style. The base's own line went with [S-18645]. Tests `OneStyleLineTests.S18686_` (every kind in
  every style).
- **[S-19405]** **A reading may lead its figure with an arrow.** The value block's reading has one optional part more, the
  trend arrow (`ItemEnd.Arrow`: up, down or flat, the 16 glyph in the secondary role before the figure on its line, its gap
  after it); an empty arrow keeps its room blank so the figure never moves when one arrives (WR-15), none takes no room. A
  kind that draws one states its widest value with its lead (`ReadoutText.Lead`), and the value's room counts it
  (`TileLayout.LineWidth`, `ItemLayout.ArrowRoom`). The single metrics' Arrow ([S-14603]) is it.
  Tests `ItemBasesTests.S19405_`.
- **[S-19406]** **A reading of two figures sets its units as one figure's** (WR-11, one typography): a used of a whole
  ("3.4 GB / 7.8 GB") is each figure in the value's type and each unit with the slash regular and secondary, as a single
  reading's unit (`ReadoutRules.Parts`; a text that is not such pairs is one figure). Tests `MeterPlanTests.S19406_`.
- **[S-19407]** **A value that runs holds its room** (WR-15, "holds"): where a kind states its widest value the value block's
  room is held to it in a row and a thin row while there is a reading (`ItemDraw.Held`, measured in the figure's type; "--"
  with its reason takes its own), the figure on the block's end; a text end holds so too, measured in its own type
  (`ItemEnd.Holds`: a quiet running value, now playing's times), an action never
  and the arrow before the held room, so neither moves as the digits change.
  Tests `MetricRulesTests.S19407_`, `ItemSlidersTests.S19407_`.
- **[S-18646]** **The tile** (owner, 2026-12-09: "the grid types should be designed not just rows inside an item, but actual
  fluent design. maybe icon on the topleft, etc... also so that it can be reused everywhere"; WR-34, "for the tiles i like how
  variant C looks"): the Grid's item and a base of its own, a compact Fluent card read from its top-left, nothing centred
  (`TileLayout`, pure; its view `ItemView.Tile.cs`). In the inset the head band, 28 tall: the lead's 28 slot (its glyph 20) at
  the left, the end (the value block's one line, a text or the button) at the right, both centred down the band; 4 under it
  the title (Body) over the subtitle (Caption, the note after it on its line), from the inset's left, cut at its right; 4
  under them the bar along the foot across the inset, one inset over the tile's edge. An item without a subtitle gives its
  title two lines (the subtitle's line and the gap over the bar hold the second, `TileLayout.TitleLines`); a reading's
  number and unit stand on one line at one size, the unit never dropped (WR-21, 2026-12-09: "the unit should be shown in the
  same font size as the value itself": "866 KB/s" had read "866"), at its kind's one size ([S-18649]).
  110 × 100, whole cells of the default grid, for every kind (WR-19); a part an item has none of
  leaves its place empty and moves nothing (WR-11); a grid's cells keep that size, whole columns with the room past them at
  the right (WR-4); a single item's tile alone grows scaled as one ([S-18685]). Tests `ItemBasesTests.S18646_`.
- **[S-18685]** *(Amended 2026-12-23 by [S-20700]: the scale and the shape are the forms'; `TileLayout.Scale` and `.Least` are
  gone.)* **A single item's tile changes its size** (owner, 2026-12-11, WR-60: "the base tile should be able to change its
  size. for example the weather summary is now not able to change its size, this should not be."; the session lead's call
  on WR-60's choice: the tile itself scales, for every single-item kind on the tile base, no weather style of its own): a
  single item drawn in the tile (Battery, the stock's Number, Weather
  summary; `ItemList.Alone`) is no fixed card. Its natural box is its tiles at 110 × 100 (the
  stock's two side by side 220 × 100); in a larger card its tiles share the width alike and each takes the
  whole height (`TileLayout.Alone`); a tile's parts inside the inset scale as one, glyph, value, name and bar together, by
  the smaller of the inset's width and height over the tile's (`TileLayout.Scale`, down to `TileLayout.Least`), laid in its
  own 110 × 100 box and drawn that much larger from the inset's corner, centred in the card, so the inset stays
  the family's and the tile keeps its proportions. The type steps are the tile's own scaled (WR-51: one value step per kind;
  WR-56 holds). A list's tiles (the Grid) keep their fixed cells (WR-4, owner 2026-11-23); the row and thin row items are
  unchanged. Tests `ItemBasesTests.S18685_`.
- **[S-20700]** **A single item's tile takes these forms** (WR-156, WR-157; `TileForms` over `GrowingFit`, [S-20707]; drawn by
  `ItemView.Tile.cs`'s `TilePanel`; every single metric's Tile style, the clock's, date's, timers', stock's, sound's and light's).
  The natural card (110 x 100) is the tile a grid draws ([S-18646]). Every other card draws one of a few sets of the item's parts, each
  with all of the one before it: its shortest figure, a shorter value ([S-20708]), the whole value, its lead, its name (and the
  trend arrow), its second line and bar; an item with a control has the control after the short value, its lead with its
  name. They stand **under each other**, centred; **beside each other**, the lead, then the value over the name; with the lead
  and the control on a line **over the value**; or **on one line** in a strip (a value of at most 14): the way that draws the value largest, and of ways that hold that size the
  first under each other (beside each other in a card 1.7 times as wide as tall). Every size is stated as a share of the value's: the lead 8/7, the
  name 0.6, the second line 0.45, a control 1.25, a bar 0.25 (the natural card's lead and texts at 14), a text at 9 or more. A name or second line too wide at its share is drawn
  smaller, whole; a value or a name may take two lines where that draws it larger. A name joins a value of 11 or more. The bar runs from inset to inset. The value is measured at its
  kind's widest (WR-15), so a new reading does not change the form. Tests `TileFormsTests.S20700_`.
- **[S-20701]** **What the tile cuts is whole in every other card**, and a value the 110 x 100 tile itself would cut (a public address, a page
  file's two sizes, "Thu, Dec 24", a value behind its trend arrow) is whole there too: that card takes a form instead of the tile's own
  places (`TileParts.Cut`). Test `TileFormsTests.S20700_at_its_natural_size_`.
- **[S-20702]** **The status mark beside a form** (WR-54): in the tile's own shape its head band makes the room, as before. A form's shape and sizes are the
  same with it and without it: it stands at the card's top end corner, the parts moved aside for it where there is room beside them;
  in a card with no such room it is not drawn and the value (or the lead where it stands alone) is in the secondary text colour (`ColourRole.TextSecondary`) while its data is
  old (a fetch under way changes nothing). Test `TileFormsTests.S20702_`.
- **[S-20704]** **On a Transparent card a form has no inset** ([S-20055]): it is laid in the card, not in the view, which the card makes larger by the padding
  it takes back (its negative margins, read by `TilePanel`), so nothing stands past the card's edge. The natural card draws the tile's own places at the card's
  width, as before. Tiles side by side (a price and its holding) keep their insets. Test `TileFormsTests.S20704_`.
- **[S-20707]** **A larger card never says less** (`GrowingFit`; the tile's rule in place of `FormFit`'s richest
  legible form box by box, which lets a part come back at the first box it fits and the value pay for it): as a card
  grows in either direction the main size (the value's) and the glyph never get smaller, the parts never get fewer and
  a text shown whole is never cut. By construction: a set of parts is drawn from its **corners** on, the least cards
  over a few heights where it costs the main size at most its stated share, and in every card at least as wide and as
  tall as one of them; and in a card without the set the main size is at most what it is in the first card over it that
  has it. The one exception is the step into the natural card, which stays as it was. Tests `TileFormsTests.S20707_`
  (every 10 from 20 to 800 along the width, the height and five diagonals).
- **[S-20708]** **A value's shorter statements** (`TileWords`), so a small card ends in a figure and not in a picture alone: a day and its month, then the day; the first unit of a
  length of time ("3d", `ItemEnd.Span`: "1:02", then "1h"); the hours and minutes, then the hour; an address' last two parts, then the last; what is used of a total with its unit, then without;
  a price from a thousand up as "4.2k"; degrees with their sign ("9°"); of words the shortest ("NTFS"). A number that could be read two ways ("1.012") and a whole number of four digits are never shortened. On two lines a
  value breaks at its own mark, which never begins a line but for "/". The least statement is measured as its kind's widest where the
  least card holds that, else as it is now. Tests `TileFormsTests.S20708_`.
- **[S-20709]** **Without a reading** ("--") the least cards show the item's lead, greyed as it is, instead of two dashes. Test `TileFormsTests.S20709_`.
- **[S-18690]** **The controls part** (owner, 2026-12-11, WR-59 and WR-63: "you dont have to follow the perfect base design, you
  may also create a new base design for these types of widgets or multiple base designs"; the design is the session lead's
  call, picked from three drawn variants): an item may carry controls (`Item.Controls`, `ItemControl`: a glyph, a name that is
  its tooltip, accessible name and menu line, whether it acts now, a switch's state, what it does), the first the primary.
  Where they stand is its base's (`ItemControls.Place`), from the most its kind ever shows (`ItemShape.Controls`), so a card
  never changes its size with a state; a face that has no room for all keeps the lowest `Keep`s in their own order
  (`ItemControls.Shown`) and **every control is a line of the card's menu** (`ItemControlsPanel.Actions`: one list feeds the
  face and the menu; a control that does nothing now is greyed on the face, WR-12, and left out of the menu). Built once per
  shape and updated in place: a tick never makes a button again. The timers are its kinds (Stopwatch, Pomodoro, Alarm, Focus
  session). Tests `ItemControlsTests.S18690_`.
- **[S-18691]** **On the row item**, on the value's row at its right edge (WR-64, owner 2026-12-11: "the buttons generally
  should be all the way on the right side, for the views where it makes sense"; WR-67: "the buttons for the focus widget
  should not be on the row under the time. they should be on the same row as the time all the way on the right side.",
  "same for stopwatch and the other widgets that use the same base", "it should be like the focus session one does it."):
  the controls stand in the row's button slot, after the value block and 12 from it, ending on the item's right inset, the
  row staying 60: every one an icon square, the primary's in the accent (WR-71, owner 2026-12-11: "start and pause should
  also be icon buttons", "generally if possible for these widgets it should just be icon buttons"; no control is a text
  button), all at the row's button height (28, `ItemControls.SlotSquare`; WR-70: "the buttons dont have the same size
  (e.g. start and the icon buttons. they shoudl have the same size)") 4 apart; a switch is the family's switch (a state of
  two, the alarm ringing, stands as two squares in its place). Never a line of their own under the face. Tests `ItemControlsTests.S18691_`.
- **[S-18692]** **On the thin row**: inline after the value, on the row's right inset (WR-64), 22 icon squares 4 apart, the
  primary's in the accent, at most three; the row stays 30. Tests `ItemControlsTests.S18692_`.
- **[S-18697]** **At most three controls on a face** (WR-69, owner 2026-12-11: "you can also remove some of the unimportant
  buttons and move them into the right click context menu. i would say max should be 3 buttons."): the row's slot, the thin
  row and the gauge show the three lowest `Keep`s (`ItemControls.MostShown`), the tile one ([S-18693]); every control, shown
  or not, is a line of the card's menu ([S-18690]). The Pomodoro's 5 minutes shorter and longer are its menu's alone. Tests
  `ItemControlsTests.S18690_`.
- **[S-19781]** **The primary may stand between others** (`ItemControl.Main`, `ItemControls.Primary`): the control that says
  it is the primary is drawn in the accent wherever it stands in its order (now playing's play/pause between previous and
  next); none that says so: the first; all saying not: none in the accent. Tests `ItemControlsTests.S19781_`.
- **[S-18695]** **A timer's bar lies at the foot of its item, across its whole width** (WR-65, owner 2026-12-11: "the
  progress bars for these widgets should be on the bottom and span the whole width"): countdown, pomodoro and focus session
  state their bar under the row (`ItemBarAt.Under`), never under the value: on the row item it runs from inset to inset 12
  under the face, under the value and the controls on its row (12 + 36 + 16 + 12 = 76, 80 on the grid); the tile's bar is
  along its foot as every tile's ([S-18646]); the thin row draws none ([S-18642]). The gauge's ring is its bar. Tests
  `ItemControlsTests.S18695_`.
- **[S-18696]** **An item's bar may be cut in segments** (WR-66, owner 2026-12-11: "for the pomodoro timer it should still
  show the individual segments on the bottom"; [S-8115]): `ItemBar.Segments` (two or more `BarSegment`s: a share of the
  bar, its own fill 0..1, its fill's role) draws the bar as that many round tracks with their own fills, 4 between two
  (`ChartRules.Segments`: the gaps first, the rest by the shares, the first on the bar's start, the last on its end; a bar
  too short for its gaps lays them touching), wherever the item's bar lies (under the row, along a tile's foot); none or
  one: the one bar as before. The Pomodoro is its kind. Tests `FamilyBlockRulesTests.S18696_`.
- **[S-18693]** **On the tile**: one control, at its top right (WR-68, owner 2026-12-11: "in the tile view there should just
  be one button, it should be placed on the topright"): the primary alone, a 22 icon square in the accent or the switch, at
  the head band's end where the end stood; the item's value stands on the texts' second line under the title, from the
  inset's start, at the Body's step at most (`TileSlots.Value`, `TileLayout.ValueStep(control: true)`), the subtitle giving
  it its place; the tile keeps every tile's one size, 110 x 100 ([S-18646]), and a single item's scales as one ([S-18685]).
  Tests `ItemControlsTests.S18693_`.
- **[S-21585]** **The stopwatch, the pomodoro and the focus session have one design and no Style** (WR-171): they stand on the timers' one card
  ([S-21510]). A style a file still names (row, thin, tile, gauge) is an unknown key: dropped at load and
  logged, the widget and the rest of its config kept. They paint no items of the item layer. Tests `SizeFollowsCardTests.S21585_`,
  `TimeStylesHostTests.S21585_`.
- **[S-19740]** **The slider part** (the session lead's design, told the owner 2026-12-09: "Volume and Brightness are the item
  with a slider where the item's second line is; the Mixer is a list of those items"): an item may carry a track the user drags
  (`Item.Slider`, `ItemSlider`: where it stands 0..100, what a drag sets, whether it acts now, greyed where it cannot (WR-12),
  its accessible name, and a hook told when the thumb is taken and let go, so a widget's readings never move a held thumb).
  It is the family's slider (`ControlsBlock.RowSlider`, the `TrackSlider` whose track acts on the release, [S-13060]), made
  the first time an item has one and rewritten in place after. The row item and the thin row draw it (`ItemSliders.Shows`);
  the tile, a table, a dense row and a kind's own columns do not. Tests `ItemSlidersTests.S19740_`.
- **[S-19741]** **On the row item** the slider stands in the subtitle's place, under the title, as wide as the texts' column
  (the lead before them, the value block after): the title's line and the thumb's band (20 + 22 = 42) centred down the row,
  which keeps its 60 (WR-19); an item with a slider draws no subtitle. Tests `ItemSlidersTests.S19741_`.
- **[S-19742]** **On the thin row** the name and the slider share the room between the lead and the value block on the one
  line: the slider three fifths (the mixer's rule since [S-449]), never under its least travel (80), the name the rest after
  8, cut with its ellipsis, so every row's slider starts at one place (`ItemSliders.Split`); the row stays 30 (the thumb's 22
  in it). Tests `ItemSlidersTests.S19742_`.
- **[S-19743]** **A slider shown is the share**: the item's bar is not drawn beside it on the row or the thin row; the tile,
  which has no slider, draws the bar along its foot as every tile ([S-18646]), so a level's tile shows the level as its bar.
  Tests `ItemSlidersTests.S19743_`.
- **[S-19744]** **A list of sliders keeps its least travel**: its least width holds a lead, the start of the name (48), 8, the slider's 80 and
  the controls beside it where its items have some (the mixer's mute, which has no value, [S-2771]; `MixerLayout`). A single item has
  no least of its own ([S-20601]). Tests `MixerItemsTests`.
- **[S-19745]** **A lead may be a control** (`ItemLead.Press`, `PressName`): a press on it runs it (on the release, never the
  item's or the card's click, [S-2004]), it lights under the pointer and pressed as a button does (the subtle fills, the one
  radius) and its name is its tooltip; the volume's speaker mutes (a mixer app's icon is no button: its mute is its own, [S-2771]). A reading's value takes its end's
  role (`ItemEnd.Role`: a muted level, a "--" with nothing to read in the disabled role) in every base.
- **[S-19746]** **A quiet control** (`ItemControl.Quiet`): a first control that is no main action (the mixer's mute on every
  app, [S-2771]) is drawn as the plain icon square, not in the accent the primary takes (WR-71), so a list of them reads as a
  column of quiet buttons, as the mixer's mute buttons did.
- **[S-19782]** **A slider may keep the subtitle** (`ItemSlider.KeepsSubtitle`): on the row item the subtitle then stands on
  the title's line after it, in the Body and secondary, dropped where the line leaves it no room (the thin row's line,
  [S-17331]), the slider under that line; the row keeps its 60 (20 + 22). On the thin row it stays after the title in the
  name's share ([S-19742]). Now playing's artist and album over its seek
  slider. Tests `ItemSlidersTests.S19782_`.
- **[S-19783]** **A slider's step** (`ItemSlider.Step`, on 0..100): a level's 1, a seek slider's finer (0.1: a long track's
  second). Tests `ItemSlidersTests.S19783_`.
- **[S-19784]** **A thin row with no name gives its slider the whole line** (`ItemSliders.Split(room, named)`): an item whose
  title and subtitle are all left out keeps no empty share before its slider (a hidden part's room closes). Tests
  `ItemSlidersTests.S19784_`.
- **[S-19791]** **A single slider's name goes first on the thin row** (`ItemSlider.NameWhole`, `ItemSliders.NameFirst`): an
  item whose slider has no other row's to line up with (now playing's Strip) gives its name its whole width and the slider
  the rest, never under the slider's least (the name then cut with its ellipsis); every other thin row keeps the shares.
  Tests `ItemSlidersTests.S19791_`.
- **[S-18649]** **A tile's value has one size per kind** (owner, 2026-12-10, WR-51, shown a tile whose "3.4 MB/s" drew
  smaller than its neighbours, asked what a tile does with a value too wide for it: "One size per kind"): every kind
  whose items can stand as tiles (an `IItemList`, which is an `ITileValue`, so none can leave it out) states its widest
  value once, the widest text its formatter can give (`TileValues`: a percentage "100 %", a size "1023 MB", a rate
  "1023 MB/s", a temperature "-129 °F", a price "99,999.99 USD"; none where its end is a text, a time or a button).
  Every tile of the kind draws its value at the largest step that widest fits beside the lead at the tile's one width
  (`TileLayout.ValueStep`: the value's own 16, then 14, then 12, semibold, the unit at the number's size), whatever the
  value is now: it never changes while running, and a grid of one kind's tiles is equal by construction. A value still
  wider at the smallest step is cut with its ellipsis (`TileLayout.Fits`): the stock's prices and rates over their
  currency (its usual "418.62 USD" too), and a network adapter's rate of four figures ("1023 MB/s"); those two kinds
  draw at the smallest step. The step is chosen in the language's own figures (an estimate, wider than other scripts'
  figures draw, so a percentage in Arabic figures draws smaller than in Latin ones). Tests `ItemBasesTests.S18649_`,
  `TileValueTests.S18649_`.
- **[S-18670]** **The message base** (owner, 2026-12-10, WR-44: "it should show a separate base design of the error message
  or of the setup prompt"): what a widget says in place of its face when it has an error, is not set up, or is a list with
  nothing to show: a trouble's glyph ([S-22529]), one sentence, an optional detail line, one optional action (`ItemListState`,
  `ItemStateAction`; `Themia.Sdk/Bases/Message`, its view `MessageView`). Its tone: a problem's glyph in the caution role, a
  set-up's action the accent main action, a quiet one (empty, off, loading) neither and its sentence secondary. It is laid in
  the card's whole box and never stands beside a face; the crash card is one too (its error the tooltip, Details on a
  right-click: a coordinator's call, the message has one action). Every state path draws it: the kit's panel, `ItemList`, the
  card's Set up, the forecast, the online readings, the calendar, the gallery, notes, the video stream, the visualizer.
- **[S-22520]** **The message's forms** (the coordinator's rulings, 2026-12-24; WR-52: "V3 Stacked centred"): a stack, a line, the
  words alone, the mark alone, each centred on both axes in the room it has: under a title bar the body, without one the whole
  card, in a strip the strip's line. No room draws nothing. `MessageLayout.Lay`, pure; the view lays out what it says. Tests
  `MessageBaseTests.S22520_`.
- **[S-22521]** **Never an empty card**: from 20 x 20 up something legible stands. Where no wording has room, a trouble's
  mark stands alone (`MessageRules.Mark`: a failure's warning, or its own picture; never the kind's own glyph; 16, down to 12). **A mark
  stands on trouble alone** (the coordinator's ruling, 2026-12-24): a failed read, a refused access, an error. A set-up, an empty list, a
  loading one and a thing that is absent ("No habits yet", "No output device", "No list") have none at any size, on a Card as on
  Transparent; where not even their shortest words fit, "--" stands (`MessageForm.Dash`), as for a value nobody knows, the words in the tooltip.
  Tests `MessageBaseTests.S22521_`.
- **[S-22522]** **One ladder**: the mark (or the dash), the reason in its shortest wording, the action, the widget's name over it ([S-22530]), the
  longer wordings up to the whole sentence, all of it on the Body step, the picture, the detail line. Each level says all the one before said, and the
  richest that fits is drawn, so a card that contains another never says less (but where its button first fits, for which the sentence
  shortens, [S-22526]), and never sets the same words smaller: they are Body only where
  everything they share the card with has room beside them. Tests `MessageBoxTests.S22522_` (the boxes from 20 to 800, both ways).
- **[S-22523]** **A reason is a ladder of wordings**, longest first, each the same said shorter ("Can't reach the service", "No
  answer", "Failed"): `ItemListState.Shorter`, `KitScreen.Shorter`, `KitStated.Shorter`; without one the sentence is all of it. The
  shared ones are `FetchState.Shorter` and the area `Locales/message/`; the kit's screens, the Set up, the wait for the device's
  location, the stopped card, the gallery and the visualizer have theirs; a kit screen whose widget gave none has its kind's
  ("Nothing", "Failed", "Signed out"; `KitScreen.ShorterIn`; "Nothing" only for an empty list, never for a permission to give or a
  list to pick), and a kit list hands down its own for an empty list
  (`KitRead.EmptyShorter`). A wording no shorter than the one before it (a language's) is left
  out. The tooltip and the screen reader have the whole sentence. Tests `MessageBaseTests.S22523_`.
- **[S-22524]** **At the family's sizes, whatever the card's**: the sentence Body, or Caption where Body has no room; the detail
  Caption; the picture 32 over the sentence or 16 beside or over it, never without the whole sentence at Body. Only the shortest
  wording goes under Caption, to 9, nothing between and nothing under; where 9 has no room the mark or the dash stands ([S-22521]). A large card leaves bare room round the message; nothing in it grows. Tests
  `MessageBaseTests.S22524_`.
- **[S-22525]** **Its arrangements, by the box and by whether a title bar stands, never by the kind** (the pictures are a trouble's alone, [S-22529]): the stack under the 32 picture, else
  the stack under the 16 one, else, where no stack stands, a line with the 16 one beside at most two lines (a button alone beside at most three) and
  the small button. A stack has the wide button where that has room; words on Caption have the small one. The sentence is on as few lines
  as fit, eight at most, broken between its words, never cut. A stack keeps the card's inset over and
  under it (12 from 54 high on). Tests `MessageBaseTests.S22525_`.
- **[S-22526]** **The action's words are never cut**: its button, the thin row item's small one, a shorter label
  (`ItemStateAction.Shorter`), then a square with its glyph (`Glyph`; a set-up whose widget gave none has the plus,
  `MessageRules.ActionGlyph`). That glyph is the button's: it never stands beside a sentence as a mark. **The action outranks every longer wording** (the coordinator's
  ruling, 2026-12-24): from the box where the shortest wording and the button fit, beside each other or stacked, the button stands; the
  sentence shortens first and the picture goes before the button does. Where not even that fits, a click on the card runs the action
  (`MessageView.CardAction`), on a real desktop outside edit mode, as a click that opens ([S-2000]). A box that shows the button never
  loses it in a larger one, but where the title bar comes ([S-22528]) and leaves under it too little, in a card under 120 high. Tests
  `MessageBaseTests.S22526_`, `MessageBoxTests.S22526_`.
- **[S-22527]** **Loading is quiet**: the word at the secondary text level, no strong weight, never an ellipsis alone ([S-18672]).
- **[S-22528]** **A title bar does not follow the state** (the coordinator's ruling, 2026-12-24): whether a card shows its bar is
  the box's and the body's item's alone ([S-20791]), the same with the kind's face and with a message, for the bar says which
  widget it is that failed. Under it the message says the wording the body holds; where the face stands without a bar, or as the
  headline, the message has the whole card. A message handed to the frame (`HeadFrame.Message`) begins at the bar's foot, without
  one at the card's edge. Tests `MessageBoxTests.S22528_`.
- **[S-22529]** **A picture says which trouble it is; a message that is no trouble has none** (design rule D3; owner, 2026-12-23: "icons
  should not just be used as fillers", which outranks the glyph of the stacked design he chose before, WR-52): a failure's warning, the
  network's without one (`KitScreen.Offline`), Windows' location glyph while that is awaited, the pause of a paused card
  (`ItemListState.Picture`), never the kind's. Loading, an empty list and a set-up say it in words and have the button beside them. Alone, where no word
  fits, a trouble's mark stands, and "--" for any other ([S-22521]). Retry stands beside a failed load wherever the kind can load again
  (`KitStatePanel.Retry`). `MessageRules.Picture`; tests `MessageBaseTests.S22529_`.
- **[S-22530]** **A card without a title bar says what failed**: a failed load's shared sentence names nothing
  (`ItemListState.Nameless`), so the widget's title, or a single metric's name, stands over it in Caption wherever the card is high enough for
  the two (`MessageMeasure.Name`) and for its button; in a strip under that the sentence stands alone with its button. Under a
  title bar, and where the sentence names its source ("Work: No network"), it is not said again; the screen reader has it always, before the
  sentence. `HeadFrame` tells its messages (`MessageView.Subject`). Tests `MessageBaseTests.S22530_`.
- **[S-22531]** **A trouble has a ground**: on a Transparent card the message of a failure stands on a plate of the caution colour's ground
  under the whole card, as a figure that warns does ([S-20969]), never its amber glyph on the bare wallpaper; the view stands on it as on a
  card, its padding kept. A quiet message and a set-up have none. `IGroundsMessage`, `WidgetCard.Trouble`.
- **[S-22532]** **What every message says alike**: `MessageWriting.OnCard` writes each wording without a closing full stop or a loading's
  dots, two sentences as one with a comma, and never the log's name (design rule D15); the tooltip has the sentence as it was given. A
  widget that reads says "Loading", whatever it reads (`ItemListState.Loading`); the way to load again is "Retry"
  (`ItemStateAction.Retry`, `KitFix.Retry`); a ladder that begins with an account to add ends in "No account", the state, never in another
  instruction. An empty state with a way out of its own (a permission to give, a list to pick) is a set-up. Tests
  `MessageBaseTests.S22532_`.
- **[S-22533]** **A widget states its own set-up**: `KitStated.Setup` (or a screen of the kind `KitScreenKind.Setup`, or `setup` of
  `KitStatePanel.Show`) is a step for the user to take where nothing failed: a permission not asked for or switched off, a list or a note to
  pick. It is the set-up message: no trouble's colour and no picture, the accent button, the same ladder ([S-22522], [S-22526]). Tests
  `MessageBaseTests.S22533_`.
- **[S-20791]** **What a widget with a title bar gives up, in one order** (WR-157): the search button, then the title bar, then
  the body. The title bar stands while an item of the body (`HeadItem`: `ItemList.Need`, `KitList.Need`; two where the row has
  no room for more than its name, three where only a column of leads fits that
  tell the rows apart) stands whole under it and seven letters of the title fit; under that the body has the box alone, and a box
  under one item shows the headline ([S-20793]). By the box and the item's size alone, never by the count, so nothing moves while a
  list loads; the bar stays while a card glides open. `HeadForms.Fit`. A body that is no list says the room of its
  smallest form worth a title bar (`HeadFrame.Least`; the curve's two days with their highs); with smaller forms of its own
  (`HeadItem.Own`) it is drawn under it too, in the whole box, in place of the headline. A message
  changes nothing of it ([S-22528]). Tests `HeadFormsTests.S20791_`.
- **[S-20792]** **The title bar's line** (WR-157): the search leaves before the title loses anything, then the chevron, then the
  title's type goes down to 9, and only a title wider than that is cut. Rolled up, the overview stays and
  the title gives way to it ([S-22490]); without one, or where the title is gone, the row says the overview alone in its middle: the icons that fit, or the count, or its
  glyph, with none of them the title's first letter. A click on the bar itself lets it down, so it needs no chevron. `HeadForms.Bar`; tests `HeadFormsTests.S20792_`.
  The mark of a problem stands before the search; it stands at every width, all else gives way to it ([S-22489]). A fetch's ring moves nothing: it is not drawn there.
- **[S-20793]** **The headline** (WR-157): the one thing a list says in a box under one item, as a lone item through the rows'
  forms ([S-20604]): what its rolled-up title bar says ([S-20166]), or its kind's own (`HeadFrame.Headline`): the next meeting and
  its start, the next task and how many are due (none due: open), today's high under its sky, the process and the app that take the
  most. `HeadlineItem`; tests `HeadFormsTests.S20793_`.
- **[S-20794]** **A narrow list's rows** (WR-157; a row keeps its height, [S-14810]): what leaves first is [S-21596]'s; under the
  room of some five letters the lead stands alone in the middle, at most the card's width. The first row in sight is never faded. An add
  row leaves where no row stands whole over it; its words are never cut: a narrow one says "Add", one too narrow for that is its + alone
  (`KitChecks.AddWords`). `RowNarrow`, `ItemRows`; tests `ListItemTests.S21594_`, `S21596_`, `RowNarrowTests.S20794_`.
- **[S-20795]** **The last line is cut, and a table's columns** (WR-4): a List's and a Table's last row and a Grid's last row of cells are cut by the card's
  foot, a Horizontal list's last item by its right edge, at their full size, on a card and on Transparent alike, and fade there ([S-21608]); one of which a
  third or less shows is not drawn (`ItemSize.IsSliver`). Across, a Grid takes whole columns alone. A table's columns stand by [S-21606], and its titles leave where no row stands whole under them.
  `ItemLayout.Lay`, `KitChecks.ViewEnd`; tests `RowNarrowTests.S20795_`.
- **[S-18672]** **One rule for a widget's data** (`MessageRules`, owner, 2026-12-10): data from before and a refresh that
  failed, for any reason, is the face from the old data with the small warning glyph in the card's corner (`KitStatus`, its
  tooltip why and how old, `KitFreshness`), never the message (WR-54: "they should as good as possible keep their old state and
  keep showing it with a little warning icon somewhere"); no data and not set up, no account or access denied the set-up
  message; no data and a failed load the problem message with Retry (a coordinator's call, 2026-12-10: nothing is left to keep);
  a list empty, off or loading the quiet message. Previews: every syncing kind has `stale` (old data, the corner glyph) and a
  state with nothing held (`offline`, `failed`). Tests `MessageBaseTests.S18672_`.
- **[S-18673]** **A face that is no list keeps its face until a real error** (owner, 2026-12-10, WR-53: "Keep face with
  "--""): a single item, a gauge or a graph only loading, offline or without data keeps its face with "--"; a real error with
  nothing held swaps it for the message (`OnlineParts.Fault`, `MetricView.PresentFault`, its item's "--" kept otherwise: weather now, air quality, the forecast's
  curve, rain, the weather and air facts, stocks and rates, a meeting, a contact). Meters keep their no-data face (WR-48).
- **[S-18675]** **The checks see the message** (`ItemDump`'s `messages`: its box, form, tone, parts and whether its action or
  sentence is cut): `scripts/item-check.py` and `scripts/gap-check.py` judge a card that shows it by its rules (`scripts/messages.py`:
  inside the inset, centred, its action whole, its sentence on a second line where one fits), never as items or a face.
- **[S-18676]** **The stale mark's room in an item that is no row** (WR-54: "a little warning icon somewhere in the corner";
  the face stays whole, the mark over no part): the top end item shortens only the line the mark stands on, never the whole
  item (`ItemRoom`, `ItemView.Room`). A table row's widest flexible column (the bar, else the title) gives the room just before
  the end, the lead and the end where every row has them, the mark before the end. A column's or a grid cell's centred title
  moves back from the mark as far as it must while it stays whole, the mark at the card's top end inset; where it would have
  to be cut (a row list's 60 column, a last column cut by the card's edge) the mark stands before its words. A tile's end
  moves back in its head band where the band holds it whole, else its lead gives way ([S-19847]; without a lead the mark
  stands before it). Tests `ItemRoomTests.S18676_`.
- **[S-19847]** **A tile's lead gives way to the mark** (the rain's stale tile at 110 x 100: the problem glyph stood on the
  cloud; two parts on each other is a fault in any widget): where the head band cannot hold the lead, the mark and the end,
  the lead is not drawn and its room is the end's, the mark in the tile's corner, the end in what is left (cut with its
  ellipsis where it is still wider). A tile without a lead
  keeps [S-18676]'s mark before its end; a tile without a mark is laid as before (`TileLayout.MarkPlace`, `TilePanel`).
  Test `ItemBasesTests.S19847_`.

- **[S-18710]** **The picture base** (owner, 2026-12-16, WR-101, asked whether the now playing widget should move onto the
  bases: "well you should basically move all to a similar design. but obviously if you think you can also create a new base /
  new base designs if they are too different so nothing would make sense"): a widget whose content is a picture is one base of
  its own, made of the other bases' parts: the picture ([S-18711]), an optional chip ([S-18712]), an optional foot item
  ([S-18713]), the message base for its states ([S-18714]); its sizing one rule ([S-18715]). Pure in `Themia.Sdk/Bases/Picture`
  (`PictureSpec`, `PictureLayout`, `PictureChip`), its view `PictureView` (`Themia.Sdk.WinUI/Bases/Picture`): a widget states
  its spec, hands in its picture, its chip and its item, and lays nothing out. The gallery holds its pictures and its message in it; now playing's Stacked (the item under the cover) and Full art (the item over the scrim)
  are drawn for. Tests `PictureBaseTests`.
- **[S-18711]** **The picture** fills the card edge to edge in the card's corners (`IWidgetCorners`, [S-11883]), whole,
  cropped or stretched as the widget's setting says (`PictureFill`; `PicturePart`): the widget hands in its source, or a
  picture it draws itself (a stream's turned frame and its video player, a sticker) to hold; the base loads nothing. An
  arrangement of many pictures (the gallery's) is no base (WR-26): each of its pictures is a
  `PicturePart` in the box its widget lays. Tests `PictureBaseTests.S18711_`.
- **[S-18712]** **The chip**, an optional part: one small status at the picture's top start, 8 in from its top and start
  (`PictureLayout.ChipInset`), never a row of them: a round 8 dot (or a 16 glyph) in a colour role, 4, its words in Caption
  primary, on the scrim ([S-18716]), the family's radius, 8 either side, one Caption line with 4 over and under it (24,
  `ChipHeight`). Tests `PictureBaseTests.S18712_`.
- **[S-18713]** **The foot item**, an optional part: an `Item` drawn by the item base's own view (`ItemView`) in the thin row
  (30) or the row (60, 80 with a bar under it), so every part the row has or gains (its lead, title, subtitle, value, its
  icon-button controls, [S-18690]) is the picture base's too and it looks as the same item in a list (WR-19). **Over** the
  picture (`PictureItemAt.Over`): the band of its height at the picture's foot, the picture running under it, on the scrim
  ([S-18716]); **under** it (`Under`): the picture over it, the item on the card's ground. Shown **always** or only **under the
  pointer and with the keyboard focus** (`PictureItemShown.Pointer`): its room is the same either way, so nothing moves when
  it shows (WR-12); a widget may show it as under the pointer for a render (`PictureView.Reveal`). Tests
  `PictureBaseTests.S18713_`.
- **[S-18714]** **Its states are the message base** ([S-18670]): an error, a set-up, a paused or loading picture is the message
  in the card's whole box in place of the picture, the chip and the item (`PictureView.Say`, `Unsay`).
- **[S-18715]** **Its sizing** (`PictureLayout.Least`, `Sizing`): a picture keeps growing with its card (pictures stay relaxed);
  its least is where every part it draws stands whole with a thin row's height (30) of picture clear of them: the chip's 32
  (its inset and height), that band and the foot item's height (counted however it shows: a hover item must never cover the
  whole picture), as wide as the item's least (a titled item the row's 220; an item of controls alone its controls and the
  inset either side). So no part gives way at any size the card can take (WR-18); in a card stored smaller the chip gives way
  first, then the item, never the picture, and never a cut item (`PictureLayout.Lay`). Tests `PictureBaseTests.S18715_`.
- **[S-18716]** **The scrim** (`ColourRole.Scrim`, `ThemiaScrimBrush`): the ground under the parts over a picture, the card's
  base ground of the theme (`SolidBackgroundFillColorBase`, #202020 dark, #F3F3F3 light) at 85 %, so the family's text keeps
  its contrast on any picture and the item over the picture reads as the item on its card. A family token (App.xaml's theme
  colour `ThemiaScrim`), never a literal in a view. Tests `PictureBaseTests.S18716_`.
- **[S-18719]** **The item's own least and its draw** (`PictureSpec.ItemLeast`, `PictureView.ShowItem(item, draw)`): a
  widget whose item gives way as it narrows (now playing's, [S-16521]) states the item's least, and that decides the card's
  least width in place of the row's 220; it may hand in how the item is drawn (`ItemDraw`: its held value, [S-19407]).
  Tests `PictureBaseTests.S18719_`.
- **[S-20872]** **As a picture card narrows its marks leave, never a part cut** (WR-157; `PictureLayout.FootForms`, data): the
  foot item with all its controls and the start of its words; with its primary control alone; its words alone; none. An item
  of controls alone: all, then its primary. The chip leaves where its words would not stand whole (`HoldsChip`). Down the
  card as before ([S-18715]): the chip, then the item. The picture is there at every size ([S-20600]). Tests
  `PictureBaseTests.S20872_`.
- **[S-20873]** **A foot item with a stated room** (`PictureSpec.ItemRoom`): a widget whose item has forms of its own (now
  playing's, [S-20874]) says how much of the card the item takes: its height over or under the picture, or its width
  **beside** it (`PictureItemAt.Beside`, a strip's). In that room the item is a lone row, in the form and at the scale it
  holds ([S-20604]; `PictureFoot`). Tests `PictureBaseTests.S20873_`.
- **[S-20883]** **A slider's thumb is whole at both ends** (`ControlsBlock.RowSlider`): its ring stands 2 outside the thumb and was cut
  flat at 0 and at the end by the slider's own edge, which now stands 2 further out; the rail stays where it was.
- **[S-18717]** **The base alone** (Debug): `--render picture-base <out.png> [--theme light|dark]` draws the picture base in
  each combination (the picture only; the chip; the item over in the thin row and in the row; the item under; a hover item
  shown and hidden) at its least, a middle and a large size, each a card in the card's ground and corners
  (`Shell/Gallery/PictureBaseRender.cs`).
- **[S-21340]** **A picture that fills its box is cropped round a band above its middle** (`PictureCrop.Of`, `CropBox`): across it is
  centred; down it the band kept has its middle at 40 % of the picture as far as the picture reaches, so a horizon and a head
  stay in it. The box is always covered and the picture keeps its shape. Its users: the gallery and the video stream. Tests
  `PictureCropTests.S21340_`.
- [S-21341] (the buttons over a picture on one plate) retired by [S-22843].
- **[S-22843]** **A picture that is a widget's whole content** (`PictureFrame`; the gallery and the video stream, WR-195): under a title bar it stands framed, with the system widgets' margins and
  corners of 4 (on a Transparent ground to the sides); where no title bar stands it reaches the card's edges in the card's corners. Nothing is drawn on it either way: words and buttons are the title bar's
  and the right-click menu's. Tests `PictureFrameTests`.
- **[S-18720]** **The checks judge a picture card by the base** (Debug's layout dump, `--layout-json`): the base names its
  picture (`pictures`, `PictureMark`) and its parts (`pictureBase`: the picture's box, the foot item's room, over or under,
  the chip's box where it shows; the ink drawn inside the picture marked `pic`). What the widget holds in the picture is the
  picture as a drawn one is: a placeholder fill with its glyph in the middle (now playing without a cover), a turned frame
  or sticker, a gallery's tiles. The item check (`scripts/item-check.py`)
  judges the foot item by the base's rules, never as a list in the card: the picture is the card's content, so the room over
  the item (or the picture behind it) is the picture's, never "space above the first item", and the picture is no mark over
  the item's text. Still findings: the picture (with the item's room) short of an edge of the card; a chip or any other mark over the item's text; the item's text outside its room (the scrim)
  or the card; the item not at the card's foot, room between it and the foot, the item not edge to edge or cut. The gap check
  (`scripts/gap-check.py`) reads the same picture: a face whose picture reaches every edge meets WR-1..WR-4 by it, by the
  face, never by a kind's name. No kind is named in either check. Tests: `item-check.py --self-test` (a card for each
  finding and the right card over and under), `gap-check.py --self-test`.

### The head base (HEAD)

The owner, 2026-12-17 (WR-108): "the contacts should have the same design as the fences, they should have a header as the
fences do, then there should be the search icon on the right which turns the header into the search input. same with search
for fences and folder portals. implement the same for the email and task as well."; 2026-12-22: "notes and calendar should get
the same header as the list widgets."; "scratchpad should also get the header"; "all the lists like bluetooth devices, device
batteries, drives, etc. should get the header." The head is every list kind's, and the notes', the calendar's and the
scratchpad's: his exception to "no card header" ([S-12480]). 2026-12-23: "cpu gpu and these similar widgets can also get a header again, the same as the list widgets and similar ones have": the
meters' card ([S-20958]). Every other kind keeps none. The rules are the SDK's
`Themia.Sdk/Bases/Head` (`HeadLayout`, `HeadSearch`, `RollUps`, `HeadPeek`, `HeadOverview`, pure), the views
`Themia.Sdk.WinUI/Bases/Head` (`HeadFrame`, the one container a kind holds; `HeadView`; `HeadRoll`). The kinds that have it now:
the fence, the folder, recent files, the file query, contacts, email, tasks, the Bluetooth devices, the feed, notes, the
calendar's six kinds and the scratchpad (`IHeaded` on the config; the other lists are being moved).

- **[S-18800]** **The head is the fence's title bar**: one row on the card's top edge, the fence's 28 grown to whole grid
  cells (`HeadLayout.Height`: 30 on the default grid; a fence's its display's title rows, [S-13040]), the title in Body Strong
  at the 12 side inset cut with an ellipsis, the kind's own parts after it (`HeadView.Trail`: a
  folder's ring, git badge and buttons, folded as a tool line's, [S-6710]), the search icon at its right end (a line button,
  its glyph on the inset; right beside a button before it, the parts' gap after anything else, `HeadLayout.GapBeforeSearch`)
  and a hairline between it and the body ([S-20167]). The kit's status (problem glyph, ring) stands in the row before the icon and the title ends
  before it ([S-12813]); the list under it leaves its top row whole (`ItemList.TakesStatus`, `KitList.TakesStatus` off). No
  other control is in it. Tests `HeadBaseTests.S18800_`.
- **[S-18801]** **The head is counted in the kind's sizing**: its band over the body's least, natural and most height
  (`HeadLayout.Over`; a relaxed most stays the ceiling), the body standing right under it. A kind's message (its state
  panel, the message base in place of its list) stands in the body too, beginning at the head's foot: the message base
  lifts itself onto a card's top edge, which under a head is the head's band, so the panel is placed by `HeadFrame.Message`
  (WR-20: nothing of it over the head's line; the task list's "Nothing open" stood 12 DIP up in its head, the
  widget audit of 2026-12-17). Tests `HeadBaseTests.S18801_`, `HeadGuardTests.S18801_` (every kind with a head and a
  message places it so).
- **[S-18802]** **The title** is the kind's own (a fence's name, a folder's, a list's chosen title) or its default; renamed in
  place where the kind lets it (a double-click on the title, `HeadView.Renames`, or the card menu's Rename): the one inline box stands in the title's box ([S-13950]), Enter or leaving it keeps the words
  (no control character, trimmed, at most 80; the default or nothing clears it, `HeadLayout.CleanTitle`), Escape takes it
  back. Tests `HeadBaseTests.S18802_`.
- **[S-18803]** **The search icon turns the head into the search input**: the one inline box stands in the title's own box,
  in its type, the placeholder "Search", the icon the cross (its tip "Close search") while it is open ([S-20110]); the row keeps its
  height and place and nothing under it moves ([S-13950], `--check inline`). The kind's items follow the words as typed;
  Enter or Down puts the cursor on the first found where the kind has one. Escape, the cross, or the box left empty when
  it loses the keys closes it: the title back, the search emptied, every item shown again (`HeadSearch`). While it has the
  keys it holds the surface's text input (`IWidgetSurface.RequestTextInput`, [S-800]), on the locked desktop and in edit
  mode alike. Tests `HeadBaseTests.S18803_`.
- **[S-20110]** **The head's button is the cross while searching** (owner, 2026-12-22: "the search icon should change its
  appearance when searching, then it should become the cross to clear / cancel search"): the magnifier while the title
  stands, the cross (`Glyphs.Dismiss`) from the search's opening to its end, typed in or not (`HeadSearch.Glyph`, the one
  source; `HeadView.SaySearch` draws it with the tip). Only the glyph changes: the button keeps its size, place and
  fills (WR-12), and the inline check counts it as one part (`InlineFit.SearchKey`). Tests `HeadBaseTests.S20110_`.
- **[S-20111]** **One press of the cross ends the search**, words in it or none: the press takes the keys from an empty input,
  which closes it before the tap arrives, so the tap does what the button showed as it went down (`HeadSearch.Down`)
  and never opens the search again. Tests `HeadBaseTests.S20111_`.
- **[S-18804]** **What a search finds**: every word typed (split on white space) is found in one of the item's words, case
  ignored, the items kept in their order (`HeadSearch.Matches`, `HeadSearch.Filter`); a search that finds nothing shows the
  kind's empty state saying so ("Nothing matches."). Tests `HeadBaseTests.S18804_`.
- **[S-18805]** **A kit list searched from its head** (`KitBinding.Query`, `KitSearch.Found`): the items whose title or
  subtitle holds every word (a message's sender and subject); a search that hides every item says "Nothing matches." in the
  kit's empty state, not the list's own empty sentence. Tests `HeadBaseTests.S18805_`.
- **[S-20452]** **What is searched can be more than what is drawn** (`KitItem.Search`): an item that draws a cut or other words
  (a copied text's first line, a notification without its app) gives the search its whole text; the search then reads that alone,
  not the title and the subtitle. It is not cut to the kit's bounds, and never drawn or logged. Tests
  `HeadBaseTests.S20452_`.
- **[S-19904]** **The head over items that stand apart** (owner, 2026-12-22, WR-118: "the header is also off when there is a
  space in the items. then the header should go edge to edge without any padding"): where a kind's items are cards of
  their own (a Transparent List, Horizontal list or Grid, [S-20054]) the head has no card under it and runs edge to edge (`HeadView.EdgeToEdge`,
  `HeadLayout.SideInset`, `HeadLayout.Overhang`): no side inset, its title from the card's left edge, its search icon's
  button ending on the right edge (never past it), its hairline from edge to edge, in line with the items' cards (no hairline on a Transparent widget, [S-20167]). On its
  card it keeps the 12 inset ([S-18800]). Tests `HeadBaseTests.S19904_`.
- **[S-20061]** **One rule for every item list with a head** (`HeadFrame.Over`): the head follows the list under it, edge to edge while its
  items stand apart; a kind hands it its list and says nothing of its own. A kit list's head (Tasks, the feed) keeps its inset.
- **[S-20160]** **Every widget with a head rolls up** (owner, 2026-12-22, WR-142: "rolling up fences should be extended to other
  widgets as well, you should have the option to make all the list kind widgets rolluppable"): the head's config
  (`HeadConfig` on `IHeaded`) says the option (`RollUp`), whether it is rolled up (`RolledUp`), where the head stands and a title of its own; never a height ([S-13012]). `RollUps` alone says what they mean
  together: rolled up is a head shown, the option on, rolled up and not open for now. A new object per clone; a hand-edited one
  is made whole by every list's repair. Tests `RollUpsTests.S20160_`, `HeadedConfigTests.S20160_`.
- **[S-20161]** **The option** "Roll up on click": off in every new widget, a fence too (WR-190). Off, nothing rolls the widget up (no
  click, chevron or menu line) and a rolled-up one stands open, at once and when loaded. Tests `RollUpsTests.S20161_`, `HeadedConfigTests.S20161_`.
- **[S-20162]** **Rolled up, the card is its head**: as high as the head on the grid, the open box kept in the arrangement and back when
  it is let down ([S-13012]; `FenceCells.Standing`, `Landed`); the body is not drawn once the glide is done ([S-13028]) and takes no
  keys. The kind's sizing is its open box's: rolling is no settings change and never goes through the refit of one.
- **[S-20163]** **Open for now** (`HeadPeek`): the search of a rolled-up widget opens it until it closes; a rename begun in it holds it
  open; then it rolls up again. The pointer over it opens nothing, nor an icon held over it: "Open on hover" is gone (WR-190). Open
  for now is memory only (`HeadConfig.Peeking`): never stored, copied or an undo step; edit mode ends it. Tests
  `RollUpsTests.S20163_`, `RollUpsTests.S20164_`.
- **[S-20164]** **The gestures, the same on every kind** (`HeadRoll`, `IWidgetSurface.RollUp`, `.Peek`): a click on the head outside its
  buttons, and its chevron (no line of the card's menu, [S-23694]). Not in edit mode, nor while a search or a rename has the head. A click while it is open for now keeps it open. A
  double-click renames where the title can be renamed, its first click taken back.
- **[S-20165]** **The overview** (owner, 2026-12-22, WR-142: "there should also be a little overview in the header that is shown,
  e.g. some of the icons of the contents, number of unread email, number of contacts. etc. number of due tasks"): rolled up, the head
  shows at its end, before the chevron and the search icon and in place of its other parts, either icons of what it holds (16
  small, 4 apart, at most 32, no names) or a glyph and a number, the words its tip; nothing at zero or while unknown.
  Tests `RollUpsTests.S20453_`.
- **[S-20453]** **The overview beside a whole title** takes the room the title leaves: in a narrower head the icons go one by one, always
  whole, down to one, and a figure stays; then the title gives way ([S-22490], a ruling of 2026-12-24; until then the overview left first).
  (Until 2026-12-22 it was cut to 48 to keep three icons: "Screen time ap…".) Tests `RollUpsTests.S20453_`.
- **[S-20166]** **What each says**: a fence, a folder, the recent files and a file query the icons of what they hold, in their order; notes how many this PC keeps; a calendar how many events today has; the scratchpad nothing; mail the unread messages of its
  list; contacts the people it lists; tasks the late and today's ones, else how many are open, in the words of the open
  card's bar (its module's [S-22087]); Bluetooth its open bar's phrase ([S-22126]); the feed how many headlines it holds; Device
  batteries how many are low, in words ([S-20410]); Drives how many there are ([S-20411]); Network adapters how many have an address ([S-20412]);
  Top processes nothing; Screen time apps the icons of the five busiest, none without time ([S-20414]); the mixer how many
  apps are playing ([S-20415]); the forecast the skies of the next five days it has a reading for, today first ([S-20416]);
  the clipboard how many entries it keeps, never a word of one ([S-20430]); Notifications
  how many there are ([S-20436]); the habit tracker keeps its "3/5 today" ([S-20439]). A count is of
  what the widget holds, not of what a search found. Tests `TaskRulesTests.S20166_`, and each kind's own.
- **[S-20167]** **The hairline** (owner, 2026-12-22, WR-141: "the header in transparent mode should not have the underline"): between
  the head and an open body on a card alone; none on a Transparent widget, none rolled up (`HeadLayout.Divided`). Tests
  `HeadBaseTests.S20167_`.
- **[S-20168]** **An open fence says no count** (owner, 2026-12-22, WR-143: "the fence should not show the 1item in expanded
  state"), and a rolled-up one none either: its icons are its overview.
- **[S-20169]** **An icon-only fence says no name on hover** (owner, 2026-12-22, WR-145): pointing at one of its icons shows neither
  the name in the cell nor a tip, but for an icon that does not work (a missing or refused target), whose tip says so
  (`DesktopCell.Silent`, `ShowsName`); the keyboard's focus and a rename still show the name. Free desktop icons in Icon only keep
  theirs: nothing else names them; so do the fence's other two item styles, whose tip holds facts, the name only where it is cut. Tests
  `DesktopIconLayoutTests.S20169_`.
- **[S-20290]** **Where the head stands** (owner, 2026-12-22: "the position of the header should be changeable. options are top like
  now, or bottom. it should also be hideable"): Top (new), Bottom or Hidden (`HeadPlace`), laid by the one container `HeadFrame`; no kind
  places a head (guard). Bottom, it stands on the card's foot edge, its hairline over it, and a foot row of the body (Tasks' add row) directly above it.
  Hidden, it takes no band in the sizing, there is no search and no rolling up, and a rolled-up widget stands open. The sizing reads the band from one rule
  (`HeadLayout.Over`). Tests `HeadBaseTests.S20290_`, `HeadedConfigTests.S20290_`, `HeadGuardTests.S20290_`.
- **[S-20304]** **The card keeps its size when the title bar moves** (WR-144, [S-20068]): Top to Bottom and back changes nothing of the card;
  hidden, the body gains the bar's band; shown again it takes that band back.
- **[S-20291]** **A fence's icons follow its bar**: their cells start at the top with the bar at the foot or hidden, whole boxes over
  it (`FenceCells.InContent`, `Snap`). With no bar a fence is moved in edit mode: a press in its body begins the lasso. Tests `FenceGridTests.S20291_`.
- **[S-20292]** **Rolled up at the foot** the head stays where it was: the card keeps its bottom edge and lets down upwards. Tests
  `FenceGridTests.S20292_`.
- **[S-20510]** **Rolled up, a card is painted where it is hit**: its head's rows of its stored box, at the foot with the head at the bottom
  (`FenceCells.Painted`). Before, the desktop fitted the box to the head's height first and drew such a card at the top of its box, while
  clicks and drops found it at the foot. Tests `RollUpsTests.S20510_`; `--check desk-select`.
- **[S-20293]** **Its settings**, last of the kind's own on the Layout tab, once for the page of several (`ListLayoutLines.Head`, added by
  the host to every `IHeaded` kind; `SharedSettings.HeadPlacement`, `HeadRollUp`): **Title bar** (Top, Bottom, Hidden; never "Header",
  a widget's name), **Title bar icon** ([S-23800]; not for several) and **Roll up on click** (both greyed while hidden: "The title bar is hidden."). Tests `HeadedConfigTests.S20293_`, `RollUpsTests.S20293_`, `SharedSettingsTests.S11752_`, `S11753_`.
- **[S-23800]** **An icon in the title bar** (owner, 2026-12-25: "for a fence or also the widgets you should be able to set an icon as well, (it should
  be shown in the header on the left side then)"): every kind with a title bar, a fence included, takes an icon the person picks (`HeadConfig.Icon`,
  drawn by `HeadView.Icon`; no kind does anything for it). None on a new widget, and nothing changes until one is picked. It stands before the title, as
  the Header widget's does: 16, the gap of 8, the title's colour; there is no setting for its size or colour. Picked, it replaces a mark the kind leads its title
  with (a stock's logo, the weather's sky, a Bluetooth device's glyph; [S-21130]), in the title bar alone. With the bar at the foot or rolled up it stands
  as at the top; hidden, or in a card too small for a title bar, it goes with the bar. An open search or rename box stands after it: opening one moves nothing (a search in a bar too narrow for both takes its place). It is picked under **Title
  bar icon**, right under Title bar on the Layout tab: the one icon picker inline ([S-1803]), its first cell None, saved at once. The page of several does not
  offer it: it is one widget's own, as its title is. A copy keeps it, and an export and an import do. Tests `HeadedConfigTests.S23800_` (every kind), `HeadGuardTests.S23800_`.
- **[S-23801]** **A stored icon is one icon** (`Glyphs.IsIcon`): one code point of a private use area, where the icon font has its glyphs. Load repair clears anything
  else, loudly. One rule for the title bar's, the Header's ([S-9600]) and the Icon widget's ([S-15011]). Test `HeadedConfigTests.S23801_`.
- **[S-23802]** **The title gives way before the picked icon** (`HeadForms.HoldsIcon`): the icon's room is taken first and the bar's line is laid in the rest by its own order
  ([S-22485]; rolled up [S-22490]), so the title is cut while its icon stands, down to two letters beside it (rolled up its first four). What stays on the line that long keeps its
  room before the icon does: a figure in a bar with no button, a rolled-up bar's overview, a part that does not fold, the buttons of a line whose name
  gives way first. A bar too narrow for them all has no icon. A kind that measures its title counts the icon (`HeadForms.IconRoom`). A rolled-up bar too
  narrow for its title says the icon where it said the title's first letter. Tests `HeadFormsTests.S23802_`, `HeadGuardTests.S23802_`.
- **[S-20294]** **The status** (problem glyph, ring) stands in the head; with it hidden, at the list's top end as in a list without one.
  In the head it is centred on the search icon in every kind, on the arrows' line (7.33 to 23.33 of a head of 30), whether the kind's view
  owns the card's top edge or lifts its head onto it. Before, a lifted head's mark (every kind but Notes) stood 4.67 lower, on the underline.
- **[S-20295]** **A search is the kind's choice** (owner, 2026-12-22: "not all of the headers have to implement search"):
  `Head.Searchable = false` and there is no icon, no Search in the menu and no gap for it; the last part ends the row. Tests `HeadGuardTests.S20295_`.
- **[S-20300]** **A list with no name of its own** (`HeadFrame.Titled`) is titled with its kind's label, or what its source calls
  itself (the feed's), until the user renames it (`HeadConfig.Title`); clearing it brings that word back. The label in a head is no breach of [S-12800]:
  the head names the list, its body still names nothing. A click on such a head does not open what the card opens.
- **[S-20302]** **The Bluetooth devices** have the head without a search, "Bluetooth devices" its title; **[S-20303]** the feed has it with one,
  over its headlines and their sites. A stored card of either keeps its box: the head takes 30 of it, so the list shows a row less;
  one under the new least (90 for Bluetooth) is grown to it as any is.

Needs a live pass: an alarm ringing (the sound, the notice and its buttons, packaged and unpackaged;
the package declares the notification activator), across sleep and a time-zone change; a USB stick
plugged in, ejected and pulled; a mapped share connected, unplugged (the cross, no hang) and remembered
but not reconnected at sign-in; a stopwatch running across a restart and a reboot.
