# The look

Colours, materials, tokens, motion. How the tags work: [SPEC.md](../../SPEC.md).

## Looking like Windows

- **[S-210]** Type comes from the **Fluent ramp**, never from a number computed off the tile. A widget
  still scales with its box — a resizable widget has to — but it scales by choosing a step, so every
  size on screen is one Windows itself uses. The web app's `clamp(min, min(Ncqw, Mcqh), max)` is what
  made the port read as a dashboard that happened to be running here.
- **[S-210a]** A hero readout on a very large tile may scale past Display, keeping Fluent's own
  line-height ratio, because the ramp stops at 68px and a clock filling a quarter of a screen
  legitimately does not.
- **[S-211]** Colour comes from **named brushes**, never from an opacity applied to a text block.
  `Opacity = 0.65` is not a colour; it is a colour the theme cannot change, and in light theme it is
  the wrong one. The single exception is the wash under a chart line, which is a translucent *area* —
  and even there the alpha belongs to the shape, never to the shared brush every other accent surface
  paints with.
- **[S-212]** Spacing is the 4px grid. No 6px, no 7px, no 3px.
- **[S-213]** A list row is a **fixed** Fluent height, standard or compact. A bigger tile shows more
  rows, never taller ones.
- **[S-214]** A card is a tint **on** something, not a flat fill: the opaque surface colour Fluent
  expects, with the real `CardBackgroundFillColor` overlay on top. That overlay is the lift that makes
  a Windows card look raised, and on its own — over a transparent window — it is nearly invisible.
- **[S-215]** A chart is the card's bottom band, edge to edge with no padding at its sides or under
  it ([S-1824] for the meters, [S-1311] for Stocks; user decision 2026-10-11, reversing the inset
  of 2026-10-05). The card's rounded corners clip it; only the text above keeps the content inset.
  Since 2026-11-19 its top too: the plot is the whole card and the text stands over it ([S-6754]).
- **[S-215b]** The graph and the bar share one grid row rather than taking one each. They are
  alternatives — one shows exactly when the other does not — and as separate rows the grid's row
  spacing still sat between them, leaving a gap under a chart that is supposed to touch the
  bottom of the card. A collapsed row has no height; it still has a gap.
- **[S-215a]** The chart is a band of bounded height at the foot of the tile, and the **reading**
  takes the slack. Giving the graph the slack put a 350px band on a tall tile that a young trace had
  no way to fill, with the number stranded at the top.
- **[S-216]** A meter whose history moves slower than its window can fill draws no graph by default.
  Free space sampled once a minute is a bare sliver for most of an hour and a flat line for the rest;
  the bar says the same thing immediately. The setting stays, for a drive that really is filling up.

## No card header (HEADERLESS)

Owner decision 2026-11-16: "headers for the widgets should actually be removed. i dont like the
ambiguity. you should be able to add your own header widget without it being tied to a widget. the
groups should already include preplaced matching headers." And: "the widgets that are grouped … dont
actually touch each other, there is still a little space vertically which i dont want there to be."

- **[S-12480]** **No card has a header.** A widget is its content: the card draws no header row, no
  title, no glyph, at any size and in any language; there is no header placement, no header fill,
  colour or opacity, no header tone or case token and no Header section on the selection's page. A
  title is a widget of its own: the **Header** widget ([S-9600], `src/Widgets/Themia.Widget.Header`),
  placed and sized like any other, joined to the cards it touches. The sizing counts no header: the content starts at the
  card's inset (`FamilySpace.ContentTop` is the inset), so every kind that showed a header by default is
  24 shorter than it was. The schema changed in place: a widget has no `header`, the design no
  `headerBackgroundColor`/`headerOpacity`, the look tokens no `headerTone`/`headerCase`; `--design` and
  `--render widget` lost their header keys; a widget has no title of its own either (no `label`, nor in a scene or a
  ready-made group): a file that still stores one loads with it dropped loudly (`AppStateStoreTests.S12480_`). Tests
  `CardContentTests.S12480_`, `SizeFitTests`, `HeaderTests` (the module's).
- **[S-12481]** **What a header carried besides a name moved into the widget's own content**, decided per
  kind and kept concise ([S-666]):
  - the sources' state, the problem glyph and the busy ring ([S-7042], [S-2661]): `KitStatus`, over the
    content's top end at the inset, taking no room (`KitBinding.Status` for the kit's lists; the weather,
    air, sky-less online and market widgets their own); a meter kind's mark the same way
    (`MeterPart.Mark`: Ping's problem glyph);
  - tools that act on what the widget shows: a **tool line** (`ToolLine`, the family's line of 20 at the
    side inset, the header's gap under it, a label for what the tools act on and its `LineParts` folded by
    `LineRules`) as the content's first row, counted in the kind's sizing where it shows: the calendar's
    period and its back and forward (every style but the agenda), the folder's name with back, up,
    search, sort, its git badge and ring; the note has no first row: its picker and "…" are a pill over its text's top end,
    shown under the pointer, its formats the text's own menus ([S-14770]..[S-14772]);
  - commands that act on the whole widget go to its card menu: Mail's compose (one per account), the
    contacts' search, Clear all notifications, the clipboard's Clear history, the quote's Show another,
    the task list picker (one line per other list, and Rename…), the agenda's Previous and Next; the
    scratchpad's Undo and Full screen join its ink bar;
  - where or which a widget is about: no place (the group's Header widget names it once, [S-12801],
    [S-9604]); a stock's symbol leads the line under its price; a countdown's name stands
    over its time (the sizing 24 taller with one); the exchange rate's day is its reading's tooltip;
  - what only labelled the widget (a meter's device or host, a fact sheet's processor, a list's account,
    title or count pill, the gallery's counter, the habit list's count) is gone: a Header widget names a
    group, and the reading's tooltip still says which drive.
- **[S-5700]** **The card gives its view's top the inset** (none where the view owns its top edge,
  `IWidgetTopEdge`: a picture, a stream, a spectrum, the album art, the quick toggles, the power buttons, the drive
  facts, whose view is its list and stands on the edge as every list does, [S-12815]),
  joined to another card or not ([S-12483]). Every view keeps its own side and foot insets
  (a Row carries the side inset to reach both edges with its hover, [S-6711]; a list, a face, a block
  pads its foot). The Set up row, the waiting row and the error card follow the same rule as a view
  that does not own the edge. The rule is `CardContent.TopInset`, laid by `WidgetCard.ApplyEdges`.
- **[S-11600]** **The top is the card's, the sides and the foot the view's**: a view never pads its own
  top; its content starts exactly one inset under the card's top edge at every size of its range (none
  where a mate joins). A chart drawn edge to edge (a history, a stock's chart) reaches the sides and the
  foot; its top is the card's as well. The edges are measured on the renders' visual trees
  (`--render widget … --tree`).
- *Retired by [S-12480]:* **[S-400]**, **[S-400a]** (the header was the card's, its trailing part the view's),
  **[S-401]** (placement per widget), **[S-402]**, **[S-403]** (the title: the user's own or the view's),
  **[S-404]**..**[S-409]** (side strips, their turn, edges, corners and trailing part).

## The widget family: tokens and blocks (FAMILY)

Every widget is built from the same few sizes, colours and parts, so the desktop reads as one family
(user decisions 2026-10-29). Owning files: `Themia.Sdk/Kit/Family/*` (the tokens and the blocks'
rules), `Themia.Sdk.WinUI/Kit/Family/*` (the tokens as WinUI parts and the seven blocks),
`Themia.Core/Widgets/FamilyCheck.cs` (the render walk's rules), `Themia.App/Shell/Gallery/Family*.cs`
and `TreeDump.cs` (the renders); tests `FamilyTokensTests`, `FamilyBlockRulesTests`,
`FamilyCheckTests` (Core), `FamilyGuardTests` (module host); `scripts/family-check.ps1`. The
module author's guide is docs/WIDGET-KIT.md 16.

- **[S-6700]** Text is drawn in **nine sizes and two weights**: Caption 12/16, Body 14/20 (BodyStrong
  at 600), Title 20/28 (600), the Readout steps Big 28/36, 40/52 (600), and the Hero steps 68/92,
  96/128, 136/180, 192/252 (600) that only a one-readout widget (Clock, Alarm, Countdown, Stopwatch,
  Pomodoro, Focus session, the quick toggles, the power buttons) may use. Weights are 400 and 600,
  nothing else. Every step is the base size times the user's text size ([S-821]). A text's line is the
  step's exactly (`LineStackingStrategy.BlockLineHeight`).
- **[S-6748]** The family's type is the app's **only** type: the shell draws on its steps too (`FamilyType`, with the
  text size).
- **[S-6701]** A value's **unit** and the **line under** it follow from its step: the unit (400,
  secondary) is 14 beside 28, 20 beside 40, 28 beside 68, 40 beside 96 and 136, 68 beside 192; the
  line under is Caption under 28, Body under 40 and 68, Title (400) under 96, 136 and 192.
- **[S-6702]** The **Readout**'s step is stated, never computed and never the box's: a data widget's
  number is the family's 28 (40 where its kind states it, [S-2220]), a one-readout widget's the family's
  one-readout step, 68 (no Size: [S-2449] retired; the card's size is the user's and the face scales with it,
  [S-12804], [S-12833]), and the kind's natural size is made from that step's widest text (`ReadoutRules.Width`,
  `Height`, widths by `HeroFit.Ems`), so its box always holds it ([S-11800]). `ReadoutRules.Step` measures which of a
  text's steps a box holds, never below 28 (the clock's faces ask it of their natural box).
- **[S-6703]** Space is one 4-based scale, **4 · 8 · 12 · 16 · 24**, and its sums: the card inset 12
  on every side at every size; the header one 20 line at 12, then 4, so the content starts at 36; a
  glyph 8 from its text; a name 12 from its value and a column 12 from the next; the text edge 36
  with a 16 lead (12 without); a 24 header button stands 2 over the header's line (`FamilySpace`).
- **[S-6704]** Shapes: rows 28 · 40 · 56 (one, two, three lines) at every size; icons 16 (header,
  row, status, inline), 32 (an avatar, an app or file icon, a cell), 48 (a large cell); one radius,
  4, for every inner rectangle, a pill, dot, ring or track round (half its short side); one stroke,
  2, with a 16 % wash under a chart line; one track, 4; a hairline 1. Buttons: a text button 28 tall
  (a one-line row) with 12 either side and Body text, an icon button 28 × 28, a header button 24 × 24,
  each with a 16 glyph (`FamilyShape`). The card's own radius is the design's setting.
- **[S-2220]** **The dense family** (owner's decision 2026-11-12: the widgets were too airy and too
  unlike each other): the card's inset is 12 and the header's gap 4, so the content starts at 36 and a
  led row's text at 36 ([S-6703]); rows are 28 · 40 · 56, one Body line with 4 over and under it, two
  or three lines with 2 ([S-6704], [S-6712]); a text button and a content icon button are 28, as tall
  as a one-line row; a header button stays 24, a button's sides 12 and the icons 16, 32, 48. A data
  widget's number is 28 (40 where its kind states it), never 68 ([S-6702]): 68 is the first Hero step,
  a one-readout widget's alone. The type's nine sizes, the card's radius and the gap between cards do
  not change. Tests `FamilyTokensTests.S2220_`.
- **[S-2221]** **The shell keeps its sizes** when the family gets denser: the edit bar, its menus, the
  properties menu's 320 × 440 panel and its 32 rows, the picker, the notices and the view bar draw on
  `ShellMetrics`, never on a widget's row, button or inset token; the widget picker's rows (32) and
  results (48) and the layout editor's icon commands (32) are `ShellMetrics.Picker.Row`, `.Result` and
  `ShellMetrics.Window.IconButton`. Test `ShellTokensTests.S2221_`; the shell's renders are pixel-equal
  before and after the density pass.
- **[S-6705]** Colours are **roles**, never values (`ColourRole`, its one table `ColourRoles`): text
  primary, secondary, tertiary and disabled; the accent with text on it (primary, secondary); Caution
  and Critical; Track (a rail), Solid (a pill over an image), Subtle (a count pill, a hover), Clear,
  Control (a standard button) and its stroke. The item layer's fills stay `ItemFill`'s. A data colour
  (a calendar's, an app's, a pen, a photo's) comes from the data through one entry point,
  `Family.Data(hex)`, as a 2 px bar, a dot or a series only.
- **[S-6706]** The accent is only for **on or selected** (a toggle that is on, today's circle, a
  checked box), the **one main action** (Set up, Join, Start, Play) and **charts and meters**, never
  for text on the card. **No success green** but on a price's graph and its change (Gain, [S-20691]): a healthy
  reading is the accent. A **count badge is neutral**: Caption in the primary role on the subtle fill.
  `UnavailableLook` stays: a part missing on this PC is drawn in the disabled role ([S-1940]).
- **[S-20691]** **Gain** (`ColourRole.Gain`, the theme's `SystemFillColorSuccess`) is the colour of a price's graph, and of the change
  written beside it, while the price is up (WR-168, owner, 2026-12-23: "stock chart should change the graph color depending on win or loss"), opposite
  Critical while it is down. Only a price's graph and change take it (the stock's, [S-20690], Stock SPEC [S-21103]): never
  any other text, a meter, a status or a healthy reading ([S-6706]). (Test `FamilyTokensTests.S20691_`.)
- **[S-20692]** **A price's candles rise in Gain** (`ChartModel.Rise`, `ItemGraph.Rise`): the kind states the role of a rising
  candle, so its candles have the two colours of its line, area and bars; unstated it is the accent, every other graph's. A
  falling candle is Critical always. (Test `ItemGraphTests.S20692_`; the stock's, [S-20693].)
- **[S-6707]** A Readout's **delta** (a price's or a rate's change, Body, in its role) stands on the
  value's line where the value, the unit and it fit; else the unit gives way and the delta stays
  beside the value; else the delta is the line under the value, in its own role (the unit back where
  the value and it fit), and the widget's own line under gives way. Measured on the delta's widest case,
  so the fold does not change as the reading moves (`ReadoutRules.Fold`).
- **[S-6710]** **Header**: the Header widget's own ([S-21300]); no card has a header ([S-12480]). **Tool line** ([S-12481], `ToolLine`): [label, Body, secondary, ellipsis] …
  [parts], one 20 line at the side inset with the header's gap under it, a widget's own first row where
  it has tools there. Its parts, from the start: the problem glyph (caution), the busy ring, an
  informing label (Caption, secondary), at most two line buttons (24, `FamilyShape.LineButton`), the
  count pill (`LineParts`). On a narrow card they give way before the label is cut: the informing
  label, then the buttons from the last, then the count; the problem glyph and the ring stay
  (`LineRules`). Parts stand 4 apart, buttons side by side, a last button's glyph on the inset. A part
  with nothing to say now is not wanted and takes no room (`LineParts.Want`); a line with no label and
  no part wanted is collapsed.
- **[S-20513]** **A tool with nothing to do now** (`ToolLine.SetEnabled`: the scratchpad's undo, the calendar head's arrows, [S-20231])
  keeps its place, its glyph in the disabled role, and is inert: a tap does nothing and no fill shows under the pointer or pressed (WR-92).
- **[S-16232]** **A pair of line buttons gives way together.** Back and forward on a line (the calendar's head, [S-20231])
  are a pair (`LinePart.Paired`, `LineParts.ButtonsPaired`): on a card too narrow for both, both give way, never one arrow
  alone that pages one way only (found at the calendar's least width, 2026-11-22). Unpaired buttons still give way the last
  first. The calendar's head also cuts its title with the ellipsis before the pair goes (`LineParts.NameGivesWayFirst`):
  "Nov…" with both arrows, the arrows giving way only where they alone do not fit. Test `FamilyBlockRulesTests.S16232_`.
- **[S-6711]** **Row**: [lead] 8 [name, Body] 12 [inline meter] 12 [value, Body, end-aligned]; a
  second line Caption secondary, a third Caption tertiary; it carries the side inset itself, so it
  and its hover reach both edges; no divider (`RowBlock`). **What is read is primary**: a fact's
  value (Humidity 71 %) is primary and its name secondary; a list item's name (a task, a mail, a
  file) is primary and its value (a time, a size) secondary (`RowRules.Roles`). A widget's rows all
  lead or none do, and lead only when the glyph tells rows apart: where every row would show the same
  glyph by construction (an envelope on every mail) none leads and the name starts at the inset
  ([S-2270]); a list that tells unread from read then does it by the name alone, unread BodyStrong
  primary, read Body secondary (`KitSpec.Unread`, `RowBlock.Quiet`). The one emphasised row of a list (today, unread) is BodyStrong. A meter's own rows
  (an engine's load, reads and writes) let their meter take all the room between the name and the
  value (`RowBlock.Meter` with no width); a table's row puts its columns in the name's place
  (`RowBlock.Cells`). A row of a part missing on this PC is all disabled
  (`RowBlock.Available`). The keyboard's ring on a row is a stroke-2 outline over its whole width in
  the accent, clear otherwise, so focusing it moves nothing (`RowBlock.Focused`, [S-1288]).
- **[S-6712]** A row's **lines are its widget's config** (Lines per row, [S-2440]), its pitch from its
  lines: a row of one line is 28, of two 40, of three 56 ([S-2220]); only whole rows are shown
  (`RowRules.Fit`). No size gives a row more lines or fewer ([S-11800]).
- **[S-13950]** **An inline box stands in exactly the box of the words it replaces** (owner, 2026-11-19: "there are layout
  shifts when i click add task in the task widget. layout shifts for these kind of inputs should never happen. fix for all
  the widgets"). Opening, typing in, committing or cancelling a box a widget types into in place of its own words (the add
  row's line, [S-3850]; a task's or a habit's name, [S-600], [S-1425]; a folder item's name, [S-1331]; a fence's title,
  [S-10910]) moves and resizes nothing else: the box is the one `InlineBox` (SDK), which takes the words' panel, place,
  cell, margin and alignment (`StandIn`; `StandOut` gives them back), their type (size, family, weight, tracking,
  alignment) and their lines' height exactly (`InlineFit`: a Body line is 20, so a row of 28 stays 28), with no padding
  or frame between its edge and its text (the text edge is the words'), no fill or frame under the pointer or on focus
  (the caret, the selection and the placeholder say where the keys go; a row's ring, [S-1288], says which row holds the
  box), no clear button and no header; one line never wraps taller (long words scroll in it), and its caret scrolls the
  words inside it, never the list round it (the row holding it is in sight already). What it stood in for comes back
  where it stood, and the row's other parts (its check or +, a due date, a habit's dots and run, a second line) never
  move. WinUI's own text box (a 32 minimum, padding 10,5,6,6, a frame, a 30-wide clear button, wrapping) had grown
  the add row to 32.7 (50.7 with long words), cutting the task list's last row, and stood a rename's text 5 to 11 right
  of the name. No widget and no kit part builds a text box of its own (`InlineBoxGuardTests`; a popup's box, the note's
  field and the desktop icon's Explorer box, [S-5607], aside). The inline check (`Themia.exe --check inline <out.txt>`,
  Debug) draws every such box open over its rest state at the kind's min, natural and max and judges every text, glyph,
  picture, row and list viewport (`InlineFit.Judge`). **A search opened on demand** (coordinator, the same day, on the
  owner's rule: "opening a search must not push the list") is the head's ([S-18803]): on every kind whose
  head searches the search icon opens the one inline box in the head's title's box (the head keeps its height and its
  parts, the items their places). Typing filters the rows in place (what they say changes, never where they stand),
  closing gives the title back; the check judges each open, typed in and closed again (filtered rows: each row drawn on a
  row's place; a list's foot, its add row, stays drawn while rows are shown, where it stood on the card's foot ([S-3850]),
  never moved or dropped: `InlineFit.FootKey`), and the head's title renamed in place.
- **[S-20451]** It judges the head of every kind that has one, on the sample machine (this PC's processes and adapters move between two
  drawings); a kind whose preview lists no such state has its head driven by the check itself.
- **[S-23701]** **A word face's text is typed over where a rule placed it** (the header's title): the panel that lays its parts by a rule
  (`PlacedPanel.Seat`) stands the box in the part's place and lays nothing anew. The box takes the free room of the part's line (`WordPart.Free`, `Typed`), its
  letters where the part's stand: on from the start; as much on both sides of a line in the middle; back from a line's end. A glyph before the words never moves, so
  a line in the middle is then typed on from its start, and one at the end inside its own box, where longer words scroll. The check holds a box's
  left edge, middle or right edge to its words', by its alignment. Tests `WordArrangementTests.S23701_`, `InlineFitTests.S23701_`.
- **[S-23702]** **Words of two lines are typed over in two** (a heading's title): the box wraps inside the lines they had and never grows taller. From
  20 up its letters are the variable font's family's, as a Caption's ([S-20455]), 16 thousandths closer: plain Segoe UI's are other letters at 40. They are another
  optical cut than the words', so a large title is up to a hundredth and a half wider or narrower while it is typed. Its height is judged at a whole scale (`--check inline --raster 100`, [S-20457]). In a title bar the
  mark before the title stays while it is renamed. Test `InlineFitTests.S23702_`.
- **[S-23704]** **A view writes a change into the widget's stored config** (`IWidgetSurface.Stored`): the config it was handed may be the copy at the device's
  place ([S-2853]), which nothing saves, so a header's new title was lost there.
- **[S-20455]** **A Caption's box draws its words' face** (a folder tile's name renamed in place): the platform's box does not know the
  variable font's optical sizes by their names and drew plain Segoe UI, thinner and narrower than the name; it is set to the family itself, 12
  thousandths closer (`InlineFit.BoxFace`), and its box is the name's. A name cut in its tile opens whole from its start, in the room the
  tile gives a name, the rest a scroll away. The check renames the first name drawn whole. Tests `InlineFitTests.S20455_`.
- **[S-20456]** What a list has built ahead under the card's foot is not judged: nobody sees it. Tests
  `InlineFitTests.S20456_`.
- **[S-20457]** **An inline box's letters stand on the device pixels of the words they replace, at every display scale.** The words draw
  their baseline on the nearest pixel; the platform's box draws its own at the face's ascent cut to whole DIPs, then on the nearest pixel.
  The box's text is moved by the whole pixels between (`InlineFit.BaselineShift`), never by a fixed length of DIPs, and as a drawing, so its
  line keeps its room. Tests `InlineFitTests.S20457_`; `--check inline`, with `--raster 100` too. A render at 150 % smears a box's letters
  that stand on an odd pixel over half a pixel (`RenderTargetBitmap` puts a text box's text on whole DIPs); the screen does not.
- **[S-20458]** The box of centred words (a folder tile's name) is never narrower than the words were measured: at 100 % it was a pixel
  narrower, and the icon centred over it stepped a pixel aside. `--check inline --raster 100`.
- **[S-15793]** **The box's words stand on their words' baseline, in their type** (WR-12: "An inline input stands in
  exactly the box of what it replaces"; owner, 2026-12-17, WR-111: "the add task button input field changes the font type
  when clicked"): the platform's text box stands its baseline at its face's ascent under its top, higher than the words'
  line puts theirs, so the box's text is drawn moved by the difference, measured on the face
  itself (`InlineFit.BaselineShift`, [S-20457]). Until
  2026-12-17 the difference was Segoe UI Variable's number (1.09 of the size) for every face, so in a design font of its
  own (the Paper look's serif) the box's text jumped 3.3 DIP up when the row was clicked. With the words' face ([S-15778])
  a renamed item's words ink every pixel row where they did at rest. The inline check judges the box's face, size and
  weight against its words' (`InlineFit.Typed`) and, where the box holds its words' very text (a rename, a title), their
  ink on the card's pixels (`InlineFit.Inked`), in the design's font and again in a serif. **An empty box's hint is drawn
  as its words are** (measured 2026-12-18 on the compositor's own pixels of the installed build, in the default font at
  150 %: the face, size and colour were the words' already, but a click on "Add a task" showed "Task name" 2 DIP over
  the line the words stood on, and the first typed letter dropped back onto it, which reads as another type): the
  platform's hint text takes the words' family, line height and stacking and their place in the box, not moved as
  the typed text is (`InlineBox.OnApplyTemplate`), and **an add row's empty box says the row's own
  words** (`KitSpec.AddLabel`; "Task name" and "Habit name" are gone, there is no second wording), so a click changes
  nothing but the caret and the row's ring. The inline check holds both: the words in a list's foot (`InlineFit.Hinted`)
  and the hint's ink where the words inked, the caret's columns left out of both. Not met: a variable design font
  with a width axis (Bahnschrift, the Harbor and Blueprint looks): the platform's box draws it at the face's own width,
  narrower and darker than the words, whatever its `FontStretch` or family name says (tried 2026-12-17: Normal,
  Undefined, UltraCondensed..UltraExpanded, the file's path, named instances); open. Tests `InlineFitTests.S15793_`.
- **[S-6714]** **Status**: a widget's state is the message base in place of its face ([S-18670]; owner, 2026-12-10,
  WR-44: "it should show a separate base design of the error message or of the setup prompt"), its tone by the one rule
  ([S-18672]).
- **[S-6737]** A **one-readout** widget (DECISIONS 2: the clock and the timers, the quick toggles and
  the power buttons) says so in its module's descriptor (`WidgetTraits.OneReadout`); it alone may climb
  the Hero steps (`ReadoutRules.OneReadout`, `ReadoutRules.Steps`), and the render walk ([S-6731])
  reads the same trait, so no list of kinds is kept anywhere else.
- **[S-6716]** **Controls** (`ControlsBlock`): what a person does to a widget, one row of 28 controls
  8 apart at the card's bottom inset: at most one main action in the accent (a text button, or a 32
  icon button for a transport's Play: `MainIcon`), standard buttons, icon buttons, a slider (its rail
  Track, its value the accent) taking the room left and an on/off switch (Windows' toggle switch, 40
  wide, its name its tooltip: an alarm that is set; `Switch`, set back without running its handler by
  `Set`). On a narrow card the icon buttons give way from the last, then the buttons, then the slider;
  the main action and the switch stay (`ControlsRules`). A button that does nothing now (a stopwatch's
  Lap before it runs) is drawn in the disabled role, its glyph with it. No control takes focus ([S-800]).
- **[S-6717]** **Chart**: one series in the accent at 2 with a 16 % wash, a second in tertiary (one of a pair in its
  shade, [S-20103]), Caution or Critical only while the reading is over its threshold (`ChartRules.Role`); a meter's
  bar is a 4 round track with its fill (`ChartBar`; a column is the same track standing up, filled from its foot or
  between two ends; its fill is cut out of its track, [S-24200]), a gauge a 240-degree arc
  (`GaugeLayout`, [S-6302]); a band (the one `Chart`, [S-6750]) is the whole card, edge to edge ([S-215], [S-6754]),
  its samples laid out by its owner (a meter's history on fixed slots, a weather graph's cells, a price's bars evenly).
  A part's role, fraction and points are set again only when they change ([S-6330]).
- **[S-24200]** **A bar's fill is cut out of its track** (`BarPiece`, drawn by the one `BarView`; owner, 2026-12-26: "the progress bar does not fill correctly, the first few percent
  dont align with the progress bar background and the progress. this needs to be pixel perfect"). Whatever a bar shows (what is filled, a range, a section, a region, a mark's track) is the
  part of the track's own rounded shape from one place along it to another; what is filled ends in the shape the track ends in, moved to that place. So a fill of one percent is a
  sliver along the track's own corner, at 100 % it is the track's shape, and two colours of one fill share one end. A border is never used for it: narrower than its two corners it draws
  smaller ones and stands out over the track's. Every bar is one: a timer's and its sections ([S-21514]), the meters' ([S-22612]), a list row's, column's and range's (`ChartBar`), its
  segments ([S-18696]), the running line, the day's strip, the seek bar, a desktop icon's.
- **[S-24201]** **Nothing is drawn at 0, and anything above it can be seen**: a fill is 2 at least (`BarPiece.Least`), of two directions 2 each, and a range is a dot of the track's thickness at least,
  inside the track.
- **[S-24202]** **On whole pixels at every scale** (`CardPixels.Edges`, `TraceField`): each straight edge of a bar, a column, a band and a plot goes to the nearest pixel of the display it is on,
  edge by edge, never a place and a length each for itself: all columns end on one row, whatever their height. A line's ends and an area's foot stand on the plot's own edges, and the
  line is cut upright there. Drawn again when the display's scale changes. While a history glides its columns stand between two pixels, across only.
- **[S-24203]** **A gauge's band is a filled outline** (`MeterArches.Outline`), its sides, round ends and cuts in one figure; a stroked line left a pixel out where its round end began.
- **[S-24204]** A gauge's round end stops at the end of the region it is in, never over the gap and the region after it. `--check fill-fit` measures [S-24200]..[S-24204] on the pixels, at 100, 125, 150 and
  200 %, for every bar, gauge and graph.
- **[S-6740]** **Split-flap cards** (the clock's Flip style; `FlipCard`): one card per part of the time, an item of the card's
  item layer in the one radius with a hairline split in the Track role across its middle, its digits in its middle. How
  large it is, and on which step its figures are, is its widget's plan's (the clock's, `ClockFace.Flip`, [S-21473]).
- **[S-6750]** **One chart** (owner, 2026-11-19: "generally i feel like the widgets have to much variance in
  themselves. they should reuse more of the same components"): every graph widget draws through the SDK's one `Chart`
  (`Themia.Sdk.WinUI/Kit/Family/Chart.cs`) over a `ChartModel` (pure, `Themia.Sdk/Kit/Family`). The model holds the
  samples (x in DIPs, a value on its `Low`..`High` scale, a role or the chart's own), a second series (tertiary), real
  periods for candles (`Ohlc`), the room its owner keeps over and under the line for its figures, what its owner stands
  over the plot's top and foot (`Over`, `Under`: a top line, a reading, the wind's arrows), shaded spans, the days'
  hairlines, now, the figures (`ChartMark`), a value's words, the times and the window's two ends (`Ends`, written at
  the foot when Simple). Its geometry is `ChartPlot`'s, tested: the outline (a line, or the line closed down to the
  foot for its wash), the runs (a gap breaks the line, a lone sample a dot when asked), the worse role of a piece's two
  ends, a column's width (60 % of its slot's cell, the stroke to half a large icon, never wider than the cell,
  [S-20100], or the width its owner laid it out at, [S-20741]) and the candles. **The types** (`ChartType`, owner:
  "more configuration options like area like now or just line graph", "a candle stick chart type for stock widgets"):
  **Area** (the stroke over the 16 % wash), **Line** (the stroke alone), **Bars** (a round column per sample from the
  foot; with none over 0 the foot's Track hairline) and **Candles**: the samples bucketed into one period per 8 DIPs
  (`ChartPlot.Bucket`: each period opens on its first sample's open, closes on its last's close and spans its lowest
  low to its highest high, so a series of points makes the candles of its sampled values and Yahoo's real open, high
  and low (`QuoteBar.Ohlc`, kept on the online shelf) make real ones); the body from the open to the close (at least
  the stroke tall) in the model's rising role (the accent; a price's Gain, [S-20692]) or Critical falling, the wick a
  hairline from the low to the high (`ChartPlot.Shape`).
- **[S-6751]** **Detailed** (`ChartDetail`; owner: "a new style for the graph based widgets like network history that
  shows more details like lines"): over Simple's chart, Track hairlines across the whole plot at the value axis' nice
  round steps (`ChartPlot.Ticks`: every multiple of the smallest 1, 2 or 5 × 10ⁿ step that leaves at most one tick per
  one and a half Caption lines of the plot, two to five) with their values (Caption tertiary at the text's left inset,
  over the line, on the Solid pill), a few times along the foot (`ChartPlot.Times`: whole steps
  of the local clock, 10 s to a year, one per 64 DIPs, two to six; a price's at bars evenly apart; a label that would
  touch the last is left out), the high over its point and the low under it with their dots (a kind with figures of
  its own, a weather graph's, keeps them instead), and the latest value's hairline across with its value in a pill at
  the text's right inset. It keeps a Caption line free over the line and one under it and the times' line at the foot,
  all at the family's inset off the plot's edges (`ChartPlot.Room`: 28 over, 48 under); a kind that keeps less of its
  own is that much taller when Detailed (`ChartPlot.Sized`: a history 76, the rate 76, the stock what its markers and
  ends do not keep), so its line keeps its height. Simple writes nothing more than it did.
- **[S-6752]** **The chart look is two settings** on every graph kind (`IChartLooks` in the SDK; `ChartMenuLines`
  puts them under the Style picker as the shared settings `chartType` and `chartDetail`, [S-11750]): **Chart type**,
  one of the types the kind's data has (the histories Area or Line; the weather graphs Area, Line or Bars; the stock's
  and the rate's history Bars, Area or Candles; the cores' graphs Area or Line, their bars and rings none), and
  **Detail**, Simple or Detailed (not the cores': no room in a cell). The defaults are each kind's look until now
  (owner: "like now"): Area and Simple, but the pressure's and the wind's Line and the UV's and the rain's Bars (their
  metrics' graphs now, [S-14713]: the default is the kind's graph's, [S-14710]), so no widget changes unasked. A type the kind does not offer (a hand-edited file) is repaired to its own and a detail it
  does not offer to Simple, both loudly. The weather graphs' former Area/Line/Bars styles are this one setting now (one
  look, one home). A single metric's trend graph takes the same two
  settings on its page, under its Trend line ([S-14703]). `--render widget … --chart
  area|line|bars|candles --detail simple|detailed` draws a kind in a look.
- **[S-6753]** **A chart is always drawn** (owner, 2026-11-19: "even if there is no rain in the next two hours or even if
  there is no cpu data available it should show the default values in the graph and not just not show the graph. for
  both cases. also for other widgets."): a series with no line to draw (no samples yet, a sensor that is not there,
  an answer still loading, failed or with nothing in its window) is the chart all the same: its frame, its grid and
  times when Detailed (a weather graph's time line when Simple, "Now" at its start), and a flat series at its baseline (`ChartModel.Baseline`, 0 or the scale's foot;
  `ChartPlot.Drawn`); an all-zero series is drawn as it is and keeps its axis. Why there is nothing is a Caption
  (secondary, at the plot's top left inset, under what its owner stands over the plot: "No data yet", the answer's
  sentence, "No forecast for the next hours"), never a Status row in the chart's place; the card menu's Refresh is the
  retry. The same for the screen-time
  chart's empty window (its days on a foot hairline). The empty chart's frame is the one with data: the plot edge to
  edge, the baseline across it ([S-6754]).
- **[S-19110]** **Every bar chart has one look** (WR-86, owner, 2026-12-12: "the screentime graph or rain graph should have
  the same look as the other bar charts"): a bar chart is the one chart's round columns ([S-6750]: `ChartPlot.BarWidth` of
  the cell, risen from the columns' foot in the sample's role), with no track behind them and the ends written under them;
  the columns in tracks with the ends on a scrim over their feet (`ChartModel.Tracks`, the rain's and the screen time's
  until now) are gone; screen time's days are the readings' item graph since 2026-12-12 ([S-19241], WR-87). A chart whose samples are slots of their own (a day, a quarter hour) states `ChartModel.Rests`: a
  slot at nothing draws its rest, the least column in the Track role, so every slot still shows ([S-6753]); its columns
  stand edge to edge (`ChartPlot.BarX`, [S-16450]). The rest for a slot at nothing is the builder's reading of the owner's
  "default values in the graph" in this look, not his sentence. Tests `ChartPlotTests.S19110_`;
  the rain's own bars ([S-21202]) follow the same.
- **[S-16450]** **The columns spread edge to edge** (owner, 2026-11-19: "Plot edge to edge"): the first column's left side on the plot's left edge,
  the last's right side on its right, the middles alike apart, each the one bar look's width (`ChartPlot.BarX`, `BarWidth`). Test
  `ChartPlotTests.S16450_`.
- **[S-6754]** **Plot edge to edge** (owner, 2026-11-19, asked whether a graph's plot should reach the card's edges:
  "Plot edge to edge": the plot and its fill reach the card's edges, the labels stand inside it, over the plot;
  docs/WIDGET-RULES.md). Every graph kind on the one `Chart`, in every type, both details and with no data, draws its
  plot as the card's whole box: the graph's view owns the card's top edge ([S-5700]: the histories, the weather graphs,
  the stock's and the rate's history; off the one chart, the screen-time chart's bars,
  [S-11505]) and the chart fills it (`ChartPlot.Frame`, tested: the plot is the box). What is written stands inside it, the family's inset (12) off every edge (`ChartFrame.Text`;
  `ChartPlot.Across`, `ChartPlot.Within`): the owner's parts over the plot's top (a weather graph's top line with its
  reading: `ChartModel.Over`) and over its foot (the wind's arrows, `Under`), the times (Detailed)
  or the window's two ends ("Now" and its end, a price's first and last time: `Ends`, Simple) on the foot's line, the
  values, the figures, the latest value's pill and the caption. None of it pushes the plot inward: the series' band
  keeps clear of what is written at the plot's top and foot (the owner's parts, then a Caption line for the figures;
  the foot's line, the owner's parts over it, 4, a Caption line), and with nothing written at an edge the band reaches
  it (a Simple history's line runs from the card's top to its foot). The wash runs down to the card's foot under the
  words; a line reaches the plot's sides where they are within half a cell of its first and last samples
  (`ChartPlot.ToEdges`; a history still filling in from the right stays where its samples are); shaded spans and the
  value grid cross the whole plot; the hairlines down it (now, the days' borders, a linked moment's marker) run between
  the owner's parts and the foot's words. Columns stand on the band's foot, so no column hides under a time. Contrast:
  the series keeps clear of the words at the plot's top and foot, which stand over the 16 % wash as they are; the grid's
  values, which the series runs under at the plot's left side, stand on the Solid pill, as the latest value does. No two labels stand on each other: by rank (the caption, the latest value's pill, the owner's figures, the
  high and the low, the times, the grid's values) a label that would touch one written before it is left out. The
  status's problem glyph keeps the inset over the plot (`KitStatus.Place`). Nothing moves on hover ([S-12831], WR-12):
  the stock's pointer readout, its crosshair and a linked moment's hairline are drawn over the plot, inside its text
  box. The gap check judges it (`scripts/gap-check.py`: each chart's plot from `--layout-json`'s `plots`, and a plot
  drawn off the chart marked one, `PlotMark`, reaches the card's edges, its top right under the card's Set up line where
  it shows one; where it does it is the card's top and foot, and where it reaches the card's left and right edges its
  sides too: a graph with no data yet, its status text over a flat zero line, is a plot edge to edge, never a WR-3
  finding of the text's short ink). *Amended 2026-12-24 (WR-171): in a card that is no list the plot runs edge to edge at the foot, its
  top free, or stands on the card's inset as bars; its content starts at the top left or stands in the middle.*
- **[S-6756]** **The hovered moment is the chart's** ([S-11910], [S-11911]): one path publishes the moment under the
  pointer and marks the one pointed at, `ChartMoments` (Themia.Sdk.WinUI, beside the Chart block): over a chart's
  surface it maps the pointer to its moment (the kind's own rule), sets `HoveredInstant` with the kind's subject, and
  hands the moment shown (this chart's own while the pointer is on it, else the one followed) to the kind's mark; a
  moment another widget points at reaches the kind too (a reading standing at it, [S-11912]). The meters (`MeterFeed`)
  and the Stock widget use it (its graph reads the point under the pointer, [S-17707]), the sample under the pointer by
  one rule (`LinkInstants.IndexAt`: the nearest of the samples spread evenly across it).
- **[S-6745]** **The shell's measurements** (`ShellMetrics`, `Themia.Sdk/Kit/Family/ShellTokens.cs`): the
  app's own chrome is drawn from the family's tokens like a widget, its own spacings on the scale; what
  Windows or Karpo measure for a piece of chrome and the family has no token for is named there, each
  with where it comes from, and nowhere else: Windows' overlay radius 8 and its menu chevron 12, a
  flyout's shadow (elevation 32, 8 down, blurred 32, 18 % light / 42 % dark), Karpo's menu (320 × 440,
  rows 32 apart with a 28 fill inset 5, its switch 40 × 20 with a 12 knob, the top row's 40 squares,
  [S-3734]), Karpo's edit bar (48 tall, 36 buttons in a 6 padding, [S-3500]), the view bar's squares
  ([S-911]), Windows' toast width 364 ([S-881]), the error details' 320 × 240 ([S-891]), the layout
  editor's window (a 48 title bar, a page at most 1000 wide inset 36, sections 30 under and 6 over,
  Windows' settings page) and the pickers' cells. Tests `ShellTokensTests` pin them: the menu's
  rectangle and rows must not change.
- **[S-6746]** **The shell's colours** are roles too (`ShellRole`, its one table `ShellRoles`; drawn
  with `ShellBrush.Of`): a flyout's solid sheet and its stroke, a
  raised sheet (a notice), a window's layer, the card's own base, fill and stroke, accent words on the
  chrome, the accent pointed at, pressed and disabled, a control pointed at, a drawn switch's track and
  rim, a strong fill (the resize marks). None is a widget's colour role ([S-6705]).
- **[S-6747]** **The guard's shell rules** ([S-6730]): a module or one of the family's blocks
  (`Themia.Sdk.WinUI/Kit`) that names `ShellMetrics`, `ShellRole`(`s`), `ShellBrush` or `ShellColours` fails it. A
  colour is made from numbers in two files only: `HexBrush` (a data colour, the user's design, a
  stored colour's swatch and the ink drawn on it, a role's 16 % wash under its stroke: the rubber band,
  a placing outline) and `ShellColours` (the colours that are no role and no data: a shadow's black,
  a see-through backdrop's clear, Windows' default accent where the custom colour dialog starts, the
  motion effects' own palettes: the hacker tiles' phosphor, the warp's black space and its stars).
- **[S-6730]** The **source guard** (`FamilyGuardTests.S6730_no_literal_outside_the_family_tokens`) reads every module,
  the SDK's UI parts and the app's Shell and Widgets (not `Tests/`, `Fixtures/`, `Gallery/`) and fails on a type size
  or line, a weight other than 400/600, a spacing, thickness, radius, row size, stroke or opacity given as a number (0
  and a hairline 1 aside; the motion code and `ScrollFade` may fade), a second ramp or an old helper (`FluentType`,
  `HeroFit` but its `Ems`, `Fluent.Space5`, `OverlayRadius`, `RowHeight`, `EmptyState`), a colour made from numbers
  (but in `HexBrush` and `ShellColours`, [S-6747]), a `Colors.*` that is not a fallback, a `#RRGGBB` string, a theme
  brush outside the roles, or the shell's tokens in a module or a block ([S-6747]). It started (baseline 2026-10-29:
  505 entries, 723 offences in 132 files) with a list of the day's offenders that only shrank; the shell sweep
  (2026-10-30) emptied it and the list is gone: **any** offence fails the test.
- **[S-6731]** The **render walk** (`Themia.exe --check family <out.json> [--theme] [--kinds]`, Debug):
  every kind at its min, natural and max ([S-2448]) in its default, its preview states and its styles, each card's header,
  view and Set up row walked element by element (a control's template skipped, its content walked)
  and judged by `FamilyCheck` (a glyph is judged as a glyph: the text inside its `FontIcon` is not
  walked): a text's size, line and weight, a glyph's size (a Hero step only in a one-readout kind,
  [S-6737]; 9 only in a least form, a box Caption does not fit, nothing between it and 12 (`FamilyCheck.IsLeast`); a Transparent
  clock's whole fitted sizes, [S-21481]), every padding, margin
  and spacing on the scale, radii 0, 4 or round, strokes 0, 1, 2 or 4, every solid colour a role (or
  the card's, the item layer's, a data colour, or clear), no text or glyph in the accent.
  `scripts/family-check.ps1` runs it for both themes and fails on any finding (kind, element, rule;
  the values stripped, `FamilyCheck.Rule`). It needs the Debug app, so it is a definition-of-done
  step, not a test. Baseline 2026-10-29: 298 lines over all 78 kinds (about 47 700 elements in the two
  themes); every kind walks clean since group G5, and the shell sweep (2026-10-30) removed the list.
- **[S-11604]** The walk says how many elements it judged per kind (its line, the JSON's `walked`, the
  script's total) besides how many offend, and a kind whose cards drew nothing is the finding "nothing
  drawn", so a clean run is a run over something. (Its "0 elements" per kind counted the offending
  elements, not the walked ones.)
- **[S-6733]** **A name over the wallpaper** (a widget with no card, the desktop icon's, [S-5606]) is
  drawn in the family's two wallpaper roles, not the card's text roles: `OnWallpaper`, light in either
  theme as Windows' desktop draws its icons' names, over `OnWallpaperShadow`, the same text cast
  `FamilyShape.TextShadowOffset` (1 DIP) down and to the right, so it reads on a light or a busy
  wallpaper too (`WallpaperLabel`, Themia.Sdk.WinUI.Kit). Two texts, not a composition shadow, so the
  renders show what the desktop shows. Only a widget that draws on no card uses them.
- **[S-6734]** An **online widget with no answer** to draw (weather now, the forecast, rain, air quality, the weather and air
  facts, stocks and rates) goes by the one rule ([S-18672]): an answer from before stays on its face with the small warning
  glyph in the card's corner, its tooltip why and how old (owner, 2026-12-10, WR-54: "i want the widget to show normally and
  just somewhere in the corner show that the network is unavailable or similar"); with none, a list shows the message in place
  of its items (a failed load, offline too, the problem tone with Retry; loading and an empty answer quiet), and a face that is
  no list keeps its face with "--" while loading, offline or without data (WR-53: "Keep face with "--"") and is the message on
  a real error alone ([S-18673]). `OnlineParts.State`, `OnlineParts.Fault`, `MetricView.PresentFault`.
- **[S-6738]** A control that draws a text colour **without its alpha** (the note editor's RichEdit) is
  given the role's opaque equivalent on the card instead: the role over the card's fill over its base, as
  the theme and the user's design have them now (`HexBrush.OnCard`, `HexColor.Over`; asked again when the card
  is drawn in another design: `IWidgetLookAware`), so its secondary and tertiary text stay secondary and tertiary. Only a role, never a colour
  of its own.

Needs a manual pass: the showcase views on the live desktop (the blocks change no widget yet, but
the card's header and the Set up row are theirs now).

## Colours, fonts and uninstall (the settings window, retired)

What the settings window (S-1540..S-1559, drawn as Windows 11's Settings app) held that lives on in
the menus: the colour submenu and the eyedropper, the font picker, the uninstall. The window itself
is gone ([S-3585]). Owning files: `Shell/ColorChoice.cs`, `Interop/ScreenColorPicker.cs`,
`Shell/Pages/Inputs/FontPicker.cs`, `Services/Uninstaller.cs`, `Services/DataPurge.cs`, `Core/Settings/UninstallPlan.cs`
(tests: `ColorPresetTests`, `UninstallPlanTests`).

- **[S-1549]** Every colour is the one colour picker ([S-1574]..[S-1577], [S-3724]): "use the
  default" (where empty means follow the theme), the recent colours, two lines of presets, the mixer,
  the hex box and the eyedropper (`ColorChoice`, `ColourPicker`). *(Until 2026-11-14 "colours are never
  typed": no hex box, "Custom colour" WinUI's `ColorPicker` in a dialog with no text entry. Changed at the
  owner's word, "the color picker should be designed in the same way that karpo has it": Karpo's picker
  types a colour in its hex box, §523.)* Colour tables: Windows' 48 accent colours and the neutrals
  (`ColorPresets.Windows`, `.Neutrals`, `.Surfaces`) name a colour that is one of them.
- **[S-1574]** **The picker as Karpo's** (karpo-app docs/widgets.md §523, §627, §670, §682, §690;
  `SettingsPanel.Picker.cs`), inline in its card ([S-2308]), from the row's name ([S-20120]) to the
  controls' end, the rule `ColourPicker.Lay`: **the swatches' column** at the left — 36 DIP swatches 4
  apart, six to a line (fewer where fewer fit): the first line Default (the options' label; none where a
  colour is required) and a fill's Transparent (slashed), then the recent colours ([S-1575]), one line
  however many, standing even when empty so the presets never move; two lines of presets under it
  ([S-1576]); the one that holds ringed 2 DIP in the primary text colour, 2 off it — **the mixer beside
  it** where the body is at least 420 wide (else under it, a pad below): a spectrum as wide as the
  mixer and 96 tall (`SpectrumBox`: the hue that holds with white across from its left and black up
  from its foot, saturation across and value up, `ColourPicker.SpectrumAt`; a white ring with a dark
  hairline where the colour stands; arrows a step, Page Up / Down the value ten), 8 under it the hue's
  slider over the rainbow, a fill's opacity slider (10 % to 100 %, the colour fading to nothing along
  its track), each a 12 track with a 20 thumb in a 28 row. A drag moves the mixer and the hex box with
  it; **letting go keeps the colour** (the pointer released, the keys leaving the control, Enter or Space
  on the spectrum) as one change. A grey keeps the hue the slider stood at (`ColourPicker.ToHsv`).
  Under the body **the hex row**: "Hex", then the eyedropper ([S-1556]), a 32 swatch of the colour in
  force, and the hex box ([S-1577]). Tests `ColourPickerTests.S1574_`.
- **[S-1575]** **Recent colours** (`AppPreferences.RecentColours`, `#RRGGBB`, newest first, at most six):
  a colour kept from the mixer, the hex box or the eyedropper goes first, a repeat moves up, the oldest
  drops off (`ColourPicker.Remember`); a swatch picked is not remembered. One list for every colour row
  of this PC; not a setting (no page sets it, the `S3592_` guard knows it). Load repair drops what is no
  colour, repeats and the excess, logged. Tests `ColourPickerTests.S1575_`.
- **[S-1576]** **Presets: two lines of six** (`ColourPicker.Presets` of the table a row names its colours
  from): an accent's `ColorPresets.Accents`, twelve of Windows' 48 round the wheel (red, orange, gold,
  green, mint, teal; Windows' blue, indigo, purple, orchid, pink, grey); a surface's (a fill, a border,
  a text) `ColorPresets.SurfaceSwatches`, six neutrals (#202020 and #F3F3F3 among them) over red, orange,
  gold, green, blue and purple; a module's own table its first twelve. Every other colour is the
  mixer's, the hex box's or the screen's. Tests `ColourPickerTests.S1576_`.
- **[S-1577]** **The hex box** (Karpo's `FlyoutField.Hex`): 240 wide, "#RRGGBB" of the colour in force, following the
  mixer as it moves; typed with or without "#", either case, three digits as CSS (`ColourPicker.Typed`); kept on Enter
  or leaving the box (the mixer goes to it), Escape puts back what holds, words that are no colour are put back on
  leaving. Tests `ColourPickerTests.S1577_`. Differences from Karpo's picker left: no opacity on a plain colour (Themia
  stores `#RRGGBB`) and so no "#RRGGBBAA"; the opacity track draws no checker; the bars do not wear a colour while it
  is dragged (Themia keeps on release; a fill's opacity slider still previews); the eyedropper is Themia's own (Karpo
  has none); the first line holds Default rather than Karpo's "None" for a colour that follows the theme.
- **[S-1550]** Stored format stays `#RRGGBB` (empty = default). Replaced: Appearance's accent,
  widget background and border colour; the calendar colours (Automatic + the six + custom); the
  palette editor's entries (rgb()/hsl() entries open on their colour, are stored as hex once
  changed); the scratchpad ink (its six inks, swatches of the palette above, [S-1497], + custom).
- **[S-1556]** The eyedropper (`Interop/ScreenColorPicker.cs`, pure rules `Core/Settings/ScreenPick.cs`):
  wherever custom colours are allowed, the eyedropper button in the picker's hex row ([S-1574]) starts it:
  it closes the flyout, waits until the screen no longer shows it (the flyout's Closed, the next XAML frame, then
  `DwmFlush`; no timer), captures every display into one 32-bit DIB and covers them with a
  topmost popup showing that frozen picture. The picked pixel goes through the same path as a
  swatch, normalised to `#RRGGBB`, and is remembered among the recent colours ([S-1575]). A failure to capture or show it is logged and raises an Error
  notice; nothing changes.
- **[S-1557]** The loupe: 11×11 pixels around the pointer, each drawn `Fluent.Space3` DIPs square,
  the centre pixel framed, its hex in Body Strong on a label filled with that colour (dark or
  light ink by luma), all framed dark-outside-light so it reads on any colour. It sits
  `Fluent.Space5` below-right of the pointer, flips left/up where it would leave the display, and
  is held inside the display under the pointer (never spilling onto the next one). Pixels outside
  the capture show black.
- **[S-1558]** Every display, mixed DPI: the process is per-monitor DPI aware (v2), so cursor,
  capture and overlay share physical pixels; the virtual screen is the union of the displays'
  bounds (left/above the primary included); a point in a gap belongs to the nearest display; the
  loupe is sized for the DPI of the display under the pointer (unknown DPI reads as 100 %). The
  overlay ignores `WM_DPICHANGED`. Arrow keys move the pointer one pixel (Shift: ten).
- **[S-1559]** A left click picks (on the release, so the click never reaches the window
  underneath); Enter or Space picks the pixel under the pointer; Escape, a right click (on release),
  another window taking the focus, `WM_CANCELMODE` or a display change cancels and keeps the old
  colour. One pick at a time. Every DC, bitmap, brush and font is a `SafeHandle`, released on every
  path; the window procedure catches, logs and ends the pick as a failure. Focus returns to the
  window that had it.
- **[S-1552]** Uninstall Themia is the last row of ⚙ › General ([S-3582]). Packaged (has a package
  identity): Themia removes its own package with `PackageManager.RemovePackageAsync` — no capability
  is needed (full trust, medium integrity, own publisher); if that fails, Settings' page for the app
  (`ms-settings:appsfeatures-app`) opens. Not packaged: Installed apps (`ms-settings:appsfeatures`)
  opens and Themia quits.
- **[S-1553]** (Loose builds; packaged see [S-1070].) The uninstall's dialog asks whether the data stays, a button each ([S-20681]).
  What "delete my data" deletes is `%APPDATA%\Themia 2` and `%LOCALAPPDATA%\Themia 2` (`AppStateStore.FolderName`), what an unfinished move left ([S-24698]),
  and nothing else — a missing/relative root or a name that is not a plain folder name deletes
  nothing. They go only after Themia has closed and saved: packaged, in-process just before the
  package is removed; loose, by `Themia.exe --purge-data <pid>`, which waits on the app's and its
  children's process handles, works the folders out again itself, and does nothing unless the id
  is a running copy of the same executable.
- **[S-1554]** The goodbye survey `https://themia.app/goodbye?v=<version>` (escaped; "unknown"
  without one) opens once the dialog is answered with an uninstall ([S-20681]), as the original installer did on an interactive one.
- **[S-1555]** Nothing is changed, removed or deleted without the answer to the uninstall's dialog ([S-20681]); no dialog, no
  uninstall; a debug render's stand-in host never uninstalls.
- **[S-1723]** Every font setting picks through one picker, `FontPicker`: the settings menu's Font
  submenu ([S-3528]), a search box over a virtualised list of the presets, then the installed families
  ([S-827]), each entry drawn in the font it names (a preset in the family it maps to, [S-826]; the
  system entry in the UI's own), the current one ticked and scrolled into view; under it "Add fonts"
  ([S-6443]).
- **[S-6440]** The list (`FontSearch.Options`): the presets, then the installed families in order; a
  set family that is not installed (removed since, or the list not read yet) right after the presets;
  nothing listed twice; an implausible name adds nothing. A symbol or icon family (every GDI report
  is the symbol charset or lacks Basic Latin: Wingdings, Segoe Fluent Icons) is named in the UI font.
- **[S-6441]** The ticked entry is the one the setting names (case-insensitively), else the system font.
- **[S-6442]** Search (`FontSearch.Filter`): case- and accent-insensitive, the query anywhere in the
  name (also with spaces left out: "segoeui"); names starting with it first, then a word starting
  with it, then the rest, each in list order. The system entry stays on top whatever is typed. Keys:
  typing on the list goes to the box; Down enters the
  list, Up from its first row returns; Enter in the box takes the best match (`FontSearch.Best`: the
  system entry only if its own name matched; nothing for a blank query or no match, which says so),
  Enter on a row takes it; Escape closes the Font submenu.
- **[S-6443]** "Add fonts" opens Windows Settings › Personalization › Fonts (`ms-settings:fonts`,
  through `ShellLauncher.OpenWindowsSettings`). `WM_FONTCHANGE` on the command window drops the
  cached family list: an open picker re-reads it and keeps its query, a later one reads the new set.
- **[S-1724]** No developer mode and nothing behind one: no preference for it, no Logs page, no developer banner, no
  `--dev` render switch, and no Web element widget (the original's pre-release widget behind developer mode). The
  debug-only render flags (`--render editbar`, `--render picker`, ...) are build tooling and stay.
- Not ported / different: karpo's status bar (removed by user request). The SDK's `TitleBar` and
  `BreadcrumbBar` controls are not used (the first crashed an earlier build; the second needs a WinRT
  collection) — equivalents are built from a grid and text blocks.

## Appearance engine (WP1)

Every Appearance setting takes effect live, on every widget and, where it applies, on the settings window. One apply
path: `DesignApplier.Apply(design)` (app-wide: theme, accent, font, text size) runs first on every state change
(`AppHost` subscribes it before any surface), then each card's `WidgetCard.ApplyDesign` (fill, border, header fill,
radius, font scope). Nothing is rebuilt: no card is re-created, no tick restarts. Pure rules live in Core
(`DesignLook`, `DesignPresets`), tested in `DesignEngineTests`.

- **[S-820]** Accent override. Empty = the Windows accent (`UISettings` Accent, AccentDark1..3,
  AccentLight1..3). A colour of the user's own is walked into seven shades (HSL lightness, hue and
  saturation kept; `DesignLook.Shades`). The framework's accent brushes are found once, by colour,
  before anything is recoloured (every `AccentFill…`/`AccentTextFill…`/`SystemControl…Accent…`
  brush is one of the seven shades at some alpha) and recoloured in place, alpha kept; the
  `SystemAccentColor*` resources are set for later lookups. So template `{ThemeResource}` uses
  follow, in widgets and in the menus. `SystemFillColorAttentionBrush` is an accent alias with no colour
  resource of its own (Light2 in dark theme, the accent itself in light) and is mapped like the others.
- **[S-821]** Text size (`FontScale`, 0.5..2) scales every family step (`FamilyType.TextScale`, size
  and line height together), so a chooser still picks real steps and a layout sheds rather than
  overflows. Live: before a card's view re-lays out on the state change, text already on the card
  whose size was set on the element is rescaled by the ratio; text built afterwards comes from the
  scaled ramp. Icons keep their size (widget scale, [S-850], scales everything).
- **[S-822]** Theme. "Windows (…)" is resolved by the engine (Windows background colour) and
  every window root gets the explicit Light/Dark. `ThemeBrush.Of` hands out one engine-owned
  brush per key, coloured from the effective theme's dictionary and recoloured in place on a theme
  or accent change — a brush looked up from code used to be the app's start-up theme, so code-made
  text stayed white in a light card. A Windows theme or accent change (`ColorValuesChanged`) re-runs
  the apply path.
- **[S-24779]** **Windows' own mode and Themia's theme may differ** (Windows' apps light, Themia dark, and the other way): everything drawn takes Themia's. The app's requested theme is Windows' and fixed at the start, so a
  look-up of a Windows style without a theme gave the other one's (settings white on white, menus black on black). Themia's own dictionary is asked only for Themia's own keys, Windows' for all others, in Themia's theme
  (`DesignApplier.FindInTheme`), and a menu's presenter is given the theme before its parts are made (`ThemeBrush.Theme`). `--windows-theme light|dark` draws a render so.
- **[S-823]** Widget background ([S-6560]): **Default** is Themia's own card ([S-2100]); a colour of
  the user's own replaces it, that colour ([S-24342]) at its opacity (0..1); **Transparent** has no fill.
  *(The old 0.2..1 opacity slider and the 60 % "translucent" card are retired: a colour with an
  opacity replaces them.)*
- **[S-2100]** **Themia's own look** (owner's decision 2026-11-12: the widgets come together on the
  desktop instead of reading as a wall of opaque slabs). The default card is one neutral colour per
  theme at one opacity (`DesignLook.Card`): dark `#1C1C1C` at 72 % over the
  blurred wallpaper ([S-2110]) and 88 % where none lies under it ([S-2111]), light `#F9F9F9`, solid ([S-24843]). Neutral on
  purpose: in dark the card takes its colour from what is behind it, so the look fits any wallpaper. It
  follows the effective theme, live when the theme is System ([S-822]). The card paints that one fill
  across the whole card, header included; there is no Fluent base-and-tint pair any more. The item
  layer's default (the Fluent subtle and control fills) and the theme's text roles read on it in both
  themes. Corner radius 8 ([S-6482]), a hairline ([S-2102]), no header band ([S-2103]), no gap ([S-2247]).
- **[S-24843]** **In light the default card is as bright as the edit bar and its pages** (owner, 2026-12-31: "in themia default light mode the
  fences and widgets are not that bright, it seems like they are partially transparent. they definitely dont have the same lightness as the
  topbar and menus. fix that"): solid (`DesignLook.DefaultCardOpacity` 1). A wallpaper showing through a near-white card only ever makes it
  darker. The Cards slider makes it see-through again; Blur is greyed meanwhile in light, as under every solid card ([S-20350], read in the mode in
  sight). Liquid glass is seen through as before (`DesignLook.SeenThrough`: its tint stands in the default card's place), and so are the styles
  whose cards say their own opacity. Tests `DesignEngineTests.S24843_`, `S2100_`.
- **[S-2102]** The theme's hairline is Themia's own pair, not Fluent's `CardStrokeColorDefault`
  (black at 10 % / 6 %, darker than a dark card and so no edge on one): white at 10 % in dark, black
  at 8 % in light, a 1px solid line (`DesignLook.DarkHairline`, `LightHairline`), drawn over the card
  at the border opacity.
- **[S-824]** Border: style None/Solid/Dashed (3-on-2 stroke widths)/Dotted (round dots two widths
  apart), width 0..8, colour (empty = the theme's card stroke), opacity 0..1. Drawn as a shape over
  the content and inset with the gap; none on a transparent widget. Where cards touch, one line between them ([S-2242]),
  none between members of one group ([S-11870]).
- **[S-6481]** Every border setting shows (`DesignLook.Ink`). A colour of the user's own is drawn
  exactly, opaque, and the border opacity fades the line once (the element's opacity, never also the
  brush's). The theme's colour is Themia's hairline ([S-2102]) for a solid line up to 1px, and the
  strong stroke (`ControlStrongStrokeColorDefault`, #8BFFFFFF dark /
  #72000000 light) for a heavier, dashed or dotted one. Drawn in the hairline's 6-10 %, a 4px,
  dashed or faded line looked exactly like none, so width, style and opacity all seemed ignored.
  The opacity never swaps the ink, so fading is monotone; at the 1px hairline it is subtle by nature.
- **[S-6480]** `--render widget … --design key=value,...` draws the cards with appearance values (`border`,
  `borderWidth`, `borderOpacity`, `borderColor`, `radius`, `background` and `items` (a fill, [S-6569]),
  `opacity` and `itemOpacity` (their colours' opacity), `header`, `headerOpacity`, `accent`, `font`,
  `itemText`, `gap`, `blur` (on|off, [S-2110]), `preset`), so a look is checked without ⚙ › Appearance. The text is read by Core's one
  `DesignText` parser, which a store scene's `design` uses too ([S-1075]): pairs in order, a colour
  `#RRGGBB` for both modes, `#RRGGBB/#RRGGBB` for light and dark ([S-24340]), or empty for the design's own; a pair it cannot read is named (the render prints and skips it,
  a scene is refused). Tests `SceneParserTests.S6480_`.
- **[S-825]** Corner radius 0..32 on the fill, tint, border and content clip; square where a joined neighbour covers the corner ([S-2241]). The edit markers stay square ([S-31b]).
- **[S-6482]** The default corner radius is 8px (`DesignState.DefaultCornerRadiusPx`; a radius that is
  not a number loads as 8): Windows' own radius for a top-level surface, the same as Themia's menus
  and flyouts (`ShellMetrics.OverlayRadius`), so cards and edit chrome agree; the family's inner
  radius stays 4. The Default preset reads it from a fresh design ([S-831]); the other presets keep
  their own ([S-2121]).
- **[S-826]** Font: `system` (Segoe UI Variable), `sans` (Arial), `serif` (Georgia), `mono` (Cascadia
  Mono, Consolas), or any installed family name; a value that is not a plausible family name is the
  system font. Applied to the card content through a presenter, so text inherits it; icon glyphs
  name their own font and are untouched. Text boxes keep the control font.
- **[S-24821]** **A font of the user's own cuts no text** (public issue 221: Inter, figures and names cut on metrics, lists, RSS and Bluetooth).
  A text measured where it inherits no font (a ruler, a probe, a chart's label placed by its width) carries the design's itself
  (`Family.Faced`); it was measured in the system's font and drawn in the user's. The font is part of the type (`TypeLook.Font`), so every
  width kept by the type is measured again with it. A change on standing cards (font, weight, tracking) measures all of them again and tells
  each view its box again (`WidgetCard.ApplyType`); a view that keeps widths of its own keeps the type they were measured in beside them.
  Tests `LookTokensTests.S24821_`, `--check type-tokens` (every kind in a wide and a narrow font).
- **[S-827]** The font picker lists every installed family (GDI `EnumFontFamiliesExW`, off the UI
  thread, cached until the installed fonts change, [S-6443]): vertical `@` faces dropped, duplicates
  folded, sorted. Each entry is drawn in its own font ([S-1723]).
- **[S-830]** Design presets, the Style picker's ([S-2122]: Karpo's palettes and Liquid glass). Each owns the colours
  (accent, widget background (one fill choice, [S-6565]), border, item background and item text, each a light and a dark
  one, [S-24340]), the font, the border's style, width and opacity, the corner radius, blur behind widgets ([S-2120]), the
  material ([S-2123]) and the look tokens ([S-2130]), and never the mode ([S-24345]), widget scale, text size or motion.
- **[S-2122]** The styles are **Karpo's palettes** (`karpo-app` `Karpo.Core/Looks.cs` `LookPalettes.All`) in Karpo's
  order and under its names, Themia's own named "Themia" as Karpo's is "Karpo": **Themia** (the fresh design),
  **Graphite** (dark `#27292D`, accent `#8FA6FF`, no outline), **Daylight** (light white, `#0067C0`, a black hairline at
  10 %), **Midnight** (dark `#121214`, `#A99BFF`, a white hairline at 12 %), **Contrast** (black, `#FFE500`, outlined
  white), **Acrylic** (dark `#2C2C2C` at 75 % frosted, `#60CDFF`, a white hairline at 12 %), **Glacier** (light `#F2F8FC`
  at 80 % frosted, `#0A6B9C`, a white rim at 60 %), **Liquid glass** ([S-2123]), **Paper** (light `#FAF6EE`, the serif,
  `#A84B24`), **Harbor** (dark `#13283F`, Bahnschrift, `#4CC8DF`), **Bloom** (light pink `#F7CFDE`, `#B0204F`), **Ember**
  (dark: burnt orange `#B23F14` cards with white text, `#FFE0B8`), **Blueprint** (dark `#13315C`, Bahnschrift,
  `#7CC4FF`) and **Moss** (dark `#1E2E25`, `#8FD18A`); radius 8, gap 8 (12 for the frosted). Each has both sides of its Karpo
  palette ([S-24340]): the values above are the side it was first made with, the other its palette's; Ember's light side is
  Themia's own (peach `#FBDCC8` cards, the orange as the accent). Not carried over: Karpo's patterns (Midnight's dots, Glacier's grain, Blueprint's grid, Moss's contours: a card
  has no pattern layer), its semibold weight (a font is its family), its near-opaque alphas (98 % and up are opaque,
  [S-2121]) and Custom (Themia's Custom is any design no preset matches, [S-833]). Every style's text reads
  in both modes ([S-24342]).
- **[S-24340]** **A colour is two: one for light mode, one for dark** (owner, 2026-12-26: "it also needs to properly work with dark
  and light mode"): `ColourPair`, for the widget background, the item background, the item text, the border and the accent,
  app-wide and per widget. Stored as `{ "light": "#FAF6EE", "dark": "#322B24" }`; a side that is not set is empty and follows
  the other ([S-24341]). On load a side that is no colour is emptied, loudly, the other kept (`ColourPair.Repaired`). Tests
  `ReadableColourTests.S24340_`, `FillChoiceTests.S24340_`.
- **[S-24341]** **A colour is picked for the mode in sight** (`ColourPair.With`). The other mode follows it until it is given a
  colour of its own there: a card, an item, a text or a border the same hue with its lightness mirrored (cream by day, a dark
  brown by night), an accent the same colour. A default colour clears both. Tests `ReadableColourTests.S24341_`.
- **[S-24342]** **Text always reads** (`ReadableColour`): the text at 4.5:1 or better on every card and every
  item, in both modes, in every state of an item. The colour is drawn as it was picked and the text on it is what follows ([S-24885]); only a colour
  neither the light nor the dark text reads on at that strength is drawn darker or lighter in its own hue, as far as it takes; what is stored stays the colour picked. Not covered: words straight on the wallpaper (a transparent card), and the glass, which has
  its own guard ([S-2134]). Tests `ReadableColourTests.S24342_`: every style in both modes over a black and a white wallpaper,
  and colours round the whole wheel.
- **[S-24885]** **A card's text follows its fill, not the mode** (owner, 2026-12-31: "when i change the card color to black in light mode it still almost shows white. why? fix that. but fix it
  wholistically"). Every picked colour was moved until the mode's own text read on it, so black in light mode came out nearly white. Now `ReadableColour.Ground` says for a fill, its opacity and what
  is under it which text reads on it, light or dark (`CardFill.Dark`), and the whole card is drawn in that theme: its text, icons, item fills, controls and marks (`InkScope`, the one place an element's theme is set). An item with
  a colour of its own does the same over its card (`ItemLook.On`), the view bar for its own fill, a card with a picture for what stands over the picture. A card in the default colour, and what stands on the
  wallpaper, is in the mode's. Tests `ReadableColourTests.S24885_`.
- **[S-24343]** **Item text of one's own reads too**: there the item keeps its colour and the text is what moves, against the
  item's fill over its card. A fence's names are the desktop's and stay as picked. Tests `ReadableColourTests.S24343_`.
- **[S-24344]** **The accent stands out**: at 3:1 or better from the app-wide card in both modes, moved in lightness where it does
  not (`DesignLook.Accent`). Tests `ReadableColourTests.S24344_`.
- **[S-24350]** **Themia's own card at an opacity of the user's own** is stored as its two neutrals (`DesignLook.NeutralCards`) and is
  still that card: its colour follows the mode and it takes the accent and the frost as at its default opacity. Test
  `ReadableColourTests.S24350_`.
- **[S-24345]** **No style sets the mode** (12 of 15 did, and Themia stopped following Windows with them): it follows Windows
  until the user picks Light or Dark, every style stands in both, and another mode is no custom look ([S-833]). Test
  `ReadableColourTests.S24345_`.
- **[S-2124]** **No card, no glass** (found live 2026-11-15): a card whose own fill is Transparent (a desktop icon,
  a widget set to no background) wears none of the glass's layers (`LiquidGlass.Wears`): no glow, lens, rim or
  lift; it stays bare as in every other style. Test `LiquidGlassTests.S2124_`.
- **[S-17251]** **Two appearances, Card and Transparent** (owner, 2026-12-06: *"also add different appearances, one should be
  as we have it at the moment, the card one, and then there should be a new one, transparent one."*): the styles list
  **Transparent** right after Themia's card: no card fill and no item fill (both Transparent), no border, the system's theme
  and accent, radius 8, no blur. It is a style like the others (`DesignPresets`), one write, Custom once anything is changed.
  Test `DesignEngineTests.S17251_`.
- **[S-17250]** **A transparent card gives no side padding** (owner, same day: *"with the transparent one there should also be
  no padding in between the items and the border. so that the text aligns with the border basically."*): a card that draws
  nothing (its effective background Transparent and no picture, `WidgetCard.DrawsSurface` false, the style's or the widget's
  own) takes back the inset its view keeps at its sides (negative margins, the card clipping what stands past its edge),
  so the content's words and an item's lead stand on the card's left and right edges; a list already stands on the top edge and
  runs to the foot (`ListEdge`, `ItemSize`), a face's top and foot go with its sides ([S-20055]). Sizing is unchanged: the content gets the inset's room. `CardContent.Margins`,
  `DesignEngineTests.S17250_`.
- **[S-20055]** **A transparent widget has no padding at all** (owner, 2026-12-22, WR-127: *"the clock widget does not respect the
  no padding rule when showing with transparent background yet"*): what its content keeps is one value, `ContentInset` (side,
  top, foot), and the card takes exactly that back: a kind's sides (`ContentInset.Rows`) unless its view says otherwise. A view says it with `IWidgetInset` (a face all round, `ContentInset.Face`); one whose fill reaches the card's edges (`IWidgetCorners`) and says
  nothing keeps none. Until then such a view counted as having none though its face stood 12 in, which was the clock's, every
  single metric's, text's and icon's padding. A row keeps the room over and under its line, which is the row's height, not
  padding. Tests `DesignEngineTests.S17250_`.
- **[S-20056]** **A graph stays edge to edge**: on a transparent card the plot keeps the card's box, both ends whole,
  and only the words over it move out to the edges. Such a view is told what it stands on (`IWidgetGroundAware`).
- **[S-20057]** **A transparent widget is not cut to a card's corners**: its clip is the inner parts' radius (4) at most, so a tile or a
  digit in its corner is whole; a desktop icon's stays none ([S-11880]). Test `CardPaintTests.S11880_`.
- **[S-2123]** **Liquid glass**, Apple's as iOS 26 and macOS 26 ship it (the regular variant, for widgets; HIG
  "Materials > Liquid Glass", WWDC25 "Meet Liquid Glass"), a material (`DesignState.Material`, `CardMaterial`;
  Appearance > Cards > Material, and the style of that name: the system's theme, frosted, no border, radius 24, gap
  12). Redrawn 2026-11-15 (owner: "the liquid glass style here seems to look very old and outdated ... for liquid glass
  style it should treat the widgets inside a group as one"): clear, a crisp edge, no sheen over the surface. Its values
  are Core's (`LiquidGlass.Light`, `.Dark`), drawn by the card (`WidgetCard.Glass`) in layers bottom up: the **lift**
  (black rings round the glass, `LiquidGlass.LiftRings`: 10 rings out to 36 DIPs, 10 down, darkening the edge by 10 %
  light / 24 % dark and falling off as (1 - d/36)^2, the look tokens' defaults [S-2132]; plain shapes, drawn alike live and in pictures, where a
  composition shadow came out as a hard box; only while the frost covers the glass), the **frost** ([S-2110]), the
  **tint** (over a Default background white in light, `#1C1C1E` in dark, from 16 % / 24 % up to 66 % / 74 % (the look tokens', [S-2132]): the least
  at which the theme's ink at the primary text level reads at 4.5:1 and at the secondary at 3:1 ([S-2134]) over the blurred wallpaper under the whole glass shape,
  `LiquidGlass.TintOpacity` over the backdrop's light grid, `Backdrop.LightUnder`, again as it moves; a colour of the
  user's stays theirs), the **glow** (white falling in at the top edge, 22 DIPs deep: 16 % > 5 % at 35 % > 0 light,
  9 / 3 / 0 dark), the **lens** (the refraction band inside the rim: three 2-DIP bands from the rim in at 34 / 18 / 8 %
  of a profile down the glass, 80 % at the top, 40 % at 12 %, 16 % at the middle, 34 % at 88 %, 66 % at the foot
  light; 60 / 26 / 10 / 22 / 46 dark), the content, the **dividers** and the **rim** (the 1-DIP border, white down the
  glass: 92 % at the top, 58 % at 6 %, 16 % at 30 %, 8 % at 55 %, 24 % at 90 %, 62 % at the foot light;
  56 / 34 / 10 / 5 / 13 / 36 dark). **Touching cards are one glass shape** (`CardJoins.Bodies`): cards whose
  painted boxes meet, and every card they meet in turn, are one body; the rim, glow and lens run down the body's height (absolute gradients from each
  card's offset in it), the tint is measured over the body's area, the lens and the lift stop at a side a joined card
  covers, and each pair of cards that meet gets one hairline divider on the upper or left card (black / white at the divider token's 10 %, 14 DIPs short of the body's outer edge, running on to a T inside). Approximated: the lensing is stepped bands
  of light, not a sampled bend of what lies behind; the light is fixed above, not the device's tilt; the blur is the
  display's one frost; continuous corners are circular arcs; the light/dark adaptation is the tint's amount over the
  theme's own glass. Tests `LiquidGlassTests.S2123_`.
- **[S-2130]** **The look tokens** (owner 2026-11-15: "the glassy macos look ... only shows it basically for the border
  but the rest looks the same ... extend the design tokens that can be changed so that the widget look can be made more
  similar to macos"): `DesignState.Tokens`, a `LookTokens`, every axis of a card's look past its fill, border and font,
  after macOS 26's widgets (HIG Materials, vibrancy, widget anatomy). One table (`LookTokens.Numbers`: key, range, step,
  default) drives the settings, `--design`, load validation and the tests; a number out of range is held to it, one
  not finite is its default, an enum that is not one its default, loudly (`LookTokens.Repair`). The file names only the
  tokens a look changed (`LookTokensJson`; a fresh set is left out, as Material is while Solid); a token of the wrong
  kind reads as its default, logged, and an unknown key is skipped. **A fresh set draws every style but Liquid glass
  exactly as before** (Windows' frost, text, type and fills, no dividers; the glass's tokens matter only on glass and
  their defaults are its own). The pure half is `LookRules` and `LiquidGlass.For(dark, tokens, accent)`; the widgets
  get them through the family (`FamilyLook`, the widgets' own brushes [S-2134]) and the item layer, never per widget.
  Tests `LookTokensTests`.

  | token | range | default | drives |
  |---|---|---|---|
  | rendering | FullColour, Tinted, Monochrome | FullColour | [S-2133] the accent and data colours |
  | frostBlur | 0..80 px | 40 | [S-2131] the backdrop's blur (sigma, display px) |
  | frostSaturation | 0..2 | 1 | [S-2131] the backdrop's saturation |
  | frostBrightness | -0.3..0.3 | 0 | [S-2131] the backdrop toward white or black |
  | accentTint | 0..0.6 | 0 | [S-2133] the accent's share of a default card or the glass's tint |
  | grain | 0..0.12 | 0 | [S-2140] a fine grain over the material |
  | glassTintLightMin/Max | 0..1 | 0.16 / 0.66 | [S-2132] light glass's clearest and most clouded tint |
  | glassTintDarkMin/Max | 0..1 | 0.24 / 0.74 | [S-2132] dark glass's |
  | glowStrength, lensStrength | 0..2 | 1 | [S-2132] the top glow, the lens band (times the theme's) |
  | rimWidth | 0..3 px | 1 | [S-2132] the rim |
  | rimStrength | 0..2 | 1 | [S-2132] the rim's light (times the theme's) |
  | shadowRadius, shadowOffset | 0..80, 0..40 px | 36, 10 | [S-2132] the lift's reach and drop |
  | shadowStrength | 0..2 | 1 | [S-2132] the lift's darkness (times the theme's) |
  | vibrancy | 0..1 | 0 | [S-2134] Windows' text levels toward the label tokens |
  | labelPrimary, -Secondary, -Tertiary, -Quaternary | 0.5, 0.2, 0.1, 0.05 to 1 | 0.88, 0.6, 0.4, 0.24 | [S-2134] each level's ink opacity |
  | headerWeight, readoutWeight, bodyWeight | Light..Bold | Semibold, Semibold, Regular | [S-2135] |
  | trackingLarge, trackingSmall | -60..40, -30..30 (thousandths of an em) | 0, 0 | [S-2136] |
  | tabularNumerals | on, off | off | [S-2136] |
  | headerTone, headerCase | Secondary, Primary; AsWritten, Upper | Secondary, AsWritten | [S-2137] |
  | innerSurface | Theme, Vibrant | Theme | [S-2138] |
  | innerFill, innerHover, innerSelected | 0..0.4 | 0.08, 0.06, 0.12 | [S-2138] a vibrant item's ink |
  | trackOpacity | 0..0.5 | 0.12 | [S-2138] a vibrant track's ink |
  | rowDividers | None, Hairline, Inset | None | [S-2139] |
  | dividerOpacity | 0..0.4 | 0.1 | [S-2139] a glass body's dividers |
- **[S-2131]** **The frost** is made with the design's tokens (`LookRules.Frost`, `DesignApplier.Frost`): the box radius
  whose three passes at the picture's 1/12 scale come nearest a Gaussian of `frostBlur` display pixels (40 is radius 3,
  the frost Themia always had), then each pixel moved from its Rec. 709 grey by `frostSaturation` and toward white or
  black by `frostBrightness` (`LookRules.Treat`); the backdrops are made again only when the frost changes
  (`DesignApplier.FrostChanged`). It is every frosted card's, any style's.
- **[S-2132]** **The glass's tokens** (`LiquidGlass.For(dark, tokens, accent)`): the tint per theme between its clearest
  and most clouded (the clearer of the two is the least), the glow, lens and rim at their strengths (an alpha never past
  1), the rim's width, the lift's reach, drop and darkness, and a group divider's opacity; the stops' places and the
  corners are the theme's. A fresh set is the theme's base glass.
- **[S-2133]** **The accent in the card and the rendering mode**, after macOS's widget rendering modes: `accentTint`
  mixes the accent into a Default solid card's colour and the glass's tint (`LookRules.AccentShare`; at least 30 % in the
  tinted mode). `rendering`: full colour; **tinted**, every data colour (`Family.Data`) in the accent's hue and
  saturation at its own lightness; **monochrome**, the widgets' accent and every data colour their own grey (the same
  relative luminance), as macOS draws a widget the desktop is not focused on (`LookRules.Tone`). The widgets' accent
  brush and the data brushes are recoloured in place (`Family.Retone`); Windows' own accent (the shell's, a control
  template's) is untouched.
- **[S-2134]** **Vibrant text levels.** The roles the tokens recolour (the four text levels, a track, the accent and the
  text on it) are the widgets' own brushes (`ColourRoles.WidgetKey`, the `Themia.Family/` prefix before the theme
  resource; `Family.Brush` hands them out), so the tokens reach the widgets and never the shell's pages, which draw
  Windows' brushes by their plain keys. A level is the theme's ink (white in dark, black in light) at Windows' own alpha
  moved toward its label token by `vibrancy` (`LookRules.Label`); at no vibrancy exactly Windows'. Text on an item takes
  the same levels (`ItemPalette`), a colour of the user's own stays theirs ([S-6540]). **Contrast guard:** the glass's
  tint rises until the ink at the primary level reads at 4.5:1 and at the secondary at 3:1 over the backdrop
  (`LiquidGlass.TintOpacity(look, dark, behind, primary, secondary)`, rounded up to the hundredth); Liquid glass's own
  tokens reach both over every backdrop in both themes (`S2134_`).
- **[S-2135]** **Weight per role** (`TypeLook.WeightOf`, `FamilyLook.Type`): a regular step (a row, a caption, a unit, a
  line under a value) the body weight, a strong one that is a number the readout weight, any other strong one (the
  header's name, a day, the emphasised row) the header weight ([S-24184]). `Family.Step` and `Family.Run` draw it
  and remember the text, so a change restyles what stands (`Family.Restyle`).
- **[S-24184]** **The number weight is the numbers', whatever their size** (owner, 2026-12-26: "number weight does not apply
  correctly i think"): a strong text is a number where it begins with one, after a sign, a currency or "AM", and holds units but no
  word ("84", "10:42 AM", "3h 41m", "60 of 60", "--"; `FigureText`, in every language); "Saturday", "December 2026" and "5 open"
  are words. Until then the size decided, from 28 up: every reading in a title bar, a row or a small card kept the title weight, and
  a large weekday took the numbers'. A text is judged by what it says where it is drawn and where it is measured (`Family.Step`,
  `Run`, `Say`, `Weigh`), without the runs in a weight of their own (a unit). A title's name is never a number (`Family.Name`).
  Numbers in regular text (a row's values, hours under a graph) are the body's. Tests `FigureTextTests`,
  `--check type-tokens`.
- **[S-2136]** **Tracking and figures**: the letter spacing (thousandths of an em, XAML's `CharacterSpacing`) is the
  small token up to 14 and the large one from 28, in a straight line between (SF's own table tightens as the size
  grows); `tabularNumerals` sets tabular figures on every family text.
- **[S-24180]** **Figures of one width off again** sets the font's own figures (`FontNumeralAlignment.Normal`), never clears the
  value: WinUI refuses to clear `Typography.NumeralAlignment` once it was set (E_INVALIDARG), which ended Themia and kept every later
  change of the appearance from being applied (owner, 2026-12-26). `--check type-tokens`, a live card of every kind.
- **[S-24181]** **A change of the type reaches every text on screen, and only those** (`LiveTable`, `Family.Remember`): a text keeps
  its step as long as it is drawn, also one no view holds in a field, and one that is gone is not touched (WinUI throws there, and the
  texts after it kept the old look). Tests `LiveTableTests`, `--check type-tokens`.
- **[S-2138]** **Inner surfaces**: `innerSurface` Theme keeps Windows' item fills ([S-6514]); Vibrant fills a Default
  layer's items with the theme's ink at a whisper, macOS's quaternary fill, a nested glass that takes its colour from
  what lies behind (`LookRules.Inner`, `ItemLook.Ink(..., tokens)`): a row clear at rest, lit by `innerHover` and
  `innerSelected`; a tile or chip on `innerFill` with those added; a track on `trackOpacity`, the widgets' track role
  too (a meter's rail, a ring's track); a disabled item at half its rest. A transparent layer's lit rows are vibrant
  too; a colour of the user's own stays theirs.
- **[S-2139]** **Row dividers** (`FamilyLook.Rows`, `RowBlock`): none (the family's own), a hairline across the row from
  inset to inset, or one from the text edge (iOS's and macOS's inset separator), in the track's role, at the row's top
  edge over every row but the first of its list: inside the row's height, so no size changes ([S-20495]). `dividerOpacity` is a
  glass body's dividers' ([S-2123]).
- **[S-20495]** **Row dividers reach every list of rows** (WR-136): one rule (`RowDividers`) and one drawing (`RowRule`) for the
  kit's rows (`RowBlock`), the item base's list (`ItemList`), the file lists' rows and details (`ItemView.Divided`) and a row a kind draws itself (`RuledRow`: the forecast's days): between
  the rows of a List of any density and of a Table, over every row but the first the card shows (none under a table's column
  titles). From inset to inset, or from the row's own text: past its lead, a table's from its title column; a kit row with an
  item for its face the same. None in a Grid or a Horizontal list, nor where List items stand side by side ([S-16633]) or
  apart, each on a card of its own ([S-20054]); a table's rows touch on either ground and keep theirs. Laid over the row's
  padding, so no row's height or size changes. A fence's rows are the desktop's icons, each an item of its own, and have none.
  Tests `RowDividersTests`.
- **[S-20496]** **Row dividers is offered while a list draws rows** ([S-20350], `AppearanceReach.Rows`): always while the app-wide
  background is a card, which the next list wears; under a Transparent one only while some list has rows that touch (a table, a
  kit list, a list on a card of its own), else greyed, saying so.
- **[S-2140]** **Grain**: a fine, fixed grain (`LookRules.Grain`, a hash of each pixel's place: the same every run) over
  a painted card's material and under its content, at `grain`.
- **[S-2141]** **On the Appearance page's More** ([S-24355]): how the widgets' content is coloured, the accent in the cards, the three
  weights, digits of one width, the lines between rows, the look of rows and tiles and the empty part of bars. A slider's range and
  step are the token's; each row writes its token alone (`SettingsMenuTests.S2141_`). Every other token is its style's; the glass's
  tint moves as one ([S-24354]).
- **[S-2142]** `--design` takes every token by its key (`frostBlur=48,vibrancy=1,innerSurface=vibrant,rowDividers=inset`,
  a fraction may be a percentage), the enums by their names, `tabularNumerals` on|off, and `material` (solid|liquidGlass).
- **[S-2143]** **Liquid glass's tokens** (`DesignPresets.LiquidGlassTokens`; every other style a fresh set, so it looks
  as before): frostBlur 48, frostSaturation 1.6, frostBrightness 0.04, grain 0.02, vibrancy 1 (labels 0.88 / 0.6 / 0.4 /
  0.24), headerTone Primary, readoutWeight Regular, trackingLarge -24, trackingSmall -4, tabular figures, innerSurface
  Vibrant (0.08 / 0.06 / 0.12, track 0.12), rowDividers Inset; the glass's own at the tokens' defaults; full colour, no
  accent in the glass. Picking it writes a copy; a changed token is a custom look ([S-6483]).

- **[S-2120]** Blur behind widgets ([S-2110]) is a preset's: a frosted look and an opaque one differ.
- **[S-2121]** Each preset is one coherent look on the new base, and none draws a header band or an
  item pane of its own (`DesignPresets`, the set [S-2122]): a frosted preset is translucent and an opaque one
  blurs nothing; every item stays on its Fluent fills (a pane of its own made every card look striped).
- **[S-831]** Default is read from a fresh `DesignState`, so a fresh install reads as Default.
- **[S-832]** Applying a preset writes its fields in one mutation and leaves every other field alone.
- **[S-833]** The picker shows the matching preset, or Custom; only owned fields are compared, colours
  case-insensitively, numbers within 0.001.
- **[S-6483]** Picking a preset while the design reads as Custom first asks in Windows' dialog
  (the app's one "are you sure?", [S-3727]): "Replace your custom look?", naming the preset and what it
  replaces (colours, font, border, corners, spacing) and what stays (text size, widget scale,
  motion); Replace, or Cancel. Cancel, Escape or a closed dialog write nothing, and Style still says
  Custom. A design that is a preset is never asked about: nothing of the user's is lost. The rule is
  `DesignPresets.ReplacesCustomLook`.
- **[S-6510]** **Two layers.** The card's background ([S-823]) and the **item background** — what the things a widget draws inside its card are
  filled with — are apart: a widget whose card is None still shows its items on the item layer.
  The item background is a fill choice like the card's ([S-6560]), app-wide on the design
  (`DesignState.ItemBackground`). Its Default draws exactly the fills the widgets drew before it
  existed ([S-6514]).
- **[S-6512]** A widget may have an item background of its own (`WidgetInstance.ItemBackground`,
  Default = follows the app-wide one, [S-6562]), set on the properties panel ([S-6566]). It wins
  whole (`ItemLook.Effective`); a duplicated widget keeps a copy of it. A fence's Default is the desktop icon's look instead ([S-20214]). Each card owns
  one item palette (`Widgets/ItemPalette`) recoloured in place from its layer on every apply, so a
  widget's layer reaches its items and no other widget's, and nothing is rebuilt.
- **[S-6513]** One path for every item fill (`ItemFill.Paint`, `ItemFill.Button` for a button whose
  fills are template resources, `ItemFill.For` for many alike): an item says its role — **Row** (list
  rows, grid cells, crumbs, row buttons, a toggle's or power button's tile, the quote's
  commands), **Tile** (a round button's circle), **Chip** (calendar events and selected days, an
  empty year day, a flip clock's card), **Track** (meter bars, gauges, rings,
  the seek bar, signal bars, the sun's night bar, the year's days ahead)
  — and its state (Rest, Hover, Pressed, Selected, SelectedHover, Disabled), and the fill comes
  from its card's palette (`ItemLook.Ink`). With a colour every role rests on it at the layer's
  opacity; a state moves it toward the theme's contrast (white in dark, black in light): hover 8 %,
  pressed 4 %, selected 14 %, selected under the pointer 20 %; a track stands 20 % off it; disabled is
  the rest at half the opacity. Default is the Fluent fill as it is; Transparent is [S-6564]. A surface that
  is not an item (a list's scroll area, a whole view's hit area, a check ring) is `Fluent.Clear()`
  and never takes the layer.
- **[S-6514]** The default fills, by role (`ItemLook.ThemeKey`): Row `SubtleFillColorTransparent` / `Secondary` (hover,
  selected) / `Tertiary` (pressed, selected under the pointer); Tile `ControlFillColorDefault` / `Secondary` /
  `Tertiary` / `Disabled`; Chip `SubtleFillColorSecondary` / `Tertiary` (any lit state); Track
  `ControlStrongFillColorDefault` / `Disabled`.
- **[S-6515]** Presets own the item layer too ([S-830]). Every preset keeps the Fluent fills
  ([S-2121]: Glass's pane of its own striped its cards).
- **[S-6560]** **One fill choice** (`FillChoice`) for the widget background and the item background,
  app-wide (`DesignState.Background`, `DesignState.ItemBackground`) and per widget
  (`WidgetInstance.Background`, `WidgetInstance.ItemBackground`): **Default**, **Transparent**, or a
  **Colour** (a light and a dark one, [S-24340]) with an **opacity** 0..1, stored as `{ "kind": "Colour", "colours":
  { "light": "", "dark": "#1B2030" }, "opacity": 0.55 }` (the kind case-insensitively on read). Default app-wide is Themia's
  card ([S-2100]) and each item's own Fluent fill; on a widget it is "follow the app-wide one". A
  Default or Transparent choice keeps the colour and opacity last picked, so going back to a colour
  finds it; they draw nothing until then and never make two choices differ (`FillChoice.SameAs`).
  Translucent is gone: a colour with an opacity is the see-through card now.
- **[S-6561]** On load (`FillChoice.Repair`, loudly, app-wide and per widget): an unknown kind is
  Default; a colour choice whose colour is not one is Default; a colour is normalised; an opacity that
  is not a number is 100 % and the rest is clamped to 0..1. A missing choice is Default, silently.
- **[S-6562]** What is drawn (`FillChoice.Effective`): a widget's own choice unless it is Default,
  else the app-wide one — the background and the item background each on their own. [S-20052] A widget's fourth
  choice, Card, is the app-wide one too, but Themia's card where that is Transparent.
- **[S-6563]** The card paints its effective background (`DesignLook.Card` → `CardFill`): Default is
  Themia's card for the theme ([S-2100]), a colour that colour ([S-24342]) at its opacity, and
  Transparent nothing — no fill and no border ([S-824]); a colour at 0 % is not transparent and keeps
  its border. The header paints no copy of it ([S-2103]). The view bar reads the app-wide background
  unfrosted (it has no backdrop), never under 20 %.
- **[S-6564]** Items on a **Transparent** item background have no fill at rest, disabled or as a
  track; a lit item (under the pointer, pressed, selected) still takes the Row's subtle Fluent fill,
  so a list keeps answering the pointer and showing its selection. Default has no opacity of its own.
- **[S-6565]** Presets own both fills ([S-830]); the old colour + opacity pairs map onto a colour
  choice: Default is Default and Default; the others are [S-2121]'s colours.
  Applying one writes copies, never the preset's own objects.
- **[S-6568]** The widgets' fill is two settings of the Appearance page: how solid the cards are (Cards, [S-24351]) and their colour
  (More › Card colour, [S-24355]); the items' is one fill line (More › Item background, [S-3724]). Settings import names each
  fill's change in words ("Theme colour", "Transparent", "#1B2030, 55%", a colour of each mode said for each).
- **[S-6569]** Debug: `--design background=default|transparent|#RRGGBB[@percent]` and `items=…` set
  the app-wide fills of a render (`opacity=` and `itemOpacity=` their colours' opacity);
  `--render widget … --background <fill> --own-items <fill>` the cards' own.
- **[S-6590]** A widget's own **background image** (user request 2026-10-25; `WidgetInstance.BackgroundImage`,
  a picture file's full path, absent for none): it covers the whole card, header included, under the
  fills and the content, clipped to the card's corners, centred and cropped to fill it
  (`UniformToFill`, `WidgetCard.Image.cs`). It is decoded near the card's own size (twice its pixel
  width, 640 to 2560 pixels), off the design pass, and a load that lands after the path changed again
  is dropped. A file that is not there, cannot be read or is no picture Windows decodes draws the card
  without it and is logged; the path stays, so the picture is back with the file. Copied with the
  widget, undone with its background ([S-6566]). Debug: `--render widget … --background-image <path>`.
- **[S-6591]** The path rule (`BackgroundImage.IsImagePath`): full (a drive or a network share, never
  relative), at most 1024 characters, no character a path cannot hold, of a picture type Windows
  decodes (.png, .jpg, .jpeg, .jfif, .bmp, .gif, .tif, .tiff, .webp). A stored path that breaks it
  loads as no image, logged ([S-1900]'s validation, not a migration); whether the file exists is not
  asked at load.
- **[S-6592]** Over an image the widget's **Background** is a tint, not a card (`BackgroundImage.Over`):
  a colour of its own lies over the picture at its opacity (the way to keep text readable on a busy
  picture); Default paints nothing, so the picture is the card. A Transparent widget draws no picture ([S-20050]). The header strip
  follows the same rule. The border is the card's as it would be without the image.
- **[S-24839]** **A background image shows as much as the user says** (owner, 2026-12-31: "you should be able to make the background image of
  a widget less visible, e.g. more transparent or opaque"): **Image opacity**, a slider from 10 to 100 % on the widget's Appearance tab, there
  only while a selected widget has a picture on a card (`WidgetInstance.BackgroundImageOpacity`, 1 on every picture; `BackgroundImage.Opacity`
  keeps it on its steps). Less than whole, the card as it is without a picture is drawn under it (`BackgroundImage.Under`: its fill, and its
  frost or glass), so the picture fades into the card and never into the desktop; the text stands as it did. Set for every selected
  widget that has a picture, one undo step a drag; another picture keeps it, removing the picture ends it. Copied and exported with the widget.
  Tests `BackgroundImageTests.S24839_`, `QuickSetTests.S24839_`.
- **[S-24886]** **No picture settings where a picture cannot be seen** (owner, 2026-12-31: "when a card color is set the background image is ignored. then there should also not be a background
  setting if it is ignored anyways"; `BackgroundImage.Hidden`): while the card's colour lets nothing through, or the card is Transparent, the rows Background image and Image opacity are not on the tab. The picture is
  kept, and shows again once the colour is taken back or made see-through. Of several widgets the rows are there while one of them can show a picture. Tests `BackgroundImageTests.S24886_`.
- **[S-6593]** **Background image** on the widget's Appearance tab, after the colours: its row says the file's name (Mixed for widgets that
  differ) and sets it by its two buttons ([S-24838]). Both apply to every selected widget in one undo step (`QuickSet.SetBackgroundImage`; a
  path that breaks [S-6591] changes nothing).
- **[S-24838]** **A background image is chosen, replaced and removed in its row** (owner, 2026-12-31: "background image should be selectable
  directly without having the expand panel"; "removing and replacing the image should also not be in the expand panel but directly in the
  row"): one row for a widget's and a view's (`BackgroundImageRow`): the picture small, its file's name, **Choose an image…** (Windows' file
  picker, starting in Pictures, picture types only; `FolderBrowse.PickFileAsync`) and **Remove image**, there only while there is one
  ([S-20354]). Nothing opens. A widget's picture that cannot be shown says so as a view's does ([S-24434]). Tests
  `SettingsMenuTests.S20354_`, `ViewsMenuTests.S24433_`.
- **[S-24433]** **A view's own background image** (owner, 2026-12-26: "for every view you should be able to optionally set a background
  image"): `ViewState.BackgroundImage`, a picture file's full path, none by default. While a display shows the view, the surface draws the
  picture over the whole display, cropped to fill it and centred (Windows' Fill), under everything else: the cards, the icons, the edit
  grid. Windows' own wallpaper is never changed. The path keeps the widgets' rule ([S-6591], `ViewOps.SetBackgroundImage`, repaired
  loudly on load) and is copied with the view, exported, and one undo step. Set in the view's card ([S-2313]): the row **Background
  image** shows the picture small and its file's name, **Choose an image…** (the widgets' row, [S-24838]) and **Remove image** as its
  two buttons. A new view has none. The picture is content of the transparent surface (`DesktopWindow.Background.cs`), never its
  backdrop, which would turn the desktop black ([S-27]); nothing is drawn until it is read. The surface is cut to the work area
  ([S-851]), so a see-through taskbar goes on showing Windows' wallpaper, and so does a display whose widgets are paused ([S-24261]).
  Tests `ViewsMenuTests.S24433_`, `ViewIconLookTests.S24433_`; `--check view-background`.
- **[S-24434]** **A picture that cannot be shown** (gone, not readable, no picture): the desktop shows as Windows has it, the log says why, the
  choice stays, and its row says so under its name. Whether the file is there is asked again, off the UI thread, whenever the Views page
  is drawn (`PictureFiles`): back again, it is drawn again on every display that shows the view; one that did not decode is given
  another chance when it was written anew. Test `ViewsMenuTests.S24434_`.
- **[S-24435]** **The cards stand on what is drawn**: frost, glass, the light the glass reads, the Appearance preview and the gallery's well take
  the view's picture as they take Windows' ([S-2112]; `DesktopWindow.Backdrop`). Another picture, a view switched to with another or
  with none, fades in over the one before in the time of the user's view-change intro (at once with animations off), once it is read;
  the frost changes in the same frame, never before it. The intros' black lies over it ([S-1005]). In add-view mode it is away, as a new
  view has none ([S-24398]).
- **[S-24436]** **A picture is in memory once and only while a display shows it**: read at the display's own size in the wallpaper's strips
  ([S-24300]), one copy for every display of that size (`Backdrops.For(display, path)`), the gallery's well included. Its blurred copy
  takes the place of Windows' ([S-2118]). Both go when the last display that shows them switches away, pauses or closes
  (`Backdrops.LetGo`).
- **[S-20050]** **A widget stands on its card or on nothing** (owner, 2026-12-22, WR-126: *"into the styles for the clock you
  should add the possibility to select card or with the background as style. the same selector should actually be added to the
  other list widgets as well ... this setting should basically be added to all the widgets"*): `WidgetGround`, **Card** or
  **Transparent**. One state, not a second flag: it is read from the widget's fill (`WidgetGrounds.Of`). Transparent: its own
  fill is Transparent (a picture it has stays stored and is not drawn), or it is Default, has no picture and the app-wide one
  is Transparent ([S-17251]). Everything else is Card, a colour at 0 % too ([S-6563]). The card asks the same
  (`WidgetCard.DrawsSurface`). Tests `WidgetGroundTests.S20050_`.
- **[S-20051]** **Background, the first row of Appearance** ([S-25135]) on every widget's page, one or
  several, of one kind or many, added in one place (`SelectionPage.Ground`): Card or Transparent, Mixed while the selected
  widgets differ; a pick is one undo step for all of them (`QuickSet.SetGround`). No kind opts out: a desktop icon starts
  Transparent and may have a card, a gallery or a stream loses its border and corners. Transparent keeps the widget's colour and
  opacity in its fill, so Card gives them back; without one Card is Default, the app-wide card. Renders `select-<theme>-ground-*`.
  Tests `WidgetGroundTests.S20051_`.
- **[S-25135]** **Background stands on the Appearance tab, first** (owner, 2027-01-02: *"background card or transparent should actually
  go into style for all the widgets, then you can also properly hide or show the colors if they can get edited or not"*; before, on
  Layout, WR-140): every row it decides is under it on the same tab and follows at once. Transparent: Card colour, Background image
  and its opacity are not there, but for a list whose items stand on cards of their own ([S-20054]), which keeps Card colour. Card:
  they are back with what they held. Tests `WidgetGroundTests.S20064_`, `S25135_`.
- **[S-25136]** **No Layout tab with nothing on it**: a widget with one look that has no lines of its own and no alignment, and several
  widgets of different kinds of which none aligns, have none (`SelectionPage.LayoutLines`). Tests `EditBarLayoutTests.S2378_`, `S2379_`.
- **[S-25137]** Debug: `--check settings` tries every row of Appearance, the widget's own colours too, on both grounds;
  `--check colours` draws both, and draws again after each change on the widget's Layout tab: a colour still offered there that
  nothing is drawn in any more is a finding.
- **[S-20052]** **A card under the Transparent style**: Card, and Default picked as a card's colour, are stored as `FillKind.Card`
  where the app-wide fill is Transparent (`WidgetGrounds.CardFill`): Themia's own card then, the app-wide one as soon as that is
  a card again. Test `WidgetGroundTests.S20052_`.
- **[S-24356]** **A widget's Appearance tab speaks as the Appearance page does**: Card colour, Item background and Item text colour are
  the same words, picked in the same picker, each for the mode in sight with the other mode following ([S-24341]). A settings import
  names them the same way.
- **[S-20053]** **Appearance dresses the card there is**: its **Card colour** (Default or a colour; no Transparent,
  `FillChoiceOptions.AllowTransparent`) and **Background image** reach the widgets that have a card to dress and read those
  alone (`QuickSet.SetBackground`, `SetBackgroundImage`): a colour or a picture never gives a transparent widget a card. Tests
  `WidgetGroundTests.S20053_`.
- **[S-20064]** **A setting never does nothing** (owner, 2026-12-22, WR-136: *"when having the transparent style selected in the
  stock widget for example then you should also not have the ability to select the background color anymore"*, *"it should also not
  be shown / greyed out depending on what makes sense"*). One rule: a line whose deciding setting stands on another tab or card is
  greyed and says why ([S-2375]); one whose deciding setting stands above it in the same card is left out. The Appearance tab's
  lines are `SelectionPage.AppearanceLines`: under Background ([S-25135]) those that reach something. On a Transparent widget
  Background image is not there, nor Card colour, except on a list whose items stand apart ([S-20054]): there it colours the
  items' cards. Item background, Item text and Scale work on either ground. Several that differ: a line is there while it reaches one
  of them, shows the value of those it reaches and sets those alone. A line gone while it was open is shut. Renders `ground-stock-card`,
  `ground-stock-transparent`, `ground-list-transparent`, `ground-mixed`. Test, over every kind in every style:
  `WidgetGroundTests.S20064_`.
- **[S-20065]** **Neither choice undoes the other**: a colour picked for a Transparent list is kept in its Transparent fill
  (`WidgetGrounds.On`), so the list stays Transparent; Transparent keeps the colour and the picture a widget had, and Card gives
  them back. A widget that stood on a card for its picture alone, under an app-wide Transparent, keeps its card when the picture is
  removed. Tests `WidgetGroundTests.S20065_`.
- **[S-20066]** **The app-wide look of cards, with no card**: while the app-wide Background is Transparent and no widget paints a
  card (`WidgetGrounds.PaintsCards`: a card of its own, or its items'), Appearance greys Made of, Border and its width, colour and
  strength and Accent in the cards, each saying why; Blur behind widgets is left out. Corners stay: a transparent widget's clip still follows it up to 4 ([S-20057]). Tests
  `WidgetGroundTests.S20066_`, `SettingsMenuTests.S20066_`.
- **[S-6570]** Whether a kind **has items** (`ItemKinds.Has`): its view paints rows, tiles, chips or tracks through the
  item layer ([S-6513]). Sixteen kinds paint none (Alarm, Audio visualizer, Brightness, Exchange rates, Gallery, Music
  (its seek bar is the Controls slider's rail, G5), Next meeting, Notes, Quote, Rain next hour, Recycle bin, the screen
  time chart and donut, Stopwatch, Video stream, Volume); Stocks' holding and Weather now's readings are Rows, and the
  quote's commands left its body for the header (G3). Each widget's descriptor states it (`Traits.HasItems`, [S-6905])
  and it cannot drift: `ItemKindsHostTests` reads every view's source (and the shared parts it builds — the flip card,
  rings, meter bars — to the fixed point) and fails when a descriptor and what its view paints disagree either way.
- **[S-6540]** **Item text colour.** The item layer has a text colour too: the colour of the text and
  glyphs drawn on items (a light and a dark one, [S-24340]; none = the theme's text colours). App-wide on the design
  (`DesignState.ItemTextColours`) and per widget (`WidgetInstance.ItemTextColours`, none = follows the
  app-wide one). The user picks it; it is drawn so that it reads ([S-24343]).
- **[S-6541]** It resolves on its own, apart from the item background (`ItemLook.TextColour`): the
  widget's own, else the app-wide one, else the theme's. A widget with a background of its own and
  no text colour of its own takes the app-wide text colour, and the other way round; a fence's default is the
  desktop icon's name ([S-20215]). A stored value
  that is not a colour reads as empty.
- **[S-6542]** The Fluent hierarchy is kept (`ItemLook.TextInk`, `ItemTextTier`): without a colour each
  tier is its `TextFillColorPrimary/Secondary/Tertiary/Disabled`; with one, primary is the colour at
  full strength and the others the colour at Fluent's own alphas divided by its primary's (dark
  #C5, #87, #5D of #FF; light #9E, #72, #5C of #E4: 77/53/36 % and 69/50/40 %). The item opacity never
  fades the text.
- **[S-6543]** On load a text colour that is not one is empty (the default), loudly, app-wide and per
  widget (`ColourPair.Repaired`); a missing one is empty, silently.
- **[S-6545]** The Appearance page's More has **Item text colour** (a colour line,
  Theme colour as its default, the neutrals first). Presets own it and none sets one (Glass's dark
  items read with the dark theme's white text). Settings import names the change.
- **[S-6546]** **Where it reaches: what stands on an item.** One path: `ItemFill.Paint` of any role but
  Track makes the element an item, and every text, glyph and shape inside it drawn in a theme text
  colour (the four `TextFillColor*` tiers) is drawn in its card palette's text brush of that tier
  (`ItemPalette.Text`). A colour the view sets later is inked as it is set (a property-changed watch),
  new content when the item is painted again or loads; runs follow their text block. `ItemFill.Button`
  sets the button's foreground resources too. What is laid over an item without being inside it says
  so (`ItemFill.OnItem`: the round button's icon, a flip card's figures); an item that stops being one says so (`ItemFill.Release`: a toggle or power
  tile turned accent or critical, the round looks' tile). **Not reached:** the card's own text outside
  items (the header, hero readouts such as a clock face, a meter's figure, a day number on a clear
  calendar cell), tracks, and any colour that is not a theme text
  colour (accent, text on accent, status, event colours, the user's own).
- **[S-6547]** Debug: `--design itemText=#RRGGBB` sets the app-wide item text colour of a render;
  `--render widget … --own-items <fill> --own-item-text #RRGGBB` give the cards a layer and a text
  colour of their own, the per-widget override.
- **[S-24915]** **A widget has colours of its own** (owner, 2027-01-01: "let me customize the colors of every individual widget as well. for example
  the color of the bar chart, or even the colors of the segments. it should be customizable on a widget level"). A widget lists them in its descriptor
  (`WidgetDescriptor.Colours`, a `ColourSlot` each: the role its view draws the part in, and what that part is called there), as its config stands: a
  style without a graph has no graph's colour. A slot's default is its role's theme colour, so it follows the mode and the accent until it is set.
  Parts there are any number of (drives, devices, a processor's cores) share one colour and its levels. Never a slot: text and
  surfaces (Item text, Item background and Background are theirs), a mark that says something went wrong, and a colour that is the user's own
  data or a service's (a calendar's, an app's, a folder's). What stands on the wallpaper has none. Tests `WidgetColoursTests.S24915_`.
- **[S-24916]** They are part of the widget's own look (`ViewWidget.Colours`, each light and dark, by the slot's name), so a copy, a layout, every view it is
  on, an undo and a backup carry them. Nothing is written while none is set. A slot this build does not know or that is no pair of colours is left out and
  logged, a text that is no colour is repaired; the widget and its other colours stay. Tests `WidgetColoursTests.S24916_`.
- **[S-24917]** **No view knows of it**: a view asks for its role as ever (`Family.Brush`) and the card exchanges the brush (`InkScope`, `CardColours`,
  `DesignApplier.Worn`), on the desktop, in full screen and in the page's preview. A colour set is drawn as picked where it stands out from the card at 3:1,
  words at 4.5:1, else moved in lightness until it does; on no fill (the wallpaper, a picture alone) as picked. The rendering mode ([S-2133]) has its
  say over it. A colour of another style's slot is kept and not drawn. With none set a card draws what it always did and nothing is walked.
  A part that copies a colour instead of drawing with the brush asks again when told (`ICopiesInk`). Tests `WidgetColoursTests.S24917_`.
- **[S-24918]** What stands on an accent of a widget's own (a switched-on tile's words, today's number) is black or white, whichever reads there.
  Tests `WidgetColoursTests.S24918_`.
- **[S-24920]** Debug: `--check colours <out.txt> [--theme …] [--kinds a,b]` draws every kind in every style and state with each of its colours changed: a slot nothing
  draws, or a part that kept the theme's colour for one, is a finding; beside each it lists what the kind draws without a slot. The few slots no
  preview state shows are named there with why. `--render widget … --colours accent=#RRGGBB,critical=…` gives the cards colours of their own.
- **[S-24921]** A part is called the same everywhere (`CommonSlots`: Graph, Progress, Tight, Nearly full, Low). An air quality index names its bands as its scale does.
  Tests `WidgetColoursTests.S24921_`.
- **[S-837]** Tracks follow the control they stand for: a seek bar is a slider
  (`SliderTrackFill` = `ControlStrongFillColorDefault`, value `AccentFillColorDefault`, 4px), and so
  are the tracks that stand for a progress bar or ring (Pomodoro's ring). None uses the disabled fill, which reads
  as a control that is switched off. A habit's open dot and an empty heat cell are the family's
  track role ([S-6717], since G6).

## File icons in one tone (ICON-TINT)

- **[S-25015]** **All file icons in one colour** (owner's list of 2027-01-02, piece 7): Appearance, More, Icons: **Icon tint**, None by
  default, and under it while there is one **Tint strength**, 10 to 100 % (`DesignState.IconTint`, a `FillChoice`; its opacity is the strength). The
  rule is `IconTint.Apply`, pure: a pixel keeps its brightness and its transparency and goes on a line from black through the colour to
  white, so what was dark stays dark and the shape reads; the strength mixes that with the icon's own colours. One colour for light
  and dark. The user's own choice: no style sets or clears it. Tests `IconTintTests.S25015_`.
- **[S-25016]** **One widget's own**: a fence, a folder, recent files, a file query and the apps (`WidgetTraits.FileIcons`) have Icon tint on
  their Appearance tab: Default follows the app, None keeps the icons' own colours there, a colour is theirs. A fence's reaches the
  icons it holds (`FenceItemInk.Tint`), and one dragged out has the desktop's again. A desktop icon has no row of its own. Copy style
  carries it between widgets that show file icons. Tests `S25016_`.
- **[S-25017]** **Where it is drawn**: in the one icon slot (`IconSlot`), so on the desktop, in fences, file lists, a rolled-up title bar's icons, an
  app layout's small icons and the picture of a drag; and in Find icon's list. Icons of sites are decoded to pixels for it. **Never tinted**:
  a picture of what is in a file (a photo's or a video's thumbnail: its colours are what it is known by), a picture or an emoji the user gave an icon, the
  glyphs and tiles of drives and devices, and the mark a sync engine draws over an icon, whose colour is its meaning (the same icon
  asked with and without its overlay says which pixels they are, `IconTint.MarkOf`). The Recycle Bin is full or empty by its shape, which
  stays. Icons of apps in other widgets (the mixer, top processes) and in menus keep their colours. The plain icon is kept; the tinted copy is
  shared and held only while a slot shows it (`TintedIcons`), and a selection never asks for one. Tests `S25017_`. Renders
  `--render desktop --tint`, `drag-fence-looks-tint-dark|light`.
- **[S-25018]** Not in the file while it is off; one that is no colour is off. Test `S25018_`.

## Fading while nobody uses them (FADE-UNUSED)

- **[S-25019]** **Widgets and fences fade when they are not used** (owner's list of 2027-01-02, piece 10), off by default: after some seconds without the
  pointer a card is drawn at a part of its strength, so the wallpaper comes through. The rule is `IdleFade` (Core, pure): it is given the time and
  says when something is next due, so each display has one timer that ticks once, and none while all of them are faded, all are used, or the
  setting is off. It glides there in 600 ms, and is there at once where nothing moves ([S-24264]). Tests `IdleFadeTests.S25019_`.
- **[S-25020]** **What fades as one**: a widget, a fence with the icons it holds, cards that are joined ([S-2240]). A desktop icon that stands free never fades: it
  is part of the desktop, and a faded icon is a cut one ([S-5545]). Every other widget can be excepted: **Fade when not used**, Default or Never, on
  its Appearance tab while the app fades at all (`ViewWidget.NeverFades`; a fence's holds for its icons). Copy style carries it. Tests `S25020_`.
- **[S-25021]** **It is whole at once** when the pointer comes within 24 of it (`IdleFade.Reach`), a finger touches it, it has the keyboard or an icon in it is selected with
  the desktop's keys, in edit mode, while something is dragged over the display (a widget or an icon
  from another display too), while a view comes in, while the desktop is called up over the windows ([S-25085]), and while something in it asks for
  attention: an alarm rings, a phase waits for its answer, a figure or a list's first reading is in the caution or critical colour
  (`Attention`, said by the frames the kinds draw in). Its menu open, it stays. Its time starts again when the last of these ends. Tests `S25021_`.
- **[S-25022]** **Where it is set**: Appearance, More, When not used: Fade widgets, and while it is on Fade after (5 to 120 s, 10 by default) and Visible when faded
  (10 to 80 %, 40 by default). The user's own choice: no style sets or clears it. Not in the file while it is as it comes. Test `S25022_`.
- **[S-25023]** **In a contrast theme nothing fades.**
- **[S-25024]** Debug: `--check fade <out.txt>` runs it with the time it really takes on a real surface off-screen, with a picture of each state.

## Title bar (TITLE-LOOK)

One widget's title bar in a look of its own. Stored beside the widget's other looks (`ViewWidget`), in the file only where it is set. Core
`Model/TitleLook.cs`, `CardColours.Words`; the host tells the bar (`ITitleBar`, `TitleDress`, `WidgetCard.Title.cs`, `DesktopWindow.Titles.cs`), which
draws it (`Bases/Head/HeadView.Dress.cs`); no kind knows of it.

- **[S-25025]** **Title font**: the app's own font choices ([S-1723]) under **Default**, the font the card is in. The title alone is in it: what stands beside it
  (figures, the line's own words) stays in the card's. The title's room is measured in it, so nothing is cut that fits. A name that is no font's is
  repaired to Default, a font that is not installed is drawn in Windows' own and kept. No size: no widget has one, the app's text size is for all.
  A widget too small for its title bar says its name on its face, in the card's font and colour as the rest of it. Tests `S25025_`.
- **[S-25026]** **Title colour**: one for light and dark until each has its own, as a widget's own colours ([S-24917]): moved to 4.5:1 on what the card paints
  (`CardColours.Words`), as picked on the wallpaper or a picture, so on a transparent list too whose items have cards of their own ([S-20054]). The icon the person put before the title follows; the kind's own mark
  does not. Test `S25026_`.
- **[S-25027]** **Show buttons on hover**: the bar's buttons (search, back, sort, the chevron that rolls it up, start and pause) are seen only while the pointer is in
  the widget, a fence's icons with it, the widget has the keyboard, an icon in it is selected with the desktop's keys, its menu is open, or it
  asks for attention ([S-25021]). They keep their room and take a press: no title moves. A touch in the widget shows them, until 5 s after the finger
  left. An open search or rename keeps them. What says something is no button and stays: a figure, a problem's mark, an alarm's switch.
- **[S-25028]** **Who has them**: every widget whose title bar stands now, on a card or transparent, on its Appearance tab; the buttons' line where the kind has some
  (`WidgetTraits.TitleButtons`) or the widget rolls up. Copy style carries all three. Tests `TitleLookTests`.
- **[S-25029]** Debug: `--check titles <out.txt>` on a real surface off-screen: what is drawn, its contrast, who shows its buttons, that nothing moves; with pictures.

## Blur behind widgets (FROSTED)

A translucent card over a busy wallpaper is hard to read. Themia's surface is on the desktop layer,
so what lies behind a card is (almost) always the wallpaper: the card shows the wallpaper itself,
blurred, under its tint. Windows' Mica, done by hand.

- **[S-2110]** **Blur behind widgets** (`DesignState.BlurBehind`, on by default; ⚙ › Appearance ›
  More, a switch, `appearance/more/blur`; a preset's, [S-2120]): every
  card whose painted fill is translucent shows its display's blurred wallpaper under the fill, the
  header and the border, clipped to the card's rounded shape (`DesignLook.Frosts`). An opaque card, a
  bare one (Transparent, or a colour at 0 %) and one with a background image of its own ([S-6590])
  draw no blur. Settings import names the change.
- **[S-2111]** **Fallback, loudly correct.** Where no picture lies under the cards (the switch is off,
  Windows shows no picture Themia can read, the file cannot be read or decoded: logged) the default
  card draws without blur at a firmer opacity, 88 % in dark (in light it is solid either way, [S-24843]), so text stays readable over
  a wallpaper it cannot soften (`DesignLook.DefaultCardOpacity`). A solid colour desktop is a picture
  of that colour, so the cards frost over it (the same colour blended under the tint). **Detected:**
  the wallpaper file, its fit and the background colour per display, as `IDesktopWallpaper` reports
  them, and their changes. **Not detected:** a live-wallpaper program drawing over the desktop that
  Windows knows nothing of (the cards then show the static wallpaper Windows has under it), Windows
  Spotlight's picture where Windows reports no file, and a desktop window of another program between
  the wallpaper and Themia.
- **[S-2112]** The picture (`WallpaperPicture`, Core `Desktop/Wallpaper.cs`): the display's wallpaper as
  Windows shows it there, at 1/12 of its pixels per side (`WallpaperLayout.Downscale`,
  `PictureSize`), BGRA premultiplied and opaque. A solid colour is a picture of that colour
  (`WallpaperLayout.Solid`). Where it comes from is a seam, `IWallpaperSource`: per display (its bounds
  in virtual screen pixels) the picture already placed for it, or none, and a `Changed` event.
- **[S-2113]** Placement, value for value with Windows' `DESKTOP_WALLPAPER_POSITION` (`WallpaperFit`,
  `WallpaperLayout.Place`): **Fill** covers the display, centred and cropped; **Fit** fits inside it,
  centred, the background colour around; **Stretch** is the display's size; **Center** the image's own
  size, centred (cropped when larger); **Tile** repeats it at its own size from the display's top-left;
  **Span** fills the bounding box of every display and each shows its part. `Plan` brings the
  placement into the picture (one image size for every copy), `Compose` lays the image over the
  background colour there (its own transparency shows the colour) and never reads outside either buffer.
- **[S-2114]** A card shows the part of its display's picture that lies behind it
  (`WallpaperLayout.Part`): its rectangle on the display, in DIPs from the display's top-left, scaled
  from the display's DIP size to the picture's; it moves with the card by the same fraction.
- **[S-2115]** The blur (`BoxBlur`): box passes over the pixel buffer, rows then columns, radius 3 at
  1/12 scale, three passes (close to a Gaussian of about 40 display pixels). Integer arithmetic, so it
  is deterministic; an edge repeats its last pixel (no darkening toward the display's edge) and no read
  leaves the buffer, whatever the radius. No package, no Win2D.
- **[S-2116]** Windows' answer (`WindowsWallpaper`, `Interop/DesktopWallpaper.cs`): `IDesktopWallpaper`
  through a function-pointer vtable (Native AOT: no built-in COM interop, no reflection, no
  `GetActiveObject`), off the UI thread in its own apartment scope: the monitor whose `GetMonitorRECT`
  is the display's bounds, its `GetWallpaper`, `GetPosition` and `GetBackgroundColor`, and every
  monitor's rectangle for Span. Every interface pointer and returned string is released by a `using`.
  The file is decoded by Windows' codecs straight to its size in the picture (`WallpaperFile`, EXIF
  orientation respected, colour-managed to sRGB). A file that is missing, unreadable or not a picture
  is logged and means none ([S-2111]).
- **[S-2117]** Changes are heard, never polled: the command window raises `WallpaperChanged` on
  `WM_SETTINGCHANGE` with `SPI_SETDESKWALLPAPER` (a new wallpaper, a slideshow step) and on
  `WM_SYSCOLORCHANGE` (the colour); a display change (`DisplaysChanged`) counts too. Nothing escapes
  the window procedure.
- **[S-2118]** One picture per display, shared (`Backdrops`, `AppServices.Backdrops`, keyed by the display's bounds):
  built when its first card asks, and again only on a change (read, decode, place and blur off the UI thread; a newer
  change cancels an older load), so it costs nothing while nothing changes. A change drops the pictures no card watches
  any more (a display gone or moved). A card (`WidgetCard.Backdrop.cs`) draws it as an `Image` the display's DIP size
  inside its surface's rounded clip, moved by minus the card's place on its surface: a drag, a resize or a display
  change moves an offset (`Canvas.Left/Top` watched), never re-blurs. The frost is outside the content's scale
  ([S-850]); the fill, the header colour and the border lie over it.
- **[S-2119]** Debug renders: `--render widget … --wallpaper <image path>` draws the cards frosted over
  that picture, the page being the screen: the page shows the picture itself behind them (placed as
  Fill) unless `--transparent`. A renderer of its own uses the one entry point
  `RenderWallpaper.Use(path, screen)` (an `IDisposable`; the screen in DIPs, the cards' `Canvas.Left/Top`
  on it) and may await `RenderWallpaper.WhenLoaded()` before its shot; every render card host then
  reports that screen and its backdrop.

Not ported, on purpose: the original's preset preview tiles (a choice lists them, like every setting); the blur that tracked opacity (the blur behind widgets
is one switch, [S-2110]); the eyedropper (optional in the audit). Motion settings are WP9's.

## Cards that touch (JOIN)

Every card paints its whole cell ([S-11884]), so cards placed edge to edge touch, and **any two cards that
touch join** into one panel: round on the outside, square inside, no line between ([S-11870]) (owner,
2026-11-17: "the widgets should connect when the edges of them touch, right now they only connect when the
edges touch and they are grouped together"). There are no groups ([S-2450]). A desktop icon never joins
([S-11880]). Joining is the cards' chrome only: a card's content is laid out the same joined or alone ([S-12483]).

- **[S-2240]** **When the cells of two cards touch along a side, they join** (`CardJoins.Outlines`, Core, pure:
  each card's box in, an outline per card out; owner, 2026-11-17). Two cards are joined on a side when that side
  of one lies on the opposite side of the other on the device lattice (each edge its whole device pixel at the cells'
  raster scale, `Lattice.Device`, [S-11893]) and they lie across each other along it by a pixel at least; cards that
  meet only at a corner do not. *(Until 2026-11-21 within half a device pixel, `CardJoins.Tolerance`: the same pairs
  for painted cells.)* There is no group and no other condition (from 2026-11-15 to 2026-11-17 only members of one
  group joined; that rule is gone with the groups, [S-2450]). Only a card that takes part in joins does
  (`CardJoins.Joins`): one whose background is not Transparent, or that has a picture of its own ([S-6590]), and
  whose kind is a card (not `WidgetTraits.NeverJoins`, [S-11880]: a desktop icon never joins); a bare widget, a
  hidden one ([S-873]) and one being dragged ([S-2244]) join nothing. The rule takes no radius and no border: two
  cards of different looks join by the same geometry, each drawing its own radius. Tests
  `CardJoinsTests.S2240_regression_ungrouped_cards_that_touch_join`,
  `CardPaintTests.S2240_regression_cards_placed_border_to_border_join_into_one_panel_with_no_group`.
- **[S-2241]** **Corners.** A card's corner is square when a joined neighbour covers it: on one of the
  two sides meeting there, a joined neighbour's span reaches that corner (within the tolerance).
  Otherwise it keeps the card's radius. A column of equal cards rounds only the top card's top
  corners and the bottom card's bottom ones; a narrow card on a wide one squares its lower corners while
  the wide one keeps the top corners the narrow one does not reach. The card's outline (`CardOutline`,
  physical sides; mirrored for a card laid out right to left) gives one corner radius per corner to
  everything that follows the card's shape (`WidgetCard.Join.cs`): the surface's clip (the frost, the
  fill, the view, a fault or setup overlay, hover and focus fills inside it), a background image, the
  header's own fill ([S-828]: its strip's outer corners, each only where the card's is round; a side
  strip maps its turned top corners onto the card's two on that edge), and a view whose own fill reaches the
  card's edge (`IWidgetCorners`, [S-11883]: a quick toggle's or a power button's tile). A surface with no round corner
  at all clips nothing in WinUI, so such a card clips its frost to its box itself (`ClipFrost`; only
  then, as a rectangle clip under a rounded one changes how the round corners are smoothed). Tests
  `CardJoinsTests.S2241_`.
- **[S-2243]** **The border's path** (`CardOutline.Stroke`, drawn by a `Path`, which replaced the
  `Rectangle`): half the stroke inside the card, a round corner an arc at the radius less that half, a
  square corner a point; all four sides drawn are one closed figure (a free card draws as before), a
  side left out breaks the path there, and the sides beside it run on to the card's edge so they meet
  the neighbour's line with no notch. Solid, dashed and dotted borders follow the rule alike; a dashed
  or dotted pattern starts again at each run's start, so two neighbours' dashes need not line up
  across a join. Tests `CardJoinsTests.S2243_`.
- **[S-2244]** **One path, live.** The desktop (`DesktopWindow.JoinCards`) and the scene renderer
  ([S-1076]) both call `WidgetCard.Join` over a surface's cards (each card's cell and its set; the rule gives
  each its outline, [S-2249]). The desktop joins again whenever the layout is applied: a relayout (a view
  switch, a design change such as a preset), a card hidden or shown, a move, a resize,
  a keyboard nudge. A card being resized is free, every corner round and its whole border, until it is
  dropped; the cards a drag carries (with the selection, once the drag has moved) are free of the cards
  standing still but stay joined among themselves, so a dragged block stays one panel ([S-2457]); their
  former neighbours get their corners back at once. Edit mode's selection outlines, handles, markers, ghosts and the snap
  guides keep their own shapes; so does an intro's cover while it plays ([S-1007]).
- **[S-2248]** **Neighbours are cells that meet** (`CardJoins.Meeting`, Core, pure). Two widgets are
  neighbours when their **cells** (the stored rect, painted whole, [S-04]) meet along a side: on the device lattice
  (`Lattice.Device`, [S-11893]: each edge its whole device pixel), a side of one on the opposite side of the other, the
  two across each other along it; a corner alone is no meeting. Every cell edge is put on a whole device pixel
  from a whole DIP (`GridGeometry.PaintedCell`, [S-11872]), so two edges are the same pixel or at least one
  whole pixel apart: one pixel apart or over is no meeting, at 100 % as at 125, 150 or 200 % and on a
  screen whose DIPs are fractional; the lattice's one tolerance only absorbs float noise. On the grid they meet on its
  line, and cards on one line share its pixel: every card stands on its display's lines ([S-11892]), so a seam's
  two ends and the edges along it are one pixel in both cards. Tests `CardPaintTests.S2248_`.
- **[S-2250]** **Inside the clip a layer is round all round or square** (`CardJoins.InsideRadius`,
  `WidgetCard.InsideCorners`). The surface's clip alone takes one radius a corner ([S-2241]). What is drawn inside
  it (the fill, the grain, the glass's glow, a background image, and the corners a view takes for its own fill,
  [S-11883]) takes the card's radius on all four corners when all four are round, and none on a joined card: the clip
  rounds it at the corners the card keeps. A filled layer with unequal corner radii is drawn only in part in a
  picture of the cards (`RenderTargetBitmap`: every render flag, the Store's scenes, the add page's and the gallery's
  pictures): a shade across the card fading out toward its joined sides, on every card of a joined panel that keeps
  one, two or three corners (found 2026-11-21 on the now-playing groups; the live desktop drew them whole). Tests
  `CardJoinsTests.S2250_`.
- **[S-2249]** **Touching cards are one connected panel** (`CardJoins.Paint`, the one path the desktop, the scenes
  and the add page's pictures take through `WidgetCard.Join`). Every card paints its whole cell ([S-11884]); cards
  whose cells meet ([S-2248]) join ([S-2240], [S-2241]) with no line between ([S-11870]): square inner corners,
  one outer outline, round outside. Placing, moving or resizing a card so it meets another joins them at once;
  moving it away parts them, each round all round again. A card that takes no part in joins (an icon, a bare
  widget) beside a panel keeps all four corners, and the panel's corner over it stays round. A card being dragged
  away (another set, [S-2457]) or resized ([S-2244]) is free until it lands; a dragged selection stays one panel
  among itself. A resize of one card changes that card's cell alone. Touching cards of any
  sizes (a 2 × 2 block of small toggles against a row of large ones) are one body because their edges are one stored
  edge, a grid line ([S-11892]); two edges a fraction of a DIP apart rounded to pixels a pixel apart, one corner
  round and one square at the seam. Tests `CardPaintTests.S2249_`, `OnTheLinesTests.S11892_`.
- **[S-11884]** **No gap between widgets** (owner, 2026-11-15: "the padding of the widgets should also be removed, the
  space between widgets will only come from how you place them now"): a card paints its whole cell, on the grid's
  lines. There is no gap setting, no gap in a preset, in `--design` or a scene's
  design text (`gap=` is refused as an unknown key) and no `widgetGapPx` in a state file; sizing (`SizeFit`, `GridFit`,
  `PlacementSizes`, `ReadyMadeGroups.Laid`, a desktop icon's box) adds nothing round a card. Space between widgets is
  where they are placed. Ready-made groups stay connected ([S-2249]). Tests `CardPaintTests.S2240_S11884_`,
  `CardJoinsTests.S2240_S11884_`, `GridFitTests.S11807_the_content_scale_is_inside_the_whole_cells`.
- **[S-11880]** **A desktop icon is no card** (owner, 2026-11-15: "the desktop icons have two rounded and two
  normal corners, this should not be"): its kind states `WidgetTraits.NeverJoins`, so it never joins the
  icons it touches on the widget grid ([S-11875]) nor is it a glass body (`CardJoins.Joins`), and on no card
  its card's surface is not clipped to a card's corners (`CardJoins.ClipRadius`): the highlight, which fills
  the cell's width from its top, kept the card's 8-DIP corners at the top and its own 2 at the bottom; now
  all four are `SelectionLook.DesktopIcon`'s. Given a card of its own it is clipped as any card, and still
  never joins. Tests `CardPaintTests.S11880_`, the module's `S9515_`.
- **[S-12483]** **A join is chrome, never layout** (owner, 2026-11-17: "the widgets now change their internal layout
  when connecting to other widgets. this should not be done"). A widget's content is laid out the same whether a card
  joins it or not: the card gives its view the family's inset at the top (none for a view that owns its top edge,
  `CardContent.TopInset`, [S-5700]) and nothing else; the view keeps its sides and its foot ([S-12800]). Joining
  changes only the card: square inner corners ([S-2241]), one outline with no line at the seam ([S-11870]), one glass
  body in Liquid glass ([S-2123]). There is no word from the card to its view about its joins (no `JoinedSides`,
  `IWidgetJoins`, `ApplyJoins`). Stacked widgets still sit flush card to card: the one-inset rule leaves no extra band
  ([S-12800]). Test `CardContentTests.S12483_a_cards_content_box_is_the_same_joined_and_alone` (also a guard: no source
  names those types).
- **[S-12800]** **One inset, no extra band** (owner, 2026-11-17: "the widgets should be designed in a way from the top
  to bottom and left and right that there is no additional spacing so that they nicely fill the whole contents. for
  example the graph widgets right now have a little bit too much spacing on the top and bottom so that they do not
  nicely tie together when stacked"). A widget's content stands one family inset (12) from the card's edge on every
  free side and reaches it (a list's first and last text too, [S-12807]): the card gives the top ([S-5700]), the view
  keeps the sides and the foot, never a second inset over the top or a margin round the whole; a graph's plot is the
  whole card and its words keep the inset over it ([S-6754]). Joined or not, the content is the same ([S-12483]). A
  reading block is centred in what its sizing counted (Weather now's sat 6 off its middle), and a sizing counts every
  line its view holds. Kept on purpose: a grid of cells keeps its foot inside the inset for the cells' marks (the
  folder's grid and icons, the contacts' grid); a list keeps the rows its config states, so fewer items than rows leave
  the rest empty ([S-11800]: content decides the size, never the items now). Tests `CardContentTests`, the stock's
  `S11161_`; renders `--render recipe` of every group.
- **[S-12801]** **A widget names no context** (owner, 2026-11-17: "the small widgets like the weather graph ones all
  show the location, but with that in a group the location would be shown x times for all the widgets. this should not
  be. stuff like that should be removed as a user would just put the location in the header"). Nothing in a widget's
  content names what a Header widget over its group says once: the place or city, the account, the device, host or
  adapter, a list's, calendar's, feed's or folder's name as a title, the kind's own name ("Temperature", "UV index",
  "Air quality"), a window's name ("Last 7 days"). **What a reading is** stays readable in a group without words: **the
  kind's glyph leads the reading**, one rule for the meters ([S-1187]; the gauge excepted by the owner, 2026-12-09,
  WR-33: "for gauge i like name under arc, but the arc should actually go over the name as well if the space allows
  it": its kind's name under the value, no glyph, [S-17860]) and the graphs (the top line: [glyph 16] 8 [the reading,
  BodyStrong] 8 [a measure the kind offers a choice of, Body secondary: the air graph's "PM2.5 µg/m³"]). Data a single
  widget needs stays: a world clock's city, the weather summary's ([S-24910]), a stock's symbol, a countdown's or an alarm's own name, the names in a list
  of several (adapters, drives, apps), the calendar's period with its arrows, the folder's tool line (where its tools
  act), the volume's output (it follows the default device), the moon's month over its grid.
- **[S-12802]** **The Header widget names the place** ([S-9604]): it holds the shared place and shows its city after
  its title while it holds one (no Show the place switch since 2026-11-19); a ready-made group's header is placed with
  no place, so setting the group's place once ([S-11753]) names it there and nowhere else. Test
  `ReadyMadeGroupsTests.S12802_`.
- **[S-12804]** **A clock's and a date's face takes the largest step its card holds** (owner, 2026-11-17: "the clock widget does not stretch
  out to fill the space properly, there is way too much spacing in it"; 2026-11-19: "the clock widget has too big of a space at the top and
  bottom"): each style's plan ([S-21473], [S-21476]) chooses the largest of the family's steps, 136 at most, whose block fits, placed by its digits rather
  than their line's leading; it is never scaled to a size between two steps. One exception: a clock on a Transparent ground, fitted to its box ([S-21481]).
- **[S-12805]** **The date is a widget of its own** (owner, 2026-11-17: "the clock widget should not have a date
  style as this should be moved into its own widget"): the clock has no Date style, no date line and no Show date
  (`ClockStyle.Date`, `ClockSetting.Date`, `showDate` gone; its line says a city and how
  far it is); the **Date** widget (`src/Widgets/Themia.Widget.Date`, [S-10800]..[S-10804]) shows today, Written, as a
  calendar Page or in Numbers. The ready-made group My day places a Date joined under its clock.
  Tests the clock's `S6011_the_clock_has_no_date_style_and_no_date_line`, the Date module's.
- **[S-12806]** **A quick toggle or power button has no real minimum** (owner, 2026-11-17: "the buttons like the night
  mode toggle should be able to be smaller than they are now, they should not really have a smallest size at all";
  WR-14, 2026-11-19: "for the widgets that can scale there should basically be no lower limit except for one that makes
  sense so you can still see the widget"): its least box is every kind's ([S-20601]), down to its glyph alone; its
  faces are [S-21050]'s and [S-21051]'s.
- **[S-12807]** **A list's rows touch and fill the content** *(amended 2026-11-20 by [S-14810]: the rows touch at their
  one size from the card's top edge and the last is cut by its foot; they no longer grow to meet it)* (owner,
  2026-11-19: "the forecast widget still has space on the top and bottom of its items this should not be, the items
  should reach the top and bottom"; "the items still dont reach to the top and bottom. they still have a little / small
  gap. they should stretch if they dont reach all the way"; then, asked how: "Rows grow, touch"). Every list of rows (a
  facts atom's, the forecast's days, a meter's items, the sun's and moon's times, the kit's lists and the schedule, the
  details' lists, the clipboard, contacts, habits, mixer, Bluetooth, removable drives, notifications, up next, recent
  files, screen time's apps, the week planner's lines, the folder's list) lays its rows from the card's top edge to its
  foot edge ([S-12815]: under a tool line, a search box or column titles from under them), every row as tall as the
  room over the stated rows (whole pixels, the rest under the last), no gap between rows and no cap: the rows' hover
  bands touch one another and the card's edges; a row's texts and lead stay centred in it, so the first and last text
  stand about the inset from the card's edges. One rule, `ItemSize` (`Rows`, `Natural` before the box is measured); a
  list takes the pitch, its rows stacked with no spacing (`KitPlan.RowHeight`, `KitChecks.ListHeight(area)`). Fewer
  items than the config's rows leave the rest of those rows empty ([S-12800]). The add row ([S-3850], `AddFooterRow`)
  stands on the foot's inset under the rows. Under a search box or a table's column titles the rows' room starts under
  them. The folder's and the contacts' grids keep their foot inside the inset for their cells' marks ([S-12800]). Tests
  `ItemSizeTests.S12807_`, `KitTests.S12807_S14810_`, the modules' `S12450_`, `S12451_`, `S12452_`; renders `--render
  widget weatherHumidity|weatherForecast|rss|topProcesses|habitTracker --state sample --sizes range`.
- **[S-12810]** **The drive widget shows the drive's own icon** (owner, 2026-11-19: "the drive widget should show the
  windows drive icon. also add one for network drives / bake it into the same if possible"). The share leads with
  the icon Windows' This PC draws for that drive (the shell's own for its root: the Windows drive, a fixed disk, a
  USB stick, a mapped network drive), at the readout's line, asked of the host once per drive
  (`IWidgetHost.FileIcons`, the root as a system folder so the shell gives its own icon, not a plain folder's). A
  mapped network drive is a drive of the same widget ([S-4650]: its share, its space; disconnected it says
  "Disconnected network drive"). A bare UNC path without a letter is not a drive here yet.
- **[S-15165]** **A preview's drive is drawn with its kind's stock icon** (`DriveRules.StockIcon`, the shell's
  `SHGetStockIconInfo` through `IFileIcons.DriveIconAsync`): a mapped share, Explorer's red X on one it cannot reach, a
  stick, a fixed disk, a disc, a RAM disk; one of no known kind (not there) none, as the shell gives none. The shell's own icon of a letter this PC may not have changed from run to run (a
  plain fixed drive for the disconnected share in one render, the share's icon with a stray row over it in another, which
  the gap check read as ink 0.6 DIP over the icon's box). The sample's system drive keeps the shell's own icon of it.
- **[S-12811]** **Every facts list is one component** (owner, 2026-11-19: "the drive facts and similar widgets should
  also show their entries like the items"; then "they dont need to have an icon neccsarily, but they should reuse the
  same base"; "generally i feel like the widgets have to much variance in themselves. they should reuse more of the
  same components"). Every list of label and value lines (the CPU, GPU, memory, network, ping, battery and drive facts,
  a detail widget's facts, the weather and air facts, the stopwatch's laps) is drawn by one component: the family's
  fact rows ([S-6711]), the same anatomy, type, roles and band as the weather facts', filling the content, touching
  ([S-12807]), so they cannot drift apart. A glyph is the line's own and optional: a list whose lines carry one leads
  every row with it (the slot kept for a line without, so the columns line up), a list without has no lead (the system
  facts have none). The inventory of the other families and their outliers is the plan for the next ones (docs: none;
  renders `--render widget cpuSpeed|driveFree|weatherHumidity|stopwatch --state sample --sizes range`).
- **[S-12812]** **One section heading** (owner, 2026-11-19: "generally i feel like the widgets have to much variance in
  themselves. they should reuse more of the same components"). A heading inside a card over a section of rows (a day
  of the agenda and the schedule, a day of the week planner, a list's done group) is one kit part,
  `SectionHeading.Make`: one row of 28 stretched as its list's rows are, BodyStrong, secondary (primary for the
  current one: today), the row's side inset. The copies (`KitList.Checked`, the week planner) are one.
- **[S-12813]** **Missing data draws the default, never nothing** (owner, 2026-11-19: "even if there is no rain in the
  next two hours or even if there is no cpu data available it should show the default values in the graph and not just
  not show the graph. for both cases. also for other widgets"). A shared part never vanishes because its data is
  missing or zero: a meter or bar stands at 0, a readout says "--", a single metric keeps its row with its label and
  "--", drawn unavailable (`MetricRules.Pick`, [S-14602]); the state ("No data", "Not connected", "Set up") is only a
  caption or the tooltip over that visual, never in its place. A facts atom whose sheet is only a note keeps its rows
  ("--") and says the note as its tooltip; a list with no rows to draw (top processes, adapters) keeps its Status row.
  A one-reading widget without an answer (Weather now, Air quality, Exchange rate) keeps its readout, "--" disabled,
  the reason as its line under; Retry is the card menu's Refresh, and not set up stays the card's Set up row
  ([S-1862]). The graphs follow it in their own widgets. The air and weather facts keep their picked rows ("--", the
  reason their tooltip, where a status glyph would cover the first "--"); the forecast its days in its style, "--" and
  the unknown sky, the reason their tooltip; screen time its readout and the donut its ring's track, "--" while nothing
  records and "0m" for a period with none spent, the reason under it; music its face, the reason in the title's place
  and the transport disabled. A list with nothing to list (Bluetooth, removable drives, the screen time apps, habits,
  the mixer's sessions) keeps its one Status row on its top edge, its stated rows empty under it ([S-12800]); a
  picture's or a stream's (Gallery, Video stream) stands on its own top, the view owning the card's edge ([S-5700]). A
  placeholder's dashes ink lower than capitals: a readout showing one is placed by the ink it draws
  (`LineInk.Placeholder` without a meter). Brightness and volume without a display or device keep their readout, "--"
  disabled, the reason its line under, over the disabled slider; brightness draws the same before the displays are
  read. Tests: the modules' own.
- **[S-12814]** **A block has no band over its first ink or under its last** (owner, 2026-11-19: "the drive widget
  still has a fucking space at the top, maybe also at the bottom. make sure that this does not happen anywhere"): its
  first ink stands on the content's top and its last on the foot's inset where it fills the height, its parts always
  together. WR-12 (owner, 2026-11-19: "some widgets like the now playing scrubber changes text sizes when hovering over
  it with the mouse ... this should not be"): a face keeps its scale (`MeterFeed`'s `Hold`) while a pointer shows
  another text in it (a meter's reading showing a linked moment's value and time). A drive, a reading or a facts list
  without data draws its default ([S-12813]: the drive's "--", its reason under it and its empty bar), never a status
  line at the top of an empty card.
- **[S-14283]** **A Controls row's switch is drawn whole** (WR-7: the controls are the block's). The switch
  (`ControlsBlock.Switch`, the alarm's) stands at its template's own height, its track (20, `ControlsRules.SwitchTrack`)
  centred in it, and its ink is that track (`Ink`, as a slider's is its thumb), so the block's last ink is the
  track's foot. Before, the switch was held to the Controls row's 32 and the template cut its track's foot flat at
  every size. Renders `--render widget alarm --state sample|off|snoozed|ringing --sizes range`.
- **[S-12815]** **A list's first row stands on the card's top edge, and the gap check** (owner, 2026-11-19: "or the
  stick too. audit all the widgets and make sure that this shit does not happen anywhere. test this properly"; "no this
  is fine if it happens, but there should not be a space at the top"). A list whose rows are the first thing in its
  card stands the inset over its view's top (`ListEdge`), so its first row's band reaches the card's top edge and its
  text stands about the inset under it, the same in every list; its rows run touching at their size, the last cut by
  the card's foot edge ([S-14810], `ItemSize.Rows`: the view's height and the top inset; `KitChecks.ListHeight`).
  Under a tool line, a search box or column titles the rows start under them. A table's column titles are a band on the
  card's top edge as a row is (their Caption line with the inset over it in whole cells, 30 on the default grid), their
  words centred in it as a row's text, the first row right under it. A list keeps a place for every row its config
  states ([S-12800]): fewer items leave the room under the last empty, which is fine; a space at the top never is
  ([S-14810]). `scripts/gap-check.py` audits the ink ([S-12831] the checks).
- **[S-12830]** **Items are whole grid cells** *(amended 2026-11-20 by [S-14500]: the whole cells are an item's
  optimal, from which it stretches to fill the card; the kind's size no longer steps by them)* *(amended again
  2026-11-20 by [S-14810]: the whole cells are the item's one fixed size; the last item the card reaches is cut)*
  (owner, 2026-11-19: "items inside widgets should be designed in a way that they match the size of the grid on the
  desktop, for example they should be designed so that they are 3 blocks high or wide, that means that a widget that is
  10 blocks hight should not show 4 items because then the items would have an uneven size which i dont want. do this
  for all the widgets."; docs/WIDGET-RULES.md WR-6). Every repeated item (a list's row, a fact row, a day of a month)
  is a whole number of the desktop grid's cells along the axis it repeats, at least the cells its natural length takes
  (a row's 28: three), all alike; a view shows as many as its room holds at those sizes, never one squeezed in at less;
  never a cell above the first item or between two (WR-5), and since 2026-11-20 none left over under the last either:
  the items stretch to fill it ([S-14500]). The cell is the grid's pitch ([S-06b]: exactly 10 DIP,
  `GridGeometry.CellDip`, [S-19621]), in the card's content units: the card hands it to its view in `WidgetArea.Cell`
  and to any part under it (`IGridCellHost`, `ItemGrids.Of`); the one rule is `ItemSize` on an `ItemGrid`
  (`Rows`/`Reach`: the pitch and `RowReach.Shown`, the rows the room reaches). A kit list's natural is its rows at
  their optimal from the card's edge (`KitSizing`), an add row one row more. Tests `ItemSizeTests.S12830_`,
  `FixedItemTests.S14810_` (10 cells: three rows of three and a third of a fourth, never four of 2.5; the pitch follows
  the display), `KitTests`, `KitRowsTests`, the folder's and removable drives' pitch tests.
- **[S-12831]** **The item check, the layout dump and the pointer renders** (docs/WIDGET-RULES.md WR-1..WR-6, WR-12,
  WR-13). A render writes its cards' item boxes beside it (`--render widget … --layout-json <out.json>`, Debug,
  `ItemDump`): each card's box and grid pitch, every item (`ItemMark`: a family row, a list's row, a fact row, an add
  row, a month's day cell) as the box it shows in the card, grouped by the panel that lays it, and the ink outside every
  item. `scripts/item-check.py` judges them for every kind, every state, at the size matrix ([S-20606]) and its range: the items
  of a column reach the card's left and right edges (WR-3), touch along the axis they repeat (WR-2), the first stands
  on the card's top edge or right under what stands over it (WR-1, WR-5), all alike and at their fixed size (WR-6,
  [S-14813]: a family row's `o` in the dump), none cut but the last, by the card's foot or its viewport (WR-4; drawn
  cell by cell round the natural too, `--sizes steps`); it writes
  `items.json` and `items.md` and exits 1 on any finding. `scripts/gap-check.py` judges the ink against the card's
  edges: the band over the first ink and under the last at most the inset of that side ([S-20603]; the padding inside an item, WR-3) and the
  4 DIP the measure may be off by, but where the card's items stand on its top edge (their boxes are the item check's);
  beside the ink the same, but where the card's item boxes reach both its edges (a list's short titles leave the right
  band wide inside rows that span the card: the item check judges the boxes; owner, 2026-11-20, "you should choose what
  works");
  its one exemption is the owner's: a picture or a video filling the card. `--hover fx,fy` and `--pressed fx,fy` show
  the item (`PointerPreview`: what lights a row) or control under that point of every card as under the pointer, for
  WR-12 and WR-13 to be judged on renders.
- **[S-14300]** **The checks measure each card at its own box.** The layout dump gives every card's place in the
  picture (`x`, `y` in the page's DIPs, beside `w`, `h`), and `scripts/gap-check.py` crops each card there, pairing it
  with its own layout entry: it never finds cards by their alpha, which merged a size label over a card into its top
  rows and skipped a card under 20 px (a quick toggle's least, 10x10), so every later card was judged with the layout
  of the one before it (126 "centred face off centre" findings on tiles that were centred).
- **[S-14301]** **A reading fills one axis and stands centred on the other** (owner, 2026-11-20, asked whether a
  reading and its caption that fill the card's height but not its width, or the reverse, may stand centred like the
  clock or the widget should rearrange to fill: "Centred is fine"; docs/WIDGET-RULES.md, Exemptions). The room left on
  the other axis is shared alike on both sides, never put between its parts (WR-7). The gap check judges a card with no
  item and no plot whose ink reaches both edges of one axis (each band within the inset and the tolerance) by the other
  axis's two bands being alike (within the tolerance); a reading that reaches neither axis is still a finding, and
  lists, graphs and items are not relaxed. *Amended 2026-11-20* (a helper's reading of the owner's answer together with
  the alignment setting the owner built, [S-6580]..[S-6584]; not a rule of docs/WIDGET-RULES.md): across, a reading
  that fills the height stands where its card's alignment puts it. A kind that aligns in its style ([S-6581]) stands as
  its card's alignment says ([S-6583]): Center, its two side bands alike; Left, its left band within the inset and its
  right side free; Right, mirrored. Any other kind has no alignment to follow and stands centred, the owner's words.
  Down, a reading that fills the width is always centred. The layout dump writes each card's `align` (`ItemDump`:
  `ContentAlignment.Shown` where the kind aligns in its style, else `center`) and the check judges by it (`python
  scripts/gap-check.py --self-test` holds the cases). A tool line inks where its words and its buttons' glyphs are
  drawn (`ToolLine.Ink`, measured).
- **[S-14302]** **A mark over the content is no ink of the content's.** The sources' problem glyph (`KitStatus`, [S-7042],
  over the content's top end) stands over a reading, not in it: the layout dump writes each mark's box (`marks`) and the
  gap check leaves it out of the measure, as the item check leaves a status glyph over a row's value. Was: a stale
  quote's, rate's or weather's glyph at 16 from the top was read as the reading's first ink, so the reading centred under
  it was "off centre" (16 over, 237 under at 520x600).
- **[S-14303]** **A free field is judged by its box** (WR-1..WR-4 on the box, as a list's rows are, [S-12831]). A widget's
  free field holds what its person put in it where they put it: the note's editor (its text from the top as written, its
  room under the last line), the scratchpad's pad (its strokes where drawn). It is marked (`FieldMark`), the layout dump
  writes its box (`fields`), and the gap check judges the box: it runs from the card's left edge to its right (short of
  either is a finding) and is the card's sides; reaching the card's foot it is the foot, starting on the card's top the
  top; what stands over or under it (the note's bar, the pad's toolbar) is judged by its ink as any card's. The text or
  the strokes in it are not judged by their bands. The note's editor reaches the card's sides and foot, its words in the
  inset as its own padding (WR-3: "the inset is padding inside the item, never a margin round the items"; it stood 8 in
  from the sides and the foot). Was: a short note (416 under its last line at 520x600) and a stroke drawn low on the pad
  (34 over it) were read as one-readout faces off centre.
- **[S-16514]** **A picture is known by the face, never the kind's name** (the owner's exemption: "A kind whose face is a
  picture or a video filling the card edge to edge ... meets WR-1..WR-4 by that picture"). A widget that draws a picture
  to fill a box in some of its looks only (now playing's cover alone, its Full art) marks it (`PictureMark`), the layout
  dump writes its box (`pictures`), and the gap check takes a picture reaching every edge of its card as the card's top,
  foot and sides; a picture inside the card (the side cover's square) waives nothing and is judged as any part. No
  kind-name list is left: the gallery and now playing's picture styles are on the picture base, whose picture marks itself
  ([S-18720]);
  `musicCover` left it with its kind ([S-16513]). A face that opens one thing but is no item of a list is no item to the dump either (`WidgetItems`, not
  `ItemMark`): a card-sized item waived every band (the audit of 2026-11-23 on now playing's light, [S-16509]). Tests:
  `gap-check.py --self-test`.
- **[S-14304]** **A cut line's end is the cut's** (a line the block cuts with its ellipsis at the width it is given).
  Cut, a text ends where its last whole letter and the ellipsis fit: the room after its ink is less than the next
  letter, not a band. The layout dump writes each text cut (`cuts`: `IsTextTrimmed`) and the gap check reads the end
  side of a card whose ink a cut text ends as on the inset. Was: the next meeting's title alone at 350x70 ("Design
  review:...", the next word's letter and the ellipsis not fitting) stood 39 from the end and was "off centre".
- **[S-14305]** **A tile's and a one-line face's sides are judged** (docs/WIDGET-RULES.md, Exemptions: tiles "The bands
  over and under a tile's face are alike; nothing else of WR-1..WR-4 is relaxed"; a one-line face "whose one line grows
  until the width stops it", only its leftover height shared). The gap check judged these kinds by their top and foot
  alone and returned: their sides were never judged. Now a tile (quick toggles, power buttons) and a one-line face
  (clock, date, header) have their bands over and under alike and their side bands within the inset as any card's; a
  one-line face that fills the height instead stands across where its card's alignment puts it ([S-14301]). Which kinds
  are tiles, one-line faces, graphs or pictures is read in one place (`classify` in `scripts/gap-check.py`), so a
  catalog of the kinds' traits can replace the names there alone. A one-line or a tile kind in a style of the item bases
  (the clock's and the date's Row, Thin row and Tile, the power button's Thin row, the quick setting's Switch: its card
  paints an item) is a card of items as any other, judged by the card's rules and the item check, not as a centred face:
  its row stands at the card's top, a taller card empty under it ([S-20191]). A kind that is a graph in some of its styles alone
  (`GRAPH_STYLES`: the rain's Graph below and Graph behind, [S-19841]) owes its plot (WR-10) in those styles; its
  Row, Thin row and Tile are the item bases' without one, as every metric's. Self tests in `gap-check.py --self-test`.
- **[S-14311]** **A quote wraps at whole words in the card** (WR-3). The quote's text wraps at the width the card's inset
  gives it (`ApplySize`), at whole words, the last line cut after a whole word; the fit plans the block on those lines
  and scales it as one. Before, measured unbounded, the quote was one line held at its floor that ran past the inset to 4
  from the card's edge and was cut mid-word by the card (300 to 330 wide).
- **[S-14312]** **No text stands in the inset** (WR-3: "the inset is padding inside the item"; the check's lower bound).
  The gap check measures each text the layout names (`ink`, `texts`) on the PNG within its own box, against its box's
  ground, and a text whose ink stands closer than the inset less the tolerance (8) to a card edge is a finding ("text in
  the inset"); a text in a plot or a free field, a picture's or a desktop icon's card, a glyph's own text, and an item's
  text against a card edge the item's box is (its padding there in the inset's place) are not judged. A text whose box
  reaches the edge but whose ink does not is fine. Over every kind it found the quote's cut line ([S-14311]), the
  calendar's weekday letters 4 from the start edge (the month's first column's own padding, [S-12832], left to its
  owner), the Header's caption in a preview strip drawn at the height of one without a caption, and the next meeting's
  "none" sentence in its least card (32 tall).
- **[S-14313]** **A mark the layout dump reads is kept** (the item check's and the gap check's measure, [S-12831]). An
  item, a plot and a free field (`ItemMark`, `PlotMark`, `FieldMark`, `HeadMark`) are one table each (`MarkTable`)
  keyed by the element, the element's managed object held for as long as it lives (a handler of its own): a plain XAML
  element's object no view holds may be collected and made anew, and the new one was not the key. Was: the screen-time
  chart's bars' grid lost its plot mark in two of three cards of a render, so its bars were judged as a reading "off
  centre top/foot" (20 over, 15 under at 350x116).
- **[S-14314]** **The month's weekday letters are their columns' heads** (WR-3; [S-12832]). The weekday line stands over
  the seven columns, each letter in a head as wide as its column (`HeadMark`), at the column's own padding (4) where the
  cells hold their numbers (chips: at the start; dots and numbers: centred), so a letter reads over its numbers. The
  layout dump writes the heads (`heads`) and the gap check reads a letter in a head against a card edge the head's box
  stands on as an item's text: the column's padding stands there in the inset's place ([S-14312]). A head is no item: it
  is not one of the cells that tile the card alike (WR-6) and the item check does not judge it. A span's chip laid over
  several cells of a week is read the same way, in their band (the week's cells as one box). Was: "text in the inset
  left 4.0" on every month with chips; moving the letters to 12 would have stood them 8 off their numbers. Items that stand on one another are one column the same way (`stacks`: a day's hour rows): the title of an event that starts on the half hour lies across two of them and stands in their rows, the foot theirs where the list runs on to it (WR-4).
- **[S-14315]** **A fence's title bar is its first row** (WR-3, [S-13040]). The title bar (the name, the count, the
  chevron) is a band from the card's left edge to its right on its top, three grid rows tall, marked as the fence's item
  (`ItemMark`): its name stands in its own padding (12 at the sides, centred down in its rows as a row's text is in its
  band), so a rolled-up fence (its title bar alone, 28 tall) is a row, not a text 6.7 off the card's foot. The bar is
  never taller than the height the card gives the view (a picture lays a rolled-up fence at the sizing's 28, unfitted,
  while its rows are 30): it is never cut by its own card.
- **[S-14316]** **A Header preview state is sized by its own config** ([S-11603]). The `plain`, `long` and `bare` states
  swap in a config of their own (`DrawnConfig`), so a render sizes the strip by what it draws: the long state's caption is
  a second line, and its strip is the one a header with a caption states (52 tall), never the 36 of one without. Was:
  the caption drawn in a 36 strip, "centred face off centre 11.3/4.0; text in the inset foot 4.0".
- **[S-14317]** **A mark stands over a text's letters, or not at all** (the item check's marks rule, [S-12831]). The layout
  dump writes each text in an item with its letters' box (`ink`: its box less its side bearings, `Ink.Of`, and the
  leading over and under its line, `Ink.Of`), and the item check finds a status glyph or ring over an item's text by
  those letters. A reading placed by its ink at its room's end ([S-14301]) reaches past its letters with its box: the
  stale UV index's "1", its letters ending where the status glyph's room begins, ran under the glyph by 1 to 10 DIP of
  side bearing ("a FontIcon at 302,16 stands over an item's text"). A glyph over the letters is still a finding.
- **[S-14319]** **A running reading never moves as it runs** (owner, 2026-11-20: "the clock right now changes its
  layout depending on the time that it shows because not all of the chars have the same width"). A readout's figures
  are tabular (OpenType `tnum`, every digit one width, measured so too: `InkText.Tabular`), and a face that shows a
  running time or count is held to its format's widest form (`FigureTemplate`: the format with every digit its script's
  8 and as many places as it ever shows; the clock's "88:88:88" and its wider meridiem, the stopwatch's form, the
  pomodoro's and the focus session's longest phase, the alarm's "88:88"): its box and the ink it stands by at its edges
  are the template's, whatever it shows, and a shorter time ("9:41" of "88:88") is padded at its start with figure
  spaces (a digit's width, no ink) where it has the template's shape. So 1:11 and 10:08 draw one box in one place (the
  clock's preview states `at0111`, `at1008` beside the sample's 10:42). A reading of another shape (a countdown's "3d
  5h") keeps its own; the meters' readings follow the design's figures. The layout dump writes a held reading's box
  (`holds`, `HoldMark`: its template's ink across) and the gap check judges its sides by it, the place every value it
  shows stands in (a "1:11" padded where "88:88" stands, a "10:42" whose "1" leaves more room before its ink than an
  8). Tests `FigureTemplateTests.S14319_`.
- **[S-15675]** **A held reading is judged down by its template too** (WR-15, owner 2026-11-20: "the clock right now
  changes its layout depending on the time that it shows"). The figures a held reading shows sit inside its template's
  ink, not on its edges: the template's 8 is round over the cap line and under the baseline, a "4" or a "2" flat on the
  baseline, so the stacked clock's "42 AM" at 520 × 600 left 4.6 DIP more under its last ink than its template does and
  the gap check, reading the drawn ink, called the face off centre (10.7 / 15.3), though it stood centred on the place
  every time it shows stands in and must not move as the minutes run (the same face at 10:48 measured centred). The
  layout dump writes each held reading's template ink down (`holds[].ink`: its box less the room `Ink.Of` measures over
  and under its template) and the gap check reads its top and foot by it where it stands further out than the drawn ink
  (`held`), as it reads its sides by its box. A hold whose ink down is not measured is read by the drawn ink. Self-test
  cases in `scripts/gap-check.py --self-test`.
- **[S-12832]** *(What a cell holds and how its numbers grow is the month's own since 2026-12-26, [S-24640]..[S-24648]; that it tiles the card stands.)* **The month tiles the card** (owner, 2026-11-19: "the calendar does not follow this design philosophy
  for example. fix that"; "Bigger numbers too"; "the calendar does not match the fucking design rules i told you"; "and
  the items dont reach from edge to edge. how did you miss that? you might have missed this for others too."). Its day
  cells tile the card (`MonthPlan`): seven columns from the card's left edge to its right sharing the width evenly on
  whole device pixels (`ItemSize.Columns`), the weekday line ending on a grid line, the weeks under it, alike, as many
  of the six as hold a day's number at their optimal (the anchor's week among them), stretched to fill the card to its
  foot at any cell ([S-14101], [S-14500]; the month is a grid of the card, not a list, and keeps filling it under
  [S-14810]: WR-9, "the calendar cells and numbers fill the card"). A cell is filled by its content: its day's events
  as one-line chips under its number where it has room for a chip line (Outlook's month view: a span a bar in its
  calendar's colour, a meeting its dot, start and title; "+k" on the number's line), its dots where it has not, its
  number alone on a day of nothing; the number grows with the cell (as large as what the chips or dots leave of its
  height and half its width allow). Without an account it keeps its face (WR-10): the month with today marked under its
  own Set up row under its head (`CalendarConfig.SetsUpInPlace`); an account gone or a problem the same row. Tests
  `MonthGridTests.S24640_`.
- **[S-12833]** **A face that scales scales down too** (owner, 2026-11-19: "you should be able to make the clock even
  smaller than it is right now. for the widgets that can scale there should basically be no lower limit except for one
  that makes sense so you can still see the widget."; docs/WIDGET-RULES.md WR-14). A face goes down until its smallest
  text is 9 DIP or its smallest glyph 12 (`ScaleFloor`, one floor for every kind). Rows and list items keep their
  whole-cell rule. **The main reading sets the floor, its smaller parts give way** (owner, 2026-11-19: "the clock has a
  min height that is way to big"): a smaller part (a meridiem, a line under, a caption, a unit) is drawn while the card
  keeps it at 9 and gives way under that, the smallest first, so no drawn text is ever under 9 and none holds the
  reading large (owner, 2026-11-19: "do this for the other widgets too"). What is left fills the card.
- **[S-14240]** **A lead glyph stands its ink on the insets, not its box** (owner, 2026-11-19, WR-1: "there should not
  be a space at the top"; WR-3, WR-4). A FontIcon's box is its em (Segoe Fluent Icons: ascent the em, descent 0), but
  most glyphs ink only part of it: the memory chip leaves an eighth over and under, the drive is a flat bar through the
  middle, the battery a third over and under and an eighth before it. A line led by one reads its ink as where the
  glyph draws in its box, measured as every glyph's is ([S-14200]: `InkMeter`, `Ink`'s glyph; unmeasured, its whole
  box; `LineInk.With(LineInk, …)`), and on the start side its box reaches back over the room its glyph leaves there, as
  measured (`InkMeter.Room`, `InkRoom.Start`; right to left, its right), so the glyph's ink stands on the start inset
  as a text's does; the gap to the value is still from its box. One path: the meter, never a table of the font's glyphs
  beside it. Tests `GlyphInkTests.S14240_`.
- **[S-14244]** **A part's change fits the block again** (WR-1, WR-4). A part of a reading's fit measured again on its
  own (its text changed: a reading becoming "--", a placeholder its reading) has the fit work out its scale and where
  its first ink stands again, even where the plan's own size stays (a Controls row wider than the reading kept it).
  Was: a brightness card waiting for its displays drew its "--" 26 under the top in a 300 × 164 card, its fit still
  placing the "0%" the dashes had replaced.
- **[S-14245]** **A part of a height of its own inks where it stands in its row** (WR-4). In a row of parts side by side
  (`Ink`), a part with a height of its own (a Controls row's 28 icon button, centred beside its 32 slider) stands
  where its alignment puts it, as a text does; only a part the row sizes inks the row's whole height. Was: the volume's
  mute button was read as reaching the row's foot, and the block stood 2 (5 drawn) over the foot's inset.
- **[S-14247]** **A Readout's line stands its ink at its ends** (WR-3). A text's advance holds room before its first
  ink and after its last (Segoe UI Variable: a figure 0.042 of its size, "%" 0.035, a dash 0.06), which a large figure
  grows to 5 to 8 beside the inset. A Readout's line reaches back over that room at its start (where no glyph leads it)
  and its end (its delta's, else its unit's, else its value's), as the meter measures it on the text drawn ([S-14200]:
  `InkMeter.Room`, the rule `InkRoom.Ends`; right to left, where the runs' order across follows their own direction,
  each side the least either run leaves there), so it never reaches past its ink; unmeasured, its box. Tests
  `GlyphInkTests.S14247_`.
- **[S-14249]** **A text is measured in the face XAML draws it in** ([S-14200], [S-14247]). A family text names no
  family of its own: XAML draws it in Segoe UI Variable at the optical size its size sets, and the meter (`InkMeter`,
  DirectWrite) measures it in that face, the optical size's nearest named one (Small 8, Text 10.5, Display 36:
  `InkMeter.FaceOf`), with the line's tracking after each character as XAML puts it. Its heights are Segoe UI's, its side
  bearings are not (a "1" leaves 0.008 of its size before its ink, Segoe UI's 0.040). Was: XAML's family name reached
  DirectWrite as a name it lacks and was measured in its fallback, Segoe UI, so a Readout's line trimmed by its first
  letter's room stood a "1.0739" 6 past the start inset of a 900 × 300 exchange-rate card. Tests
  `GlyphInkTests.S14249_`.
- **[S-14200]** **A face stands on its ink as drawn** (docs/WIDGET-RULES.md, the exemptions: a tile's face and a
  one-line face "Centred is fine", the bands over and under it alike). Where a text's or a glyph's ink stands in its
  box is measured on the font, as the text is laid out (`InkMeter`, the host's DirectWrite meter `InkMeasure` installed
  at start: the font, size, weight, block line height with its baseline where XAML puts it (the font's ascent's share
  of its own line, 0.81 for Segoe UI Variable: the model's 0.8 put a large clock's figures 2 to 4 DIP off), the width
  it wraps at and its tracking; the room over the first ink and under the last off the layout's overhang, fallback
  fonts included), never the family's model of capitals on the baseline (`LineInk.Of`), which missed a descender
  ("Friday, 20 November", "Sleep", "Sign out": 0.23 of the size), the letters over the capitals and the figures'
  overshoot (the clock's "10:42", 0.03), and a glyph's own room in its em box (Wi-Fi's arcs start an eighth under its
  top, its dot a sixth over its foot). `Ink` reads a family text and a glyph so (a glyph alone in a panel stands where
  its box does), and a readout its value, unit and line under. A line saying nothing yet, and a placeholder read as
  what it stands for ([S-12813]), keep the model; without a meter (Core's tests) the model stands. Tests
  `InkCentringTests.S14200_`.
- **[S-15674]** **A wrapped text's sides are its lines' as they stand** (WR-3; a centred face's two bands alike, the
  owner's "Centred is fine"). `Ink` read a text that wraps onto several lines by its first letter's room at its start
  and none at its end, so a centred block of it (the word clock's sentence) stood by a box whose end was taken for ink:
  "It's twenty to / eleven" at 900 × 300 stood 47.3 / 52.0 from the card's sides, the "o" ending its widest line leaving
  4.7 DIP of its own room. Such a text is measured as its lines stand at the width it wraps at and where its alignment
  puts them (`InkText.Width`, `InkText.Align`: `InkAlign` Start, End or Center, set on DirectWrite's layout as XAML's
  `TextAlignment`), the room before its first ink and after its last both read off the lines (a centred sentence's
  widest line's bearings either side, a shorter line centred under it). A text on one line is measured unbounded as
  before.
- **[S-14201]** **A tile's face is centred on its ink** (owner, 2026-11-19, of a quick toggle's or a power button's
  icon and name: "Centred is fine"): its first ink (the glyph's top, the circle's) and its last (the last line's
  baseline or descender) stand as far from the top as from the foot, measured, never by its box. Judged by
  `scripts/gap-check.py`.
- **[S-14202]** *(Replaced 2026-12-23 by [S-22806]: a toggle not read yet dims its glyph and never says "--".)*
- **[S-12834]** **What stands over a list is whole cells, and the rows start right under it** (owner, 2026-11-19,
  docs/WIDGET-RULES.md WR-1: "there should not be a space at the top"; WR-5: "Empty stated rows / leftover whole cells
  may stand at the foot; never above the first item, never between items"; WR-6: "Every repeated item is a whole number
  of desktop grid cells along the axis it repeats; all items of a widget are the same size"; WR-3: "An item's box ...
  runs from the card's left edge to its right edge"). A **tool line** (`ToolLine`: the calendar's period, a folder's)
  is a band of whole cells under the card's inset (`LineRules.Band`: its 20 and the gap under it grown to end on a grid
  line counted from the card's top edge, 28 on the default grid of 10), its label's box filling the band (its words on
  the line's top, `SectionHeading.Fill`), so the rows under it start right under it on a grid line; a kind's sizing
  counts `LineRules.NaturalBand`. A state or a Set up is the message base in place of the face ([S-18670]). A **section
  heading** (`SectionHeading`, [S-12812]) is 30 tall ([S-21609]) and an item of the list's, so a section's rows touch
  it. A widget's **search field** over its rows is the family's control of 28 grown to a grid line (`SearchBox.Fill`,
  `LineRules.Under`), the rows right under it; the search opened on a tool line stands in the label's whole box
  ([S-13950]); one opened in a list's first line is that line (an item, a row's height). The **add row** stands right
  under the last row ([S-3850], [S-14811]). A list of rows (facts, a forecast's days, screen time's apps) shows them at
  their size, the last cut by the card ([S-14810]). **Rows under a reading** (a stopwatch's laps; a stock has none
  since [S-20090]) are rows, never scaled with the face: the reading stands at its natural lines (the stopwatch's face
  and controls), grown to a grid line, and the rows stand from right under it at their size, the last cut by the card's
  foot ([S-14810]). **Days side by side** (the week planner) are the columns of one grid of cells, each 200 from the
  card's left edge, the last the card's right edge reaches cut by it ([S-14812]; was the month's shared columns), every
  line of the week running across the card, a day with fewer lines holding its place with empty cells. A **status
  mark** (`KitStatus`'s problem glyph or ring over the content's top end corner) never covers an item's text: the row
  standing at that corner (a kit list's top end row, a table's column titles, a facts list's first row) ends that much
  sooner (`IStatusRoom`, found however deep the part stands; a list built after the status spoke asks for its room,
  `KitStatus.Ask`). **The mark never moves an item's end** (WR-21; the coordinator's call on the 2026-12-09 audit,
  passed by the owner on its before/after sheets the same day: "All pass"; which found a stale stock, weather now and
  air quality value 24 short of its fresh place and a stale RSS or mail list's first time 24 to 36 short of the
  others): in an item of the item base whose end holds something (a value, a time, a button: `ItemView.Room`) the room
  is taken from its texts, never its end. The mark stands before that end, the S2 gap between them and centred on the
  end's line (`KitStatus.Before`, laid from where the end was laid), the title and detail cut that much sooner; the
  end's right edge is the same in every state and the even end column a list holds is measured without the room. An
  item with no end, a face of another shape (a table's row, a stack) and any other top end row keep the mark in the
  corner and end that much sooner, as before. Tests `FamilyBlockRulesTests.S12834_`, the folder's `S11203_`; renders
  `--render widget folder|tasks|habitTracker|weekPlanner|contacts|screenTime|email --state sample|done|search|stale
  --sizes range` judged by `scripts/item-check.py`.
- **[S-12835]** **A widget's states go by one rule** ([S-18672], owner, 2026-12-10): data from before stays on the face with
  the corner glyph (WR-54); no data and a failed load is the message in the problem tone with its way out; a list empty, turned
  off or loading the quiet message (WR-46); not set up, no account or access denied the set-up message (WR-44); a single item,
  gauge or graph keeps its face with "--" while loading or offline (WR-53: "Keep face with "--""). Before, from 2026-11-19
  (WR-10: "even if there is no rain in the next two hours or even if there is no cpu data available it should show the default
  values in the graph"), every face was kept and said why in a compact line; meters keep that face still (WR-48).
- **[S-17940]** **A kit list's state is the message at every size, always saying why** (owner, 2026-12-10, WR-52: "V3 Stacked
  centred"), in the longest wording the card holds ([S-22520]..[S-22526]); its sentence whole in the tooltip.
- **[S-17941]** **The state's rows are the list's own rows** *(retired 2026-12-10)*: the message stands in place of the rows
  (WR-44); no placeholder rows are drawn under it.
- **[S-14260]** **A list's state stands in place of the list** ([S-18670]): the message in the list's box, under a tool line
  from its foot (the folder's, the calendar's day under its head). Before 2026-12-10 it stood inside a row of the list
  (owner, 2026-11-19, WR-3), retired by WR-44.
- **[S-12816]** **The pointer never changes a widget's layout** (owner, 2026-11-19: "some widgets like the now playing
  scrubber changes text sizes when hovering over it with the mouse … this should not be"). Hover and press are paint: a
  fill, a colour, a thumb or a ring drawn over the parts, never a part shown or hidden, resized or re-texted in a way
  that changes what a face is measured by. The seek bar's thumb fades in and out (opacity, so a hover costs no layout
  pass). Paint only: the Controls row's sliders (Brightness, Volume: their thumb's ink is the constant read from the
  slider's template, `Ink`, their PointerOver states recolour), buttons and tiles (quick toggles, power buttons: the
  face recolours), link cards and lit rows (`LinkLook`, `ItemFill`, the selection chrome: fills and colours), list
  rows' hover bands. Not a hover look but a reading: a meter's number standing at a moment pointed at on a linked chart
  ([S-11914]) says other text (the moment beside it, no lead), and its fit follows that text. Renders `--render widget
  music --state sample --hover 0.6,0.62 --sizes 352x120,900x300` (the seek bar under the pointer) draws the same type
  size as at rest, run after run ([S-16510]).
- **[S-11870]** **No line between joined cards** (owner, 2026-11-12: "the lines in between the widgets in one
  group dont look good. remove them."). Between two joined cards ([S-2240]) no line is drawn at all: neither card
  draws a side, or the stretch of a side, where a card it joins lies across it. Touching cards read as one sheet:
  the outer border stays whole, round outside ([S-2241]). A side wholly across its neighbours is not drawn, a side
  partly across them keeps its other stretches (`CardOutline.Seams`, fractions of the side from its physical
  start, mirrored for a right-to-left card). It follows the join's own life ([S-2244]): a move, a resize, a
  placement or an undo lays the cards out and joins them again, so the lines go or come back at once; a card
  dragged away is free while it moves ([S-2457]) and, dropped where it touches none, draws its whole border; a
  dragged selection keeps its seamless inside. Tests `CardJoinsTests.S11870_`.
- **[S-11871]** **A side in runs** (`CardOutline.Stroke`): a seam breaks its side, so a side draws as
  one or more runs. A run that stops at a seam runs on into it by the stroke's width, under the end
  of the line the card across draws down its own side to that edge ([S-2243]), so the two meet
  with no notch; a run that reaches a corner turns it as before. Tests `CardJoinsTests.S11871_`.
- **[S-11872]** **One sheet, no seam.** With no line between them, nothing else may mark where two
  joined cards meet. The card's fill is one flat colour at one opacity ([S-2100]; no gradient, no header
  band, [S-2103]), so it needs no shading over the panel's bounds; the frost is the display's one
  blurred picture placed by the card's place on it ([S-2114]), so it runs on across a join (measured
  across every join of the ready-made groups at 100, 150 and 250 %: equal on both sides). What did show was
  the edge itself: a card edge between two device pixels (an odd DIP at 150 %, most at 125 %) was drawn
  half by each neighbour, their translucent fills each half covering one row, so the wallpaper showed
  through there as a light line. A card's cell now puts each edge on a whole device pixel
  (`GridGeometry.PaintedCell(rect, screen, rasterScale)`, rounded from the same whole DIP, so a side two
  cards share is one device pixel in both): the desktop's layout and the join, and a
  scene's cards. Test `GridGeometryTests.S11872_`.

## Motion: intros, hyperspace, hacker (WP9-MOTION)

Ported from the original's `src/SPEC.md` [S-15], [S-16], [S-23], [S-24], [S-26], [S-27], [S-28] (`introSheets.ts`,
`hyperspace.ts`, `hacker.ts`). Rules in `Themia.Core/Motion/*`, tests in `MotionTests` and `ShellSettingsTests`; the
surface side is `Shell/DesktopWindow.Motion.cs` and `Shell/Motion/*`.

- **[S-1000]** Three moments, each with its own style and length in `DesignState`: **Startup**
  (`IntroAnimation`/`IntroAnimationMs`), **View change** (`TransitionAnimation`/`…Ms`) and **Unlock**
  (`UnlockAnimation`/`…Ms`); default Scale / 500 ms each. One resolver (`IntroMotion.StyleFor`/`MsFor`)
  maps a moment to its pair. Styles: None, Fade, Scale, Slide, Sides, Top and bottom, Flip, Blur,
  Hyperspace, Hacker. Lengths are 100..5000 ms (the original's stepper); load clamps out-of-range
  values into it and a non-finite one to 500. A length is the **whole** show's ([S-1760]).
- **[S-1760]** **The length is the animation's whole wall time** (user requirement: it used to run far
  longer): the overlay, the wait for its jump, the wave across every widget and the last widget's
  own animation all fit inside it, and the last widget comes to rest exactly on it
  (`IntroSchedule.For`, tested for every style, moment, length and 1..200 widgets). The wave
  over a whole screen takes 60 % of the widgets' time whatever their number ([S-23512]); each
  widget animates for what the wave leaves. Hyperspace's overlay timeline (static, accel, cruise,
  jump, decel, fade; 4.5 s natural) is played faster or slower as one piece to the length, so the
  widgets wait for the scaled jump, the shake and the veil follow the same clock, and the overlay's
  fade ends with the show. Before, each widget took the whole length after its cascade (20 widgets
  at 500 ms took 1040 ms) and hyperspace added 4.1 s to whatever was set.
- **[S-1001]** Intros are **armed one-shots** per display (`IntroArming`): a surface's first layout
  that the user can see (loaded, usable size) plays Startup; a layout of a different view than the last
  plays View change. Every other rebuild is silent: a rename, a widget placed, pasted, restored or
  synced in, a settings change, a game-mode resume. A widget added to a live desktop never animates.
- **[S-1002]** Widgets start one after the other as a wave over the screen reaches them ([S-23510]), not in the view's widget order.
  A card that draws nothing does not animate.
- **[S-23510]** **The wave** (owner, 2026-12-24: "for the animations like scale or flip, it should animated it staggered in a wave pattern
  over the screen, not all at the same time."; `IntroWave`): a ring leaves one point and widens over the
  screen at one speed; a widget starts as it passes the widget's middle, the first at once. A view change starts **where the user clicked** to
  make it (a chip, a menu, a row or tile of the Views page), and with no click to go by (a shortcut, the keyboard, startup, unlock, a view changed on another
  display) always at the same point, the screen's upper left corner (owner, 2026-12-26: "the animation wave should also be from the place where you clicked with
  the mouse to transition the view, otherwise if there is no mouse position to get it should start from a fixed always same point"). Every style but the
  two sheets ([S-1004]) runs it, Hacker's tiles too.
- **[S-23511]** Cards that are joined ([S-2240]) move as one body: one start, turned and scaled about one point; so does a fence with the
  icons it holds. A joined sheet whose members span more than a third (0.35) of the wave's way ripples card by card: moved as one, the
  whole screen would go at the same time.
- **[S-23512]** The wave never makes a show longer: it takes 60 % of the length over a whole screen, less over a part of one, and every
  widget plays for the rest (`IntroSchedule.WaveShare`). Before, the delays followed the widget list, so neighbours had nothing to do with
  each other, and took 40 %, which the arrivals' steep easing hid.
- **[S-1003]** The keyframe styles are the original's keyframes as data (`IntroTracks`), with its
  curve `cubic-bezier(0.22, 1, 0.36, 1)`: Fade (opacity), Scale (opacity, 0.94→1, 16 DIP rise), Slide
  (opacity, 40 DIP rise), Flip (−32° about the top edge with a 900-DIP perspective), Blur (opacity and
  1.04→1). Every track ends on the identity. **Not ported:** Blur's 12-px blur itself — a live XAML
  element cannot be blurred without re-rendering it into an effect surface every frame; the fade and
  settle carry the style.
- **[S-1004]** Sides and Top and bottom slide the view in from two opposite edges as two **rigid
  sheets** (`IntroSheets`): a widget joins the near sheet when its centre is in the first half of the
  axis, otherwise the far one; each sheet has one offset, sized by its deepest member plus 24 DIPs, so
  the sheet arrives whole; no wave. Opaque by 12% of the trip.
- **[S-1005]** Hyperspace at **Startup or Unlock** (never on a view change) plays a full-screen
  overlay under the widgets: a black veil and a 100-star field around a core at 68% of the height.
  The warp (`Hyperspace.Warp`): static 900 ms, a tease to 0.06 over 1220 ms, a 280-ms smoothstep snap
  to full warp, cruise to the **jump at 3300 ms**, a cubic drop over 900 ms. The veil holds black to
  the jump and lifts across the deceleration; the overlay fades out over the last 300 ms. These are
  the natural times, scaled to the length ([S-1760]). Stars are compositor sprites bound by expressions to two animated
  numbers, the warp level and its travel (closed form `Hyperspace.Distance`/`Angle`: speed grows with
  depth; past the edge a star is reborn at the core on its next ray, turned by the golden angle);
  streaks are cut at the core. The surface's hit region is the work area ([S-851]), so the veil is
  seen edge to edge. The overlay never takes a click itself.
- **[S-1006]** Under the overlay each widget waits for the jump, then flies in from the core at 0.02
  scale on a steep ease-in (`cubic-bezier(0.55, 0, 1, 0.45)`), hits its slot over-scaled (1.05 at 38%)
  and judders to rest. The widget layer takes the original's screen shake (`Hyperspace.Shake`, 3300 ms
  after the static hold, hardest at the jump); the stars never shake. On a view change Hyperspace is
  the fly-in alone, with no wait.
- **[S-1007]** Hacker covers each widget with its own **tile** (`HackerTile`, through
  `WidgetCard.SetMotionCover`): opaque green phosphor from the first frame, one of five panels by
  index (console log, molecule, CCTV, hex dump, radar, oscilloscope; neighbours never repeat), then a
  fade that reveals the widget. Cover 65% of the length, fade the rest, the wave added to the
  reveal, all inside the length: the last tile is gone exactly at it ([S-1760]). Panels move by compositor loops, not a
  redrawn canvas. The palette is the style's own, deliberately not the accent.
- **[S-1010]** Nothing plays — no intro, no overlay — while Windows' **Animation effects**
  is off (`UISettings.AnimationsEnabled`, read when an intro would start), the desktop's
  `prefers-reduced-motion`. The Motion settings are greyed and say so when it is off ([S-20353]).
- **[S-24264]** **One switch over everything that moves** (owner, 2026-12-26: "somewhere you should be able to set if animations are enabled or
  not, if not there should be no animations at all"): Appearance › Motion › **Animations**, on by default, the user's own choice, never a
  style's (`DesignState.Animations`). Off counts as Windows' own setting does, and either off is off: `SystemMotion.AnimationsEnabled` is the one
  answer, asked as each move is about to start. No intro and no wave between views (a view is there at once), no fade of edit mode, no glide of a
  card, a fence's items, a page or the gallery, no turning digit, confetti or passing rainbow, no fade of a notice or a grid, no smooth graph. The
  other lines of Motion stay, greyed, and say why. What goes on: values and clocks, once each time they change, and what is itself a
  picture of now (a video, the audio visualizer). `AnimationGuardTests` reads the source: code that moves something and asks nobody fails. Test
  `SettingsMenuTests.S24264_`.
- **[S-24265]** **Windows' own controls stand still with it**: a button's fade to its hover, a switch's knob, a tip and a menu opening are WinUI's, which asks
  Windows' setting alone. `StillParts` takes the moves out of each one's template as it comes on screen (and out of those that stand there as the
  switch goes off), and every flyout is made through `StillParts.Flyout`. One stilled moves again only once it is made anew. On, it costs one question a
  control. Not reached: the glide of a scroll with the wheel or a finger, which is Windows'. `--check still-parts`.
- **[S-24690]** **What Themia asks of WinUI's objects, the published build can answer** (found 2026-12-27). It leaves out every type nothing makes, and an object
  WinUI made then comes as its nearest base: the moves in a stock control's states came as plain timelines, so with the animations off [S-24265] took them for
  unknown and took them out, and a debug build showed nothing of it. `KeptTypes` names each type that is asked for and never made; `KeptTypesGuardTests`
  fails on one it lacks, `--check kept-types` and `--check still-parts` judge a published build (`dotnet publish -c Debug -p:Optimize=true`).
- **[S-24266]** **Waiting without a move**: the busy ring is three dots (`BusyMark`, the app's one busy mark), a page's waiting rows stand, and the line that runs out
  before a power button lets go is shorter once a second.
- **[S-1011]** Unlocking the session (`WTS_SESSION_UNLOCK` only, heard by the command window)
  replays the Unlock intro on every display, overlay included for Hyperspace. Unlock = None turns it off.
- **[S-1012]** A replay (unlock, preview) is ignored on a display whose intro is still playing; a view
  change replaces a show still running.
- **[S-1013]** Purely cosmetic: intros move the cards' composition visuals, never their layout, so the
  hit region, drag geometry and saved rects never see a half-animated box, and every widget takes clicks
  from the first frame. The show ends on its animations' completion (a scoped batch for each slice of cards), not a timer.
- **[S-1014]** The settings menu's Appearance › More › Motion ([S-3529]): one section per moment (Startup,
  Unlock, View change) with the style, the length of the whole animation (100..5000 ms) and Play it
  now ([S-6330]: live values never move, so there is no switch for them). Any change replays that moment on the
  desktop. The startup sound ([S-1008], [S-1009]) is removed.
- **[S-1015]** Every intro runs on the compositor (`MotionKit`): keyframe and expression animations,
  no per-frame managed timer, no layout pass, no redraw of a widget.
- **[S-1016]** Debug: `Themia.exe --render motion <outDir>` freezes the intros mid-flight on a stand-in
  screen, posed from the same Core data (keyframe styles at 250 ms of 500, the wave of Scale and Flip at 40 to 360 ms from either side ([S-23510]), Sides at 60 ms, Hyperspace
  at 600/2300/2900/3450/3800 ms of its natural 4.5 s, Hacker tiles through the real hook). It proves the choreography, not the
  compositor's playback.
- **[S-1017]** A show never leaves a card mid-flight. Every layout pass of a surface first ends a show still
  running there (`IntroArming.BeginPass`: the pass that started it starts it last, after placing the cards, so
  only a later pass ends it), and a show that ends in any way (its animations completed, a later pass, a
  view change replacing it, the surface closing) stops every track and sets each card's visual to the rest
  pose outright (`IntroPose.Rest`: opacity 1, scale 1, no translation, no rotation; every style's tracks end
  there). A show whose compositor never reported its end no longer keeps the cards at their start pose,
  unseen, and no longer refuses every replay ([S-1012]) for good.
- **[S-1018]** Debug: `Themia.exe --check startup <out.txt> [--state <state.json>] [--show <view>] [--hold ms]
  [--hide] [--twice] [--wallpaper <picture>] [--interrupt ms]` starts a real surface on a stand-in display
  off-screen on that view as the app starts (a copy of the state, read only; a detached store) and, once the start
  has settled ([S-15902]: the intro's end heard; `--hold ms` instead reads that far into it, on purpose), reports
  every card as the compositor holds it (NOT AT REST marks one that is not), the desktop's list and its
  children as UI Automation sees them ([S-5576]), and draws the surface to `out.png`.
