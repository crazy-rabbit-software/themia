# Scratchpad (PJ)

The module `scratchpad` ([S-6911]): a pad to draw on, with the original's inks and nibs, an eraser,
undo, clear and full screen; it shows one of the drawings kept on this PC. Its tags are this file's alone; the
root `SPEC.md` holds the host's sections (a widget's popup [S-1500], the keyboard lease
[S-800], the colour picker [S-1549], the ladder rules [S-660]..[S-666]).

Owning files: everything in this folder: `ScratchpadModule.cs` (descriptor, view factory, menu
lines, JSON context, glyph), `ScratchpadConfig.cs`, `InkGeometry.cs` (the strokes as stored, thinning,
the eraser), `InkPalette.cs` (the inks and nibs), `ScratchpadLayout.cs` (the sizing), `PadLayout.cs` (the forms and the tools laid),
`PadDrawing.cs` (a drawing as its file holds it), `PadPage.cs` (a widget's hold on the one it shows), `PadFrame.cs` (where the drawing stands and how it grows), `PadHistory.cs` (undo), `ScratchpadView*.cs`, `ScratchpadMenu.cs` (its
properties-menu lines), `Preview/` (Debug renders), `Localization/Locales/` (its own `ScratchpadStr`).
Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- **[S-24568]** **Which drawing it shows** (owner, 2026-12-26: "for the task list you should also be able to select the tasklist on the
  topright somewhere like the notes allows it. same should be implemented for scratchpad"): the title bar's picker, root [S-24560], the first of
  the bar's buttons: every drawing kept on this PC (root [S-24565]) with when it was last drawn on, the shown one checked, then New drawing, which
  shows it. Full screen has the name and the same picker at the start of its toolbar; another drawing brings its own paper. The widget's page has the
  same as the **Drawing** line (`DocumentMenuLines`, the notes' own): pick, Rename, New drawing, Delete drawing. A widget with none gets one of its own
  the first time it is shown ("Drawing", "Drawing 2"), never in a picture. **Delete drawing…** is on the card's menu too, behind the
  widgets' one confirmation ([S-1500]). Tests `ScratchpadMenuTests.S24568_`.
- **[S-24567]** **The title is the drawing's name**, renamed in the bar (root [S-18802]), by the card's Rename and on the page, for every widget showing it. A drawing that
  was deleted is told in the pad's place with the way to choose another, and is replaced by none; one whose file is damaged or cannot be read is
  told and never written over. While the last write failed the bar says "Not saved, trying again" where the words stand beside the name. Undo goes back over this widget's own strokes;
  another drawing, or a stroke from another widget, starts it again. Tests `PadPageTests`.
- **[S-21717]** **A new scratchpad is 300 × 230** (`ScratchpadLayout.Sizing`: 300 × 200 of pad and tools under the head's 30); its card takes any size.
- **[S-21711]** **The forms** (`PadLayout`), by the card's shape: from 160 × 160 the title bar, the pad and a row of tools at its foot; from 90 high without
  the bar the pad and its row; under 90 high one line, the drawing's picture, the name from 200 wide (whole, in Caption where it must be, or not at all), the tools that fit; under
  60 wide, and in a narrow tall card, the picture alone, a pencil while nothing is drawn. Where the pad is not drawn on (the line, the picture) a click
  opens full screen, where all tools are. In a line the name's step is the one it has in the highest line, so
  it never falls in a higher card. The part Show tools off leaves the pad its row's room. Tests `PadLayoutTests`.
- **[S-21712]** **The tools give way in one order** and never grow: a button is 24 with a glyph or a dot of 16 whatever the card. All six inks from 300 wide, the nibs
  where they fit beside them, else the chosen nib (from 200, beside the tools at the end, so it is not read as one more ink) and the chosen ink, each opening its choices in a popup of its own ([S-1500]); the eraser, undo and full
  screen at the end, clear and full screen in the title bar where that stands, beside the way to another drawing ([S-24568]; undo was there too until 2026-12-26: a bar has two buttons). The first and the last glyph stand on the inset, on a Transparent card at its edges.
- **[S-21713]** **The drawing keeps its scale** (`PadFrame`): its paper stands centred in the pad as it was drawn, never larger, moved only as far as the ink
  must to stay whole with its air (12 as made, less where the paper ends). Only where that does not fit is it drawn smaller, whole inside the card's own inset,
  the one the tools stand on (12, at every edge of the card; none on a Transparent card, as the bar), its lines thinner with it and never under 1.25; and never smaller in a larger card: where a title bar, a row or a button comes in, the cards before it already show it at that scale. For that the width it was made at is kept
  beside its shape (`PadDrawing.Across`, in DIPs; the strokes are stored as before, in the unit square). A drawing with none is taken
  to be a new card's 300 across. The picture in a small card is the ink alone, in the middle. Tests `PadFrameTests`.
- **[S-21714]** A stroke may go anywhere on the pad: a stroke past the drawing's paper, or one on paper that reaches past the pad, makes the pad the
  paper, every point staying where it is seen, those an undo can bring back too. So nothing moves as the pen is lifted; only
  where the drawing is shown smaller than made does a stroke into the card's inset make it smaller again, to stand inside it.
- **[S-21715]** An empty pad says "Draw here" in its middle, never taking the pointer; a line says it after the name where both stand whole, else "Draw", else the
  pencil: no word is cut.
- **[S-21716]** On a Transparent card the title bar, the pad and the tools reach the card's edges (`IWidgetInset` None, `HeadFrame.Apart`).
- **[S-651]** Undo (greyed with nothing to undo), Clear everything ([S-24594]) and Full screen are the last tools ([S-21712]);
  the eraser is the one of [S-1498]. A hidden eraser is switched off.
- **[S-24594]** **Clear everything** (owner, 2026-12-26: "scratchpad should have a clear everything button as well"): a button in the title bar beside
  Full screen (one part with it, Undo is in the tool row), greyed while nothing is drawn, on full screen's toolbar, and a line of the card's menu while there is a drawing. It asks
  nothing, because Undo brings every stroke back in its order (`PadHistory`, 32 steps): the button, Ctrl+Z after a click on the pad and in full
  screen, and **Undo** on the card's menu while there is something to undo. The steps are the running widget's: they are gone with a change of view
  or a restart. Ctrl+Z on the pad stays the pad's with nothing left to undo. Tests `PadHistoryTests`.
- **[S-1497]** The pens: six preset inks (`InkPalette`, shared with the pen colour's swatches on the properties menu, [S-1501]) and the original's
  three nibs 2/4/8 px. An ink is a 16 dot in its colour (a data colour, `Family.Data`, [S-6705]), a nib a dot of its width + 2 in the secondary
  role, the chosen ones ringed in the accent; each a subtle button (the subtle fills on hover and press, no border). The inks are six
  swatches of the host's one palette ([S-1549]), named by it: Default blue, Pale red, Gold, Mint
  light, Iris spring and Light gray. Picking an ink or a nib leaves the eraser. Not ported: export as PNG.
- **[S-20240]** **The scratchpad's head** (owner, 2026-12-22: "scratchpad should also get the header"): the head base (root
  [S-18800]) on the card's top edge, the pad right under it. Its title **[S-20299]** is the
  drawing's name ([S-24567]); its tools are [S-21712]'s. **It has no search** (owner, the same day: "not all of the headers have to implement search."): a
  drawing is strokes, there are no words in it to find. Counted in the sizing by the head's 30 (`HeadLayout.Over`); laid by
  the head base's container (`HeadFrame`, root [S-20290]). Rolled up it shows no overview: a drawing has nothing to count. Full screen shows the pad and its toolbar without the head. Tests
  `ScratchpadTests.S21717_`.
- **[S-1498]** The eraser (user requirement: an erasing stylus) is a tool after the
  pens, drawn with Windows' eraser glyph, on in the accent's fill with its glyph on it ([S-6706]). A hidden eraser never leaves
  the pad erasing. It removes the whole strokes it touches. A pen's eraser end erases whatever
  tool is chosen, as in Windows Ink.
- **[S-1499]** **Full screen** (user requirement; one of its tools), the one of every widget (root [S-23710]): the same pad moves over the whole
  display and back, so the drawing, the undo history and the gesture are the pad's own, nothing copied. On the card's own ground (root [S-23711]), a toolbar at the top
  (the inks, the nibs and the eraser, then undo, clear everything and Exit full screen, always shown whatever
  Show tools says), and under it a sheet of the pad's shape, with the whole drawing in it, inside a hairline in the track role
  at the family's radius, as large as the display holds: the one place a drawing is shown enlarged. Needs a live pass: pointer and
  pen input in the popup, a top or side taskbar, mixed DPI.

- **[S-1501]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. The drawing it shows ([S-24568]), then **Pen color** (the one colour submenu, [S-3724]:
  the six inks first, no Default since a pen always has a colour, Custom colour and the eyedropper),
  **Pen size** (typed, 1–24 px, [S-3726]); the pad's tools apart from the pen (user request
  2026-10-19) are its part `tools`, **Show tools** in the Controls card at the top ([S-19003]: the pens, the eraser, undo and
  full screen, [S-21712]; Full screen is on the card menu too, with or without them). Clearing the drawing stays on the pad ([S-24594]). It paints no item fill, so it has no Item background or Item text
  ([S-6570], [S-6571]).
  (Tests `ScratchpadMenuTests`.)

Needs a manual pass: pen, touch and mouse drawing on the live desktop at every tier, and full
screen on a top or side taskbar and mixed DPI ([S-1499]).
