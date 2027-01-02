# Foundations

State, geometry, the grid, views, storage, memory, failures. How the tags work: [SPEC.md](../../SPEC.md).

## Geometry model

- **[S-01]** A widget's position and size are **fractions of its screen** in memory (`FracRect`), and stored as the
  whole cells of its arrangement's grid they are ([S-20890]): `x, y` is the
  top-left corner (below 0 or near 1 for a widget hanging over an edge, [S-6608]), `w, h ∈ (0, 1]`
  the size. `x`/`w` are fractions of screen **width**,
  `y`/`h` of screen **height**. "The screen" is the **whole monitor**, taskbar included, never the work area
  ([S-840]).
- **[S-02]** Geometry is resolution-independent: the same view opened on a larger screen gives
  every widget proportionally more cells of that screen's grid, each axis on its own ([S-20891]). No stored pixel geometry; the stored grid is the
  arrangement's own, in whole 10-DIP cells ([S-19620]).
- **[S-03]** The persisted document is `{ schemaVersion, views, activeViewId, monitorViews, design }` (schema 4). A
  view is `{ id, name, widgets, arrangement }`: its widgets once, each `{ id, config }` and its own look, and its one arrangement
  `{ grid, area, boxes }`: the grid it was made on, how much of it was visible where not all was, and a box `{ id, column, row, columns,
  rows }` (whole cells of that grid) for every widget in drawing order ([S-19600], [S-20890]). A read binds the boxes to
  the widgets and mends, loudly: a box naming no widget of the view goes, a widget's second box goes (the
  first is kept), a widget with no box is laid at its natural size in the free spot nearest the top left, a second widget of one id
  gets an id of its own; and the grid's rows of [S-19620]. A file of another schema is not read ([S-1050]), but that of
  the released 1.0.1, which is upgraded first ([S-24050]).
- **[S-11893]** **One set of rules, one tolerance** (code audit 2026-11-21: six rules for "touching", four for "the same
  rect" and nine tolerances, from none to half a device pixel, so a lasso, a join and a packed icon could disagree about
  one pair of edges). Every geometry rule of Core compares by `Lattice` alone: two values are one edge (`Same`), two
  spans lie across each other (`Across`), two rects overlap (`Overlaps`: touching edges do not), meet side to side
  (`Meeting`, `Touches`, `Follows`; a corner alone does not), touch in sets (`Touching`), are the same rect (`Same`), and
  which of a rule's edges in order a value is (`Edges`, `Index`: a group's fit, a block's resize).
  The joins ([S-2248]), the refit's followers ([S-14104]), a block's resize ([S-2460]), the work-area settle ([S-855]), the
  grid settle ([S-11892]), the desktop grid ([S-11876]), the fences ([S-13040]), the lasso
  ([S-1581]) and the lasso's area ([S-13018]) keep no rule or tolerance of their own. The one tolerance,
  `Lattice.Epsilon` (= `GridCells.Noise`, 1e-6, in the unit compared: a fraction, a device pixel, a cell), is float
  noise: every edge compared stands on a lattice whose steps are orders of magnitude wider (grid lines at least a
  thousandth of the screen apart, whole device pixels, whole cells). Painted cells are compared on the device lattice
  (`Lattice.Device`: each edge the whole device pixel it stands on). Tests `LatticeTests.S11893_`.
- **[S-11895]** **One grid, one rounding** (code audit 2026-11-21). A screen's widget grid is a `GridSpace` (what
  `GridGeometry.GridDims` gives): its lines as whole numbers, `Cols` across and `Rows` down, line `i` at `i / Cols` of the
  screen. It is the one place a fraction becomes a line (`Col`, `Row`; in cells `Nearest`, `Up`, `Down`) and a line a
  fraction (`X`, `Y`): the snap of every gesture and of a block's move (`GridGeometry.Snap`, `SnapEdge`),
  a group's fit (`GridFit.Layout`), the grid settle ([S-11892]), the desktop grid's spots, ranges and reading order
  ([S-11876]) and the fences' rects (`FenceCells.Snap`, `DesktopFences.Snap`) round by it alone. The nearest line is
  **half a cell up**, as every edge's DIP and device pixel is ([S-11873]); a count within float noise of a line is on it
  (`Lattice.Epsilon`, [S-11893]). *(Until 2026-11-21 the snap rounded half to even, so a rect 2.5 cells off a line went
  down to 2 and one 3.5 off up to 4, a placement centred on a line landing left or right of it by the line's parity; the
  desktop grid, the fences and a group's fit rounded half away from zero.)* Tests `GridSpaceTests.S11895_`.
- **[S-11896]** **What the one grid does not do yet** (code audit 2026-11-21, item 3 fix (b); each a rule change for the
  owner's word, not a refactor):
  1. *Integer rects through the rules.* The rules still compute in fractions of the screen and compare by the lattice's
     tolerance ([S-11893]); `GridSpace` only turns fractions into lines and back where a rule rounds. Carrying an
     integer rect (column, row, columns, rows) through the snap, a move, a block's move and resize, the fit, the refit,
     the settles, the desktop grid, the fences and the joins (fractions only at the store, device pixels only at paint,
     "touching" an integer equality) needs every writer on the lines first (3), and the pitch decided (2).
  2. *A pitch of whole DIPs.* The grid is `round(W / 10)` columns of `W / cols` DIPs (9.974 on a 1536-DIP display, 125 %
     of 1920), so a line stands between DIPs and each edge is put on its DIP and pixel on its own (`PaintedCell`). A pitch
     of whole DIPs on whole device pixels, the remainder at the far edge, moves such a display's lines (line 153 of 1536
     DIPs from 1526.0 to 1530), so every layout stored there is off its lines by more than the grid settle's one DIP: it
     needs a one-time settle of stored layouts. At 125 % no pitch near 10 DIPs is both whole DIPs and whole pixels but 8
     and 12 (a device pixel is 0.8 DIP): the owner picks.
  3. *Writers that leave the lines on purpose.* Done 2026-12-16 ([S-19624]): the work area that geometry settles
     against is counted in grid lines, so a placement clear of a taskbar and the work-area
     settle land on lines, and the visible minimum is whole cells.
  4. *Sort keys that round*: the desktop grid's reading order goes by X rounded to 1e-6;
     on an integer grid they are the lines' indexes. (A group's fit and a block's resize told their edges apart by
     rounding too, 1e-9 and a millionth of a cell, until 2026-11-21: now `Lattice.Edges`.)
  5. *Stored names*: the design's `cornerRadiusPx` and `borderWidthPx` hold DIPs ([S-11894]); renaming a state file's keys
     drops the owner's values once.
- **[S-11894]** **Units by type** (code audit 2026-11-21): a box in DIPs is a `DipRect` (a card's cell, a face part, a
  flyout, the work area as a surface lays it out), a box in a raster's own pixels a `DeviceRect` (a display, its work
  area and a window as Win32 reports them, in virtual-screen pixels; a backdrop picture's), and nothing converts one
  into the other but the display's raster scale (`GridGeometry.DisplayScreen`). A stored fraction becomes DIPs only as
  a card's painted cell (`GridGeometry.PaintedCell`: DIPs, every edge on a whole device pixel), always with the raster
  scale it is drawn at (no default). Names say their unit: `…Dip` holds DIPs (`MinWidgetDip`, `MinVisibleDip`,
  `FracRect.FromDips`, `GridGeometry.AllowedDips`), `…Px` only physical pixels (`LineWidthsPx`,
  `CrispLine`'s width). The design's stored `cornerRadiusPx` and `borderWidthPx` say Px for DIPs: they are keys of the
  state file, renamed only with the owner's word.

## Rendering

- **[S-04]** Each widget renders at `left = x·W`, `top = y·H` and paints its **whole cell**: there is no gap
  between widgets ([S-11884]); logical edges are rounded to a shared whole-pixel boundary, so adjacent widgets
  meet exactly. *(Until 2026-11-15 each card was inset by `widgetGap / 2`.)*
- **[S-05]** The DIP space a fraction resolves into is the **display's real bounds divided by the window's real
  rasterization scale** (`GridGeometry.DisplayScreen`) — not `ActualWidth`, and not the window's client rect, which is a
  pixel short of the display ([S-11892]). Changing display scale resizes the
  content without changing the client's pixel size, so no `SizeChanged` fires and `ActualWidth` can
  hold a stale pre-DPI value; trusting it rendered every widget 1.5x too far out on a 150% display.

## Grid snap aid

- **[S-06]** **The grid is always on** (owner, 2026-11-15: "it should also not be possible to disable the
  grid anymore. grid is always fixed"): every gesture's rect (drag, a block's move, resize, placement, paste,
  the arrow keys) lands on the nearest grid line, at any display scale ([S-11892]: a block's move is whole cells), and
  every widget's size is whole grid cells ([S-11807]), a desktop icon's too ([S-11875]). There is no setting, no toggle, no Alt to suspend it and no free path
  (`GridGeometry.Settle`, `BlockGeometry.Move`, `KeyboardNudge`, `PlacementPayload` take no snap flag);
  storage is the fraction the gesture landed on. *(Until 2026-11-15 `design.gridSnap` and Alt switched it
  off; gone, and a state file no longer carries it.)*
- **[S-06b]** A cell is **exactly 10 DIP** on every display (`GridGeometry.CellDip`, [S-19621]), matching the original
  app: the pitch is that constant, never a screen's size over a count, and a layout's extent is whole cells of it. At
  that density the overlay stroke has to be very faint, or the mesh reads as a grey wash over the desktop rather than as
  a grid. *(Until 2026-12-16 the drawn pitch was the screen's width over its rounded count of 10-DIP cells, 9.98 DIP on a
  2560 × 1440 panel at 150 %.)*
- **[S-06a]** The whole cell overlay is drawn in edit mode, always (`SnapGridOverlay`); a scene's edit
  block draws it too. While a widget is moved, resized or placed only the local grid shows ([S-11874], [S-23581]).
- **[S-06c]** Every **5th** line (`GridGeometry.MajorEvery`), counted out from the centre line ([S-23750]), is a **major**
  line: wider (`LineWidthsPx`: minor about
  1 DIP, major half as wide again, at least one physical pixel more) and a little stronger (0.15
  against 0.09 opacity; until 2026-12-25 0.26 and 0.18, owner: "the grid in edit mode when not dragging should be less visible / more transparent"), in the same theme brush. Purely visual: snapping stays on every line. Each
  line stands on the device pixel a card's edge on it is painted at (`GridGeometry.LinePixel`, [S-19622]) and covers
  whole physical pixels (`CrispLine`) so it stays sharp at any DPI. The overlay is
  a few strips of one row of pixels ([S-24302]), laid again only on layout. `--render grid <outDir>` renders it in both themes.
- **[S-23423]** **Two lines go through the centre of the view** (owner, 2026-12-25: "in edit mode there should be alignement
  helper lines that go through the center of the screen / view"): one across, one down, drawn with the grid in edit mode on
  every display (`SnapGridOverlay`, `GridGeometry.CentreLine`). The centre is that of the **visible desktop**, the whole
  cells the display's own work area holds (`ScreenMetrics.GridArea`), not of the whole display: the layout begins at the
  visible desktop's corner ([S-19100]) and nothing is placed behind a taskbar. Each stands **on a grid line**, the one nearest
  that centre: with an even number of cells as many lie on one side as on the other; with an odd number one more lies before
  it, since the strip narrower than a cell ([S-19621]) lies after the last, so the line is at most half a cell off. A widget
  of an even number of cells can have its middle on it. A picture's grid (the gallery's) has no centre lines. *(Until
  2026-12-25 the line ran through the middle of a cell where the number was odd.)* Tests `TenDipCellTests.S23423_`.
- **[S-23750]** **The centre lines are major lines** (owner, 2026-12-25: "the vertical and horizontal screen divider line
  should be aligned to the 5by5 grid"): the major lines ([S-06c]) are counted out from them, so the 5 by 5 grid stands the
  same on both sides and is cut at the display's edges alone. Every drawing of a display's grid counts them so (the gallery's, a scene's); the
  local grid round a held widget has no major lines. Before, they were counted from the layout's corner and ran a cell or two
  beside the centre lines. Tests `TenDipCellTests.S23750_`.
- **[S-23424]** They are a little thicker than the major lines (`CentreWidthPx`: 3 px at 100 %, 4 at 150 %) and stronger
  (0.55), in the same theme brush, on whole pixels, and lie under the widgets as the grid does. They stay while a widget is
  moved, resized or placed, when they help most ([S-23581]).
- **[S-23580]** **What edit mode shows is one look** (`EditChromeLook`, `EditChrome.Wanted`, Core), each part with a strength of
  its own: the edit bar with what hangs from it, the whole grid, the centre lines, the widgets' marks, and the marks of the
  widgets no gesture holds. `DesktopWindow.EditChrome.cs` draws it. Tests `EditChromeTests.S23580_`.
- **[S-23581]** **A held widget has the screen to itself** (owner, 2026-12-25: "when moving a widget around in edit mode it
  should hide the topbar and should also hide the grid and only show the grid and the widget corners around the widget that is
  being moved"): from the first step past the drag threshold (a resize's: the first new cell) the edit bar with its open flyout,
  the whole grid and the other widgets' marks (but those near it, [S-23588]) go, on every display, and the local grid ([S-11874]) stands round what is
  held, with the centre lines. A moved widget shows its four corners, no edge bars; several moved, their frame's four corners
  ([S-14310]). A resize keeps the marks of what is resized, whose grip is held. The same while something is placed (from the add page, a
  paste, or dragged off the gallery), the local grid round where it would land; the line "Click to place" stands in the bar's room only
  where a click places it, not under a drag. On the drop, on Escape or when it is given up everything comes back, the flyout as
  it stood. A nudge with the arrow keys hides nothing. `--check editmode <outDir>` draws each and checks it.
- **[S-24884]** **A lasso has the screen to itself too** (owner, 2026-12-31: "when i start to drag and create a lasso on the desktop the topbar should hide during the process, same way as it does when
  i drag something"): from the first step past the drag threshold until the lasso ends the edit bar with its open flyout is away, on every display. The grid and the widgets' marks stay: they are what is
  being selected. Tests `EditChromeTests.S24884_`.
- **[S-23588]** **The widgets near what is held show their corners** (owner, 2026-12-25: "when moving the widgets in the edit mode the
  corners close to the widget that gets moved should show up"): as on the locked desktop ([S-11881]), a widget near where the held one
  would land shows its four corners at the local grid's strength there (`LocalGrid.Borders`, `EditChromeLook.MarksOf`), for a move, a resize
  and a placement alike. Let go, they rise to whole with all others, never dipping first. Tests `EditChromeTests.S23588_`,
  `--check editmode` (`moving-near`).
- **[S-23582]** **It comes and goes softly**: every part moves from what is drawn to where it belongs on the shell's one
  glide (`PageReveal.Glide`), 250 ms coming (`EditChrome.ComeMs`), 180 leaving edit mode (`GoMs`), 120 stepping
  aside, as the local grid comes (`AsideMs`). A change met half way goes on from there. Its clock starts with its first drawn frame. At once
  while Windows' animations are off. Tests `EditChromeTests.S23582_`.
- **[S-23583]** **Entering and leaving edit mode** (owner, 2026-12-25: "the topbar should also get an animation when going into
  edit mode / leaving edit mode"; "when entering / leaving edit mode there should also be an animation as well"): the bar slides
  in from past the work area's top edge as it fades in, and back out as it fades out; the grid, the centre lines, the marks and the widgets shown in
  edit mode alone ([S-873]) fade with it, all as one. What hangs from the bar goes with it. Tests `EditChromeTests.S23583_`.
- **[S-23584]** **Nothing waits for it.** What comes takes the pointer and the keys from its first frame, what goes takes
  none from its first frame: the desktop is the locked one the moment edit mode ends, under a look still fading. An icon
  moved then ends the fade at once. What edit mode drew is let go when it is gone ([S-3593]).
- **[S-23585]** A view bar at the top glides to its place under the edit bar and back, and one that edit mode alone shows
  ([S-907]) fades with the rest; a gesture never moves it.
- **[S-24183]** **While an Appearance page is open the widgets stand bare** (owner, 2026-12-26: "when in edit mode but the
  appearance tab is open it should not show the grid and it should not show the corners so that a person can see the style
  better"): with the bar's Appearance page open, or a widget's settings on their Appearance tab (`OpenFlyout.JudgesLook`), no grid,
  no centre lines, no corners, frame or grips are drawn, on any display; the bar and its page stay. They fade
  ([S-23582]) and are back when the page is closed or another tab chosen. Selecting, moving and resizing go on as ever, and a held
  widget shows what it always shows ([S-23581]). Widgets hidden outside edit mode stay in sight. Tests
  `EditChromeTests.S24183_`; `--check editmode`.
- **[S-24580]** **What is dragged shows its corners, whatever went before** (owner, 2026-12-26: "i just had a bug that the corners
  were not shown when dragging a widget around, now it works again"): a drag right after another, after one given up, after an
  Appearance page, a placement, add-view mode, a pause, a view's change or a display gone and back. A widget dragged right after another
  was dropped near it shows its corners alone, no edge bars. `--check editmode` drags after each and measures the corners on the picture.
- **[S-24581]** **Whether something is held is read off the displays' gestures** (`DesktopWindow.HoldsWidgets`, `AppHost.SyncHolds`),
  never remembered beside them. A gesture whose release will not be heard is given up, everything back where it was and nothing
  stored: its display goes or pauses, or the held widget leaves the view (`GiveUpHeld`). Before, the bar and the grid stayed
  away on every display until something else was dropped.
- **[S-24582]** **A display that comes (back) in edit mode enters it** as the others did (`ShowSurface`): its bar, grid and marks stand.
  Before, it showed none of them, a widget dragged there could show no corners, and once edit mode was left its icons moved without corners until edit
  mode was entered again.

## Constraints

- **[S-08]** Minimum widget size is a **pixel floor**, one grid cell (`MinWidgetDip` = `WidgetSizing.Floor`, 10 DIP,
  [S-06b]; was 32 until 2026-11-17, owner: the quick toggles "should not really have a smallest size at all"), converted to a
  fractional floor at the moment of resize (`GridGeometry.MinFraction`: exactly one line apart on every display, [S-19621];
  until 2026-12-16 10 DIP over a screen's size, a fraction of a cell off where the pitch was not 10), so it means the same
  physical size on every monitor. It
  is every widget's last floor: a kind's sizing never starts under it ([S-11800]), and a resize stops at
  the sizing's Min first ([S-2445]).
- **[S-09]** Widgets are kept **in reach** (`GridGeometry.Clamp`), not inside: at load against the
  whole screen, and against the **work area** of the view's displays (every one showing it, [S-855]) for drag,
  resize, placement, paste, drop and the arrow keys ([S-841]), each by the one rule of [S-6608] (a placement also
  lands clear of the taskbars, [S-11], [S-855]). No widget is ever bigger than that area.
  Clamping is **total**: a non-finite or inverted rect collapses to a valid one rather than
  propagating NaN into storage. A widget is also held to its sizing: painted fitted into it
  ([S-2446]), resized within it ([S-2445]); its Max may be larger than the work area allows, and the
  work area wins.
- **[S-6608]** A widget may always hang over **every edge of its monitor, a taskbar's included** (no setting, [S-2330]; owner,
  2026-11-21: "the widgets should be able to go over the screen"), but always keeps at least
  `MinVisibleDip` (**32 DIP**, a grab's worth; the [S-08] floor was 32 until 2026-11-17 and is one grid cell now) of
  itself on the allowed area on each axis, as **whole cells**: the fewest cells of that axis's pitch that hold 32 DIP
  (**4 cells, 40 DIP** at a 10-DIP pitch; `GridGeometry.VisibleMinimum`, [S-19624]; until 2026-12-16 exactly 32 DIP,
  no whole number of cells, so a widget slid back to it stood 2 DIP off the lines), kept on the area on the grid
  (`ScreenMetrics.GridArea`): a widget no larger is never cut at all, a bigger one always leaves that much to see, grab
  and drag back. Pushed further, it slides back just that far, keeping its size; a
  resize stops the moved edge there. The minimum is kept on the **work area**, so nothing can be lost
  under the taskbar either; an area narrower than it keeps what it can hold. It is cells of the screen's grid, so about
  the same DIPs at any display scale. The surface clips the overhang at the work area ([S-851]): the hit
  region, the markers and the painting stop there. One surface per display ([S-21], [S-23]) means a widget
  hanging over the edge **towards a neighbouring monitor is clipped at its own monitor's edge** and not
  shown on the neighbour; moving it there is the hand-off of [S-76]. The rule holds at the moment of
  the gesture and at load (against a 1920 × 1080 reference): stored fractions scale with the display
  ([S-02]) and nothing re-settles on a display change ([S-841]), so on a much smaller display the
  overhang scales with it. (Tests `S6608_`.) **A taskbar's edge is hung over like the monitor's** (owner, 2026-11-21:
  "the widgets should be able to go over the screen"; the owner's taskbars stand on the left and right of both his
  displays, so until then no widget could go over a left or right screen edge at all): every gesture (a drag, a
  block's move, a resize, a block's resize, the arrow keys) may take a widget past a work-area edge that ends inside
  the monitor (a taskbar on any side, an appbar, on this display or another showing the view, [S-855]); the part past
  it is behind the taskbar, the surface clipping at the work area ([S-851]), and the visible minimum stays on the work
  area, so it can always be grabbed back. What stays it there is the user's: no settle pulls it out ([S-855] (3)).
  Only what is **placed** (a new widget, a paste, a ready-made group, a hand-off) lands wholly clear of a taskbar
  ([S-11], `GridGeometry.Land`). *(2026-11-20 to -21 a taskbar's edge held the whole widget, `GridGeometry.Holds`,
  for every gesture, and the settle pulled anything past it back out on every change: gone.)*
- **[S-24500]** **Every grid line pulls the same: a steady drag goes one cell at a time.** A moved rect, block or resized edge
  lands on its nearest line (`GridGeometry.SnapEdge`), at the end of the work area and over it as anywhere: no line is skipped, none is
  held longer, and the way back meets the same ones. An arrow press moves one cell until the visible minimum stops it. The centre lines
  of edit mode are drawn on the grid and pull nothing. *(Until 2026-12-26 the work area's edges were a magnet of 8 DIPs, [S-6609]: where a taskbar or a dock ends between
  two lines the next one could not be reached, a drag went two cells there and the arrow keys stuck. Owner: "at some point it skips over one of the
  grid lines in the grid and moves only by two cells instead of just one.")* (Tests `MoveSweepTests.S24500_`: 28 displays at five
  scales, a pointer step a device pixel, over the whole screen and back.)
- **[S-24501]** **A resize goes one cell at a time too, and the other edge stands still**, over the whole screen. (Tests `MoveSweepTests.S24501_`;
  a block of unequal widgets keeps its common step, [S-2461].)
- **[S-24502]** **A widget keeps its size while it is moved, on every display.** What a gesture holds is drawn in the pointer's cell, as large as it
  was: a move of one, of several and of a fence, the ghost of a placement, a card off the gallery; a grip's and the frame's resize show the cells the pointer
  gives. That holds where the display shows its view otherwise than it was made ([S-20891]): on a display of the design's own grid with
  a taskbar or a dock more, the drop puts the design on that visible area ([S-20895]) and stands just there with nothing else moved; on
  a smaller screen the place is worked out once, at the drop, and may be a cell beside ([S-20900]). *(Until 2026-12-26 each step was drawn where the
  drop would stand, worked out anew for each cell: the calendar came 27 and 28 rows tall by turns, and skipped a line now and then. Owner: "when i move
  a widget on my screen it sometimes changes its size while moving.")* Tests `ScaledMoveSweepTests.S24502_`, `--check displays`.
- **[S-24503]** **And to the device pixel** (`BlockMove.Painted`). Where a cell is no whole number of pixels (12.5 at 125 %, 17.5 at 175 %) the lines
  are a pixel nearer and farther by turns; a card is painted from line to line, so one of an odd number of cells is a pixel larger on every other line. While a move
  carries it, it keeps the painted size it had and goes by as many pixels as the block's corner, so nothing in it is laid out anew and cards that touch go on
  touching; let go it is painted on its lines again, a pixel at the most. At 100, 150 and 200 % there is no difference. Tests `MoveSweepTests.S24500_`.
- **[S-6610]** The properties panel ([S-3708]) anchors to the **part of the selection that shows**
  (its box cut to the work area), so it stands beside the visible part of a widget hanging over an
  edge and never beside an edge that is off the screen. (Tests `S6610_`.)
- **[S-31]** Edit mode draws **eight** handles: four corners and four sides. A corner drags one edge
  on each axis; a side handle drags **only its own edge**, leaving the opposite edge and the whole
  other axis untouched. An edge dragged past its opposite stops at the [S-08] floor instead of
  inverting the rect.
- **[S-31a]** Settling a resize snaps and limits **only the edges the handle moves**: a moved edge
  rounds to the grid, may pass the
  monitor's edge or a taskbar's ([S-6608]), and stops where the widget would outgrow the work area or keep less than the visible
  minimum on it ([S-6608]); an anchored edge never moves. The moved edge also stops at the widget's
  sizing's Min and Max and lands on any grid line between, a fixed axis has no handle ([S-2444], [S-2445]). Snapping the whole rect rounded the anchored
  edge too, and clamping the whole rect pushed the widget about instead of stopping the moved edge.
- **[S-31b]** Edit mode draws no outline round a widget. The eight handles are its markers
  (`EditMarkers`): a **square-cornered L-bracket** at each corner (arms 14 DIPs, never rounded, whatever
  the card's radius) and a **16-DIP bar** at the centre of each edge, about 3 DIPs thick and
  **centred on the cell's edge** (half outside, half inside, in whole device pixels), each over a
  1-DIP contrast halo (`SolidBackgroundFillColorBase`) so it reads on any wallpaper. Two widgets that
  meet on an edge or a corner draw their marks there on the same pixels: one line, a T or a cross,
  never two marks with a seam. So the surface draws every card's ink on one layer above all cards
  (`EditMarkerLayer`: every halo, then every bar; the grips stay on the cards; what lies in front is cut out, [S-25120]), a selected widget's
  bars over an unselected neighbour's, and the neutral bars in the strong stroke as it shows over the
  halo, made opaque (`EditMarkers.Over`), so overlapping bars do not brighten. A side too short for two arms, a bar and
  4-DIP gaps shrinks the arms and bar alike (never below half the thickness). Every edge lands on a device pixel at the window's scale. A handle's grip is
  its ink plus the old 10-DIP square on its corner or edge midpoint; grips never overlap. Cursors and
  the keyboard resize are unchanged. (Tests `S31b_`.)
- **[S-31c]** Every widget in edit mode shows its markers: a selected one in the accent
  (`AccentFillColorDefault`), every other one in the neutral strong stroke (`ControlStrongFillColorDefault`).
  Two or more selected on a display show none of their own: the selection's frame round them alone marks them
  ([S-14310], [S-2460]). `--render editbar` (`--only marks`) writes `marks-<theme>-r4.png`, `-r16.png` (one selected) and
  `-multi.png` (three selected: the frame, no member's brackets).
- **[S-25120]** **No mark of a widget is drawn over one in front of it** (owner, 2027-01-02: "the corners of the widgets get drawn in front of other
  widgets even if the widget is infront of the other"). The marks of all cards stand on one layer over the cards ([S-31b]), so what a card in front
  covers is cut out of them (`MarkCovers`: its box and the room its own marks take round it), in the drawing order, a held widget's lift
  included, whatever its background. Widgets that only meet cover nothing of each other: their marks stay one line. An icon never covers the marks of
  the fence it stands in. Worked out again with each layout, step of a move or resize and change of order (`WidgetCard.CoverMarks`). Tests
  `MarkCoversTests.S25120_`; `--check corner-order`: every style, in use and in edit mode, measured on the picture.
- **[S-25121]** **A selected widget behind another shows its covered marks faintly** (0.4 of the accent, no halo) where the other lies over them: its
  grips take the press there ([S-1597]), so they can be seen, and the widget still reads as the one behind. One not selected shows nothing there.
  The frame round several selected ([S-2460]) marks the selection, no one widget, and stays whole. `--check corner-order`.

## Defaults & placement

- **[S-10]** A widget kind states its sizes ([S-2438]); a new widget lands at its **Natural** size in DIPs
  (`WidgetDescriptor.Natural`, the default config's). At placement that is converted to a fraction of the current
  screen, so a newly dropped widget has a consistent physical size on any monitor, and scales per [S-02] thereafter
  (painted fitted into its sizing, [S-2446]).
- **[S-11]** Placement centres the widget on the drop point, then snaps ([S-06]) and keeps
  it in reach ([S-09]): one dropped near the monitor's edge may hang over it, but keeps the
  visible minimum on the work area ([S-6608]); one dropped on a taskbar lands wholly clear of it ([S-855]), on
  every display showing the view. The ghost shows exactly that.

## Views & displays

- **[S-12]** Views are switched as a whole. Each holds its own widget list. The last view cannot be
  deleted — a desktop with no view has nowhere to put a widget.
- **[S-13]** A widget's properties menu ([S-3719]) edits the widget's **live** config and saves as
  each pick is made — there is no Cancel. It does not mirror the config into local state and sync it
  back. Live, not a copy, because several widgets write their own config as they are used (a note's
  text, a habit's check-offs): a menu holding an older copy would overwrite those on save.
- **[S-13a]** Because the menu edits the object a view already holds, a view must never decide what
  changed by comparing that object with itself. A view that reacts to particular settings keeps its
  own snapshot of the settings it last acted on and compares against that. Comparing the live object
  was the bug: a new feed address, stock symbol, weather place or folder sort stayed unfetched until
  the next scheduled refresh.
- **[S-18]** `monitorViews` maps a display's **stable id** ([S-842]) to a view id; a display with no entry shows
  the active view until the display pass gives it one ([S-1705]). An entry pointing at a deleted view
  is dropped at load, not resolved.
- **[S-19]** Showing a view puts it on **one display**: that display's own assignment changes, and
  the active view follows so a display plugged in later starts on the last view chosen. Switching
  only the active view is not enough and was the bug: every display gets an assignment at startup
  ([S-18]) and an assignment always wins, so the View menu changed nothing on screen.

## Transparency

- **[S-27]** The surface is genuinely transparent: no backdrop that paints, so the wallpaper (and
  whatever else is behind) shows everywhere the widgets do not.
  - The SDK ships only Mica and Desktop Acrylic, and a window with `SystemBackdrop = null` composes
    **opaque black** — which over a whole monitor is a sheet across the desktop. So a custom
    `SystemBackdrop` installs a transparent composition brush instead.
  - The brush must come from a **system** compositor: the projection types
    `ICompositionSupportsSystemBackdrop.SystemBackdrop` as `Windows.UI.Composition.CompositionBrush`,
    not the `Microsoft.UI.Composition` one.
  - That compositor needs a **system** `DispatcherQueue` on the UI thread, which is a different type
    from the `Microsoft.UI.Dispatching` one WinUI already provides. Without it, constructing the
    compositor fails with "The caller must initialize DispatcherQueue on this thread".
- **[S-24001]** **The clear backdrop follows nothing**: when Windows' colours, contrast or a window's activation change, WinUI tells the backdrop,
  and its own handling threw there and left the surface without frames (2026-12-25). `TransparentBackdrop` answers that call with nothing.
- **[S-27a]** Because the window paints nothing, a widget card must paint its **own** base. Fluent's
  `CardBackgroundFillColor` is a ~5% white overlay in dark theme, designed to sit on an opaque
  window; used alone it made the card invisible and left the clock unreadable over whatever was
  behind. `SolidBackgroundFillColorBase` is the surface that overlay expects, so it is the base here.
  The same applies to the snap grid, which uses a text brush rather than a control stroke.
- **[S-27b]** Fill and content are separate elements, so the surface-opacity setting fades the card
  without fading the text on it.
- **[S-27c]** The opaque base is painted **under** the card stroke, not only inside it. The stroke
  is a faint overlay; with the base stopping at its inner edge, every card had a nearly clear outer
  ring, and two cards at a 0px gap showed wallpaper between them.

## Ticking

- **[S-24]** Every widget shares **one** timer. Its cadence is the finest any subscriber asked for;
  it drops to once a minute when nothing needs seconds, and stops entirely when nothing is
  subscribed or the surface is hidden.
- **[S-25]** Each wake is re-aligned to the next real boundary plus a small bias, rather than using a
  repeating timer. Waking exactly on the boundary rounds down about half the time, showing the
  previous second for a whole tick; a late wake must not push the schedule permanently off.
- **[S-26]** A subscriber fires when its period index changes, so a once-a-minute widget sharing a
  one-second timer still only runs on the minute.

## Live widgets and resource use (R6-RESOURCES)

Owning files: `Themia.Core/Widgets/WidgetLiveness.cs`, `Themia.Core/Widgets/FolderRealize.cs`,
`Themia.App/Shell/DesktopWindow.Layout.cs`, `Themia.App/Shell/WidgetCard*.cs`,
`Themia.App/Services/ReleaseSweep.cs`, `Themia.App/Shell/Gallery/SwitchCheck.cs`. Tests:
`WidgetLivenessTests`, `FolderRealizeTests`.

- **[S-1880]** Only a **live** widget is attached, ticks, polls or holds anything (the system hub reads what every view's widgets need, [S-2513]; gallery sources linger 2 min after their last widget, [S-3413]): one in a view some
  display shows (`WidgetLiveness.ShownViews`, each display's own view or the active one, a view on two
  displays once) that runs ([S-1881]). A view no display shows costs its JSON and nothing else: no
  card, no ticker subscription, no service subscriber. Shared services start with their first
  subscriber and stop with their last, so a service whose widgets are all hidden does no work. The
  exceptions by design are the screen-time tracker ([S-459]) and the offline sync ([S-2608]), which
  keeps the account and feed widgets of every view synced so a view switch asks nothing.
- **[S-1881]** A widget that needs setting up ([S-1860], [S-1861]) **runs and keeps its face** ([S-12835], WR-10):
  its view is attached under the card's compact Set up line and draws what it has (its rows empty, its reading "--",
  its month); it has nothing to poll until the user configures it. Only a widget waiting for the device's location
  ([S-2854]) is **parked**: built, never attached, so it polls nothing, ticks nothing and logs nothing, and a fresh view
  is attached once the location comes; a parked view hears no config, no size, no keys and offers no context
  actions. A widget whose view draws its own Set up line or waiting look (`ISetupRule.SetsUpInPlace`: the calendar's
  under its head, [S-12832]; an own desktop icon that opens nothing yet and takes the drop that sets it
  up, [S-9511]) gets **no line from the card**. A view acquires nothing in its
  constructor that only Detach releases (a timer's Tick roots the view from the native side): such
  subscriptions are made in Attach. A routed handler (`AddHandler`) is removed with the delegate object it was added
  with, held in a field: `RemoveHandler` with a new delegate or a cast method group removes nothing, and one left on the
  display's root kept every detached Character view alive (`S1881_`). A card detaches its view exactly once, whichever path asks first,
  and a view whose Attach throws half-way is still detached.
- **[S-1882]** A layout pass matches cards to widgets by the widget object (`WidgetLiveness.Reconcile`);
  every other card is **released before** any new one is built, so a view switch never holds the old
  view and the new one together. A pass that released cards asks for one background collection, at
  low priority after the new view is drawn (`ReleaseSweep`, one per burst): a card's native XAML tree
  is freed only when its managed wrappers are collected, and a widget layer allocates so little
  managed memory that, left alone, released views piled up (about +60 MB per pass over the showcase
  views, 412 MB to 820 MB private in eight passes). With the sweep the figure stays in one band.
- **[S-1883]** Debug render: `--check switch <rounds> [<out.txt>] [--ordinary | --show <view>]
  [--per-view] [--dwell ms]` builds a real host and surface off-screen over a detached state holding
  the showcase views and an empty view, switches through every view `rounds` times and prints, after
  each round and a forced collection: working set, private bytes, managed heap, cards alive, views
  attached against the live widgets, ticker subscriptions (less the system hub's own and the drive walk's while only
  the hub's disk source holds it, `DriveService.Hold`), threads and handles, marking a breach LEAK; after the last
  round every view and card still alive is a LEAK too, and each breach fails the check.
  `--per-view` prints each view's cost while shown; `--show` measures one view and draws it, then
  with every list scrolled to its end. `--busy` is the long-running desktop on two displays ([S-6601]).
- **[S-23500]** Debug check: `--check switch <rounds> [<out.txt>] --times [--dwell ms] [--state <state.json>]` times a view switch on a
  real host and surface off-screen: two full desktops (some twenty widgets of many kinds and forty icons each), each switch from the press
  (`AppHost.ShowView`) to the first frame after it, to the frame every card stands in and to rest, the longest the UI thread was held,
  their medians, and what each stage took (`SwitchProfile`, Debug only). It fails where the first frame waited for the last card.
- **[S-23501]** **Edit marks are built when they are first shown.** A card's eight grips, their halos and its lift
  (`WidgetCard.Markers`, on `EditMarkerLayer`) come with edit mode or an icon's move, never with the card: outside edit mode they were
  some thirty hidden parts a card, a sixth of a view switch.
- **[S-23502]** **A view switch answers the press with the next frame** (owner, 2026-12-24: "when i click on switch view it takes kind of
  long for it to switch. is this something that we can speed up?"). The pass that changes the view takes the old cards off and lights the
  view bar's chip; every frame after it builds as many of the new cards as 10 ms hold (`DesktopWindow.Build`), in the order the intro's
  wave reaches them ([S-23510]), and each joins the wave as it comes: at its own moment, or at once where that has passed. The whole view
  used to be built, laid out and drawn in one go before anything was seen. The old view's cards still go before the first new one is built
  ([S-1882]); the release sweep waits for the last. Another layout pass meanwhile goes on with what is left; a move or a resize has the
  rest built at once. The loop is `FrameBuild`, the galleries' too ([S-23864]). The surface's first layout, a resume and a language change build whole. Measured ([S-23500], Debug, 60 cards,
  Scale 500 ms, median of 12): first frame 646 to 71 ms, every card 646 to 482 ms, at rest 1166 to 760 ms.
- **[S-1884]** Debug builds keep a weak census of every card and attached view (`LiveCensus`) for the
  switch check: after a collection, a card of a view no display shows that is still alive is a leak.
- **[S-23730]** The census keeps the surface's passing parts too (an edit page's flyout, its page, a notice): `--check switch 1 <out.txt>
  --edit-menus` lands on a row (which glides into sight and lights), lets a notice run out and closes one, and fails on any of them alive
  after Done. The Appearance page's preview cards ([S-2311]) are counted as shown while it is open.
- **[S-23731]** **A timer that is held lets go when it stands still** (`HeldTimer`, Sdk.WinUI). A `DispatcherQueueTimer` is no XAML object: the
  collector cannot see the circle of a view that holds a timer whose Tick holds the view, and `Stop` does not break it. Every Folder and Recent
  files widget, of every view ever shown, was kept with its card that way (the wait of [S-22208]); an edit page after its first glide or lit row,
  and a desktop icon after a second click ([S-23204]), had the same circle. `HeldTimer` hears its ticks only from its start until it ran out or was
  stopped, so its holder stops it in Detach and is free. A dispatcher timer in a field has its Tick taken off again in the same file, or is a
  `HeldTimer` (`HeldTimerGuardTests`).
- **[S-23732]** **What follows one of the app's brushes does so on screen only.** The family's brushes live as long as the app, and a property
  callback on one holds its owner natively, where no list of ours shows it. A `LevelSlider` followed its colour from its constructor and let go
  on Unloaded, which a slider that is built and never shown has none of: every now playing card too small for its progress was kept, and
  recoloured its unseen slider at each change of theme or accent. It copies the colour when built and follows from Loaded to Unloaded.
- **[S-23733]** A media session hooked while its widget goes (its events come on WinRT's threads) is unhooked again by whoever hooked it.
- **[S-1885]** Baseline (switch check `--ordinary`, Debug build, one 1920x1080 stand-in display at
  100%): the empty surface is about 155 MB working set; eight everyday widgets (clock, CPU, memory,
  folder, shortcuts, notes, now playing, volume) add about 40 MB. Per view of seven showcase widgets,
  while shown: Folder about 13 MB
  (was about 175 MB before [S-1887]), everything else under 7 MB.
- **[S-1886]** "Not set up yet" is a state, not a fault: a fetch status change to it is logged at debug
  level, never as a warning (`FetchState.LogLevelFor`); real failures stay warnings, an answer after
  one is an info line.
- **[S-1887]** The folder widget builds only the items in view and one viewport below
  (`FolderRealize.Target`), in order and whole rows at a time; the rest is a spacer of exactly their
  height (`FolderRealize.SpacerHeight`), so the scroll range is right from the start. Scrolling,
  growing the tile, the keyboard cursor (End, Page down) and a rename build further; nothing built is
  taken down before the next full redraw. The "+N more" row comes once everything is built.

## Memory

What a desktop left running for hours holds, and what bounds it. Most of the process is native: XAML
elements and text layouts on the process heap, decoded pictures and video frames in the graphics
driver's buffers; the managed heap is a few MB of live objects. Figures are from the switch check's
busy desktop ([S-6601]), Debug, private bytes.

- **[S-6600]** What is built is bounded by what can be seen. Only the views the displays show run
  ([S-1880]); a list builds the rows in view and one viewport below ([S-1887], [S-6603]); a picture is
  decoded at the size drawn ([S-3411]); a video plays the rendition the tile needs ([S-6602]); a cache
  of what nobody sees has a byte or entry cap (pictures [S-6605], program icons 512, file icons,
  favicons, program names). The
  release sweep ([S-1882]) and the one that gives memory back at rest ([S-23904]) are the only forced collections.
- **[S-6601]** Debug render: `--check switch <rounds> [<out.txt>] --busy <pictures> [--stream <url>]
  [--soak s]` is the long-running desktop: two 2560x1440 stand-in displays, one with seven galleries
  (every style) over a picture folder, one with a video stream, the visualizer, top processes, the
  meters, CPU details, the screen-time chart and a clock; measured after 5 s and every 30 s for
  `--soak` seconds, then the showcase views switched through on the first display `rounds` times
  with the second keeping its view, then both emptied. Every measurement of the switch check also
  prints the GC's committed bytes, the icons held, the process heaps (committed and in use,
  `HeapSummary`) and the private memory in 32 MB blocks (the driver's picture and video buffers).
  `--state <path>` takes the views from a copy of a state file, never written back.
- **[S-6602]** HLS video is capped at the rendition the tile needs. The master playlist is read once
  for its renditions (`HlsVariants.Parse`, at most 256 K characters; anything else has none) and the
  adaptive source's `DesiredMaxBitrate` set to the smallest rendition that fills the tile at its
  physical size (`HlsVariants.CapFor`: one side when letterboxed, both when cropped or stretched, the
  sides swapped when turned), again on every resize; it starts at the highest bitrate under the cap.
  No cap when no rendition is that large or any does not declare its size. The 1080p test stream in
  a 1000 px tile plays 720p: about 160 MB less after three minutes.
- **[S-6603]** A detail list (top processes, drives, adapters) builds only the rows in view and one
  viewport below, with a spacer for the rest (`FolderRealize`, as the folder widget); a scroll, the
  keyboard cursor or a taller tile builds more, nothing built is taken down. Top processes had a row
  per process in every list: seven tiles cost 327 MB private, now 203 MB.
- **[S-6604]** The process runs on the segment heap (`app.manifest`, `heapType`), as packaged UWP
  apps do. The default heap kept what it once committed: with both displays empty again it held
  about 230 MB committed for 80 MB in use; the segment heap gives the pages back (about 110 MB).
- **[S-6605]** Decoded pictures nobody shows are kept up to half as much again as those on screen,
  at least 32 MB (one full-bleed 4K picture) and at most 96 MB (was as much again, 48 to 192 MB).
  Each one also costs its copy in the driver's buffers.
- **[S-6606]** Not done, on purpose: no `EmptyWorkingSet` or `SetProcessWorkingSetSize` trim (it moves
  pages to the standby list, the commit stays, and the next frame faults them back in), no periodic
  `GC.Collect` (nothing is collected while nothing was built or let go), no `HeapCompact` (measured: it releases
  nothing on top).
- **[S-6607]** Busy desktop ([S-6601], 300 s soak, two showcase rounds, the Mux 1080p test stream,
  200 pictures of 2 to 24 MP), before and after [S-6602]..[S-6605]: 642 MB private after the soak, now
  395 MB; 769 MB after the showcase rounds, now 443 MB; 539 MB with both displays empty, now 329 MB.
  Working set at the end of the rounds 873 MB, now 560 MB.
- **[S-23900]** **What Themia costs in the background is measured and held** (owner, 2026-12-25: "what needs how much ram, what are the
  main parts that use the ram? same for cpu"). Debug render: `--check resources <out.txt> [--part rest|edit|move|switch|gallery|cpu]` runs a
  real host with a full desktop on each of two stand-in displays of 3840x2160 (some 20 widgets of the everyday kinds and 40 icons
  each, a second view to switch to, the wallpaper) and says the private memory by owner (the .NET heap, the native heaps, whole pixel
  buffers, the graphics driver, stacks) and the graphics memory: at rest, and at once and half a minute after edit mode three times,
  a widget moved, ten view switches or the widget gallery (`--times n`: opened n times, for what grows with every time). The parts
  run side by side; `--widgets a,b` measures those kinds alone, `--widgets all` every kind there is.
- **[S-23901]** Its processor part (`--part cpu [--seconds n]`) counts over a minute in which nobody touches the desktop: milliseconds
  and wake-ups of every thread, frames drawn, bytes allocated. `--covered` and `--away` measure [S-23906] and [S-23908]; without
  them nothing counts as covering the stand-in displays, whatever the user has open (until 2026-12-26 a full-screen app did, so what was
  called in sight, and its budget, was often half covered: two full desktops in sight took 5600 to 8600 ms on a busy PC that day). The checks'
  own frame loop rests meanwhile (`RenderSettle.Rest`).
- **[S-23903]** The published build is judged (a build that is compiled as it runs is not): private memory 235 MB at rest, and half a
  minute after edit mode or a move 245, view switches 270, the gallery 300; graphics memory of its own 280 MB, after edit mode
  340, a move 320, view switches 370, the gallery 390 (64 MB of it is a surface's third buffer, there in one run and not in the next); the processor 2400 ms a minute and 300 wake-ups a second in sight,
  1600 and 260 covered, 300 and 180 with nobody there. The processor is judged on a build as users get it, optimised (`dotnet publish -c Debug -p:Optimize=true`):
  a plain Debug publish is not, and costs half as much again. An optimised one took 1140 to 1330 ms on 2026-12-27, 1710 held to the PC's slow cores; a plain one there 2680. A figure over its budget is a cost to find, not a number to raise. About half
  of the memory at rest is WinUI's own (a window with nothing in it: 129 MB), and some 125 wake-ups a second are the graphics driver's.
- **[S-23904]** **What a change leaves behind goes back to Windows once the desktop rests** (owner, 2026-12-25: "is there any
  way how we could reduce the amount of ram that is used by themia?"). The collector keeps what a burst committed for the next
  one, and on a desktop that only ticks no full collection comes: the widget gallery left 112 MB of .NET heap for 29 MB in
  use. Six seconds after the last card built or let go, or after edit mode was left (`ReleaseSweep.WhenAtRest`, never in edit
  mode), one full collection, the finalizers, and one that compacts and gives back, off the UI thread. Native AOT, two full
  desktops of 3840x2160 ([S-23900]): at rest 244 MB private, now 214; half a minute after the gallery 358 MB, now 278.
- **[S-23905]** **A reading makes nothing it already has.** The graphics counters' instance names (some 1500 a second, a name an
  engine and process) are made once and compared in place; a counter is its adapter's by the whole `luid_…` token, never by its
  start. The network adapters are walked every tenth reading or when Windows says one changed, the bytes read every second.
  Native AOT, the widget alone on a 4K desktop: the network 1179 ms of processor time a minute, now 314; the graphics card
  39 MB allocated a minute, now 13.
- **[S-23906]** **What nobody can see is not drawn** (owner, 2026-12-25: "think of this software as running in the background, so
  it is essential that it is optimized in that regard"). While an app's window (maximised or full screen) covers a display's whole
  work area, its widgets skip every draw that comes more often than once a minute (`Sight`, through `Ticker.CatchFaults`), and
  each draws once, with what is true by then, as soon as the display is in sight. Nothing is taken down and histories go on;
  the visualizer gets a frame a second. A translucent window, an overlay, one that does not say how opaque it is and Themia's own
  hide nothing; nor is anything skipped in edit mode, with the desktop raised, or for a widget that counts a time the user
  started ([S-23641]). Nothing polls for it: a draw asks, the windows are read when they change and at most every 5 s
  (`ZOrderPolicy.HiddenBy`), so a cover may be noticed 5 s late and its going at the next draw. Game mode ([S-23640]) stays the
  user's own switch and takes the widgets down as well.
- **[S-23907]** A source whose every watch is out of sight is read every 10 s (`SystemCadence.IdleSeconds`), and at once when one
  is seen again; one that keeps a history (a graph) is read on.
- **[S-23908]** With the session locked or the displays off nobody is there: the shared ticker rests, as for [S-928], unless a widget
  counts a time the user started; back, everything is drawn at once. Windows says both (`WM_WTSSESSION_CHANGE`,
  `GUID_SESSION_DISPLAY_STATUS`). Native AOT, two full desktops ([S-23900]): 2600 ms of processor time a minute in sight, 1230 with
  both displays covered, 250 with nobody there.
- **[S-24686]** An unlock says a display is on, whatever was last heard of it: the rest of [S-23908] never outlasts it.
- **[S-23909]** **A picture as large as a display is in memory once.** The wallpaper at a display's own pixels (the widget gallery's
  ground) is 32 MB: it is made into what the display shows where it was decoded, never in a second array, and handed to the
  graphics card as a `SoftwareBitmapSource`, never as a `WriteableBitmap`, which keeps its pixels beside it. The widget gallery
  open on a 3840x2160 desktop: 409 MB private, now 349.
- **[S-24300]** **A picture of a display's size goes to the graphics card in strips** (owner, 2026-12-26: "try to optmize ressource
  usage further"). The driver keeps the memory a picture was handed over in, for the next one: 33 MB of private memory for the widget
  gallery's wallpaper on a 4K display, long after it closed. In strips of 256 rows (`Backdrop.PlainStripsAsync`) it keeps none of
  it. A strip's picture is never disposed by hand: with a frame that draws it still under way, that ends the process.
- **[S-24301]** **A graphics counter's name is read once.** The some 1500 names a second ([S-23905]) stand for the same few engines:
  each name is taken apart when it is first seen and remembered with its engine (`GpuEngines`), forgotten when it is gone.
- **[S-24302]** **What edit mode draws over a whole display holds no picture of the display.** A shape that spans a display is one
  picture of the display's size on the graphics card, 33 MB at 4K, and so is a panel with several things in it while it is
  see-through as a whole; both stay with the process afterwards. So the grid is images of one row of pixels stretched over the
  display (`GridLines`, `LineStrip`), every strip at its own strength, and the marks of a card fade by card (`EditMarkerLayer.SetStrength`).
  Two displays of 3840x2160 with one clock: 482 MB of graphics memory after edit mode, now 268. `--check resources` holds the
  graphics memory to a budget too ([S-23903]).
- **[S-24303]** **A reading lays out nothing but itself.** A card of one reading (`MetricView`) fits its head again when its settings,
  the language, its message or its names changed, not with every value.
  Seven such cards: 57 MB allocated a minute, now 47.
- **[S-24304]** **The local grid is one small picture** (`LocalGridPicture`): the lines in the box and its fade, drawn when the block
  reaches another cell, let go once it has faded. It was ten shapes of the display's size on each display: 512 MB of graphics
  memory after a move over two 4K displays, now 171.
- **[S-24306]** **A player's news waits while nobody sees the music card.** Players say where they are in a song every few seconds, and
  each time the card read the session and was laid again; now that is done once, when it is in sight again (`NowPlayingFeed.Attach`). The folder
  widget does the same ([S-24305]). Two full desktops with nobody at the PC: 250 ms of processor time a minute, now 93.
- **[S-24307]** **A list whose length changes builds no row anew.** The programs that use the processor are more or fewer with every read,
  and each read took item views down and built others; up to 16 a shorter read has no item for now stand by, hidden, for the next
  longer one (`ItemList`). `--check list-draw` fails where a list of 20, 14 and 20 again builds one. With [S-24308], the process list
  alone, side by side: 2210 ms of processor time a minute, now 1702, and 2137, now 1881.
- **[S-24308]** **A list's redraw climbs the tree once.** Inking what stands on an item ([S-6546]) looked its card up from every text,
  glyph and shape in it; the item's palette is now handed down (`ItemInks.Ink`).
- **[S-24309]** **A read of the process list builds nothing for the order it comes in.** Its programs change places each time, and
  a row built its icon again (`ItemList.LeadAgain`: the one standing shows the new program's), took its pointer handlers off and on
  (`LinkLights.Clear` keeps them for the rows registered again), and the programs were grouped in seven walks (now one, `ProcessTable.Rank`).
  38 to 42 MB allocated a minute, now 28 to 29; the processor time is the same within what two runs differ by. What it costs is mostly Windows listing every process, about 8 ms a read with 540 of
  them running; no cheaper call says their times. `--check list-draw` fails where items in another order build a picture again.
- **[S-24670]** **The bars of one colour are one outline, and a reading hands over its points alone** (owner, 2026-12-27: "Yes, graphs
  next"). Each bar was a figure of its own, so a graph was some hundred objects that XAML made, laid out and freed with every reading.
  Now one outline goes round them all, along their feet from each to the next, and back the same way where the feet are not level, so
  only the bars are filled (`PathText.Bars`); its objects are kept (`DrawnBars`). A line is one segment of many points. The same pixels.
  Twenty meter cards, side by side with the build before: 1265 ms of processor time a minute, now 973; two full desktops 1296, now 1232. Tried and dropped: a `Polygon` (dearer to lay out),
  points handed over as numbers instead of text, and a meter's regions worked out once a graph (neither measurably cheaper).
- **[S-24671]** **A meter card has one tooltip, whose words change** (`MeterPanel.Tip`). Handed over as words, XAML built another and took the
  last one down with every reading: 36 ms a minute for twenty cards, now 11. One that is open stays open and shows the new reading.
- **[S-24693]** **A counter with a thousand instances is read into the room its last read took** (`PdhCounter.Room`). Asking Windows how much room is needed
  cost as much as the read, and was done every time. A name is known by its place in the last read, and looked up only where that one differs
  (`PdhQuery`, `GpuEngines`).
- **[S-24694]** **A bar under every coloured region is one plain part**, without its regions being worked out (`MeterBars.Parts`): most bars of most graphs.
- **[S-6611]** The GC's gen0 budget is 4 MB (`GCgen0size`, compiled into the Native AOT binary as a
  runtime option, `Themia.App.csproj`), so its ceiling is 6 MB instead of about 15 MB: the managed heap
  holds a few MB of live objects, and the default budget kept 15 to 25 MB committed for garbage not yet
  collected. The switch check's first line prints the ceiling in force. Ordinary view
  ([S-1885]), Debug AOT, with the view emptied again: GC committed 18.7 MB, now 9.4 MB; private
  141.6 MB, now 132.8 MB. The price is more gen0 collections, each over a heap of a few MB. A JIT
  build (`dotnet build`) keeps the default.
- **[S-6612]** At start (after the single-instance hand-off) the process lowers its memory priority to
  below normal (`SetProcessInformation`, `ProcessMemoryPriority`, `MemoryPriority.Lower`), so under
  memory pressure Windows repurposes Themia's trimmed pages before those of the apps the user works
  in. Not low: the surface is on screen and redraws every second (the clock, the meters), and pages
  taken from it before a background indexer's would fault back in on the next tick. A refusal is
  logged, never fatal. It changes nothing while memory is plentiful; the switch check applies it as
  the app does and prints the priority in force. Not done, on purpose: EcoQoS
  (`ProcessPowerThrottling`). It is the whole process or nothing, and the same process plays a
  video stream, the audio visualizer, the intros and every drag of edit mode; on the efficiency
  cores at a lower clock those frames come late, and an idle Themia already sleeps between ticks.

## Persistence

- **[S-40]** Writes are **atomic**: serialise to a sibling temp file, then move over the target, so a
  crash mid-write cannot leave a truncated document.
- **[S-49]** The move over the target (`AtomicFile.Replace`, every store's atomic write: state,
  notes, accounts, tasks, habits, screen time, sync vault, settings export, boot guard) is retried
  on an access-denied or sharing/lock-violation error only, at most 5 attempts with a doubling pause
  from 10 ms (150 ms in all), each refusal logged: an indexer or a virus scanner holding the fresh
  file without delete sharing refuses the rename for a moment (seen as a flaky
  `Access to the path is denied` in the note store's concurrent-writers test). Any other error, and
  the last attempt's, is handled by the store as before.
- **[S-41]** There is a **single writer**, and saves are coalesced. The live state is the UI thread's alone: every
  change asks for a save (`StateWriter.SaveSoon`: `Mutate`, the end of a drag or resize, an undo step; a change made in
  place outside `Mutate`, a widget's own config or an alarm that switched itself off, through `AppHost.SaveSoon`), the UI
  thread's one-shot timer (`StateWriter.SaveDelay`, 400 ms, started again by every ask) takes the state's bytes there
  once the changes pause (`StateSnapshot.Take`), and the store writes them on the thread pool through its one gate, a
  newer snapshot replacing one still queued. The store is never handed the state: no member of `AppStateStore` takes
  or keeps an `AppState` (`AppStateStoreTests.S41_`). *(Until 2026-11-20 it kept the live object and serialised it on
  the thread pool: a widget list changed mid-write threw and lost that write, one that did not throw could write a
  rect half moved.)*
- **[S-42]** `FlushAsync` takes the write gate *before* reading the pending snapshot, so a flush that
  finds nothing queued still waits for an in-flight write to land. Reading the snapshot first let a
  shutdown flush return while a debounced save was mid-write, i.e. "flushed" without durability. At exit the
  state is taken once more as the closed surfaces left it (a widget writes its last words into its config as it
  detaches), asked for or not, and flushed (`StateWriter.FlushAsync`).
- **[S-43]** Load distinguishes **absent** from **corrupt**. A missing file is a fresh profile. A
  file that is empty, unparseable, or from a newer `schemaVersion` is corrupt: defaults are returned,
  loudly, and the original is **moved aside, never deleted**. The file of Themia 1.0.1 is neither: it is upgraded
  ([S-24050]), and kept beside the new one ([S-24051]).
- **[S-24322]** **Unreadable is neither.** A state file another program holds (a virus scanner, a backup, a sync client at sign-in) is read
  sharing everything and asked for again as [S-49] does (`AtomicFile.ReadText`). Where it still cannot be read the defaults stand in for this
  run, nothing is written over it (`AppStateStore.IsUnread`; a start saves its layout at once, which until 2026-12-26 replaced the user's
  whole layout with the starting one), and a notice that stays says so: restart to get the layout back, changes until then are not kept.
  Tests `AppStateStoreTests.S24322_`.
- **[S-44]** A loaded document is repaired back inside its invariants rather than rejected — dangling
  ids, duplicate ids, a config's own out-of-range values, out-of-range design values and
  off-screen geometry are all fixed, and every repair is reported. A config cannot disagree with its
  widget's kind any more: the config's discriminator is the kind ([S-6908]).
- **[S-45]** Closed sets are enums, not strings (`FillKind`, `AppTheme`, `ClockStyle`), except the
  sets other assemblies extend: widget, provider, feature and cadence ids are validated ids, closed by
  the registry compiled in ([S-6900], [S-6902]). Widget config is a discriminated union with the discriminator written into the JSON,
  so a config can never be silently read as the wrong widget's shape. An unknown widget kind is
  dropped with a report, because this build cannot render it at all ([S-1900]).
- **[S-1900]** A widget whose kind is a name this build does not have (a removed widget, a hand edit)
  is taken out of the document **before** the typed read (`StateDocument.Parse`, by its config's `kind`
  string), and each one is reported ("dropped widget 'calc' of unknown kind 'calculator' from view 'Desk'"); the rest
  of the document loads. The typed read would otherwise refuse the whole file over one widget and
  set it aside. A property the model no longer has (a widget's old `parentId`) is ignored like any
  unknown JSON, so a widget that sat in a removed container loads on the desktop at its own rect.
  Validation, not migration ([S-1050]).
- **[S-6908]** A widget is known by its config's `kind` (its module id, [S-6900]). A widget whose
  id no module in this build declares (a settings file from a build with a module this one lacks, a
  hand edit), or whose id is not an id at all, is dropped on load like an unknown kind ([S-1900]):
  taken out element by element before the typed read (System.Text.Json would refuse the whole
  document over one unknown discriminator), named in the load's log line with its id and its view
  (one line a kind, with its count and every widget it took: "dropped 2 widgets of unknown kind 'hello': 'w3' from
  view 'Desk', 'w9' from view 'Desk'"; a kind the app removed goes from every view at once, as the weather facts
  widget did when it became a widget a fact, [S-13900]), and gone from the next save. No
  placeholder card, no raw JSON kept. A deliberate exception to "never delete user data on a
  recoverable error": nothing this build can do brings a widget without its code back (Q15). So is a
  widget without a config (it has no kind). A widget's own `kind` beside its config's, which files
  from before ids carry, is not read and no longer written. A known id with a broken config is
  repaired by its own rules ([S-44]).

## Failure rules

- **[S-60]** No Win32 callback may let a managed exception unwind into native code. The command
  window's `WndProc` and the monitor enumeration callback each wrap their whole body and fall
  through.
- **[S-61]** Every GDI handle is freed on all paths. `SetWindowRgn` takes ownership of the region on
  success, so the handle is deleted only while still owned and on every failure path.
- **[S-62]** No error is silent. Every catch either handles, logs, or is annotated with why ignoring
  it is correct.
- **[S-63]** One failing display, widget or tick subscriber must not cost the user the others:
  surface creation, tick dispatch and log sinks all isolate per-item failures.
- **[S-64]** Themia puts **nothing** in the notification area. It is wallpaper with widgets on it,
  not a program the user runs, and a permanent tray entry says otherwise. That removes the menu the
  app used to hang everything off, so what it was the only route to has to live somewhere else:
  edit mode on a global hotkey, and everything that menu offered on the edit toolbar.
- **[S-65]** **Ctrl+Alt+W** toggles edit mode, registered `MOD_NOREPEAT` so a held key does not
  toggle it dozens of times a second. Edit mode is reached by this hotkey and by launching Themia
  again ([S-66]); the line **Edit mode** leads there too and back out: one line with one wording on every
  right-click menu (a card's in and outside edit mode, [S-1743], [S-1758]; empty surface's in edit mode, [S-1744]; a
  desktop icon's of either source, [S-5582]; empty desktop's, [S-5551]), under its pencil on and off ([S-23970]), running the one toggle (`ShellCommand.ToggleEditMode`,
  `SetEditMode`; `shell.menu.editMode`, English only so far). *(Until 2026-11-14 the line read Edit layout / Done
  editing on a card and Edit widgets on empty desktop, and a desktop icon's menu had none; user report: "the right
  click context menu does not allow to lock / unlock". 2026-11-14 to -16 it was Unlock widgets / Lock widgets with a
  padlock; owner, 2026-11-16: "unlock widgets should be renamed into edit mode".)* A
  double-click on a widget does **not** enter edit mode (user decision 2026-11-07, issue 75): a click
  on a widget opens what it is about ([S-2000]), and waiting out the double-click time before every
  such click was the reason the first attempt was retired. Another program may already own the
  combination; that is logged as an error and leaves a working app, because launching Themia again
  still reaches edit mode. The hotkey is unregistered on shutdown — one that
  outlives its window is a combination nothing can claim until the session ends, including the copy
  the user starts next.
- **[S-66]** Launching Themia while it is running **activates the running copy** instead of starting
  a second. Two processes drawing two widget layers over one wallpaper is indistinguishable from
  one, and with no tray entry there is nothing left to tell them apart by. The running copy is found
  by its command window's class name, which must therefore stay stable across versions. Started
  again **by hand** (Start, a shortcut, `Themia.exe` with no argument), the running copy enters edit
  mode and opens the edit bar's **settings menu** ([S-3520]) at its first level under ⚙ on the main
  display (the primary monitor's), the keyboard in it: Themia has no window, so that is what
  starting it again opens, as Karpo's every way to its settings opens the edit bar's menus. Edit mode
  already on, it stays on and ⚙ opens all the same (already open, it goes back to its own rows); another of
  the bar's menus open there closes, and a placement in progress is dropped. Started again **at
  sign-in** (the Run entry's flag or the package's startup task, [S-934]) it does nothing: a second
  autostart entry never throws edit mode up over the desktop. The copy that stands down says which
  in the activation message (`SecondStart.Encode`); any other value is logged and ignored
  (`SecondStart.Decide`, a trust boundary); a start by hand hands the foreground on
  (`AllowSetForegroundWindow`) so the menu gets the keys. Tests `SecondStartTests`.
- **[S-67]** Quitting is offered nowhere in Themia's own chrome: no settings line since [S-3532] retired, and
  never a button beside **Done** (it is the only action there that cannot be undone and **Done** is the one
  the user presses constantly); Themia ends with Windows' session, or as Uninstall closes it ([S-3582]).
- **[S-68]** **A flag Themia does not know starts nothing.** The start's first argument is classified
  before anything else (`StartArguments.Classify`): no argument or a value is the app, as is the Run
  entry's `--autostart` ([S-934]); `--render` or `--check` runs a render command and exits ([S-69]); any
  other argument starting with a dash prints an error naming it (stderr and the log) and exits with code 2,
  never starting the app and never reaching the hand-off of [S-66], which would toggle the running copy's edit
  mode. Tests `StartArgumentsTests`.
- **[S-69]** **The renders and checks are one command surface.** `Themia.exe --render <name> …` draws off-screen
  to files and exits; `Themia.exe --check <name> …` runs a check, says each expectation `ok` or `FAIL` (stdout and
  its text file), ends with `<name>: PASS`, `<name>: FAIL (n)` or `<name>: CRASHED`, and exits with its verdict. Every
  command exits 0 drawn or passed, 1 on a failure (a render that could not draw what it was asked), 2 when it threw
  (also when its UI thread threw something nobody caught while it ran, a layout cycle for one: the app carries on over
  such a throw, a render says `render: unhandled on the UI thread: …` and never calls the half-laid card drawn),
  64 on a wrong command line (an unknown name, a missing or wrong argument: nothing ran; the usage is printed). The
  verb is the first argument only ([S-68]); the name follows it. The commands are one registry (`RenderCommands`;
  Core's `RenderCommandLine` parses and holds the codes): `--render list` prints each with its usage, so the list of
  renders is generated, never kept by hand; `--render states <Kind>` prints one kind's catalog entry. A Release build
  has `--check add-pictures` ([S-11854]) and `--render list` alone. What every render shares is one harness
  (`RenderHarness`: the off-screen window, the design its `--theme` and `--design` ask for, a ticker, preview card
  hosts, the services its cards read, the cleanup whatever threw); the checks that need the desktop build a real host
  and surfaces on stand-in displays over a detached store (`StandInDesktop`). A command may read the application theme
  it draws in before the resources load (a scene's own; a ready-made group and the family walk dark unless `--theme
  light`). No render or check sleeps for a fixed time: each waits through the harness's one settle ([S-15900]) and a
  stand-in desktop through its ready signal ([S-15902]); a run ends with one `settle:` line (how many settles, how long,
  how many hit their ceiling). Tests `RenderCommandLineTests`.
- **[S-15900]** **A render settles on its page, never on a clock.** `RenderHarness.SettleAsync` (the app's
  `RenderSettle`; Core's `RenderSettling` decides) looks at a page once a frame (the compositor's own clock): laid
  out; while anything under it is still loading (a bitmap read from a URI, the host's loads announced through
  `LoadWatch`: a file's or desktop icon's shell icon, a thumbnail, a folder's count, a picture read from disk, a live
  preview's cards shown on their samples (`SampleCards`); a replayed recording's answers; what the caller names, such
  as a lookup's search, `PageView.DebugSearching`, or for a shot that draws a search still waiting on purpose only its
  typing settling, `DebugTyping`) it waits for that; then, from the page's fourth frame on (a page is never drawn to a
  bitmap while it first draws), it draws the page to one small bitmap (its long side at most 1024 px) each frame until
  the picture is the same `RenderSettling.QuietFrames` (2) frames in a row, so an entrance, a glide or a fade has
  ended. The page's tree is walked for its loading bitmaps and what turns forever seldom (as the settle starts, after
  8 looks that changed, and once more before it calls the page settled): a walk wraps every element it passes, and a
  settle allocates nothing per frame (its looks drawn into two buffers kept for the run, one frame handler). All under
  one ceiling (`RenderSettling.DefaultCeiling`, 15 s; a page's own signal, the add page's pictures, a minute): past it
  the run says `settle: <what> NOT SETTLED after n s: still loading …` (or `the picture was still changing at (x,y w×h
  DIPs: the elements there)`) on stdout and in the log and takes the picture as it stands. A page that only has to be
  laid out before something is measured on it (a flyout hung at its height) skips the picture. A menu is waited for by
  its popups opening and closing (`RenderSettle.PopupsAsync`), a check that reads a model after a step and draws
  nothing by the UI thread's queue drained (`IdleAsync`), the card's own drag steps a frame apart. What stays a time
  is a time on purpose and says so: a pose frozen at its moment (the motion render's ms are the pose's), `--hold` and
  `--interrupt` (the startup check's moment), `--live`'s real input paced as a hand moves, the switch check's dwells
  and soaks (what the process holds that long after is what it measures), the layout editor's `waitMs`. Tests
  `RenderSettlingTests`.
- **[S-15901]** **What turns forever is no change.** A settle compares two looks at a page byte for byte, outside what
  turns forever on purpose (an active indeterminate `ProgressRing`, masked by its box and a ring's size round it, as
  its animation draws past its box; an indeterminate `ProgressBar`, by its box; the caret of a focused text box, which
  fades in and out as long as it has focus, masked a few DIPs round it): a loading state or an inline box open for
  typing settles like any other. Tests `RenderSettlingTests.S15901_`.
- **[S-15902]** **A stand-in desktop is ready when its surfaces are at rest.** `StandInDesktop.ReadyAsync` settles every
  surface (or one) with what keeps it from rest as its busy signal (`DesktopWindow.NotAtRestForCheck`: its root not
  loaded, no usable size, its first layout pass not run (`IntroArming.StartupPending`), an intro playing): the checks
  wait for it after a show, a mode, a move or a drop, never a diagnostic's sleep. A check that draws no picture (the first
  drag, the drag and UI benches) asks for it without the picture compare: at rest and nothing loading is ready, so a
  live reading (the PC's own sound in a visualizer) cannot hold it to the ceiling.

## Not on this machine (UNAVAILABLE)

User request 2026-10-19: "if there is no brightness to set it should still show the slider just
greyed out … do the same for the battery widget". Owning files: `Themia.Sdk/Widgets/Unavailable.cs`
(the figures), `Themia.Sdk.WinUI/Widgets/UnavailableLook.cs` (the look). Tests `UnavailableTests`.

- **[S-1940]** A widget whose subject is not on this machine (no battery, no display brightness, no
  output device, no graphics adapter, an output the capture cannot reach, a quick setting Windows does
  not offer here) draws its own content, the same ladder and parts as when the subject is there, in
  the family's disabled role (`UnavailableLook`: `ColourRole.TextDisabled` for text, glyphs and a
  level's fill, [S-6706]; its controls `IsEnabled = false`). Nothing on it takes a click, the wheel, a key or a menu;
  the reason is the tile's tooltip and help text. No empty state replaces it. Not this rule: a widget
  waiting for setup ([S-1862]), an online widget's states (the kit's), a list whose items are data that
  is simply not there (Bluetooth devices, notifications, removable drives, a drive not connected:
  their own states stay), and the properties menu (its options stay hidden where they change nothing).
  As built: Brightness [S-4445], Volume ([S-21016]), Mixer ([S-19762]), Battery details and GPU
  details ([S-1942]), GPU [S-433], Audio visualizer [S-14265], the quick-setting toggles ([S-3904]: their
  own item in its disabled state) and the power buttons (already so). The Battery without a battery says so,
  no graph and no track ([S-21446]).
- **[S-1941]** What the content stands at (`Unavailable`): a level part (a slider's thumb, a battery's
  fill, a ring's sweep, a gauge) at the middle, `Share` 0.5 (`Percent` 50 on a
  slider), claiming neither empty nor full; a number is never made up: the figure reads "--" ([S-82]).
  Only a thing not on the machine stands at the middle; one that is there but unreadable right now is
  [S-82]'s dimmed "--" with an empty part. A meter's history is an empty plot ([S-20747]).
- **[S-1942]** A detail widget's sheet for a thing not on this machine (`Unavailable.Sheet`): the hero
  "--" and the facts it leads with when the thing is there, each "--", labels and figures dimmed, the
  reason the tile's tooltip (battery: time left, health, full charge and design capacity, cycle count,
  voltage; GPU: load, temperature, GPU clock, memory clock). `--state unavailable` renders it.

## Clipboard & transfer between displays

- **[S-70]** In edit mode the surface handles **Ctrl+C / Ctrl+X / Ctrl+V / Ctrl+A**,
  **Delete** and **Escape**, each acting on the whole selection ([S-1592]). The cards are focusable,
  because with nothing focusable in the tree no `KeyDown` is raised at all and the shortcuts never
  fire. Clicking empty surface also takes focus, so the shortcuts keep working after clicking away
  from a widget. Escape backs out one step: placing, then the selection, then edit mode ([S-1583]).
- **[S-71]** The clipboard is **in-process**, not the system clipboard: the payload is a live widget
  configuration, and putting it on the system clipboard would clobber the user's actual clipboard.
- **[S-72]** A clipboard entry is a **snapshot** of the selection — every selected widget ([S-1588])
  — with configs and relative layout. It survives the originals being moved, reconfigured or deleted.
- **[S-73]** A **cut is a mark**, not an immediate removal: the originals stay until a paste
  **lands**, so changing your mind — or cancelling the paste's placement — costs nothing. A cut is
  consumed by the one paste that lands (landing it twice would mean moving the same widgets to two
  places); a copy stays available for repeat pastes.
- **[S-74]** A paste never drops widgets at a computed spot: it starts a placement ([S-1587]) on the
  display under the pointer, and the clipboard's widgets follow the pointer as one block, centred on
  it, snapped and clamped as a block ([S-1584]) until a click lands them in the view of the display
  clicked on.
- **[S-75]** A landing removes what it moves and adds what it places in **one** mutation, so a cut
  across views can neither duplicate a widget nor lose it, and pasting a cut back into its own view
  leaves exactly one of each. A pasted cut is a **move**: the widgets keep their ids ([S-1590]).
- **[S-76]** A drag that ends with the pointer over another display hands **every dragged widget**
  to that display's surface, keeping their identity ([S-1591]). Only when the destination shows a
  **different** view — when both show the same view the widgets are already on both, so moving them
  would be a no-op that rewrote their positions against the wrong screen.
- **[S-77]** The drop **point**, not the dragged rects, decides the destination: those are kept in
  reach of their own screen ([S-09]) and are clipped at its edge ([S-6608]), so they never show on
  the next display. The held widget's centre goes to the point, the others keep their offsets to it,
  and the block is kept in reach of the destination's work area as a whole: a point over the taskbar
  counts as that display and the block lands clear of it ([S-841], [S-855]).
- **[S-78]** While widgets are dragged, a **ghost** shows where they would land — one outline per
  widget — on the display under the pointer, only when that display would really receive them
  ([S-76]), with the cards on the screen they are leaving faded. Only a move hands widgets across; a
  resize that ends over another screen is still a resize.

## No backwards compatibility

Themia 1.0.1 is in the Microsoft Store since 2026-12-07 and has users; what is on this branch since is not released. So what
a release wrote is upgraded, and what none wrote changes in place. Validation of
corrupt, hand-edited or wrong-typed data at trust boundaries is another matter: that is robustness, rejected or
repaired to defaults and logged, never an upgrade. S-1050..S-1059.

- **[S-1050]** **A saved shape a released version wrote needs an upgrade step with a frozen file; an unreleased one changes in
  place.** The one step there is reads the state file of 1.0.1 ([S-24050]). Nothing else reads an older shape: no
  migration between unreleased schemas, no legacy-key reader, no "old shape" repair, no flag, and none may be added.
  `WidgetConfig.Repair()` only clamps ranges and drops values a hand edit made unusable. Changing the schema, a kind or a
  setting 1.0.1 had means `StateUpgradeTests` must still pass: the step then writes the new shape. The next release's file
  is frozen when that release is tagged, once the shape changes after it.
- **[S-1051]** `AppState.CurrentSchemaVersion` is read, and schema 1 through its upgrade ([S-24050]). A newer state file is
  refused (`NewerSchema`), any other older one (2 and 3, never released) as not supported (`NotState`); the file is set aside as
  `.corrupt`, the first-run desktop starts, and the user is told. The same holds for the settings import. Test
  `StateUpgradeTests.S1050_`.
- **[S-1055]** A value of a closed set (an enum) that names none of its members (a hand edit, a member renamed
  or removed) is put back, before the typed read, to what a fresh object of its type holds there (left out where
  that is none), loudly, one line each (`design.borderStyle: "wavy" names no value; using "Solid"`); the rest of
  the file loads. The typed read would otherwise refuse the whole file over one word and start a default desktop.
  The pass walks the serializer's own metadata (`StateDocument`), so every enum in the state is covered, a widget's
  config's too, without a list; a property read by a converter of its own (a widget's style, a lenient list) is
  left to it, and a number that is no member reads and is the repair's. The same holds for any other plain value its
  type cannot read (a setting whose type changed in place, a hand edit):
  `views[...].widgets[...].config.connectedOnly: 1 is no Boolean; using False` (2026-11-23, a regression: one such value
  refused the whole file). Tests `AppStateStoreTests.S1055_`.

## The state file of 1.0.1 (UPGRADE)

What a Store user's `state.json` becomes when Themia is updated from 1.0.1 (schema 1). Owning files: `Storage/StateUpgrade.cs` (the one
step, pure, on the parsed JSON), `Storage/StateDocument.cs`, `Storage/AppStateStore.cs`. Tests `StateUpgradeTests` over
`Fixtures/state-1.0.1.json`, a frozen file 1.0.1's own code wrote, with every kind it had. S-24050..S-23959.

- **[S-24346]** 1.0.1's one colour goes to the side of the mode it was made for ([S-24340]): the mode set, or with Windows' the one
  it reads in; the other side follows it. A design that was a style gets both of that style's sides, so it still is that style
  (`StateUpgrade.UpgradeColours`). Test `StateUpgradeTests.S24346_`.
- **[S-24050]** A document of schema 1 is turned into the current schema before anything else reads it
  (`StateUpgrade.FromRelease101`, called by `StateDocument.Parse`), so the app's own file and a settings import are read the
  same way. Views, their names, icons and colours, the displays' views, scales and view bars, the design, the preferences, the known desktop items,
  every widget's look and its account, note and habit list ids are kept. What was done is logged, a line a
  widget whose kind changed. A setting nothing stands for is dropped by the load, by name, as any unknown key. What was upgraded
  loads again without a repair. A damaged file is refused or mended as any other.
- **[S-24051]** The old file is never lost: before the first save over it, a copy goes beside it as `state.before-upgrade-<stamp>.json`
  (whole or not at all; one of the backups, [S-24985]). Where that fails nothing is saved over the old file, an error is logged, and the next
  save tries again. Loading writes nothing.
- **[S-24566]** **A drawing leaves the state file** ([S-24565]): 1.0.1 and every build until 2026-12-26 kept a scratchpad's strokes in its widget.
  Each drawing, and each scratchpad the user named, goes to the drawings' own store as it stands in the file (`StateUpgrade.MoveDrawingsOut`,
  at the app's start and for an import), named by the user's title or "Scratchpad", "Scratchpad 2"; the widget then shows it. Its id
  is made from the widget and the strokes, so a start that never got to save makes no second one. The drawings are on
  the disk before the state without them is saved (`AppHost.TakeDrawings`), and the old file is kept as after any upgrade ([S-24051]).
  Tests `StateUpgradeTests.S24566_`.
- **[S-24052]** A widget's box, fractions of the whole monitor then, is whole cells of its view's grid, counted from the corner of the visible desktop
  ([S-19100], [S-20890]): each edge on its nearest line, so within half a cell of where it was, and shared edges stay shared. The
  view's visible part becomes the arrangement's area. The desktop icons follow [S-24805].
- **[S-24805]** **A display that showed no desktop icon starts with them off** (`StateUpgrade.HideIconsWhereNoneWere`): until 2.2.0 a view showed the icons
  chosen for it, then every view showed them all, now each icon is on one view ([S-24950]). In a file that does not name `displaysWithoutIcons` (every one since does), each
  display whose view has no icon at all is named there ([S-24803]), unless nothing was known on the desktop; `newIcons` and the stand-ins'
  `fallbacks` are taken out. An icon that was on no view gets one. Tests `StateUpgradeTests.S24805_`, against a file 2.2.0 wrote.
- **[S-24053]** 1.0.1 did not write how large the screen was; the grid is found from the boxes, which stand on its lines
  (`StateUpgrade.GridFinder`): of the common screens at every scale, the one where the most desktop icons have an icon's size,
  then where the most edges are on a line, then where what the visible part leaves is a taskbar (48 or 40 DIPs), then the one most of the file's views may have
  been on, then the more common. A screen not listed is found by its lines. A wrong pick is shown scaled ([S-20891]), nothing worse.
- **[S-24054]** **Kinds that went** become the one that shows the same: `batteryCharge` Battery, `cpuLoad` CPU, `cpuCores` CPU showing each processor, `gpuLoad` and
  `gpuEngines` GPU, `memoryInUse` Memory, `driveActivity` Disk, `exchangeRate` and `exchangeHistory` Stock showing the exchange rate, `stockHistory`
  Stock, `screenTimeChart` Screen time (Days, or Month for its calendar), `screenTimeDonut` Screen time apps (Split gauge), `weekPlanner` the Week,
  `meetings` the Agenda, the Calendar's week, day, agenda and year styles the calendar of that span, the Habit tracker's heatmap
  Habit history, `metrics` the widget of its reading (hours of sun: Daylight; nitrogen dioxide and the two indexes: Air
  quality), the USB sticks and network drives Drive and Drives, the power buttons Power (`gpuEngines`, the drives and Power by the kinds' own merges, [S-14713]).
  The Character and the Divider have nothing that stands for them ([S-6277], [S-6278]) and are dropped, by name.
- **[S-24055]** **Settings under another name** keep the choice: a switch for a part of a widget (seconds, day numbers, a
  source, a preview, a date, a path) is in or out of the hidden parts, the one account and list of Tasks are its accounts and
  lists, the parts Music shows are those it does not hide, and a style that was renamed is the new one.
- **[S-24056]** A rolled-up fence has its open box again and is rolled up in its title bar; every fence takes the size and layout the desktop's icons
  had, which its own followed.

## Displays (WP2)

The display watcher, stable monitor identity, the per-display switch and scale, and the geometry
model that keeps widgets still when the taskbar changes (S-840..S-859).

- **[S-840]** The grid and every stored fraction are of the **whole monitor's size** in whole cells (its extent,
  `ScreenMetrics.Width`/`Height`: the monitor's DIPs floored to 10, [S-19621]; the strip past them narrower than a cell),
  taskbar included, and counted from the corner of the display's **visible desktop** ([S-19100]). The surface window covers the monitor's bounds but its last pixel row ([S-23]; a pixel short at the foot,
  `GridGeometry.SurfaceWindow`, so the shell never takes it for a full-screen app); `Metrics` is the monitor's bounds in
  DIPs, never that window's client rect ([S-11892]); the snap grid overlay spans it. Resizing, moving or auto-hiding the taskbar therefore
  never rescales a widget and never rewrites a stored place ([S-19104]); a taskbar or dock at the left or top moves the whole layout with the visible desktop's corner ([S-19100]). Was: the window and
  the fractions followed the work area, so every taskbar change rescaled every widget; then (until 2026-12-12) the layout began at the monitor's corner, so a view shown on two displays kept a taskbar's width free on both sides of both.
- **[S-841]** The **work area** is the region *new* geometry may use: `ScreenMetrics.Allowed`, the
  visible desktop's size as a fraction of the layout's extent ([S-19621]; at most all of it), from the layout's corner (`GridGeometry.DisplayScreen`: it always begins at 0, 0). Placement, drag, resize, paste,
  drop and duplicate settle against it ([S-6608]), so nothing is lost under the taskbar; a rect that
  does not fit shrinks to it, one pushed out of reach slides back to the visible minimum keeping its
  size (a gesture may leave the rest of it behind the taskbar, [S-6608]; a placement lands clear, [S-11]), and one
  dragged by the taskbar's edge lands on the nearest grid line ([S-24500]); every rule that stores geometry
  counts the work area in grid lines (`ScreenMetrics.GridArea`, [S-19624]), chrome the work area itself (the display's own
  DIPs, its strip past the last cell included: `GridGeometry.WorkAreaDips`). A widget or icon that a taskbar at the right or the foot
  later grows over **stays where it is stored** ([S-19104]) and is shown scaled clear of it ([S-20891]); the part of one the user hung over
  the taskbar is clipped ([S-851]): load validation keeps it in reach of the whole screen only. For a view shown on several displays the work area is the part every one of them holds ([S-855], [S-19101]). An unusable work area
  (non-finite, empty, off the monitor) allows the whole screen. An auto-hidden taskbar reserves
  nothing, so the whole screen is allowed.
- **[S-842]** A display's id is its monitor **device interface path** (from
  `DISPLAYCONFIG_TARGET_DEVICE_NAME.monitorDevicePath`, lower-cased), never `\\.\DISPLAYn`, which is an
  ordinal Windows re-deals on every topology change. Every per-display setting (`MonitorViews`,
  `DisabledMonitors`, `MonitorScales`, `ViewBars`) is keyed by it. The DISPLAYCONFIG structs match the
  SDK byte for byte (a `LUID` is two 32-bit halves, never a `ulong`, which pads the header to 24 bytes
  and gets every lookup refused with `ERROR_INVALID_PARAMETER`); their sizes are checked and a
  mismatch, a per-path lookup failure or a failed query is logged with its Win32 code.
  `ERROR_INSUFFICIENT_BUFFER` (topology changed between sizing and querying) re-sizes and retries.
- **[S-843]** A monitor with no device path (a virtual or remote display, or a panel still waking)
  falls back to its GDI name, flagged unresolved and logged. An unresolved id is never *given* a view
  assignment: it shows the active view until it resolves, so a waking panel does not store a binding
  under a key the next display change abandons. One that already has a view (a permanently path-less
  display) keeps it. When the path appears, the same pass re-keys the fallback to the real id before
  planning (`DisplayPlan.Rekeys` / `AdoptResolvedIds` / `SurfaceRekeys`): whatever is stored under the
  ordinal (view, on/off, scale, view bar) moves to the path, replacing the path's own entry (it is what
  the screen showed; where no surface ran under the ordinal, [S-24762]), an ordinal with nothing stored moves nothing, and the surface is re-keyed in
  place, so the screen keeps its view and its widgets are not restarted. Monitors that report one
  device path in one enumeration (`DisplayIdentity.Separate`): the first keeps it, every later one
  falls back to its own GDI name the same way, logged, so each screen keeps a surface and its widgets
  (classic #176: two identical monitors, and the second screen showed nothing).
- **[S-844]** One display pass (`AppHost.ReconcileDisplays`, plan in `DisplayPlan.Reconcile`) builds,
  closes and updates surfaces, matched by stable id, so a surface follows its panel whatever order
  Windows enumerates them in, and a surviving surface keeps its cards (a taskbar change restarts no
  widget). A surface whose window died is closed and rebuilt. Startup, display messages, the
  per-display switch and an import all go through it.
- **[S-845]** Per-display switch: a display in `DisabledMonitors` gets no surface, so its whole screen
  passes through to the desktop. The last display Themia is on cannot be switched off (the toggle is
  disabled and the host refuses). If every connected display is off anyway (the only one on was
  unplugged), the primary is shown without changing the setting.
- **[S-846]** An empty monitor enumeration builds nothing and closes nothing: it is a driver
  mid-change, and the next display message runs the pass again. No phantom fallback surface.
- **[S-847]** `DefaultViewForNewDisplays` (Display ▾ › New displays show, [S-3545]): a display without a
  view shows that view, shared rather than claimed. Unset ("The last view shown"), it shows the
  active view: the last one the user showed anywhere ([S-19]). Was: unset gave each new display an
  empty view of its own.
- **[S-848]** The watcher is the command window: `WM_DISPLAYCHANGE`, `WM_SETTINGCHANGE` with
  `SPI_SETWORKAREA`, `WM_DPICHANGED` and Explorer's `TaskbarCreated` each request a pass. Requests are
  **coalesced, not timed**: the first queues one pass at low dispatcher priority, behind the rest of
  the burst; a later message queues the next. It is subscribed before the first surface is built, so
  a change during startup is heard.
- **[S-849]** Each pass also checks every surface's window rect against its monitor and re-places one
  that moved. A display-scale change resizes windows to a rect Windows scales from the old one; the
  surface's rasterization-scale change requests a pass so it is put back over its monitor.
- **[S-850]** Per-display **widget scale** (`MonitorScales`, 50–200 %, 100 % stored as no entry)
  magnifies widget content only: the card's cell stays where it is and the same size, the content is
  laid out at cell ÷ scale and render-scaled back up, so a view discloses less at a bigger scale
  ([S-663]). Each widget's own ([S-6532]) multiplies in through the same path; there is no
  app-wide one ([S-3590]).
- **[S-851]** The hit region never covers the taskbar: it is the work area itself (not the whole
  window), in edit mode and outside it ([S-21]). A widget the taskbar has grown
  over is clipped there (`SetWindowRgn` clips painting as well as input) rather than moved. The
  rectangle is one pure rule (`GridGeometry.SurfaceRegion`: the work area relative to the window,
  never past it), so a strip another program reserved as an appbar (the taskbar, a dock such as Karpo
  holding its space) is never painted on or clicked through to, whatever the z-order is; it is set by
  one call from one place and re-applied on every path a new work area arrives by ([S-848]; the
  guards in `DockGuardTests`). A dock that only **floats** over the work area without reserving a
  strip is not in the work area, so the region cannot leave it out: there the z-order alone keeps
  the widgets under it ([S-20], [S-33f]).
- **[S-852]** The edit bar ([S-3500]) and the placement hint sit inside the work area
  (`GridGeometry.AllowedDips`), the bar on its edge ([S-24882]), so a taskbar on the top edge does not cover them.
- **[S-853]** Display ▾ ([S-3543]) names its display by the monitor's name ("(primary)" on the
  primary) and its resolution, the id never shown, and holds its widget scale and its view bar
  ([S-3544]); its Show Themia on lists **every connected display**, switched off or not ([S-3545]).
- **[S-854]** **Nothing writes geometry before a surface's metrics settle** (owner's report 2026-11-15:
  at start each surface laid out at 3840 × 2160 at scale 1 before its real 2560 × 1440 at 150 %, and the
  icons aligned and a clock refitted on that first pass were stored on a grid 1.5 times too fine). A
  surface is settled once its root has loaded with a positive rasterization scale (`SurfaceMetrics.SettledScale`,
  `DesktopWindow.TrySettleMetrics`), and unsettled again by a scale change until the display pass that
  puts its window back ([S-849]). A layout may be drawn at provisional metrics; nothing that stores a rect
  runs by them: the icons' alignment ([S-5589]), their settle ([S-5562]),
  the reconcile's arrivals ([S-5520]: a read of the desktop before then waits, its renames kept) and an
  icon-size rescale run only when every live surface has settled (`SurfaceMetrics.AllSettled`). The settle is one event per surface
  (`AppHost.SettleSurfaces`, also at the end of each display pass) that runs what waited. A pass at
  provisional metrics then real ones stores what the real ones alone do. Tests `SurfaceMetricsTests`,
  `SettledMetricsTests` (Modules).
- **[S-855]** **Every taskbar is kept clear by placement, on every display that shows the view; a gesture may still go over one ([S-6608]); no stored place is rewritten for one ([S-19104])** (owner, 2026-11-20: "themia does
  not properly take the taskbars into account, when i show the same view on two screens it calculates the center
  without the taskbar this leads to hidden widgets on both screens. fix this. (happens on left and right taskbars
  like i have it.)"; two 2560 × 1440 panels side by side, the taskbar on the left of one and on the right of the
  other). (1) **A view's work area is the part of the layout every display showing it holds on its visible desktop**
  (`GridGeometry.Shared`, `SharedAllowed`; a surface's `Metrics` carries it, through `AppHost.SharedLayout`; [S-19101]):
  placement and its ghost, a paste, a hand-off, a drag, a block's move, a resize, the arrow keys, a refit, the desktop
  icons' arrivals, settle, auto arrange and sort, and the fences all lay geometry inside it, so what is put on one
  display is clear of the other's taskbar; each display's own chrome (the edit bar, its flyouts and the add page, the
  view bar, the notices, the placement line) stands in its own work area (`DesktopWindow.WorkArea`). (2) **A taskbar's
  edge is a strip's** (`GridGeometry.Strips`, `ScreenMetrics.Bars`): a side of the layout where the work area ends
  inside the display, on this display or another showing the view (the taskbar on any side, a dock registered as an
  appbar). A gesture may take a widget over it to the visible minimum ([S-6608]; owner, 2026-11-21: "the widgets should
  be able to go over the screen"); what is **placed** lands wholly clear of it (`GridGeometry.Land`,
  `BlockGeometry.PlaceAt`/`Land`: a new widget, a paste, a ready-made group, a hand-off, [S-11], [S-77]), so nothing
  lands hidden behind one; a side that is the display's own edge is still hung over. An auto-hidden taskbar reserves
  nothing: its edge is the monitor's. (3) **What is stored is settled by one rule** (`WorkAreaSettle`, in every
  mutation, on settled metrics [S-854]; a display pass or a work-area change runs none, [S-20896]): **nothing is lost**: every
  widget keeps the visible minimum on its view's work area on each axis, sliding back only that far (a set of touching
  widgets by one translation where one does it); everything else stays where it is ([S-19104]). The desktop's icons keep their own settle ([S-11887]);
  nothing is ever resized by it. A widget placed at a display's work-area centre lands centred there, never on the
  monitor's centre. Tests `TaskbarSidesTests.S855_` (the shared area of two displays, areas that share nothing, a
  placement at either far edge clear of both taskbars, held by a taskbar and still hung over the display's own edge,
  centred in the work area; an unsettled display waits; icons left alone), `TaskbarSidesTests.S6608_` (a gesture over
  every taskbar side to the visible minimum, a placement there clear; one wholly behind a taskbar brought out only to
  the visible minimum), `WorkAreaGeometryTests.S6608_S855_`, `S11_S855_`, `S31a_S6608_S855_`,
  `EdgeOverhangTests.S6608_S855_`, `WidgetSizingTests.S2447_S855_`. `--check displays <outDir>` shows one view on two
  stand-in displays whose taskbars are on opposite sides (2560 × 1440, 72 pixels) through a real host and surfaces, and
  checks that each display begins the layout at its own visible corner, every card against each display's own work
  area, where a widget placed at either far edge lands, a widget dragged half over each display's own taskbar (it stays
  there through the settles after, partly behind it, the visible minimum on both work areas), each edit bar's room, and a
  second view shown on both whose widgets are stored exactly as before (`displays.txt`, PASS or FAIL;
  `display-left.png`, `display-right.png`, `display-left-work.png`, `display-right-work.png` with each taskbar's strip
  tinted). **Needs a live check** on the owner's two displays: the real work areas, a real drag over the left and the
  right taskbar on each display (the part behind it clipped, the card grabbed back by what shows), a placement on each,
  a view shown on the other display, a taskbar moved or set to auto-hide.
- **[S-24760]** `--check display-changes <out.txt> [--seed n]` runs the real display pass over displays it says Windows reports (`Monitors.StandIn`):
  thirteen resolutions from 640 × 480 to 7680 × 4320, upright and very wide; a display unplugged and back, renumbered, the primary one, on another
  connector, without its path, of no size; none reported; a remote session's alone; a widget held, one selected, a placement, the gallery open; a window
  lost; the scale changed twice, the window missing one, late for one, never following ([S-24845]); then forty changes in any order from the seed. After each: one surface over every display, every card on its cells and in sight, every surface
  settled; after all of it what was shown at the start, and nothing stored. **Needs a live check**: a real cable, a real scale change, a sleep.
- **[S-24761]** **A display of no size gets no surface** (`DisplayPlan.IsUsable`): a driver mid-change reports one for a moment; its surface would never
  settle and so hold up what waits for all of them ([S-854]). Only such ones reported is [S-846]: nothing closed, nothing built.
- **[S-24762]** **A panel keeps its own settings over those of a display that had its number**: what is stored under an ordinal moves to the path
  ([S-843]) where a live surface ran under it, or the path has nothing of its own. Otherwise it was another display's (a virtual or remote one's) and stays.
- **[S-24763]** **A monitor on another connector looks as it did** (`DisplayPlan.AdoptOtherConnector`): a device path names a panel *on its connector*, so
  another port or a dock is another id. An id with nothing stored takes a copy of the view, switch, scale and view bar of the monitor of its model
  (`DisplayIdentity.Model`) that is not connected; the old id keeps its own. Several away whose settings differ, a model that is connected, or Windows'
  `default_monitor`: a new display ([S-847]). No undo step ([S-887]).
- **[S-24764]** **Nothing stays selected out of sight**: when a pass ends with no surface showing the selection's view, the selection goes (Delete would
  take away widgets nobody sees); a surface closed clears the desktop's icons' too.
- **[S-24765]** A pass is also requested when the PC resumes, the session is unlocked and the screens are lit, and, while a display runs without its path
  ([S-843]), when Windows' devices change (`DBT_DEVNODES_CHANGED`): a panel awake at last is found by its path, not left under its ordinal.
- **[S-24766]** **One surface's failure stays its own**: closing, changing and placing a surface are each guarded and logged in a pass; one that failed
  half-made or half-closed is dropped and its window closed, and the next pass builds it anew. A window that is gone is not closed again: one whose HWND was destroyed under XAML would end the app (an access violation; seen with a raw `DestroyWindow`, which the check does not repeat, as XAML cannot exit after it).
- **[S-24845]** **A surface stands at its display's scale** (issue 220: a resolution set, its scale 250 % first and 225 % a moment later; the
  surface's window stayed at 240 DPI on a display at 216, and the desktop under it was black until the app ended). Each pass compares the DPI Windows
  reports for the display (`GetDpiForMonitor`) with the window's (`GetDpiForWindow`), `SurfaceScales.Judge`: another one the first time queues one
  more pass, behind all Windows sent the window meanwhile; the same again there, and the surface is closed and made anew by that pass, as one that
  lost its window is ([S-844]). Once for a scale: a new window that does not follow either is left, logged. Never a wait. Tests `SurfaceScalesTests`,
  `--check display-changes`. **Needs a live check**: two scale changes in a row on a real display; why Windows leaves the window is not known.
- **[S-24767]** **What the pointer holds is given up when its display's bounds or work area change** ([S-24581]): it goes back where it was, nothing stored.
- **[S-19100]** **The layout begins at the corner of the display's visible desktop** (owner, 2026-12-12: "fix it so
  that the layout is only for the area that is actually visible on the display. without the sidebar included. right now
  on both sides there has to be a space beacause the layout is tacked on the whole screen although it should be tacked on
  the visible desktop background only", "the layout is a little shiften on both screens in the end. never stretch the
  layout though or change the grid resolution. the location of the widgets need to be stable in every circumstance.";
  his displays: a dock 59 pixels wide on the right of one and on the left of the other). A display's metrics carry
  where the layout's corner (the stored fraction 0, 0) stands on it (`ScreenMetrics.Origin`, DIPs from the display's
  corner: the work area's corner, so past a taskbar or dock at its left or top, on whole device pixels;
  `GridGeometry.DisplayScreen(display, workArea, scale)`, the one maker). The one painter adds it
  (`GridGeometry.PaintedCell`: rounded in the layout, then moved, so two cards meet on the same pixels on every
  display). **Nothing is stretched**: a fraction is still of the monitor's size, the grid's cells and pitch are the
  monitor's ([S-01], `GridDims`), a widget is as large as before. Asked whether the layout moves with the visible
  desktop when a sidebar hides or shows, he said "Yes, move with it": a taskbar or dock that appears, hides or changes
  its width at the left or top moves the whole layout with it on that display, and stores nothing. Tests
  `TaskbarSidesTests.S19100_` (the corner per taskbar side; never stretched, the same grid; whole device pixels at his
  dock's 59; a taskbar that hides moves the layout and stores nothing), `WorkAreaGeometryTests.S840_S19100_`,
  `S841_S19100_`.
- **[S-19101]** **One view fills every display that shows it, with no margin for another display's taskbar.** Each
  display's allowed area begins at its own layout's corner, so the area a view shown on several displays shares is the
  smallest extent on each axis (`GridGeometry.Shared`): on his two displays the whole width between dock and far edge
  on both, where the old rule (the intersection on the monitor) kept the dock's width free on both sides of both. A
  display larger than the shared area keeps the rest at its right or foot. The regression test:
  `TaskbarSidesTests.S19101_one_view_fills_two_displays_whose_taskbars_are_on_different_sides_with_no_margin_for_the_others`.
- **[S-19102]** **A point of a surface becomes a place in the layout one way, and back** (`GridGeometry.FractionAt`,
  `FractionOf` for a box, `PointAt`; the surface's `FractionOfDip`, the host's `AppHost.Fraction`): a press, a drop, a
  rubber band, a drawn fence, a menu's landing hint, a hand-off to another display and the screen boxes the desktop's
  selection reads (`DesktopWindow.LayoutCorner`) all count from the layout's corner. Test `TaskbarSidesTests.S19102_`.
- **[S-19103]** **What draws the layout in a layer of its own stands at the layout's corner** and counts from its own
  (`ScreenMetrics.Local()`): the snap grid, the local grid and the widget gallery's layer are placed at the origin
  (`DesktopWindow.AtLayoutCorner`), so a grid line is where a card's edge is and a gallery cell is a desktop cell; the
  gallery's well still shows the display's wallpaper from the display's corner. A picture of the desktop on a page (the
  Appearance preview, the style picker) draws from its own corner. Chrome (the edit bar, flyouts, notices) stays in the
  display's own DIPs (`GridGeometry.AllowedDips` adds the origin).
- **[S-19321]** **The layout dump names what is drawn out of its shape** (`distort`): a part whose transform to the card
  scales one axis more than the other, and an image, a view box, an image brush or a drawing that fills a box of another
  shape (`Stretch.Fill`); a plain box (a rectangle, a border or panel with nothing in it: a bar's fill, a level) has no
  shape to keep and is never named. A text names its letters' box (`ink`).
- **[S-19322]** **The catalog says how each look takes a larger box** (`rooms`: each style's sizing room, `""` the
  default config's; `Face` a face that scales as one, [S-17100]; after it the axes it keeps, `keepsHeight`, `keepsWidth`).
- **[S-19104]** **No stored place is rewritten for a taskbar** (owner, 2026-12-12: "the location of the widgets need
  to be stable in every circumstance."). The rule of 2026-11-20 that moved a widget clear of a taskbar a change of the
  area would newly hide (the whole view by one translation, else each touching set), and the area a view remembered for
  it (`ViewState.WorkArea`, `workArea` in the file), are gone: with the layout begun at the visible corner a taskbar at
  the left or top hides nothing, and one that grows at the right or foot, or a second display with less room, changes nothing
  stored: the view is shown scaled onto what is visible, so nothing stands behind it, and as it was once the room is back ([S-20891],
  [S-20896]; until 2026-12-23 what stood past it stayed there, clipped). Dropping the push-in rule is the builder's reading
  of "stable in every circumstance", not the owner's sentence. Tests `TaskbarSidesTests.S19104_` (the owner's view
  through every display and taskbar side unchanged; a taskbar that grew).

Not ported, deliberately: the original's legacy ordinal-key migration ([MI-03]/[MI-04]; no
compatibility, by decision); its ~1 s work-area self-heal sweep ([DW-04]), which polls, replaced by
[S-848]'s messages plus [S-849]'s check on every pass; its adoption sequence counter ([MI-07]): the
pass runs synchronously on the UI thread, so there is no await for an older adoption to win across.

## Views on screens (ARRANGEMENT)

A view has one arrangement, and a screen of another size shows it scaled, every widget on that screen's grid (WR-159, owner,
2026-12-23: "after that we also dont need the adaptive size system with the layouts anymore, throw all of it out. when you scale to
a screen it should be tried so that the grid still aligns with all the widgets."). It replaced one layout per screen size
(2026-12-16 to 2026-12-23, WR-93..WR-96, WR-98; its entries below are retired). WR-97 stays: nothing stands off the grid.

- **[S-20890]** **One arrangement a view** (`ViewState.Design`, an `Arrangement`): a box a widget in whole cells, their drawing order, the
  grid it was made on (`Grid`, columns and rows of 10-DIP cells, [S-19621]) and how much of that grid was visible (`Area`: what lies past it was
  behind a taskbar). The file (schema 4) holds it as the view's `"arrangement": { grid: { columns, rows }, area?: { columns, rows },
  boxes: [{ id, column, row, columns, rows }] }`, `area` once it is known ([S-20901]). Only its own schema is read
  ([S-1050]). A ready-made view is made on 256 x 144 cells (`Arrangement.DesignGrid`, [S-893]), 139 of its rows visible ([S-20903]), a new empty view on the grid of the display it is
  made on, and an empty view takes the grid of the display its first widget is placed on. Tests `ArrangementFileTests.S20890_`, `ViewInvariantsTests.S20890_`.
- **[S-20891]** **Shown on a screen of another size, the arrangement is scaled to it** (`ArrangementScale.Boxes`, `ArrangementScaling.Derive`): a
  cell stays 10 DIP and nothing is zoomed; a widget gets more or fewer cells. Each axis is scaled on its own, over the visible part of
  the one screen onto that of the other, and what is scaled is **lines**, not boxes: every edge at one line is one line there too. On a
  screen of the same grid and the same visible part the boxes are the stored ones, exactly, and an axis that is the same on both is as it is; a
  taskbar on a display of the design's own grid brings in what stood where it is now, shown and never stored. A desktop icon keeps
  its size and its place in its column ([S-20905]) while the cards make room beside them; a rolled-up head keeps its height, its open box scaled for when it
  unrolls; a fence is scaled as any widget, on whole cells, never held to whole icon boxes, and lays its icons in what it got
  ([S-13040]). Pure and deterministic. Tests `ArrangementScaleTests.S20891_`, `ScaledArrangementsTests.S20891_`.
- **[S-20892]** **What the scale keeps**, in this order, as far as the screen has the cells: everything inside the screen and what was flush
  with an edge flush; each widget's least size ([S-20600]); the order of the lines, so nothing comes over anything it did not lie over;
  a cell of room where cards had room between them (none between a card and an icon: a gap kept there would not come back from
  a finer screen as it was, [S-20893]). Widgets that met always meet, on a cell of edge at the least, never at a corner alone. Among all whole lines that keep these it takes those whose
  farthest line is nearest its scaled place (`AxisScale`). Two equal cards side by side are equal wherever they can be ([S-20906]). Then equal gaps of up to four cells and equal sizes stay
  equal where no line goes more than a cell and a half from its place for it; where the scaled size cannot be had by all, the nearest one that can is taken; with none, one of them is a cell or more larger than another. A widget
  hung over an edge hangs over it there by the same share of it ([S-20907]), its visible minimum kept ([S-6608]). Tests `ArrangementScaleTests.S20892_`.
- **[S-20893]** **Coarse to fine and back is the same arrangement, but for a cell now and then**: scaled to a finer screen and from there to the
  first, every widget stands where it stood, or, in at most two desks of a hundred, a line of a card stands a cell beside where it did: never more. That one is the price of
  [S-20906], which comes first (`AxisScale.Map` tries the forms of a grown axis and takes the one that comes back nearest). So an arrangement edited on a finer screen, and the edit put
  back, shows on the coarse one as before. Showing never stores, so looking at a view on any screen is the identity in any case. An icon keeps its
  size on every screen, so where icons are strewn among cards that stand close, a few desks in a hundred come back with a cell's difference and one in several hundred
  with more. Tests `ArrangementScaleTests.S20893_`, `ScaledArrangementsTests.S20893_`.
- **[S-20894]** **A screen too small for it all**: the least sizes win over the gaps, and then over the order: a widget keeps its least size inside
  the screen and may lie over another, rather than leave the screen. An icon with no room where it would stand takes the nearest free cells
  in reading order; with none free it stays, inside the screen, over what is there. Tests `ArrangementScaleTests.S20894_`.
- **[S-20895]** **An edit made on any screen goes into the one arrangement, in the same step** (`ArrangementScaling.WriteBack`). A change
  works on the view as the display shows it (`AppHost.EditArrangement`, `ScaledArrangements.Open`; a change that names no display on the
  design, or on what the first display shows where none is of its grid). On a screen at least as fine as the design, across and down, or of
  the design's very grid with less or more of it visible (a taskbar, a dock: [S-24502]), the design takes that screen's grid, its visible area and the boxes shown: the edit lands exactly, nothing else moves, nothing is lost ([S-20893]). On any other
  screen [S-20900] holds. So the design's grid is the finest it was edited on, and never becomes a coarser one. The other displays follow at
  once and may shift by a cell. A write that moves a scaled arrangement without asking for it is taken back and logged in a Debug build
  (`AppHost.GuardScaled`). Tests `ScaledArrangementsTests.S20895_`.
- **[S-20900]** **An edit on a coarser screen changes the design box of the edited widget and nothing else.** The design keeps its grid and
  the box of every widget the change left alone, bit for bit, also where the edited one is let go half behind the taskbar (its own design box alone is
  brought into reach, [S-6608], and what else a display needs for that is shown, never stored): the places a small screen forces are never taken as the design. The edited widget gets
  the design box whose place on that screen is nearest to the drop (`Settling`: it begins at the lines it meets there,
  beside the icons it stands by or lies over ([S-20908]), or at its scaled place, is put right by what it misses, and tries the boxes round the nearest; one that came over
  another widget in the design alone weighs against it), and settles there: the drop itself or a cell beside it, except on a desk full of icons,
  where it may be a few (past sixty widgets fewer boxes are tried, [S-20902]). Moved whole it keeps its design size, so one that had been squeezed there takes its own size again where there is room. Another widget may shift there by a cell, for the lines between are
  shared. (Until 2026-12-23 the design took the coarser screen's grid where no design box showed the drop exactly: a nudge on a laptop
  rearranged the main display.) **An icon left beside a widget comes to stand over none there**: a clear place among those tried is taken before the
  nearest (until 2027-01-02 the icons of a removed tab could pull its frame under themselves). Tests `ScaledArrangementsTests.S20900_` (random desks, up to 33 icons), `ScaledArrangementsDropTests.S20900_`, `.S25056_`.
- **[S-20896]** **A scaled arrangement is held and never stored** (`ScaledArrangements`): one a view and grid, so displays of one size share it; it follows its
  design in place after every change (a card keeps its placement, `WidgetLiveness.Reconcile`, `WidgetCard.Rebind`) and goes when no display
  shows it. **A display that changes size, scale or resolution, comes or goes writes nothing, a taskbar that comes, goes, moves or grows neither, on a display of the design's own grid as on any**. A taskbar or dock that hides and comes back moves
  nothing: the least area seen while a display shows the view is kept ([S-19100]). What was scaled before a display's metrics settled ([S-854]) is
  scaled again on the real ones before anything is settled or written (until then the first change stored widgets moved off a taskbar
  the first metrics did not know). Tests `ScaledArrangementsTests.S20896_`, `.S20891_`.
- **[S-20901]** **Showing a view stores nothing, with no exception; the first edit states the visible area.** An arrangement with no `area` (a file that
  names none) is shown as it is stored on a display of its own grid, whose visible area counts as its own for as long as it is not known, and as made on the whole grid on
  any other. The area is stated with the first edit made on a display of its grid, in that edit's undo step: one undo takes both back (`ScaledArrangements.Close`).
  A new arrangement states it when it is made. So a start at logon before the taskbar is up stores no wrong area (until 2026-12-23 the first
  display to show a view taught it one). An edit that puts the design on another screen's grid takes that screen's area with it. Tests
  `ScaledArrangementsTests.S20901_`, `ArrangementUndoTests.S20901_`.
- **[S-20903]** **A ready-made view states the visible area it was designed for** (`FirstRunDesktop.Area`): 256 x 139 cells, the design grid over a
  taskbar of 48 DIPs. So Home's meters stand on the taskbar of every display, on a PC that never has a 2560 x 1440 one too, and nothing is left
  for an edit to state ([S-20901]). Every box of it is inside that area. Test `NoticesBootTests.S20903_`.
- **[S-20904]** **A run of arrows shows where it will land.** On a smaller display that shows its view scaled a nudged widget is drawn in the place
  [S-20900] gives it, not in the cell asked for; the other widgets stay where they are until it lands. It is one search for both (`ScaledArrangements.Settle`,
  `Settling`): the landing stores what was shown last, not one worked out again. It writes nothing. The keys go on from the cell they are at, not from the place shown, and until the box shown moves ([S-20909]).
  A gesture of the pointer is drawn at the pointer instead ([S-24502]; until 2026-12-26 at the place too). On a display of the design's own grid, or a finer one, a drop lands where it is let go, and nothing is worked out. An icon held over a fence that
  does not take it stays under the pointer; the drop alone puts it beside ([S-16463]). Tests `ScaledArrangementsTests.S20904_`, `--check displays`.
- **[S-20905]** **Desktop icons keep their columns on every screen** (`IconColumns`). The columns that begin at the left or right edge, and those beside
  them, keep their cells from it and from the top, or from the card over them: the order down a column never changes; a hole in it stays while the column fits with it,
  and closes from the foot up only as far as needed; what does not fit goes on, in order, as one run in a column of its own beside it, and the next
  columns move over; where a column fits, an icon taken out or put back moves no other. The cards share what the columns leave.
  Icons out among the cards are scaled with them, those that stand together as one block. It follows from the arrangement as stored alone, never from what was
  shown before. Icons between cards in one column stand by those cards, so moving such a card moves them. (Until 2026-12-23 an icon that did not fit took the
  nearest free cells one by one: 45 icons came as a staircase, out of order.) Tests `ArrangementScaleRulesTests.S20905_`.
- **[S-20906]** **Two equal cards side by side are equal on every screen where both can be**: a row of them takes one size, the nearest to the scaled one the
  screen has the cells for, and where a whole row cannot, each two of it that can. It goes before an exact way back ([S-20893]). Side by side is up to four
  cells apart ([S-20892]). Only on screens of 800 x 600 and less, full to their least sizes, two may come out unequal (fewer than one pair in a thousand). Tests
  `ArrangementScaleRulesTests.S20906_`, `ScaledArrangementsDropTests.S20906_` (the ready-made views on 15 displays: none).
- **[S-20907]** **A widget hung over an edge keeps its share over it.** The part off the screen is scaled as the rest, both ways, so a card let go half over
  an edge does not grow, and one pulled back in stands where it was let go. Tests `ScaledDropDisplayTests.S20907_`.
- **[S-20908]** **A card dropped among icons stands where it was let go, and the icons stay.** A card that lies over icons goes with one of them (the one its first
  corner lies on, else the nearest to it), as many cells from it on every screen, and parts no column; so nothing gives way under it. An icon nobody touched moves for a card only where that card stands over or
  under it in its column. A drop is within a cell of where it was let go in 98 of 100 without icons and with a column of ten. With three full columns, up to six on a small
  screen, about nine of ten: in the empty part of a column that went on, and under full columns on a taller display than the design's, no place of the design shows, and the card stands by the nearest icon. Tests
  `ScaledDropDisplayTests.S20907_S20908_`.
- **[S-20909]** **An arrow press always does something**: on a display that shows its view scaled it goes on until the box shown moves, or the widget is at the edge or its
  least or greatest size (`KeyboardNudge.Until`). Tests `ScaledArrangementsDropTests.S20909_`.
- **[S-20902]** **An arrangement is worked out once a change of it or of the display's metrics, and quickly.** What a display shows is kept with what
  it came from (`ScaleSolution`: each widget's box, least size and hold, both screens): a setting changed, a card drawn again or a display pass that changes
  nothing scales nothing, and a change that moved no widget is written nowhere. The solver holds its lines as a graph with one set of places
  that keep it (`AxisScale.Constraints`), so one more thing to keep is a push from its line alone. In Release, 250 widgets take
  under 0.05 s, 30 about 5 ms; a drop whose place was worked out already takes 11 ms with 60 cards and 60 icons (20 at the most) and
  38 ms with 130 and 120 (76 at the most), from 3840 x 2160 to 1536 x 864 (until 2026-12-23 every setting changed worked it out again, 250 widgets in up to a half second).
  Tests `ScaledArrangementsTests.S20902_`.
- **[S-20897]** **An undo puts back the arrangement with its grid** ([S-19612]): an edit on a finer screen that moved the design to that grid is taken back whole. Tests
  `ArrangementUndoTests.S20897_`.
- **[S-20898]** **To look at it**: `Themia.exe --render scaled <outDir> [--displays WxH[+bar],..]` (Debug, `ScaledRender`) draws Home, Work and a sample desktop as
  displays of seven sizes show them: the real cards with the grid over them, and a sheet a view with every display beside the design,
  each box named with its cells, a kept seam green, a lost one red, what is off its cells, outside or over another outlined red; it fails
  where showing stored anything. `--check displays` shows a view on a coarser and a finer stand-in display: nothing stored, every card
  painted on its display's grid lines, a widget dropped there where it was let go with nothing else moved (on the coarser within a cell, no other stored box changed), every gesture drawn in the pointer's cell and landing there (on the coarser within a cell, [S-24502]), a run of arrows where it was drawn ([S-20904]), one undo, the
  display gone with nothing stored; and a taskbar that comes, hides and comes back on a display of the view's own grid ([S-20896], [S-20901]).
- **[S-20899]** **Nothing of the layouts per screen size is left**: no type, command or string of theirs.
- **[S-19600]** **A view owns its widgets; its arrangement holds their boxes.** Which widgets a view has, each one's config and its own look
  (background, scale, alignment) are the view's, stored once (`ViewState.Widgets`, the shared `ViewWidget`). The arrangement is one box a
  widget and their drawing order, and nothing else ([S-20890]); one scaled from it shares the same widgets. `ViewState.CheckInvariants` holds them together. Tests `ViewInvariantsTests.S19600_`.
- **[S-19602]** **Nothing is stretched.** Every display draws at zoom 1 on square cells of 10 DIP; a card is only ever drawn at a size a
  gesture on that grid could give it. There is no made-on screen's zoom, no stretched cell and no "Fit to this display"; the item grid has one pitch. A view of another screen's size gets
  more or fewer cells ([S-20891]). Tests `WidgetLivenessTests.S19602_`.
- **[S-19605]** **The arrangement changes by the user's gestures and commands, a widget added and a widget deleted, and by nothing else**; no config
  change writes a rect ([S-20068]). What writes geometry takes the metrics by one rule (`ArrangementScreens.Of`): the display's that shows it, with its widget
  scale, waiting while they have not settled ([S-854]); with no display showing it, its own grid's screen at scale 1. Every result is whole cells. Tests `SettledMetricsTests.S19605_`.
- **[S-19610]** **Desktop icons and fences**: an icon's cell and a fence's box are the arrangement's; an item is on one view ([S-24950]),
  what a fence holds ([S-13000]) is the view's. An item that arrives gets a cell by the arrival rule ([S-5520]) on the screen the view is worked
  on ([S-20895]), at the drop on the display it was dropped on; with no free spot it stands at the last ([S-24801]). An icon that joins into a fence stands at the fence's corner and
  the fence lays it (`AppHost.LayFences`). Moved out of its fence it is free. A fence rolled up keeps its open box in the arrangement, never a height
  in its config ([S-13012]). Tests `FenceGridTests.S13012_`.
- **[S-19612]** **One undo history; a step restores what it changed.** Ctrl+Z takes back the newest step wherever it was made ([S-884]). A step
  holds the arrangement before and after it (`StepShapes`); an undo writes the before-values of exactly what differs between the two onto the state
  as it is now, a redo the after-values (`StepShapes.Scoped`, then the one restore of [S-884], objects reused by their keys): the views and their order, a
  view's name, icon, colour and desktop icons, each widget's membership and own look (a fence's items with it, [S-13010]), and the
  arrangement's grid, boxes and drawing order. What the system changed since without a step stays. A duplicate or an import of a view copies its arrangement whole ([S-900]). Tests `ArrangementUndoTests`.
- **[S-19620]** **Nothing stands off the grid** (WR-97: "sometimes the grid or the widgets slightly move a
  few pixels and are not aligned with the grid anymore … it should not happen"). A box is stored as whole cells of its arrangement's grid, never
  a fraction, and no rule stores one between grid lines: a slide, a landing at a taskbar's edge, a settle and the scale all end on whole cells. A save that meets a
  box off its cells (a bug of the rule that wrote it) logs an error naming the widget, the view, the grid and the box's DIPs and writes it
  on its nearest lines (`StoredArrangement.Of`; under a debugger it breaks there). The read mends, each loudly: a box out of reach is brought back and put on the
  lines ([S-6608]); a box of no cell is laid at its natural size; a grid of no or of an absurd size (`GridBoxes.MaxCells`, 2048) becomes 256 x 144,
  the boxes kept in place where it had a size; a visible area larger than its grid is the grid; a view with no arrangement gets one. Tests `ArrangementFileTests.S19620_`.
- **[S-19621]** **A cell is exactly 10 DIP on every screen** (`GridGeometry.CellDip`), counted from the layout's corner
  ([S-19100]); a screen whose size is no multiple of it keeps a strip narrower than one cell at its right and its foot
  (built 2026-12-16; the builder's proposal, told to the owner that day; until then the pitch was the screen's width over
  a rounded count, [S-06b]). A layout's extent (`ScreenMetrics.Width`/`Height`) is always whole cells: any size it is made
  of is floored to them (`GridGeometry.Extent`: 1920 × 1080 at 125 % is 1536 × 864 DIPs, a layout of 1530 × 860, 153 × 86
  cells); the display's own size stays `ScreenMetrics.Display`, what
  covers the display (the wallpaper under a frosted card, the chrome's margins, a menu's place in pixels) and the chrome's
  work area (`GridGeometry.WorkAreaDips`) count in. Nothing is placed in the strip (the allowed area is at most the
  layout, [S-841]); a widget hung over the edge may reach into it ([S-6608]). The one-cell floor is exactly one cell on
  every display ([S-08]). Tests
  `TenDipCellTests.S19621_`.
- **[S-19622]** **One function turns a grid line into a device pixel** (`GridGeometry.PixelAt`, a line's
  `GridGeometry.LinePixel`: the line's whole DIP from the layout's corner, 10 × its index, then its device pixel, half
  up), and every painter uses it: a card's edges (`PaintedCell`), the snap grid (`SnapGridOverlay`), the local grid of a
  move and its lit box (`LocalGridOverlay`, `LocalGrid.Lit`), the selection's frame (round the cards' painted cells,
  `CardJoins.Frame`) and the gallery's layer (`PaintedCell` on the display's own layout). A card's edge and the grid line
  it stands on are the same pixel on every display, at every scale (built 2026-12-16; until then the overlays put a line
  on its whole DIP and the card on its pixel, a pixel apart at 125 %). Tests `TenDipCellTests.S19622_`.
- **[S-19624]** **No rule stores a box between grid lines** (WR-97; the first stage of [S-19620], built 2026-12-16, on
  today's fractions and pitch). The owner's displays (3840 × 2160 at 150 %, a 10-DIP grid, a 59-pixel dock and the
  taskbar) leave a visible desktop of 2520.67 × 1392 DIPs whose right and bottom edges are no lines, and the rules that
  stopped a box at the work area's edge stored it there: the edge magnet of then, a placement or a refit held clear of a strip, the
  visible minimum's 32 DIPs. Now **the area geometry settles against is counted in grid lines** of the layout's grid
  (`ScreenMetrics.GridArea`, the one function: its start rounded up to a line, its end down; 2520.67 is 2520, 1392 is
  1390): placement and landing (`GridGeometry.Land`, `BlockGeometry.PlaceAt`/`Land`), reach and the visible minimum
  (`Reach`, `Keep`, `Clamp`), the settle of a move and of a resize ([S-31a]), a block's move and resize ([S-1584],
  [S-2460]), the arrow keys ([S-1970]), a refit's followers ([S-14104]),
  the work-area settle ([S-855]), the shared area of a view on several displays ([S-19101], derived from the shared
  work area) and the desktop icons' rules ([S-11876], [S-11887]) all read it. Chrome that stores nothing (the edit bar's
  margins, flyouts, notices, the hit region, `GridGeometry.AllowedDips`) keeps the true work area (`Allowed`). The
  visible minimum is the fewest whole cells that hold 32 DIPs on
  each axis ([S-6608], `GridGeometry.VisibleMinimum`). An area narrower than a cell on an axis keeps its own edges
  there. Tests `OffTheGridTests.S19620_` (every writer on the owner's two displays: a drag, a resize and a block by the
  dock and the taskbar, the visible minimum of a widget, a block and the arrow keys, placement of a widget and a block
  by either strip, the work-area settle when the dock returns, his Work clock by each of its writers, a card at
  the right edge unmoved when the dock hides). **Stored boxes off the grid are put on it** on settled metrics ([S-854]) by one rule, idempotent and logged
  once per repair: every edge of a card to its nearest line, joined edges to one line, the size kept at least its
  kind's minimum, the box then kept in reach by the work-area settle in the same mutation (`GridSettle`, [S-11892],
  with no exemption for an edge flush on the work area or one far off its line); a desktop icon to its nearest cell of
  the icon grid by the icons' own rule, two that would land on one cell laid by its collision rule (`DesktopGrid.Settle`,
  [S-11887]). A card on the grid never moves when a dock or taskbar hides or returns; nothing else is rewritten for a
  taskbar ([S-19104]). Tests `OffTheGridTests.S19620_` (a card flush on the old edge, 1.5 DIPs off and his Work clock
  put on their nearest lines; the least size kept; the settle on settled metrics, once, one note a card; his three Home
  icons at 39.33, 119.33, 199.33 put on 40, 120, 200) and `OnTheLinesTests.S11892_S19620_`.

## Logging (WP7)

Ported from the original's logging pipeline (`src-tauri/SPEC.md` [LOG-01..09]). Pure rules in Core
(`Diagnostics/LogFileRules`, `LogPolicy`, `LogRedactor`, `LogFormat`), tested in `LoggingTests`; the
sinks in `Services/LogFiles.cs` and `Services/EventLogSink.cs`. There is no settings page and no
switch for it ([S-1724]).

- **[S-980]** Bounded, rotating log folder: `%LOCALAPPDATA%\Themia 2\logs` (machine-local, not
  roaming; covered by the uninstall's data purge). The current file is `themia.log`; before a write
  would take it past 2 MB it is renamed to `themia-<UTC yyyyMMdd-HHmmss-fff>[-n].log` and a fresh
  one starts. An empty file is never rotated (one oversized record cannot chain empty archives).
  One writer: a lock around one open stream (shared for read and delete), flushed per record. A
  write that fails with an I/O error turns the file sink off for the session instead of throwing
  on every record. Only the real app writes files: the debug renders get the
  debugger and session-buffer sinks only, and a second copy that hands its request to the running
  one never opens the file.
- **[S-981]** Level policy: warnings and errors are always recorded; info and debug only in a debug
  build. A record under the floor is dropped in `Log` before it is redacted or formatted. The
  original kept only errors by default; warnings are kept here too because they are rare in this app
  and are what explains most "it stopped updating" reports.
- **[S-983]** Redaction, central: `Log` passes every message and every exception's full text
  through `LogRedactor` before any sink sees it, so no sink — file, event log, debugger
  — can carry a secret. Removed: `Bearer`/`Basic` credentials; secret-named parameters
  (`access_token`, `refresh_token`, `id_token`, `client_secret`, `password`, `api_key`, `cookie`,
  `authorization`, …) in `=`, `:` and JSON form; OAuth query parameters (`code`, `state`, `token`,
  `code_verifier`, `sig`, `key`, …); JWTs; GitHub/Anthropic/Slack/Google token prefixes; runs of 40+
  base64 characters mixing upper case, lower case and digits; URL user info. Email addresses keep
  their first character and domain (`j***@example.com`). Audit of the existing call sites: none
  logs a token or password directly; account ids (`imap:<user>@<host>`, `caldav:…`, `saved
  <account>`) and exception messages carrying addresses were the leaks, and the central pass covers
  them.
- **[S-984]** Record format: `yyyy-MM-dd HH:mm:ss.fff zzz LEVEL scope: message`, the exception
  (inner exceptions and stack) indented four spaces under it. Line breaks inside a message become
  " ⏎ " so a message cannot forge another record. A record is cut at 32 KiB.
- **[S-985]** Retention: at most 9 archives beside the current file (≤ 20 MB in all), and none older
  than 14 days. Swept at start (before the first write) and after every rotation. Only names
  `[S-980]` produces are ever deleted; anything else in the folder is left alone. Best-effort: a
  folder that cannot be listed or a file that cannot be deleted is skipped, never fatal.
- **[S-986]** Errors are mirrored into the Windows Application event log, source `Themia`, event
  id 1000 (`RegisterEventSourceW`/`ReportEventW`, handle held in a `SafeHandle` for the process).
  25 per session, then one notice that the rest are suppressed, then nothing. Text cut at 2,000
  characters without splitting a surrogate pair. The source is registered by the installer (HKLM,
  later package); without it Windows still files the event, wrapped in its "description cannot be
  found" preamble. A failure to register or report is silent: the caller is the logging pipeline.
- **[S-987]** Only an explicit quit ends the process: `Application.DispatcherShutdownMode` is
  `OnExplicitShutdown`, and every way out (Quit, the single-instance hand-off, the data purge, the
  renders) calls `Exit`. WinUI's default ends the process when the last window closes, and Themia has
  no main window: the display pass closes a surface before it builds its replacement ([S-844]), so a
  lone display that changed id, a dead surface being rebuilt, or every panel powering off at once
  exited without a log line (the original's #87 / [EX-01]).
- **[S-23530]** An unhandled exception's log line says where it came from. One that passes through the UI framework comes back as an error
  number without its stack (seen: `COMException 0x8000FFFF`, a `LayoutCycleException`), so the last faults of COM and the framework are
  noted where they are raised (`RaisedFaults`), and the line carries the number, the framework's words and, for one with no stack, the
  place its number was last raised, or that nothing of ours raised it.
- **[S-988]** An exception that escapes on a background thread is logged
  (`AppDomain.UnhandledException`) before the process ends, and a faulted task nobody awaited is
  logged and observed (`TaskScheduler.UnobservedTaskException`). The UI thread's own throws are logged
  and handled ([S-891] keeps one widget's fault in its card).

Not ported, on purpose: the original's Developer section and Logs page — developer mode, verbose
logging, the session list of records ([S-1724]); DevTools (no web view), demo mode and dev views (the
showcase views, [S-1810], play that role), the per-window webview log forwarding gate and console-noise
filter ([LOG-02], [LOG-03]; no webview), the dependency DEBUG cap ([LOG-06]; .NET libraries do not
log into `Log`). Not done here: the original's pre-release gate on the Google sign-in provider (a launch decision, not a developer feature).

## Network safety (WP6)

Classic `widgets/netguard` (NG-01..07) and `widgets/netproxy` (PX-01..10), built on the guard of
[S-1301]. Owning files: `src/Themia.Core/Widgets/NetworkGuard.cs` (address classes, verdicts),
`src/Themia.Core/Net/ConnectRules.cs` (proxy hop, routes, CONNECT), `src/Themia.App/Services/Web/NetGuard.cs`
(resolve, judge, connect, the switch), `src/Themia.App/Services/Net/GuardedHttp.cs` (the one HTTP
client factory, connect callback, per-request check), `src/Themia.App/Services/Net/GuardedTcp.cs`
(raw TLS for IMAP, tunnel). Tests: `NetworkSafetyTests` (`S96x_`).

- **[S-960]** One guard, one connect path. Every HTTP client is built by `GuardedHttp.Create` — the
  shared `WebFetch` client (feeds, favicons, weather, quotes and symbol search, the photo of the day,
  the public address) and the `AccountHttp` client (sign-in, token refresh, Microsoft Graph,
  Google, CalDAV/CardDAV) — and every
  connection it opens goes through one `ConnectCallback`. IMAP (account check and every sync) opens
  through `GuardedTcp.OpenTlsAsync`. Both end in `NetGuard.OpenSocketAsync`. A refusal is a
  `NetRefusedException` carrying the sentence ("x is on the local network. Themia goes there only
  for an address you typed yourself"): `FetchStatus.Refused` in a widget, `AccountError.Refused`
  for an account. The camera stream is guarded too ([S-3840]); only the Windows media player it hands a
  real video to opens its own connection, to the address the guard just let through.
- **[S-961]** Address classes (NG-01), one table for the whole app (`NetworkGuard.IsBlocked`):
  [S-1301]'s list plus site-local fec0::/10, and an IPv6 address carrying an IPv4 one — mapped
  ::ffff:a.b.c.d, IPv4-compatible ::a.b.c.d, NAT64 64:ff9b::/96 — is judged as that IPv4 address.
- **[S-962]** DNS-rebinding resistance: a direct connection resolves the name once, judges every
  address (one bad address refuses the connection), and connects only to the addresses it judged,
  so the checked address is the connected address — on every new connection, not when a feed or an
  account was added (the classic app's "re-validate the stored host before reconnecting"). A name
  that resolves to nothing fails as HostNotFound. An IP literal is judged as written.
- **[S-963]** Proxy as the original had it: Windows is the only source (`HttpClient.DefaultProxy`:
  manual box, automatic WPAD / setup script, the bypass list incl. `<local>`); a failure to read it
  is direct (PX-05). The proxy's own address is never judged (PX-07, proxies live on 10.x). The
  destination behind a proxy is checked with NG-07: a literal or a name that resolves here is
  judged, a name only the proxy can resolve is allowed. Checked per request (`GuardedHandler`,
  because a proxied plain-http request rides the proxy's pooled connection) and again in the connect
  callback for a tunnel. A connection to another endpoint than the request's own authority is the
  proxy's (`ConnectRules.IsProxyHop`).
- **[S-24328]** A proxy that asks for a sign-in (407, NTLM or Kerberos: company networks, #65) is answered with the user signed in to Windows
  (`DefaultProxyCredentials`), as Windows' own apps do. Only the proxy Windows names is answered, never a server. Mail's tunnel ([S-964])
  does not sign in. Needs a live pass behind such a proxy.
- **[S-964]** IMAP through a proxy (PX-08): the service is put to Windows as `https://host:port/`; an
  HTTP proxy gets `CONNECT host:port HTTP/1.1` with Host and the app's user agent, the reply is read
  one byte at a time to the blank line (16 KB cap), and only a 2xx opens the tunnel. A 407 says the
  proxy requires authentication; another status is shown with the proxy's own status line; a SOCKS
  proxy is refused out loud rather than bypassed. Bounded by the IMAP job's deadline.
- **[S-965]** Retired: account servers followed the local-network switch, which is gone. A typed
  CalDAV/CardDAV or IMAP server on the local network is reached by [S-3843].
- **[S-966]** Redirects: both clients follow them by hand, never the stack, so every hop is a new
  request through the guard. One rule for which hops to follow (`RedirectRules.MayFollow`, [S-519]):
  http(s) only, never https→http, never from a public host into local space; at most 5 hops.
  `RedirectRules.IsLocal` uses the guard's address classes (CGNAT, documentation and embedded IPv4
  now count as local).
- **[S-967]** "This machine only" (`NetReach.ThisMachine`): the loopback hardware monitor's
  `localhost:8085` is fetched by a second client from the same factory whose connections admit
  loopback addresses only, whatever grant came along, and are never proxied.
- **[S-968]** One user agent for every HTTP and CONNECT request (PX-10); TLS 1.2 or newer for HTTP
  and IMAP; timeouts and caps: web 8 s connect / 20 s request / 4 MB body, accounts 10 s connect /
  30 s per request / 16 MB body, IMAP 30 s per job, 1 MB line, literal cap; favicons 64 KB.
- **[S-969]** Retired with the switch ([S-3840]). Nothing reaches the LAN without a grant, from the
  first request on.
- **[S-3840]** The local network without a switch (`Core/Net/LocalGrant.cs`, tests `LocalGrantTests`):
  a private, loopback or CGNAT address is reached only as the host of an address the user typed into
  a setting (a feed, a camera stream, an account's mail or DAV server), through a `LocalGrant` for that
  host the caller hands in. The grant is bound to its host: a redirect to another host, and every
  address read out of fetched content (feed links, pictures, favicons, DAV hrefs to elsewhere) carry
  none and meet the guard as before. A redirect from a public host into local space is refused
  outright ([S-966]). Granted requests ride their own client and pool (`GuardedHttp.CreatePair`), so a
  connection opened under a grant is never lent to a request without one.
- **[S-3841]** DNS rebinding: only an address that names the local network as typed earns a grant
  — an IP literal, a single-label name (`nas`, `localhost`), or a name under .local, .lan, .home,
  .home.arpa, .internal, .localdomain or .localhost. A typed public name (`rss.example.com`,
  `nas.mydomain.com`) earns none even when the local DNS points it at 192.168.x: the user cannot see
  where a public name resolves. Split-DNS setups type the address or the local name instead.
- **[S-3842]** What a grant can open: loopback, 10/8, 172.16/12, 192.168/16, 100.64/10, fc00::/7,
  fec0::/10. Never, whatever was typed: link-local (169.254/16 with the cloud metadata address,
  fe80::/10), 0/8 and ::, 240/4, the documentation ranges. A granted name that also resolves to one of
  those is refused whole ([S-962]). A proxy is no bypass: an ungranted literal is judged as before.
- **[S-3843]** Account servers: an IMAP server's host and a CalDAV/CardDAV collection's host (and,
  while adding, the address typed) earn a grant on every request of that account; Microsoft and Google
  never do. Discovery that redirects to another host goes on without one.

Not ported: proxy authentication (classic known limit; Windows stores no proxy credentials) and
proxy failover; the classic per-scheme+host proxy cache and its invalidation (PX-04) — .NET's
`DefaultProxy` owns caching and notices setting changes itself; the updater path (PX-09; no updater).

## Localization infrastructure (LOC-INFRA)

- **[S-1100]** One string layer in Core (`Themia.Core.Localization`): every UI text is a member of the
  generated `Str` enum (key `settings.language.label` → `Str.Settings_Language_Label`, summary = its
  English text), read with `Str.X.Text()`, `Str.X.Format(("name", v))` or `Str.X.Plural(n)` in
  `Strings.Current`, or `Strings.Get(locale, id)` for an explicit language. Lookup is an array read;
  no `ResourceManager`, no reflection, nothing loaded at run time (Native AOT clean).
- **[S-1101]** Source: one JSON file per language, `src/Themia.Sdk/Localization/Locales/<code>.json`
  (en, de, es, fr, it, ja, pl, pt, zh, hi, ar, bn, ru, id, ur, mr, vi, ko, nl, tr, zh-Hant, te, ha, pa,
  sw, fil, ta, fa, th, gu), flat `"dotted.key": "text"` or a plural object. en.json is the
  master (its keys, in order, are the enum). `Themia.Localization.Generator` (Roslyn incremental
  generator, build-time only) compiles them; a malformed file, a bad key, a duplicate, a key en.json
  lacks, an unknown locale file or two keys clashing on one member name is a build error
  (`THEMIALOC001`..`009`) with the file position. Each language's table is built on first use.
- **[S-1102]** Placeholders are `{name}` (ASCII letters, digits, `_`), filled in one pass; a value is
  never re-scanned; a placeholder without an argument stays visible; number arguments are formatted
  for the language (`1,500` / `1.500`).
- **[S-1103]** Plurals are CLDR cardinal categories for whole numbers (`zero one two few many other`):
  en/de/es/it/ur/mr/nl/tr/te/ha/sw/ta one = 1; fr/pt/hi/bn/pa/gu/fa one = 0 and 1; fil one = every
  count not ending in 4, 6 or 9 (0, 1, 2, 3, 5, 7, 8, 10 …), other the rest; pl one / few (2–4, not 12–14) / many;
  ru one (1, 21, not 11) / few (2–4, not 12–14) / many (and `other` for fractions = few's text);
  ar zero / one / two / few (n%100 3–10) / many (n%100 11–99) / other (100–102 …); ja/zh/zh-Hant/ko/
  id/vi/th other only. Russian and Arabic plural keys supply every category (test).
  `Plural(n)` fills `{count}`; a missing category uses the language's `other`, then English.
- **[S-1104]** A string the language lacks falls back to English, logged once per key and language at
  debug level; an id or key nobody has returns the key text. Never an exception, never empty.
- **[S-1105]** Completeness test (`LocalizationTests.S1105_*`): every key is in every locale or is
  listed under `"$englishOnly"` in en.json (a listed key translated everywhere fails as stale); every
  form's placeholders equal English's; plural keys are plural in every language and use only that
  language's categories; no text is blank.
- **[S-1106]** Formatting without `CultureInfo` (`LocaleFormat`, data in `LocaleData`, transcribed
  from CLDR per main region — en-US, pt-BR, zh-CN, es-ES, ar-SA with the Gregorian month names,
  bn-BD, ur-PK, hi-IN, mr-IN, ko-KR, nl-NL, tr-TR, zh-TW for zh-Hant, te-IN, ta-IN, gu-IN, pa-Guru-IN,
  ha-NG, sw-KE (Windows' Swahili), fil-PH, fa-IR, th-TH, the rest their home country): month and weekday names
  (wide/short/narrow; Polish, Russian and Vietnamese months declined inside dates, long and short,
  Persian months with the ezafe inside a date: "۴ مهٔ ۲۰۲۶"),
  8 `DateStyle`s, times on the language's default clock or forced 12/24 h (with seconds, which take
  the minutes' separator: Indonesian 15.05.09), integers and decimals with the language's
  grouping/decimal marks (es and pl leave 4-digit numbers ungrouped; hi, bn, mr, te, ta, gu and pa
  group in lakh and crore, 12,34,567), percent (Turkish before the number, %42), first day of the week
  (Monday, Sunday or Saturday: ar-SA, ko-KR, zh-TW, the Indian languages, sw-KE, fil-PH and th-TH are
  Sunday, ha-NG Monday, fa-IR Saturday, [S-564]). Every date is Gregorian, in every language: Persian
  and Thai get their language's Gregorian month names, not the Solar Hijri or Buddhist-era calendars
  Windows' fa-IR and th-TH default to (the app draws no other calendar). Pure
  functions; overloads without a locale use `Strings.Current`. Arabic relative times say one and two
  in words ("قبل دقيقتين"), as CLDR does.
- **[S-22030]** **A length of time is written one way** (`Formatting.Duration`), a unit of none left out: hours and minutes
  ("4h 20m", "3h", "35m"), never days unless the caller asks ("27h 15m"), "<1m" for some of less than a minute, "--" for none (a
  caller for which none is a reading says its own "0m"). A caller that states how many units gets
  that many at most that follow one another, from the largest there is, days down to seconds: two say "3d 5h", "3d", "1h 5m",
  "12m 5s", "42s", "0s" at none; a figure that ticks may keep its zeros ("12m 0s"). What is under the last unit is cut, not rounded.
  Units and the way two are joined are each language's own (`widgetsB.units.*`). Tests `FormattingTests.S22030_`.
- **[S-22444]** **The widest a time can be is worked out once** (`HeldTime` in `Themia.Sdk/Time/`), for every card that is laid by its widest value:
  a clock time and a full hour on the clock in use, a weekday, a month, a date in a style, a length of time under a limit, each in the language given, as the
  text and as the value to say a sentence with. Widths are the table's (`HeroFit.Ems`), names and patterns `LocaleFormat`'s. No time, date or
  length the app writes is wider. Tests `HeldTimeTests.S22444_`.
- **[S-1107]** Relative time (`LocaleFormat.Relative`): under 1 min "now", then whole minutes, hours,
  days, weeks (from 7 d), 30-day months (from 30 d), 365-day years (from 365 d), truncated; past
  "… ago", future "in …"; long and short styles, plural-correct.
- **[S-1108]** "Follow Windows": `GetUserPreferredUILanguages` (read once; changing it needs a
  sign-out), first tag whose primary subtag Themia has, else English. Chinese goes by script, as
  in Windows and Karpo: `zh-Hant*`, and `zh-TW`/`zh-HK`/`zh-MO` without a script, → zh-Hant
  (Traditional); every other Chinese tag (`zh-CN`, `zh-SG`, `zh-Hans-HK`, `zh`) → zh (Simplified,
  zh-Hans). Every Portuguese tag (`pt-BR`, `pt-PT`) → pt, the Brazilian table. `fa-IR`, `fa-AF` and Dari
  (`prs-AF`) → fa; `fil-PH` and Tagalog (`tl`) → fil; `sw-KE`/`sw-TZ` → sw; `ha-Latn-NG` → ha;
  `pa-IN`/`pa-Guru*` → pa, but Shahmukhi (`pa-Arab*`, Pakistan) is not taken for the Gurmukhi table and
  the walk goes on. Walks the whole list, not only its head.
- **[S-1109]** ⚙ › General › Language ([S-3536]): Windows' setting + the forty, each named in its own
  language. The host resolves the setting before any window is built and again on every state
  change (an import or reset), and `SetLanguage` applies it at once.
- **[S-1110]** Live switch: `Strings.Changed(Locale)` fires on the UI thread after the language
  changed (not when it is set to the same one). The edit bar's open menus write their words in the
  new language on it, keeping what is open ([S-3531]). Cards, widgets and the
  surfaces subscribe in the extraction round; every subscriber unsubscribes on Detach/close.
- **[S-1111]** Area fragments: a language may also be split into `Locales/<area>/<code>.json`
  (`<area>` lowercase, `-` between parts, e.g. `shell`, `widgets-a`; one folder level only), so
  parallel authors never edit the same file. All of a language's files merge into one table; English
  key (enum) order is the root file, then areas by name. A key is defined once per language: a second
  definition is `THEMIALOC008` naming both files. A fragment may only hold keys the `en.json` of its
  own area has (`THEMIALOC006`, which also covers an area with no `en.json`), so a stray or
  misplaced key fails the build; an unknown-language fragment is `THEMIALOC003`, a bad area folder
  name `THEMIALOC009`. `$englishOnly` lists keys of its own file. The root `en.json` is still required;
  the root files stay valid. The S1105 completeness tests run on the merged result; the generator
  rules are tested in-process by `LocaleFragmentTests`.
- **[S-1112]** Seventeen languages: the nine the original shipped plus Hindi, Arabic, Bengali,
  Russian, Indonesian, Urdu, Marathi and Vietnamese, the same set as Karpo's (Italian and Polish stay
  as extras). Each is a `Locale`, an `AppLanguage` (persisted by name) and a file per locale folder;
  `LanguageResolver.Setting` maps a locale back to its setting. The eight new languages are machine
  translations marked for native review in every file's `$comment`. Twenty-one since Korean,
  Dutch, Turkish and Traditional Chinese (`zh-Hant`, Taiwan wording: 設定, 檔案, 桌面) joined, the rest
  of Karpo's set; also machine translations marked for native review, reusing Karpo's wording where
  it has the same concept. One file per language: `pt` is Brazilian Portuguese (pt-BR), `zh` is
  Simplified Chinese (zh-Hans); their file codes stay short, their layout tags carry the variant.
  Thirty, the thirty most widely spoken, since Telugu, Hausa, Punjabi (Gurmukhi), Swahili, Filipino
  (`fil`, the one three-letter code), Tamil, Persian, Thai and Gujarati joined (named తెలుగు, Hausa,
  ਪੰਜਾਬੀ, Kiswahili, Filipino, தமிழ், فارسی, ไทย, ગુજરાતી); also machine translations marked for native
  review in every file's `$comment`.
  Forty since Malay, Ukrainian, Romanian, Greek, Czech, Kannada, Malayalam, Amharic, Yoruba and Burmese
  joined (named Bahasa Melayu, Українська, Română, Ελληνικά, Čeština, ಕನ್ನಡ, മലയാളം, አማርኛ, Yorùbá,
  မြန်မာ), so Themia has the same forty languages as every Lometics app and site. Czech counts
  one/few/other and Romanian one/few/other ("many" is for fractions only); Malay, Yoruba and Burmese
  write one form; Kannada and Amharic take the singular for nought too. Burmese keeps Latin digits.
  **[S-24330]** All forty have every text: the 1,905 texts that stood in English were translated and the older ones proofread
  (machine work, no native speaker has read it); `$englishOnly` is for a text just added, until it is translated.
- **[S-21878]** A full hour on an axis (`LocaleFormat.Hour`): the time on the user's clock without its minutes, "8 AM", "16"; a day's end is
  "24" on the 24-hour clock. The same hour said in a sentence is `LocaleFormat.HourSaid`: "from 2 PM", and on the 24-hour clock its clock time,
  "ab 14:00". Tests `LocalizationTests.S21878_`.
- **[S-1115]** Native digits: a language that writes its own digits gets them in the text, not from
  DirectWrite's contextual substitution, which follows the neighbouring script (an Arabic agenda row
  "09:00–09:15 · Teams" was drawn with Latin digits). `LocaleFormat` swaps them in as the last step
  of every date, time, number, percent and relative time (`LocaleData.DigitZero`), and
  `LocaleFormat.Digits(locale, text)` does it for numbers a view composes itself (the clock readout
  and its local offset, calendar day numbers, hour labels and "+N"). Arabic does: Arabic-Indic
  ٠–٩ with ٫ decimal, ٬ grouping and ٪ (CLDR "arab"); so does Persian, with the Extended Arabic-Indic
  ۰–۹ (U+06F0, CLDR "arabext", Windows' fa-IR default) and the same marks. Thai, Telugu, Tamil,
  Gujarati and Punjabi keep Latin digits: Windows' th-TH, te-IN, ta-IN, gu-IN and pa-IN default to
  them (native digits are an opt-in there). Urdu keeps Latin digits (Windows' ur-PK and
  CLDR default); Bengali keeps Latin ([S-1114]). The swap is one character for one, so the clock's
  character-count type ladder and the agenda's measured time column (measured on the language's own
  "00:00") see the digits that are drawn. Never applied to text that must stay as written: URLs,
  addresses, stock symbols, "UTC+2", what the user typed.
- **[S-1116]** No digits typed into prose: a number in a string ("Last {count} days", "Reset to
  {percent}", "{minutes}-minute steps", "{zero} is off") is a placeholder in every language, filled
  from code through `LocaleFormat`, so Arabic and Persian draw it in their own digits. Names that
  merely contain digits stay Latin and are listed in the test's allow-list: ports (993, 65535), key
  names (F2), formats (MP4), heading levels (H1), chart ranges (1D, 5D); the shell's `%1` insert is
  not prose. A Core test fails on any other Latin digit in the Arabic or Persian files, and the
  module test host runs the same rule over every module's own table, with the modules' share of the
  allow-list (by widget and key) beside it.
- **[S-1113]** Right to left: Arabic, Urdu and Persian (`TextDirection.IsRightToLeft`). The direction is set
  on the roots whose whole content is text-like UI — the app-layout editor, each card, the edit bar,
  the view bar, the notices, the placement hint, the anchor menus on the bare surface open from —
  and never on a desktop surface itself: its canvases, the hit region (`SetWindowRgn`), the rubber
  band and every stored geometry stay physical, so no widget moves when the language changes and
  `WidgetArea`/view-bar fit (widths and heights only) are unchanged. Flyouts, menus and
  tooltips take the direction of the element they open on. Kept left to right on purpose: a card's
  resize grips (physical corners), media transport and the seek bar (Music, the Gallery slideshow),
  charts over time (meter sparklines, Stocks, Screen time, the Sun's day arc), the audio spectrum and
  the analog clock face. Numbers stay left-to-right runs by the bidi algorithm. Directional icons
  mirror (`TextDirection.MirrorsGlyph`: back, forward, chevrons, send, reply, undo/redo, return,
  open outside, sign out, bulleted and checked lists, via `FontIcon.MirroredWhenRightToLeft`);
  play/previous/next never do. The layout editor's caption buttons stay where Windows draws them
  (right); a right-to-left title bar keeps their width clear at its start.
- **[S-1114]** Fonts per language follow Karpo's rule: no font is named per language, the layout tag
  (`TextDirection.LayoutTag`, the language with its main region) makes DirectWrite's fallback pick
  the script's Windows UI face — Nirmala UI for Devanagari (hi, mr) and Bengali, Segoe UI for
  Latin (incl. Dutch and Turkish), Cyrillic, Vietnamese, Arabic and Urdu, Yu Gothic UI for
  Japanese, Microsoft YaHei UI for Simplified Chinese (zh-Hans), Malgun Gothic for Korean (ko-KR),
  Microsoft JhengHei UI for Traditional Chinese (zh-TW), Nirmala UI for Telugu, Tamil, Gujarati and
  Gurmukhi (te-IN, ta-IN, gu-IN, pa-IN), Leelawadee UI for Thai (th-TH), Segoe UI for Persian (fa-IR),
  Hausa (ha-NG, with its hooked letters), Swahili (sw-KE) and Filipino (fil-PH). No Nastaliq for Urdu: "Urdu Typesetting" ships only with the Urdu language
  pack, and its tall lines would overflow the line-height budgets. Bengali is tagged bn-IN rather
  than bn-BD: Windows' bn-BD digits are Bengali and run about a quarter wider than the Latin advance
  the type ladder measures, which clipped the tall clock.
- Ported from `main`: 1,673 of the original's 1,748 keys with all nine translations (key names
  kept; `folder.showHidden_`/`showExt_` → `showHiddenMenu`/`showExtMenu`; `shortcut.appCountOne/Other`
  and `binCountOne/Other` → plural keys; `<br/>` → newline; `settings.language.system` takes the
  translations of `settings.theme.system`). Dropped as out of scope: tray, updater, telemetry consent,
  Lemon Squeezy key activation, newsletter, pop-out, always-on-top, YouTube. Not built yet (with the
  extraction round): replacing the literals, rich text (`tm`), the literal scanner (`i18nScan`), the
  widget picker's translated + English search names. Polish plural keys have only
  one/other until translated (few/many fall back to other). The CLDR tables want a native-speaker
  review in the translation wave. Not verified live: the language switch in the running app (no app
  run here); the General row was checked with the settings window's render, since gone ([S-3585]).
