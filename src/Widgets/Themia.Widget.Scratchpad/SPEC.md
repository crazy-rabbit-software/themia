# Scratchpad (PJ)

The module `scratchpad` ([S-6911]): a pad to draw on, with the original's inks and nibs, an eraser,
undo, clear and full screen; the drawing is the widget's config. Its tags are this file's alone; the
root `SPEC.md` holds the host's sections (the widgets' one confirmation [S-1500], the keyboard lease
[S-800], the colour picker [S-1549], the ladder rules [S-660]..[S-666]).

Owning files: everything in this folder: `ScratchpadModule.cs` (descriptor, view factory, menu
lines, JSON context, glyph), `ScratchpadConfig.cs`, `InkGeometry.cs` (the strokes as stored, thinning,
the eraser), `InkPalette.cs` (the inks and nibs), `ScratchpadLayout.cs` (the ink bar's ladder), `ScratchpadView*.cs`, `ScratchpadMenu.cs` (its
properties-menu lines), `Preview/` (Debug renders), `Localization/Locales/` (its own `ScratchpadStr`, 30 languages).
Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- **[S-651]** The scratchpad's Undo (greyed with nothing to undo) and Full screen are the ink bar's last
  group, after the eraser (they come and go with Show tools; the head holds the name alone, [S-20240]). Clear the drawing is the card menu's command
  while there is a drawing, behind the widgets' one confirmation asked beside the widget ([S-1500]);
  the ink bar's eraser is the one ([S-1498]). A hidden eraser is switched off.
- **[S-1497]** Scratchpad ink bar (original S-02 toolbar): six preset inks (`InkPalette`, shared
  with the pen colour's swatches on the properties menu, [S-1501]) and the original's three nibs
  2/4/8 px at the foot of the pad, whole, while Ink bar is on ([S-11205]); nothing more on a larger
  pad (the stroke count at W ≥ Expanded is retired, concise widgets). The bar is a
  row of 28 tools on the card's bottom inset ([S-6716]), each a subtle button (the subtle fills on
  hover and press, no border): an ink a 16 dot in its colour (a data colour, `Family.Data`,
  [S-6705]), a nib a dot of its width + 2 in the secondary role, the chosen ink and nib ringed by a 24
  ring of stroke 2 in the accent; inks, nibs and the eraser in groups 8 apart. The inks are six
  swatches of the host's one palette ([S-1549]), named by it: Default blue, Pale red, Gold, Mint
  light, Iris spring and Light gray (G6: they were the module's own Blue, Rose, Amber, Emerald,
  Violet and Chalk; a stroke keeps the colour it was drawn in). Picking an ink or a nib leaves the
  eraser. An empty pad says "Draw here" in the Status row at its top ([S-6714]), never taking the
  pointer. Not ported: export as PNG.
- **[S-20240]** **The scratchpad's head** (owner, 2026-12-22: "scratchpad should also get the header"): the head base (root
  [S-18800]) on the card's top edge, the pad right under it. Its title is the widget's name, "Scratchpad", until
  the user gives the pad one of its own **[S-20299]** (a double-click on it or the card menu's Rename, root [S-20300]); its tools stay on
  the ink bar at the foot. **It has no search** (owner, the same day: "not all of the headers have to implement search."): a
  drawing is strokes, there are no words in it to find. Counted in the sizing by the head's 30 (`HeadLayout.Over`); laid by
  the head base's container (`HeadFrame`, root [S-20290]). Rolled up it shows no overview: a drawing has nothing to count. A card placed before keeps its size: its pad is 30 shorter and the drawing, kept in
  the pad's own units, that much flatter. Full screen shows the pad and its toolbar without the head. Tests
  `ScratchpadTests.S11205_`.
- **[S-14267]** *(The pad stands under the head since [S-20240]; the bar as said.)* **The pad from the top edge, the bar across** (owner, 2026-11-19, WR-1: "there should not be a space at
  the top"; WR-3). The pad owns the card's top edge (`IWidgetTopEdge`, as the spectrum does): the card gives it no inset
  there, so it is drawn on from the edge, its "Draw here" line on that edge. The ink bar runs across the card on its
  bottom inset: the inks, the nibs and the eraser from its start, undo and full screen at its end, its spare room between
  them, its first and last glyphs on the side insets (`ScratchpadLayout.Overhang`, as a line's buttons, [S-6710]); before,
  the bar stood at its start at its own width and left the rest of a wide card's foot (152 at 768) and 18.7 at its end.
  Full screen's toolbar holds the same bar packed. Renders `--render widget scratchpad --state confirm --sizes range`.
- **[S-1498]** The eraser (user requirement: an erasing stylus) is a tool of the ink bar, after the
  nibs, drawn with Windows' eraser glyph, on in the accent's fill with its glyph on it ([S-6706]);
  it is on screen while the bar shows (and on full screen's toolbar). A hidden eraser never leaves
  the pad erasing. It removes the whole strokes it touches, as before. A pen's eraser end erases whatever
  tool is chosen, as in Windows Ink.
- **[S-1499]** **Full screen** (user requirement; an ink bar tool): the same pad moves into a windowed
  popup over the whole display and back, so the drawing, the undo history and the gesture are the
  pad's own, nothing copied. On the solid role's fill, a toolbar on the flyouts' chrome at the top
  (the inks, the nibs and the eraser, then undo, clear and Exit full screen, always shown whatever
  Show tools says), and under it the pad at the tile's own shape inside a hairline in the track role
  at the family's radius (the strokes are in pad units; another shape would stretch them), as large
  as the display holds. The tile's button
  leaves it; so does the widget detaching (a view switch, a removal). Needs a live pass: pointer and
  pen input in the popup, a top or side taskbar, mixed DPI.

- **[S-1501]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then **Pen color** (the one colour submenu, [S-3724]:
  the six inks first, no Default since a pen always has a colour, Custom colour and the eyedropper),
  **Pen size** (typed, 1–24 px, [S-3726]); the pad's tools apart from the pen (user request
  2026-10-19) are its part `tools`, **Show tools** in the Controls card at the top ([S-19003]: the ink bar with Undo and
  Full screen, [S-651], [S-1497]). Clearing the drawing stays on the pad (its card menu), behind its
  confirmation ([S-1500]). It paints no item fill, so it has no Item background or Item text
  ([S-6570], [S-6571]).
  (Tests `ScratchpadMenuTests`.)
- **[S-11205]** Converted to the sizing ([S-2438]): a free range, 200..800 wide and 160..600 high (a new
  one 384 × 260 with the ink bar, 320 × 260 without) under the head's 30 ([S-20240]: 190 high at least, 290 new,
  `ScratchpadLayout.Sizing`); the pad takes what the card has. The ink bar is Show tools'
  (on by default): one row of 28 (inks, nibs, eraser, undo, full screen), whole from 384 across; it leaves a smaller card as
  [S-20848] says.
- **[S-20848]** **A small scratchpad** (`PadForms`, root [S-20840]), the richest first: the title bar, the pad and the whole ink bar; the bar
  without its nibs (under 384 across); the title bar and the pad ([S-20856]); the pad alone. The drawing is whole in every one ([S-20855]),
  its lines thinner where it is drawn under 200 × 160, never under the thinnest pen. A bar that leaves takes the eraser's
  mode with it. Tests `PadFormsTests`. Renders `--state drawing|empty`.
- **[S-20855]** **A drawing keeps its proportions** (`PadFrame`): the pad's shape is kept with it (`ScratchpadConfig.Shape`; none: a new pad's), and on
  a pad of another shape it stands whole in the middle, the room beside it free, never stretched. A stroke may go anywhere: the drawing
  then takes the pad's shape, every point staying where it is seen. Where the pad is the whole card the drawing keeps the small card's inset.
- **[S-20856]** **The ink bar comes with inks or not at all**: its nibs leave first, then all of it, so there is never an eraser without a pen; it
  stands only where 120 of pad stay under it, the title bar only where 72 do. A pad without it has Full screen, where all of it is, on its card menu.

Needs a manual pass: pen, touch and mouse drawing on the live desktop at every tier, and full
screen on a top or side taskbar and mixed DPI ([S-1499]).
